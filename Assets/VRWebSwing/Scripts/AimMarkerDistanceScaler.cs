using UnityEngine;

namespace VRWebSwing
{
    // Runs after WebRope.LateUpdate so scaling uses the marker's current hit position.
    [DefaultExecutionOrder(300)]
    public sealed class AimMarkerDistanceScaler : MonoBehaviour
    {
        [Min(0)] public float nearDistance = 2f;
        [Min(0.01f)] public float farDistance = 40f;
        [Min(0)] public float minScale = 0.22f;
        [Min(0)] public float maxScale = 0.8f;

        Camera hmdCamera;

        void LateUpdate()
        {
            
            if (!hmdCamera) hmdCamera = Camera.main;
            if (!hmdCamera) return;

            float near = Mathf.Max(0, nearDistance);
            float far = Mathf.Max(near + 0.01f, farDistance);
            float minimum = Mathf.Max(0, minScale);
            float maximum = Mathf.Max(minimum, maxScale);
            float distance = Vector3.Distance(hmdCamera.transform.position, transform.position);
            float t = Mathf.InverseLerp(near, far, distance);
            float scale = Mathf.Lerp(minimum, maximum, t);
            transform.localScale = Vector3.one * scale;
        }
    }
}
