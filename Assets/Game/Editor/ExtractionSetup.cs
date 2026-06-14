using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TopDownShooter.EditorTools
{
    /// <summary>
    /// 一键在当前场景加入"限时撤离"目标：撤离点（绿色触发区 + 光柱）+ 撤离管理器。
    /// 玩家在限时内走进撤离点即撤离成功，超时未到则失败。
    /// 菜单：Tools/Top-Down Shooter/Setup Extraction Objective
    /// </summary>
    public static class ExtractionSetup
    {
        private const string MaterialFolder = "Assets/Game/Materials";

        [MenuItem("Tools/Top-Down Shooter/Setup Extraction Objective")]
        public static void SetupMenu()
        {
            // 以玩家位置为基准放置撤离点；没有玩家就用原点。
            var player = Object.FindFirstObjectByType<TopDownPlayerController>();
            Vector3 basePos = player != null ? player.transform.position : Vector3.zero;
            SetupObjective(basePos);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        /// <summary>在 <paramref name="playerPos"/> 附近建立撤离点与撤离管理器（可被主搭建流程复用）。</summary>
        public static void SetupObjective(Vector3 playerPos)
        {
            EnsureManager();

            // 撤离点放在玩家正前方一段距离，并贴地。
            Vector3 spot = FindGround(playerPos + new Vector3(14f, 0f, 0f));
            CreateExtractionZone(spot);

            Debug.Log("[Extraction] 撤离目标已就绪：限时内走进绿色撤离点即可撤离成功，超时失败。");
        }

        private static void EnsureManager()
        {
            var existing = Object.FindFirstObjectByType<ExtractionGameManager>();
            if (existing != null) return;
            var go = new GameObject("GameManager");
            go.AddComponent<ExtractionGameManager>();
        }

        private static void CreateExtractionZone(Vector3 groundPos)
        {
            // 复用已存在的撤离点，避免重复创建。
            var prev = Object.FindFirstObjectByType<ExtractionZone>();
            if (prev != null) Object.DestroyImmediate(prev.gameObject);

            var root = new GameObject("Endpoint");
            root.transform.position = groundPos;

            // 触发区（盒形）。竖直方向做得很高并以撤离点为中心，
            // 这样即便撤离点与玩家行走的地面有高低差，玩家也能落入触发器范围。
            // 真正的抵达判定由 ExtractionZone 用水平距离完成，盒体只是额外的触发路径。
            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(7f, 40f, 7f);
            trigger.center = Vector3.zero;
            root.AddComponent<ExtractionZone>();

            Color green = new Color(0.25f, 1f, 0.45f);

            // 地面圆盘
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "ZoneDisc";
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.transform.SetParent(root.transform, false);
            disc.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            disc.transform.localScale = new Vector3(6f, 0.06f, 6f);
            Paint(disc, green, "Extraction_Mat");

            // 竖直光柱，俯视视角下远处也能看见
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "ZoneBeam";
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            beam.transform.SetParent(root.transform, false);
            beam.transform.localPosition = new Vector3(0f, 6f, 0f);
            beam.transform.localScale = new Vector3(0.5f, 6f, 0.5f);
            Paint(beam, green, "Extraction_Mat");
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
            EnsureFolder(MaterialFolder);
            string path = $"{MaterialFolder}/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                mat = new Material(shader);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
                // 让撤离点自发光，醒目
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color * 0.8f);
                }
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
