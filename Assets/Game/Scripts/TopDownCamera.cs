using UnityEngine;
using UnityEngine.InputSystem;

namespace TopDownShooter
{
    /// <summary>
    /// 俯视跟随摄像机（塔科夫/鸭科夫式高角度俯视）。
    /// 以固定偏移跟随目标并平滑过渡；按住鼠标右键左右拖动可绕目标旋转镜头。
    /// </summary>
    public class TopDownCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [Tooltip("相对目标的基础偏移：高、偏后形成俯视角。会随镜头旋转。")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 16f, -9f);
        [SerializeField] private float followSmooth = 0.12f;
        [Tooltip("注视点相对目标的抬高，避免镜头过于贴地。")]
        [SerializeField] private float lookHeight = 1f;

        [Header("右键旋转")]
        [Tooltip("每像素鼠标位移对应的旋转角度（度）。")]
        [SerializeField] private float rotateSpeed = 0.2f;

        private Vector3 velocity;
        private float yaw;

        public void SetTarget(Transform t) => target = t;

        private void LateUpdate()
        {
            // 目标引用丢失时自动抓取玩家，确保相机始终进入俯视跟随
            if (target == null)
            {
                var player = FindFirstObjectByType<TopDownShooter.TopDownPlayerController>();
                if (player != null) target = player.transform;
                if (target == null) return;
            }

            // 按住右键 → 用鼠标水平位移绕目标旋转
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
                yaw += mouse.delta.ReadValue().x * rotateSpeed;

            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 desired = target.position + rot * offset;

            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, followSmooth);
            transform.LookAt(target.position + Vector3.up * lookHeight);
        }
    }
}
