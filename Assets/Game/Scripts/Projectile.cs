using UnityEngine;

namespace TopDownShooter
{
    /// <summary>
    /// 子弹：沿自身前方飞行，命中带 Health 的目标时造成伤害。
    /// 使用触发器检测命中，靠 Rigidbody 连续碰撞减少穿透。
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private float speed = 30f;
        [SerializeField] private float damage = 25f;
        [SerializeField] private float lifeTime = 4f;

        private Transform owner;   // 发射者，避免打到自己
        private Rigidbody rb;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        /// <summary>由发射者调用，设定方向与归属。</summary>
        public void Launch(Transform shooter)
        {
            owner = shooter;
            rb.linearVelocity = transform.forward * speed;
            Destroy(gameObject, lifeTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            // 忽略发射者本身及其子物体
            if (owner != null && other.transform.IsChildOf(owner)) return;
            // 忽略其它子弹
            if (other.GetComponent<Projectile>() != null) return;

            var health = other.GetComponentInParent<Health>();
            if (health != null)
                health.TakeDamage(damage);

            Destroy(gameObject);
        }
    }
}
