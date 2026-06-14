using UnityEngine;

namespace TopDownShooter
{
    /// <summary>
    /// 撤离点：玩家抵达即通知 <see cref="ExtractionGameManager"/> 判定撤离成功。
    ///
    /// 抵达判定用"水平距离"（忽略 Y）而不是单纯依赖触发器盒体重叠：
    /// 低多边形地形高低不平，撤离点和玩家常常不在同一高度，触发器盒体很容易在竖直方向对不齐，
    /// 导致玩家从盒体下方/上方擦过、OnTriggerEnter 不触发。改用水平半径判定后更稳。
    ///
    /// 判定中心默认取"可见的绿色圆盘"(<see cref="arrivalCenter"/>)，而不是本物体根节点：
    /// 因为根节点带着碰撞体/脚本，而圆盘是玩家真正看到并走上去的目标。
    /// 若只拖动了子物体圆盘、没拖根节点，根节点和圆盘会相距很远（距离平方会有上千），
    /// 这时仍以圆盘为准，玩家走到绿盘上就能撤离。
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ExtractionZone : MonoBehaviour
    {
        [Tooltip("被判定为玩家的 Tag。")]
        [SerializeField] private string playerTag = "Player";

        [Tooltip("玩家进入此水平半径（米，忽略高度差）即判定抵达。")]
        [SerializeField] private float arrivalRadius = 3.5f;

        [Tooltip("抵达判定的中心。留空则自动取名为 ZoneDisc 的子物体（可见绿盘），再不行才用本物体。")]
        [SerializeField] private Transform arrivalCenter;

        private ExtractionGameManager manager;
        private Transform player;

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
            if (arrivalCenter == null) arrivalCenter = ResolveCenter();
            manager = FindFirstObjectByType<ExtractionGameManager>();
            ResolvePlayer();
        }

        private void Update()
        {
            if (player == null && !ResolvePlayer()) return;

            Vector3 d = player.position - arrivalCenter.position;
            d.y = 0f; // 只看水平距离，忽略高低差
            if (d.sqrMagnitude <= arrivalRadius * arrivalRadius)
                TryExtract();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag(playerTag)) TryExtract();
        }

        /// <summary>判定中心：优先用可见的绿盘子物体，没有则用自身。</summary>
        private Transform ResolveCenter()
        {
            var disc = transform.Find("ZoneDisc");
            return disc != null ? disc : transform;
        }

        private bool ResolvePlayer()
        {
            var go = GameObject.FindGameObjectWithTag(playerTag);
            if (go != null) player = go.transform;
            return player != null;
        }

        private void TryExtract()
        {
            if (manager == null) manager = FindFirstObjectByType<ExtractionGameManager>();
            if (manager != null) manager.ReportExtraction();
        }

        // 在 Scene 视图里可视化抵达半径，方便调试摆放。
        private void OnDrawGizmosSelected()
        {
            Transform c = arrivalCenter != null ? arrivalCenter : ResolveCenter();
            Gizmos.color = new Color(0.25f, 1f, 0.45f, 0.6f);
            Gizmos.DrawWireSphere(c.position, arrivalRadius);
        }
    }
}
