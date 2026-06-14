using UnityEngine;

namespace TopDownShooter
{
    /// <summary>
    /// 简单敌人：在水平面上朝玩家移动，靠近后周期性造成接触伤害。
    /// 自带 Health，被子弹打到会掉血并死亡。
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Health))]
    public class SimpleEnemy : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 3f;
        [SerializeField] private float attackRange = 1.6f;
        [SerializeField] private float attackDamage = 10f;
        [SerializeField] private float attackInterval = 1f;

        private Rigidbody rb;
        private Transform target;
        private Health targetHealth;
        private float attackTimer;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            // 冻结倾倒(X/Z)，Y 轴朝向用 MoveRotation 控制；放开垂直位置并开启重力，会自然下落站地。
            rb.constraints = RigidbodyConstraints.FreezeRotationX
                           | RigidbodyConstraints.FreezeRotationZ;
            rb.useGravity = true;
        }

        private void Start()
        {
            var player = FindFirstObjectByType<TopDownPlayerController>();
            if (player != null)
            {
                target = player.transform;
                target.TryGetComponent(out targetHealth);
            }
        }

        private void FixedUpdate()
        {
            if (target == null) return;

            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            if (dist > attackRange)
            {
                Vector3 dir = toTarget.normalized;
                Vector3 v = dir * moveSpeed;
                v.y = rb.linearVelocity.y;
                rb.linearVelocity = v;
                if (dir.sqrMagnitude > 0.001f)
                    rb.MoveRotation(Quaternion.LookRotation(dir));
            }
            else
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            }
        }

        private void Update()
        {
            attackTimer -= Time.deltaTime;
            if (target == null || targetHealth == null) return;

            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude <= attackRange && attackTimer <= 0f)
            {
                targetHealth.TakeDamage(attackDamage);
                attackTimer = attackInterval;
            }
        }
    }
}
