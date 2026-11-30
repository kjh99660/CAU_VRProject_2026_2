using NUnit.Framework;
using UnityEngine;

namespace VRWebSwing.Tests
{
    public sealed class WebAimTests
    {
        GameObject root;
        SwingSettings settings;
        WebAimQuery query;
        readonly Vector3 origin = new Vector3(0, 1000, 0);
        Ray Shot => new Ray(origin, Vector3.forward);
        [SetUp] public void Setup()
        {
            root = new GameObject("Temporary aim test surfaces");
            settings = ScriptableObject.CreateInstance<SwingSettings>(); query = new WebAimQuery();
        }
        [TearDown] public void Cleanup()
        {
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(root);
        }
        BoxCollider Box(float x, float z, int layer = 8, float width = 1)
        {
            var go = new GameObject("Aim test surface"); go.layer = layer;
            go.transform.SetParent(root.transform);
            go.transform.position = origin + new Vector3(x, 0, z);
            var box = go.AddComponent<BoxCollider>(); box.size = new Vector3(width, 2, 1);
            Physics.SyncTransforms(); return box;
        }
        bool Find(out RaycastHit hit) => query.Find(Shot, origin, settings, 1 << 8, out hit);

        [Test] public void NearMissConnectsToRealVisibleSurfaceAndCanBeDisabled()
        {
            var building = Box(0.8f, 10); // Center ray misses by 0.3m.
            Assert.That(Physics.Raycast(Shot, 40), Is.False);
            Assert.That(Find(out var hit), Is.True);
            Assert.That(hit.collider, Is.EqualTo(building));
            Assert.That(Vector3.Distance(building.ClosestPoint(hit.point), hit.point), Is.LessThan(0.001f));
            settings.aimAssist = false; Assert.That(Find(out _), Is.False);
            settings.aimAssist = true; settings.aimAssistRadius = 0; Assert.That(Find(out _), Is.False);
        }
        [Test] public void ExactHitWinsOverCloserOffAxisCandidate()
        {
            Box(0.8f, 10); var exact = Box(0, 20);
            Assert.That(Find(out var hit), Is.True); Assert.That(hit.collider, Is.EqualTo(exact));
        }
        [Test] public void ChoosesSmallestAimAngleInsteadOfUnorderedSweepResult()
        {
            Box(-0.9f, 8); var aligned = Box(0.7f, 12);
            Assert.That(Find(out var hit), Is.True); Assert.That(hit.collider, Is.EqualTo(aligned));
        }
        [Test] public void ForegroundWallBlocksAssistedShot()
        {
            Box(0.8f, 10); Box(0, 5, 0, 4);
            Assert.That(Find(out _), Is.False);
        }
        [Test] public void AngleRadiusRopeAndRayLimitsRemainEnforced()
        {
            Box(0.8f, 10);
            settings.aimAssistAngle = 1; Assert.That(Find(out _), Is.False);
            settings.aimAssistAngle = 3; settings.aimAssistRadius = 0.1f; Assert.That(Find(out _), Is.False);
            settings.aimAssistRadius = 0.5f; settings.maxRopeLength = 5; Assert.That(Find(out _), Is.False);
            settings.maxRopeLength = 40; settings.maxAttachDistance = 9; Assert.That(Find(out _), Is.False);
            settings.maxAttachDistance = 40;
            Assert.That(query.Find(Shot, origin + new Vector3(0.8f, 0, 9.5f), settings, 256, out _), Is.False);
        }
        [Test] public void TriggersNonAttachableAndZeroDirectionAreRejected()
        {
            var target = Box(0.8f, 10); target.isTrigger = true; Physics.SyncTransforms();
            Assert.That(Find(out _), Is.False);
            target.isTrigger = false; target.gameObject.layer = 0; Physics.SyncTransforms();
            Assert.That(Find(out _), Is.False);
            Assert.That(query.Find(new Ray(origin, Vector3.zero), origin, settings, 256, out _), Is.False);
        }
        [Test] public void DirectPreviewUpdatesEveryFrameAndOverridesCachedAssist()
        {
            Box(0.8f, 10);
            var state = new WebAimQuery.PreviewState();
            Assert.That(query.FindPreview(Shot, origin, settings, 256, 10, ref state, out _), Is.True);
            var exact = Box(0, 20);
            Assert.That(query.FindPreview(Shot, origin, settings, 256, 10.001f, ref state, out var first), Is.True);
            Assert.That(first.collider, Is.EqualTo(exact));
            var movedAim = new Ray(origin, new Vector3(0.4f, 0, 20));
            Assert.That(query.FindPreview(movedAim, origin, settings, 256, 10.002f, ref state, out var second), Is.True);
            Assert.That(second.collider, Is.EqualTo(exact));
            Assert.That(Vector3.Distance(first.point, second.point), Is.GreaterThan(0.3f));
        }
        [Test] public void OnlySurroundingSearchWaitsForPreviewInterval()
        {
            var state = new WebAimQuery.PreviewState();
            Assert.That(query.FindPreview(Shot, origin, settings, 256, 10, ref state, out _), Is.False);
            Box(0.8f, 10);
            Assert.That(query.FindPreview(Shot, origin, settings, 256, 10.001f, ref state, out _), Is.False);
            // A shot does not wait for the preview's search interval.
            Assert.That(Find(out _), Is.True);
            Assert.That(query.FindPreview(Shot, origin, settings, 256, 10.1f, ref state, out _), Is.True);
        }
        [TestCase(false)] [TestCase(true)]
        public void CachedAssistImmediatelyInvalidatesWhenAimOrOcclusionChanges(bool wall)
        {
            Box(0.8f, 10);
            var state = new WebAimQuery.PreviewState();
            Assert.That(query.FindPreview(Shot, origin, settings, 256, 10, ref state, out _), Is.True);
            if (wall) Box(0, 5, 0, 4);
            Ray changed = wall ? Shot : new Ray(origin, Vector3.back);
            Assert.That(query.FindPreview(changed, origin, settings, 256, 10.001f, ref state, out _), Is.False);
        }
        [Test] public void DirectHitDoesNotRestartTheAssistSearchTimer()
        {
            var state = new WebAimQuery.PreviewState();
            Assert.That(query.FindPreview(Shot, origin, settings, 256, 10, ref state, out _), Is.False);
            var exact = Box(0, 20);
            Assert.That(query.FindPreview(Shot, origin, settings, 256, 10.001f, ref state, out _), Is.True);
            exact.enabled = false; Box(0.8f, 10); Physics.SyncTransforms();
            Assert.That(query.FindPreview(Shot, origin, settings, 256, 10.002f, ref state, out _), Is.False);
            Assert.That(query.FindPreview(Shot, origin, settings, 256, 10.1f, ref state, out _), Is.True);
        }
        [Test] public void InvalidDirectSurfaceCannotFallBackToOldAssistedMarker()
        {
            Box(0.8f, 10);
            var state = new WebAimQuery.PreviewState();
            Assert.That(query.FindPreview(Shot, origin, settings, 256, 10, ref state, out _), Is.True);
            Box(0, 20); settings.maxRopeLength = 15;
            Assert.That(query.FindPreview(Shot, origin, settings, 256, 10.001f, ref state, out _), Is.False);
        }
        [Test] public void SaturatedCandidateBufferFailsClosed()
        {
            for (int i = 0; i < 18; ++i) Box(0.8f, 10 + i * 0.2f);
            Assert.That(Find(out _), Is.False);
        }
    }
}
