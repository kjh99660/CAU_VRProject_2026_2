using UnityEngine;

namespace VRWebSwing
{
    [DefaultExecutionOrder(200)]
    public sealed class WebRope : MonoBehaviour
    {
        public Transform aimMarkerL, aimMarkerR, aimMarker;
        public LineRenderer LaserL, LaserR;

        public SwingSettings settings;
        public SwingInput input;
        public LineRenderer line;
        
        [Tooltip("Static attachable surfaces. Walls outside this mask still occlude aiming.")] public LayerMask attachMask = 1 << 8;
        public bool Attached { get; private set; }
        public Vector3 Anchor { get; private set; }
        public Transform AnchorSurface { get; private set; }
        public float Length { get; private set; }
        public float TargetLength { get; private set; }
        public bool HasFloorSample { get; private set; }
        public float SampledFloorY { get; private set; }
        public bool FloorClearanceLimited { get; private set; }
        public bool ManualReelActive { get; private set; }
        public float ManualReelTargetLength => Mathf.Max(settings.minRopeLength,
            Mathf.Min(settings.maxRopeLength, settings.manualReelMinLength));
        public bool Reeling => Attached &&
            ((settings.autoShortenForFloor && TargetLength < Length - 0.001f) ||
             (ManualReelActive && ManualReelTargetLength < Length - 0.001f));
        public SwingHand Owner { get; private set; }
        public string Status { get; private set; } = "Ready";
        
        public bool CanAttachL { get; private set; }
        public bool CanAttachR { get; private set; }

        public bool CanAttach { get; private set; }
        public int StateVersion { get; private set; }
        public int SuccessfulShots { get; private set; }
        public int FailedShots { get; private set; }

        void Awake()
        {
            // Layer 8 is the endless demo's explicit building-layer contract. None cannot fire at any surface.
            var motor = GetComponent<SwingMotor>();
            if (attachMask.value == 0 && motor && motor.course && motor.course.IsEndless)
                attachMask = 1 << 8;
        }

        readonly WebAimQuery aimQuery = new WebAimQuery();
        public bool FindAnchor(Ray ray, out RaycastHit hit) => aimQuery.Find(ray,
            transform.position + Vector3.up * settings.pivotHeight, settings, attachMask.value, out hit);

        public bool TryAttach(Ray ray, SwingHand hand, Vector3 pivot)
        {
            if (!aimQuery.Find(ray, pivot, settings, attachMask.value, out RaycastHit hit)) { ++FailedShots; Status = "Miss (previous web preserved)"; return false; }
            float distance = Vector3.Distance(pivot, hit.point);
            Anchor = hit.point; Length = distance; Owner = hand; Attached = true; ManualReelActive = false;
            AnchorSurface = hit.collider.transform;
            PlanFloorReel(pivot, hit.normal);
            ++StateVersion; ++SuccessfulShots; Status = "Attached: " + hand;
            if (hit.collider.TryGetComponent(out FragileAnchor fragile)) fragile.OnRopeAttached(this);
            return true;
        }

