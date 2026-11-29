using UnityEngine;

namespace VRWebSwing
{
    // 연결한 오브젝트(최대 3개)의 Y 위치(부모 기준, 인스펙터 Transform의 Position Y)를 한곳에서 맞춘다.
    // 에디터에서 값을 바꾸면 바로 반영되고, 실행 중 풀에서 다시 켜질 때도 다시 적용한다.
    [ExecuteAlways]
    public sealed class HeightAdjuster : MonoBehaviour
    {
        public const int MaxTargets = 3;

        [System.Serializable]
        public struct Target
        {
            [Tooltip("이름")] public string name;
            [Tooltip("높이를 바꿀 오브젝트")] public Transform target;
            [Tooltip("부모 기준 Y 위치(m)")] public float y;
            // 새로 연결한 오브젝트는 Y=0으로 튀지 않도록 현재 높이를 먼저 가져온다.
            [SerializeField, HideInInspector] internal Transform bound;
        }

        [Tooltip("최대 3개. 오브젝트를 연결하면 현재 Y가 들어오고, 그 뒤로 값을 바꾸면 오브젝트가 따라 움직인다.")]
        public Target[] targets = new Target[MaxTargets];

        void OnEnable() => Apply();

        public void Apply()
        {
            if (targets == null) return;
            for (int i = 0; i < targets.Length && i < MaxTargets; ++i)
            {
                Transform t = targets[i].target;
                if (!t || Mathf.Approximately(t.localPosition.y, targets[i].y)) continue;
#if UNITY_EDITOR
                if (!Application.isPlaying) UnityEditor.Undo.RecordObject(t, "Height Adjuster");
#endif
                Vector3 p = t.localPosition;
                t.localPosition = new Vector3(p.x, targets[i].y, p.z);
            }
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (targets != null && targets.Length > MaxTargets) System.Array.Resize(ref targets, MaxTargets);
            if (targets == null) return;
            for (int i = 0; i < targets.Length; ++i)
            {
                if (targets[i].target == targets[i].bound) continue;
                if (targets[i].target) targets[i].y = targets[i].target.localPosition.y;
                targets[i].bound = targets[i].target;
            }
            // OnValidate 안에서 다른 오브젝트의 Transform을 바꾸면 경고가 날 수 있어 한 프레임 뒤에 적용한다.
            UnityEditor.EditorApplication.delayCall += () => { if (this) Apply(); };
        }

        [ContextMenu("현재 Y 값 가져오기")]
        void ReadCurrentHeights()
        {
            UnityEditor.Undo.RecordObject(this, "Read Heights");
            for (int i = 0; i < targets.Length; ++i)
                if (targets[i].target) targets[i].y = targets[i].target.localPosition.y;
        }
#endif
    }
}
