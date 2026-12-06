using UnityEngine;

namespace Rpg.View
{
    /// <summary>쿼터뷰 고정 카메라: 각도는 고정, 대상을 부드럽게 따라간다.</summary>
    public class QuarterViewCamera : MonoBehaviour
    {
        public Transform target;
        public float distance = 15f;
        [Range(20f, 80f)] public float pitch = 45f; // 내려다보는 각도
        public float yaw = 45f;                    // 수평 방향
        public float followSpeed = 8f;
        public Vector3 lookOffset = new Vector3(0f, 0.8f, 0f);

        void LateUpdate()
        {
            if (target == null) return;
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            var desired = target.position + lookOffset - rot * Vector3.forward * distance;
            transform.SetPositionAndRotation(
                Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-followSpeed * Time.deltaTime)),
                rot);
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(target.position + lookOffset - rot * Vector3.forward * distance, rot);
        }
    }
}