        void PlanFloorReel(Vector3 pivot, Vector3 surfaceNormal)
        {
            TargetLength = Length; HasFloorSample = FloorClearanceLimited = false; SampledFloorY = 0;
            if (!settings.autoShortenForFloor) return;
            // A fixed, one-shot sample set, not a continuous ground search or full-circle simulation.
            Vector3 outsideWall = Vector3.ProjectOnPlane(surfaceNormal, Vector3.up).normalized * settings.floorProbeOffset;
            Vector3 underAnchor = Anchor + outsideWall;
            SampleFloor(underAnchor);
            SampleFloor(new Vector3(pivot.x, Anchor.y, pivot.z));
            SampleFloor(Vector3.Lerp(underAnchor, new Vector3(pivot.x, Anchor.y, pivot.z), 0.5f));
            if (!HasFloorSample) return;
            float allowed = Anchor.y - SampledFloorY - settings.pivotHeight - settings.floorClearance;
            FloorClearanceLimited = allowed < settings.minRopeLength;
            TargetLength = RopeMath.FloorLimitedLength(Length, Anchor.y, SampledFloorY,
                settings.pivotHeight, settings.floorClearance, settings.minRopeLength);
        }
        void SampleFloor(Vector3 column)
        {
            // Start just below the attach height so overhead targets do not count as the floor.
            Vector3 origin = new Vector3(column.x, Anchor.y - 0.05f, column.z);
            int mask = settings.floorMask.value & Physics.DefaultRaycastLayers;
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, settings.floorProbeDistance, mask, QueryTriggerInteraction.Ignore)
                || hit.normal.y < settings.floorNormalMinY) return;
            if (!HasFloorSample || hit.point.y > SampledFloorY) SampledFloorY = hit.point.y;
            HasFloorSample = true;
        }
        // Called only after the motor's collision-aware correction succeeds.
        public void SetManualReelActive(bool active)
        {
            ManualReelActive = active && Attached && Length > ManualReelTargetLength + 0.001f;
        }
        public float NextReelLength(float current, float dt, float remainingCorrection)
        {
            float next = current;
            if (settings.autoShortenForFloor && TargetLength < current - 0.001f)
                next = Mathf.Min(next, RopeMath.ReelLength(current, TargetLength, settings.floorReelSpeed, dt, remainingCorrection));
            if (ManualReelActive && ManualReelTargetLength < current - 0.001f)
                next = Mathf.Min(next, RopeMath.ReelLength(current, ManualReelTargetLength, settings.manualReelSpeed, dt, remainingCorrection));
            return next;
        }
        public void CommitReelLength(float length)
        {
            float lowerLimit = TargetLength;
            if (ManualReelActive) lowerLimit = Mathf.Min(lowerLimit, ManualReelTargetLength);
            Length = Mathf.Clamp(length, lowerLimit, Length);
        }
        public void StopReeling() { TargetLength = Length; ManualReelActive = false; Status = "Reel stopped by obstacle"; }
        public void Release(SwingHand hand) { if (Attached && Owner == hand) Detach("Released"); }
        public void Detach(string reason)
        {
            if (Attached) ++StateVersion;
            Attached = false; ManualReelActive = false; AnchorSurface = null; TargetLength = Length; HasFloorSample = FloorClearanceLimited = false; Status = reason;
        }
        public void ShiftOrigin(Vector3 offset)
        {
            if (Attached) Anchor -= offset;
            previewStateL = previewStateR = default;
            if (aimMarkerL) aimMarkerL.position -= offset;
            if (aimMarkerR) aimMarkerR.position -= offset;
        }
        WebAimQuery.PreviewState previewStateL, previewStateR;
        RaycastHit previewL, previewR;
        void LateUpdate()
        {
            if (line)
            {
                line.enabled = Attached;
                if (Attached) { line.SetPosition(0, input.Hand(Owner).position); line.SetPosition(1, Anchor); }
            }
            Vector3 pivot = transform.position + Vector3.up * settings.pivotHeight;
            CanAttachL = aimQuery.FindPreview(input.Aim(SwingHand.Left), pivot, settings, attachMask.value,
                Time.unscaledTime, ref previewStateL, out previewL);
            if (!input.IsVR) { CanAttachR = CanAttachL; previewR = previewL; }
            else CanAttachR = aimQuery.FindPreview(input.Aim(SwingHand.Right), pivot, settings, attachMask.value,
                Time.unscaledTime, ref previewStateR, out previewR);
            CanAttach = CanAttachL || CanAttachR;
            UpdateMarker(aimMarkerL, CanAttachL && !(Attached && Owner == SwingHand.Left), previewL);
            UpdateMarker(aimMarkerR, CanAttachR && !(Attached && Owner == SwingHand.Right), previewR);
            // Older generated validation scenes have a single marker instead of the two hand markers.
            if (!aimMarkerL && !aimMarkerR)
                UpdateMarker(aimMarker, input.PreviewHand == SwingHand.Left ? CanAttachL : CanAttachR,
                    input.PreviewHand == SwingHand.Left ? previewL : previewR);
            if (LaserL) LaserL.enabled = !(Attached && Owner == SwingHand.Left);
            if (LaserR) LaserR.enabled = !(Attached && Owner == SwingHand.Right);
        }
        static void UpdateMarker(Transform marker, bool visible, RaycastHit hit)
        {
            if (!marker) return;
            marker.gameObject.SetActive(visible);
            if (visible) marker.position = hit.point + hit.normal * 0.04f;
        }
        void OnDisable()
        {
            Detach("Disabled"); if (line) line.enabled = false;
            if (aimMarkerL) aimMarkerL.gameObject.SetActive(false);
            if (aimMarkerR) aimMarkerR.gameObject.SetActive(false);
            if (aimMarker) aimMarker.gameObject.SetActive(false);
            if (LaserL) LaserL.enabled = false; if (LaserR) LaserR.enabled = false;
            CanAttach = CanAttachL = CanAttachR = false; previewStateL = previewStateR = default;
        }
        void OnDrawGizmosSelected()
        {
            if (!Attached) return;
            Gizmos.color = Color.cyan; Gizmos.DrawSphere(Anchor, 0.15f); Gizmos.DrawWireSphere(Anchor, Length);
            if (HasFloorSample)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawLine(Anchor, Anchor + Vector3.down * TargetLength);
                Gizmos.DrawWireCube(new Vector3(Anchor.x, SampledFloorY, Anchor.z), new Vector3(2, 0.02f, 2));
            }
        }
    }
}
