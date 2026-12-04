using System;
using UnityEngine;

namespace VRWebSwing
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class SwingMotor : MonoBehaviour
    {
        public SwingSettings settings;
        public SwingInput input;
        public WebRope rope;
        public SwingCourse course;
        public Vector3 Velocity { get; private set; }
        public Vector3 PreviousPosition { get; private set; }
        public bool Grounded { get; private set; }
        public bool Paused { get; private set; }
        public int ResetVersion { get; private set; }
        public event Action MotionReset;
        public event Action OriginShifted;
        public Vector3 BodyCenter => body.center;
        public float BodyRadius => body.radius;
        public Vector3 SteeringDirection
        {
            get
            {
                Vector3 forward = Vector3.ProjectOnPlane(input.head.forward, Vector3.up).normalized;
                return forward * input.Move.y + Vector3.Cross(Vector3.up, forward) * input.Move.x;
            }
        }
        public Vector3 Pivot => transform.position + Vector3.up * settings.pivotHeight;
        CharacterController body;
        float correctionUsed;
        readonly RaycastHit[] hazardHits = new RaycastHit[16];
        readonly Collider[] hazardOverlaps = new Collider[16];
        void Awake() { body = GetComponent<CharacterController>(); }
        void FixedUpdate()
        {
            PreviousPosition = transform.position;
            while (input.TryConsume(out SwingCommand command))
            {
                switch (command.kind)
                {
                    case SwingCommandKind.Restart: course.Restart(); return;
                    case SwingCommandKind.Respawn: course.Respawn(); return;
                    case SwingCommandKind.Attach:
                        if (!Paused && course.State != CourseState.Complete) rope.TryAttach(command.ray, command.hand, Pivot);
                        break;
                    case SwingCommandKind.ToggleWeb:
                        if (!Paused && course.State != CourseState.Complete)
                        {
                            if (rope.Attached && rope.Owner == command.hand) rope.Release(command.hand);
                            else rope.TryAttach(command.ray, command.hand, Pivot);
                        }
                        break;
                    case SwingCommandKind.Release: rope.Release(command.hand); break;
                    case SwingCommandKind.ManualReelStart:
                        if (!Paused && course.State != CourseState.Complete && rope.Attached &&
                            (!command.ownerBoundInput || rope.Owner == command.hand))
                            rope.SetManualReelActive(true);
                        break;
                    case SwingCommandKind.ManualReelStop:
                        if (!command.ownerBoundInput || (rope.Attached && rope.Owner == command.hand))
                            rope.SetManualReelActive(false);
                        break;
                    case SwingCommandKind.Jump:
                        if (!Paused && Grounded) { Velocity = new Vector3(Velocity.x, settings.jumpSpeed, Velocity.z); Grounded = false; }
                        break;
                }
            }
            if (Paused || course.State == CourseState.Complete) return;
            Vector3 direction = SteeringDirection;
            float dt = Time.fixedDeltaTime;
            Velocity = SwingMotionMath.IntegrateVelocity(Velocity, direction, Grounded, settings, dt);
            int steps = Mathf.Max(1, Mathf.CeilToInt(Velocity.magnitude * dt / settings.collisionStep));
            correctionUsed = 0;
            for (int i = 0; i < steps; ++i)
            {
                Vector3 previous = transform.position;
                CollisionFlags flags = body.Move(Velocity * (dt / steps));
                Grounded = (flags & CollisionFlags.Below) != 0 || (Velocity.y <= 0 && ProbeGround());
                if (Grounded && Velocity.y < 0) Velocity = new Vector3(Velocity.x, 0, Velocity.z);
                if (rope.Attached)
                {
                    Vector3 correction = RopeMath.Correction(Pivot, rope.Anchor, rope.Length);
                    correctionUsed += correction.magnitude;
                    if (correctionUsed > settings.maxCorrection) rope.Detach("Correction budget exceeded");
                    else
                    {
                        if (correction.sqrMagnitude > 0) body.Move(correction); // capsule sweep; never teleport through walls
                        if (Vector3.Distance(Pivot, rope.Anchor) > rope.Length + settings.ropeTolerance)
                            rope.Detach("Wall blocked rope constraint");
                        else if (Vector3.Distance(Pivot, rope.Anchor) >= rope.Length - 0.001f)
                            Velocity = RopeMath.RemoveOutwardVelocity(Velocity, Pivot, rope.Anchor);
                    }
                }
                if (course.CheckSegment(previous, transform.position)) return;
            }
            Vector3 beforeReel = transform.position;
            ApplyReel(dt);
            if (course.CheckSegment(beforeReel, transform.position)) return;
            if (TouchesHazard(PreviousPosition, transform.position, out Transform hazard)) { course.Die(DeathCause.Laser, hazard); return; }
            if (transform.position.y < settings.failHeight) course.Die(DeathCause.Fall);
        }
        // Thin hazard triggers (lasers) can be skipped by a 0.7m step, so sweep the whole frame path plus the end pose.
        bool TouchesHazard(Vector3 from, Vector3 to, out Transform hazard)
        {
            hazard = null;
            float half = Mathf.Max(0, body.height * 0.5f - body.radius);
            Vector3 top = from + body.center + Vector3.up * half, bottom = from + body.center - Vector3.up * half;
            Vector3 delta = to - from;
            float distance = delta.magnitude;
            if (distance > 0.0001f)
            {
                int count = Physics.CapsuleCastNonAlloc(top, bottom, body.radius, delta / distance, hazardHits, distance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
                for (int i = 0; i < count; ++i)
                    if (HitHazard(hazardHits[i].collider)) { hazard = hazardHits[i].collider.transform; return true; }
            }
            int overlaps = Physics.OverlapCapsuleNonAlloc(top + delta, bottom + delta, body.radius, hazardOverlaps,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < overlaps; ++i)
                if (HitHazard(hazardOverlaps[i])) { hazard = hazardOverlaps[i].transform; return true; }
            return false;
        }
        static bool HitHazard(Collider collider)
        {
            if (!collider || !collider.isTrigger || !collider.TryGetComponent(out LaserTrigger laser)) return false;
            laser.OnPlayerHit();
            return true;
        }
        void ApplyReel(float dt)
        {
            if (!rope.Reeling) return;
            float remaining = Mathf.Max(0, settings.maxCorrection - correctionUsed);
            float nextLength = rope.NextReelLength(rope.Length, dt, remaining);
            Vector3 correction = RopeMath.Correction(Pivot, rope.Anchor, nextLength);
            if (correction.magnitude > remaining) return; // defer rather than exceed the normal correction budget
            if (correction.sqrMagnitude > 0)
            {
                CollisionFlags flags = body.Move(correction);
                Grounded = (flags & CollisionFlags.Below) != 0 || (Velocity.y <= 0 && ProbeGround());
            }
            // Tighter tolerance for reeling prevents repeated length reductions through a blocked capsule.
            if (Vector3.Distance(Pivot, rope.Anchor) > nextLength + 0.001f)
            {
                rope.StopReeling(); return; // retain the old valid rope length, do not push through the obstacle
            }
            rope.CommitReelLength(nextLength);
            if (Vector3.Distance(Pivot, rope.Anchor) >= rope.Length - 0.001f)
                Velocity = RopeMath.RemoveOutwardVelocity(Velocity, Pivot, rope.Anchor);
        }
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            float inward = Vector3.Dot(Velocity, hit.normal);
            if (inward < 0) Velocity -= hit.normal * inward;
        }
        bool ProbeGround()
        {
            // Small downward moves can stay within the controller skin and report no Below flag.
            Vector3 bottomCenter = transform.position + body.center + Vector3.down * (body.height * 0.5f - body.radius);
            return Physics.SphereCast(bottomCenter + Vector3.up * 0.04f, body.radius * 0.9f, Vector3.down,
                out RaycastHit hit, 0.12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && Vector3.Angle(hit.normal, Vector3.up) <= body.slopeLimit;
        }
        public void TeleportTo(Vector3 feet)
        {
            if (!body) body = GetComponent<CharacterController>();
            body.enabled = false; transform.position = feet; body.enabled = true;
            PreviousPosition = feet;
            ++ResetVersion; Paused = false;
            Velocity = Vector3.zero; Grounded = false; rope.Detach("Reset"); input.Clear();
            MotionReset?.Invoke();
        }
        public void ShiftOrigin(Vector3 offset)
        {
            body.enabled = false; transform.position -= offset; body.enabled = true;
            PreviousPosition -= offset;
            rope.ShiftOrigin(offset);
            input.ShiftOrigin(offset);
            OriginShifted?.Invoke(); // clear prediction coordinates without changing velocity or mask strength
        }
        public void Stop() { Velocity = Vector3.zero; rope.Detach("Stopped"); input.Clear(); ++ResetVersion; MotionReset?.Invoke(); }
        public void SetPaused(bool paused) { Paused = paused; Stop(); PreviousPosition = transform.position; }
        void OnDisable() { Velocity = Vector3.zero; Grounded = false; if (rope) rope.Detach("Motor disabled"); }
        void OnDrawGizmosSelected()
        {
            if (!settings) return;
            Gizmos.color = Color.yellow; Gizmos.DrawSphere(Pivot, 0.08f); Gizmos.DrawRay(Pivot, Velocity * 0.2f);
        }
    }
}
