using UnityEngine;

namespace VRWebSwing
{
    // One reusable buffer per rope. A full buffer fails closed instead of choosing an arbitrary subset.
    public sealed class WebAimQuery
    {
        public struct PreviewState
        {
            internal float nextAssistSearch;
            internal bool hasCachedHit;
            internal RaycastHit cachedHit;
        }
        enum CenterResult { Miss, Valid, Rejected }
        readonly RaycastHit[] candidates = new RaycastHit[16];

        // Shots always query current physics state, independently of either hand's preview cache.
        public bool Find(Ray ray, Vector3 pivot, SwingSettings settings, int attachMask, out RaycastHit hit)
        {
            hit = default;
            if (ray.direction.sqrMagnitude < 0.000001f) return false;
            ray.direction = ray.direction.normalized;
            var center = FindCenter(ray, pivot, settings, attachMask, out hit);
            if (center != CenterResult.Miss) return center == CenterResult.Valid;
            return AssistEnabled(settings) && FindAssisted(ray, pivot, settings, attachMask, out hit);
        }

        public bool FindPreview(Ray ray, Vector3 pivot, SwingSettings settings, int attachMask,
            float now, ref PreviewState state, out RaycastHit hit)
        {
            hit = default;
            if (ray.direction.sqrMagnitude < 0.000001f) { state = default; return false; }
            ray.direction = ray.direction.normalized;
            // This inexpensive center ray runs every rendered frame, even between assist searches.
            var center = FindCenter(ray, pivot, settings, attachMask, out hit);
            if (center != CenterResult.Miss)
            {
                // Direct hits bypass the cache without restarting the assist-search schedule.
                return center == CenterResult.Valid;
            }
            if (!AssistEnabled(settings)) { state = default; return false; }
            if (now >= state.nextAssistSearch)
            {
                state.nextAssistSearch = now + 1f / Mathf.Max(1, settings.aimPreviewRate);
                state.hasCachedHit = FindAssisted(ray, pivot, settings, attachMask, out state.cachedHit);
                if (state.hasCachedHit) hit = state.cachedHit;
                return state.hasCachedHit;
            }
            // Reuse only the candidate, not its validity. A changed aim, range or foreground wall
            // must invalidate the old marker immediately without launching another sphere sweep.
            if (!state.hasCachedHit || !TryVisibleCandidate(ray, state.cachedHit.point, state.cachedHit.collider,
                pivot, settings, attachMask, out hit))
            {
                state.hasCachedHit = false;
                return false;
            }
            state.cachedHit = hit;
            return true;
        }

        static CenterResult FindCenter(Ray ray, Vector3 pivot, SwingSettings settings, int mask, out RaycastHit hit)
        {
            hit = default;
            if (!Physics.Raycast(ray, out var center, settings.maxAttachDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || !IsAttachable(center.collider, mask))
                return CenterResult.Miss;
            if (!InRange(center.point, pivot, settings)) return CenterResult.Rejected;
            hit = center;
            return CenterResult.Valid;
        }
        static bool AssistEnabled(SwingSettings settings) => settings.aimAssist && settings.aimAssistRadius > 0 && settings.aimAssistAngle > 0;

        bool FindAssisted(Ray ray, Vector3 pivot, SwingSettings settings, int attachMask, out RaycastHit hit)
        {
            hit = default;
            int count = Physics.SphereCastNonAlloc(ray, settings.aimAssistRadius, candidates,
                settings.maxAttachDistance, attachMask & Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == candidates.Length) return false;
            float bestDot = -1, bestDistance = float.PositiveInfinity;
            int bestId = int.MaxValue;
            bool found = false;
            for (int i = 0; i < count; ++i)
            {
                var candidate = candidates[i];
                // Initial overlaps have an undefined sweep contact point; never attach to that point.
                if (candidate.distance <= 0 || !TryVisibleCandidate(ray, candidate.point, candidate.collider,
                    pivot, settings, attachMask, out var visible)) continue;
                Vector3 delta = visible.point - ray.origin;
                float distance = delta.magnitude;
                float dot = Vector3.Dot(ray.direction, delta / distance);
                int id = visible.collider.GetInstanceID();
                if (found && (dot < bestDot || (dot == bestDot &&
                    (distance > bestDistance || (distance == bestDistance && id >= bestId))))) continue;
                bestDot = dot; bestDistance = distance; bestId = id;
                hit = visible; found = true;
            }
            return found;
        }

        static bool TryVisibleCandidate(Ray ray, Vector3 point, Collider target, Vector3 pivot,
            SwingSettings settings, int mask, out RaycastHit hit)
        {
            hit = default;
            if (!IsAttachable(target, mask) || !target.enabled || !target.gameObject.activeInHierarchy || target.isTrigger) return false;
            Vector3 delta = point - ray.origin;
            float distance = delta.magnitude;
            float minimumDot = Mathf.Cos(settings.aimAssistAngle * Mathf.Deg2Rad);
            if (distance <= 0.001f || distance > settings.maxAttachDistance
                || Vector3.Dot(ray.direction, delta / distance) < minimumDot) return false;
            // Refresh the actual surface point/normal and reject any foreground wall or other building.
            if (!Physics.Raycast(ray.origin, delta / distance, out var visible, distance + 0.02f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || visible.collider != target || !InRange(visible.point, pivot, settings)) return false;
            delta = visible.point - ray.origin;
            distance = delta.magnitude;
            if (distance <= 0.001f || distance > settings.maxAttachDistance
                || Vector3.Dot(ray.direction, delta / distance) < minimumDot
                || Vector3.Cross(ray.direction, delta).magnitude > settings.aimAssistRadius + 0.001f) return false;
            hit = visible;
            return true;
        }
        static bool IsAttachable(Collider target, int mask) => target && ((1 << target.gameObject.layer) & mask & Physics.DefaultRaycastLayers) != 0;
        static bool InRange(Vector3 point, Vector3 pivot, SwingSettings settings)
        {
            float distance = Vector3.Distance(pivot, point);
            return distance >= settings.minRopeLength && distance <= settings.maxRopeLength && distance <= settings.maxAttachDistance;
        }
    }
}
