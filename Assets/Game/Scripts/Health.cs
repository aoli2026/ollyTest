using UnityEngine;

namespace TopDownShooter
{
    /// <summary>
    /// 通用血量组件，玩家和敌人共用。
    /// </summary>
    public class Health : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;
        [Tooltip("死亡时是否销毁物体。玩家一般设为 false，只触发事件。")]
        [SerializeField] private bool destroyOnDeath = true;

        public float Current { get; private set; }
        public float Max => maxHealth;
        public bool IsDead { get; private set; }

        /// <summary>受击事件（参数为本次伤害）。</summary>
        public event System.Action<float> OnDamaged;
        /// <summary>死亡事件。</summary>
        public event System.Action OnDeath;

        private void Awake()
        {
            Current = maxHealth;
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f) return;

            Current = Mathf.Max(0f, Current - amount);
            OnDamaged?.Invoke(amount);

            if (Current <= 0f)
                Die();
        }

        private void Die()
        {
            if (IsDead) return;
            IsDead = true;
            OnDeath?.Invoke();
            if (destroyOnDeath)
                Destroy(gameObject);
        }
    }
}
