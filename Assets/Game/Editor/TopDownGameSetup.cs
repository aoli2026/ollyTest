using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TopDownShooter.EditorTools
{
    /// <summary>
    /// 一键在当前场景搭建俯视射击 Demo：玩家 + 摄像机 + 子弹预制体 + 敌人，并全部连好引用。
    /// 菜单：Tools/Top-Down Shooter/...
    /// </summary>
    public static class TopDownGameSetup
    {
        private const string PrefabFolder = "Assets/Game/Prefabs";
        private const string MaterialFolder = "Assets/Game/Materials";
        private const string ProjectilePath = PrefabFolder + "/Projectile.prefab";

        [MenuItem("Tools/Top-Down Shooter/Setup In Current Scene")]
        public static void Setup()
        {
            EnsureFolder(PrefabFolder);
            EnsureFolder(MaterialFolder);

            Vector3 spawn = FindGround(Vector3.zero) + Vector3.up * 1.1f;

            GameObject projectile = CreateProjectilePrefab();
            GameObject player = CreatePlayer(spawn, projectile);
            SetupCamera(player.transform);
            SpawnEnemies(spawn, projectile, count: 4, radius: 9f);

            // 限时撤离目标：撤离点 + 撤离管理器
            ExtractionSetup.SetupObjective(spawn);

            Selection.activeGameObject = player;
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[TopDownShooter] 搭建完成。玩家位于 {spawn:F1}。按 Play 试玩：WASD 移动，鼠标瞄准，左键射击。");
        }

        // ---------- 玩家 ----------
        private static GameObject CreatePlayer(Vector3 pos, GameObject projectilePrefab)
        {
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.tag = "Player";
            player.transform.position = pos;
            Paint(player, new Color(0.2f, 0.6f, 1f), "Player_Mat");

            var rb = player.AddComponent<Rigidbody>();
            rb.constraints = RigidbodyConstraints.FreezeRotation;

            player.AddComponent<Health>();

            // 朝向指示用的"枪管"小方块
            var gun = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gun.name = "GunVisual";
            Object.DestroyImmediate(gun.GetComponent<Collider>());
            gun.transform.SetParent(player.transform, false);
            gun.transform.localPosition = new Vector3(0f, 0.2f, 0.55f);
            gun.transform.localScale = new Vector3(0.18f, 0.18f, 0.8f);
            Paint(gun, new Color(0.15f, 0.15f, 0.15f), "Gun_Mat");

            // 枪口
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(player.transform, false);
            muzzle.localPosition = new Vector3(0f, 0.2f, 1f);

            var controller = player.AddComponent<TopDownPlayerController>();
            var so = new SerializedObject(controller);
            so.FindProperty("muzzle").objectReferenceValue = muzzle;
            so.FindProperty("projectilePrefab").objectReferenceValue = projectilePrefab;
            so.FindProperty("aimPlaneHeight").floatValue = pos.y;
            so.ApplyModifiedPropertiesWithoutUndo();

            return player;
        }

        // ---------- 摄像机 ----------
        private static void SetupCamera(Transform target)
        {
            // 优先复用场景里已有的摄像机，避免重复相机/多个 AudioListener
            Camera cam = Camera.main;
            if (cam == null) cam = Object.FindFirstObjectByType<Camera>();
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.tag = "MainCamera";

            cam.orthographic = false;
            cam.fieldOfView = 50f;
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 200f);

            var follow = cam.GetComponent<TopDownCamera>();
            if (follow == null) follow = cam.gameObject.AddComponent<TopDownCamera>();
            follow.SetTarget(target);

            // 给个合理初始位姿，避免第一帧跳变
            cam.transform.position = target.position + new Vector3(0f, 16f, -9f);
            cam.transform.LookAt(target.position + Vector3.up);
        }

        // ---------- 敌人 ----------
        private static void SpawnEnemies(Vector3 center, GameObject projectilePrefab, int count, float radius)
        {
            var parent = new GameObject("Enemies").transform;
            for (int i = 0; i < count; i++)
            {
                float ang = (360f / count) * i * Mathf.Deg2Rad;
                Vector3 p = center + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * radius;
                p = FindGround(p) + Vector3.up * 1.1f;

                var enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                enemy.name = "Enemy " + (i + 1);
                enemy.transform.position = p;
                enemy.transform.SetParent(parent, true);
                Paint(enemy, new Color(0.9f, 0.25f, 0.2f), "Enemy_Mat");

                enemy.AddComponent<Rigidbody>().constraints = RigidbodyConstraints.FreezeRotation;
                enemy.AddComponent<Health>();
                enemy.AddComponent<SimpleEnemy>();
            }
        }

        // ---------- 子弹预制体 ----------
        private static GameObject CreateProjectilePrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePath);
            if (existing != null) return existing;

            var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            temp.name = "Projectile";
            temp.transform.localScale = Vector3.one * 0.28f;
            Paint(temp, new Color(1f, 0.85f, 0.2f), "Projectile_Mat");

            var col = temp.GetComponent<SphereCollider>();
            col.isTrigger = true;

            var rb = temp.AddComponent<Rigidbody>(); // Projectile 也会要求，但先建好以便设置
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            temp.AddComponent<Projectile>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(temp, ProjectilePath);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        // ---------- 工具 ----------
        private static Vector3 FindGround(Vector3 xz)
        {
            var from = new Vector3(xz.x, 100f, xz.z);
            if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, 500f))
                return hit.point;
            return new Vector3(xz.x, 0f, xz.z);
        }

        private static void Paint(GameObject go, Color color, string matName)
        {
            string path = $"{MaterialFolder}/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                mat = new Material(shader);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
                AssetDatabase.CreateAsset(mat, path);
            }
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(folder);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
