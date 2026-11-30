using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace VRWebSwing.Tests
{
    public sealed class WebAimRuntimeTests
    {
        [UnityTest] public IEnumerator MarkerFollowsDirectAimBeforeNextAssistSearch()
        {
            var root = new GameObject("Per-frame marker test"); root.SetActive(false);
            var building = new GameObject("Direct marker surface");
            var settings = ScriptableObject.CreateInstance<SwingSettings>();
            try
            {
                root.transform.position = new Vector3(0, 1000, 0);
                var head = new GameObject("Test aim").transform; head.SetParent(root.transform, false);
                var marker = new GameObject("Test aim marker").transform; marker.SetParent(root.transform, false);
                var input = root.AddComponent<SwingInput>(); input.enabled = false; input.forceDesktop = true;
                input.head = input.leftHand = input.rightHand = head;
                var rope = root.AddComponent<WebRope>(); rope.input = input; rope.settings = settings;
                rope.aimMarkerL = marker; settings.pivotHeight = 0; settings.aimPreviewRate = 1;
                building.layer = 8; building.transform.position = root.transform.position + Vector3.forward * 10;
                building.AddComponent<BoxCollider>().size = new Vector3(4, 2, 1); Physics.SyncTransforms();
                root.SetActive(true); yield return null; yield return null;
                Assert.That(marker.gameObject.activeSelf, Is.True);
                Vector3 first = marker.position;
                head.rotation = Quaternion.LookRotation(new Vector3(0.4f, 0, 10));
                yield return null;
                Assert.That(marker.gameObject.activeSelf, Is.True);
                Assert.That(Vector3.Distance(first, marker.position), Is.GreaterThan(0.3f));
                Assert.That(rope.FindAnchor(input.Aim(SwingHand.Left), out var expected), Is.True);
                Assert.That(Vector3.Distance(marker.position, expected.point + expected.normal * 0.04f), Is.LessThan(0.001f));
            }
            finally { Object.Destroy(root); Object.Destroy(building); Object.Destroy(settings); }
        }
        [UnityTest] public IEnumerator AssistedPreviewMatchesShotAndFailedTransferPreservesWeb()
        {
            var root = new GameObject("Assisted web test");
            var building = new GameObject("Assisted building");
            var settings = ScriptableObject.CreateInstance<SwingSettings>();
            try
            {
                root.transform.position = new Vector3(0, 1000, 0);
                var rope = root.AddComponent<WebRope>(); rope.enabled = false;
                settings.autoShortenForFloor = false; settings.pivotHeight = 0; rope.settings = settings;
                building.layer = 8; building.transform.position = root.transform.position + new Vector3(0.8f, 0, 10);
                building.AddComponent<BoxCollider>().size = new Vector3(1, 2, 1);
                Physics.SyncTransforms();
                var ray = new Ray(root.transform.position, Vector3.forward);
                Assert.That(rope.FindAnchor(ray, out var preview), Is.True);
                Assert.That(rope.TryAttach(ray, SwingHand.Left, root.transform.position), Is.True);
                Assert.That(Vector3.Distance(rope.Anchor, preview.point), Is.LessThan(0.001f));
                float length = rope.Length; Vector3 anchor = rope.Anchor;
                Assert.That(rope.TryAttach(new Ray(root.transform.position, Vector3.back), SwingHand.Right, root.transform.position), Is.False);
                Assert.That(rope.Attached, Is.True); Assert.That(rope.Owner, Is.EqualTo(SwingHand.Left));
                Assert.That(rope.Anchor, Is.EqualTo(anchor)); Assert.That(rope.Length, Is.EqualTo(length));
                Assert.That(rope.TryAttach(ray, SwingHand.Right, root.transform.position), Is.True);
                rope.Release(SwingHand.Left); Assert.That(rope.Attached, Is.True);
                rope.Release(SwingHand.Right); Assert.That(rope.Attached, Is.False);
                yield return null;
            }
            finally { Object.Destroy(root); Object.Destroy(building); Object.Destroy(settings); }
        }
    }
}
