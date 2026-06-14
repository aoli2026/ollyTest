using UnityEngine;
using UnityEngine.InputSystem; // 新版 Input System

namespace TopDownShooter
{
    /// <summary>
    /// 俯视射击玩家控制器：
    /// - WASD 相对摄像机方向移动（Rigidbody 驱动）
    /// - 朝向鼠标在地面上的投影点
    /// - 按住左键开火
    /// 朝向不再交给刚体（非运动学刚体的旋转会被物理覆盖，反复出现"瞄准不转"）。
    /// 改为：刚体冻结全部旋转，枪管/枪口挂在一个无刚体的子节点 AimPivot 下，
    /// 直接旋转该子节点的 Transform —— 不经过物理，必定生效。
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TopDownPlayerController : MonoBehaviour
    {
        [Header("移动")]
        [SerializeField] private float moveSpeed = 6f;

        [Header("射击")]
        [SerializeField] private Transform muzzle;            // 枪口（子弹生成点）
        [SerializeField] private GameObject projectilePrefab; // 子弹预制体
        [SerializeField] private float fireRate = 8f;         // 每秒发数

        [Header("瞄准")]
        [Tooltip("瞄准用的水平面高度；通常用出生点高度即可。")]
        [SerializeField] private float aimPlaneHeight = 1f;

        [Header("调试")]
        [Tooltip("勾选后每 0.5 秒在 Console 打印瞄准状态，便于排查。")]
        [SerializeField] private bool debugAim = true;

        private Rigidbody rb;
        private Camera cam;
        private Transform aimPivot;       // 旋转的子节点（无刚体）
        private float fireTimer;
        private Vector3 moveVelocity;     // 已换算到世界空间的水平移动方向
        private Quaternion aimRotation;   // 目标朝向
        private bool warnedNoCam;
        private float debugTimer;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            // 只冻结旋转防翻倒；垂直方向放开并开启重力，角色会自然下落、站在地面碰撞体上。
            // 朝向交给 AimPivot（无刚体子节点），不依赖本体旋转。
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.useGravity = true;
            aimRotation = transform.rotation;
            ResolveCamera();
            SetupAimPivot();
        }

        /// <summary>建立 AimPivot 子节点，并把枪口/枪管挂到它下面（运行时自动完成，无需重跑搭建菜单）。</summary>
        private void SetupAimPivot()
        {
            var existing = transform.Find("AimPivot");
            aimPivot = existing != null ? existing : new GameObject("AimPivot").transform;
            aimPivot.SetParent(transform, false);
            aimPivot.localPosition = Vector3.zero;
            aimPivot.localRotation = Quaternion.identity;

            if (muzzle != null && muzzle.parent != aimPivot)
                muzzle.SetParent(aimPivot, true);

            var gun = transform.Find("GunVisual");
            if (gun != null)
                gun.SetParent(aimPivot, true);
        }

        private Camera ResolveCamera()
        {
            if (cam != null) return cam;
            cam = Camera.main;
            if (cam == null) cam = FindFirstObjectByType<Camera>();
            return cam;
        }

        private void Update()
        {
            ReadMoveInput();
            AimAtMouse();
            if (aimPivot != null) aimPivot.rotation = aimRotation; // 纯 Transform 旋转，不经过物理
            HandleShooting();
        }

        private void FixedUpdate()
        {
            Vector3 v = moveVelocity * moveSpeed;
            v.y = rb.linearVelocity.y;
            rb.linearVelocity = v;
        }

        private void ReadMoveInput()
        {
            var kb = Keyboard.current;
            float x = 0f, z = 0f;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) z += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) z -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            }

            // 相对摄像机方向：W 永远是"画面里的前方"，镜头转动后依然直观
            Vector3 fwd, right;
            if (cam != null)
            {
                fwd = cam.transform.forward; fwd.y = 0f; fwd.Normalize();
                right = cam.transform.right; right.y = 0f; right.Normalize();
            }
            else { fwd = Vector3.forward; right = Vector3.right; }

            moveVelocity = Vector3.ClampMagnitude(fwd * z + right * x, 1f);
        }

        private void AimAtMouse()
        {
            ResolveCamera();
            var mouse = Mouse.current;
            if (cam == null)
            {
                if (!warnedNoCam) { Debug.LogWarning("[TopDownShooter] 场景里找不到相机，瞄准无法工作。"); warnedNoCam = true; }
                return;
            }
            if (mouse == null) return;

            Vector2 mousePos = mouse.position.ReadValue();
            Ray ray = cam.ScreenPointToRay(mousePos);
            // 与玩家所在水平面求交得到瞄准点；若射线打不到该平面（相机角度过平/鼠标在地平线以上），
            // 退而使用射线自身的水平方向，保证任何相机角度下枪管都能转。
            var plane = new Plane(Vector3.up, new Vector3(0f, aimPlaneHeight, 0f));
            bool hit = plane.Raycast(ray, out float enter) && enter > 0f;
            Vector3 dir = hit ? (ray.GetPoint(enter) - transform.position) : ray.direction;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                aimRotation = Quaternion.LookRotation(dir);

            if (debugAim && (debugTimer -= Time.deltaTime) <= 0f)
            {
                debugTimer = 0.5f;
                Debug.Log($"[Aim] cam={cam.name} mouse={mousePos} planeHit={hit} yaw={aimRotation.eulerAngles.y:F0}");
            }
        }

        private void HandleShooting()
        {
            fireTimer -= Time.deltaTime;
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.isPressed) return;
            if (fireTimer > 0f) return;

            Fire();
            fireTimer = 1f / Mathf.Max(0.01f, fireRate);
        }

        private void Fire()
        {
            if (projectilePrefab == null) return;
            Transform spawn = muzzle != null ? muzzle : transform;

            GameObject go = Instantiate(projectilePrefab, spawn.position, aimRotation);
            if (go.TryGetComponent(out Projectile p))
                p.Launch(transform);
        }
    }
}
