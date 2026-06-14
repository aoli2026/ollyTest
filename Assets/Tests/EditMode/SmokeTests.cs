using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TopDownShooter;

namespace SweetDiner.Tests.EditMode
{
    /// <summary>
    /// 冒烟测试（EditMode）：只验证工程“能立起来”——能编译、核心脚本可用、
    /// 关键资源存在、所有场景能在编辑器里打开。不进 Play 模式、不需要图形，
    /// 适合每次提交后用 Unity batch 模式快速跑一遍。
    ///
    /// 注意：EditMode 下 AddComponent 不会自动调用 Awake/Start，
    /// 因此这里只断言不依赖生命周期的契约（如序列化默认值、方法可调用）。
    /// 需要验证运行时行为（扣血、移动等）请改用 PlayMode 测试。
    /// </summary>
    public class SmokeTests
    {
        // ---- 1. 核心脚本可用：能引用并实例化 = 运行时程序集链接正常 ----
        [Test]
        public void Health_Component_CanBeCreated_AndExposesContract()
        {
            var go = new GameObject("HealthSmoke");
            try
            {
                var health = go.AddComponent<Health>();
                Assert.IsNotNull(health, "应能给 GameObject 添加 Health 组件");

                // Max 由序列化默认值提供，不依赖 Awake
                Assert.AreEqual(100f, health.Max, "Health.maxHealth 默认应为 100");
                Assert.IsFalse(health.IsDead, "新建组件不应处于死亡状态");

                // amount <= 0 会提前返回，是安全的空操作，不会触发编辑器内的 Destroy
                Assert.DoesNotThrow(() => health.TakeDamage(0f), "TakeDamage(0) 应为无副作用的空操作");
                Assert.IsFalse(health.IsDead, "受到 0 点伤害后仍不应死亡");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        // ---- 2. 关键资源存在（用 GUID 查询，避免硬编码易变的路径）----
        [Test]
        public void CriticalAssets_Exist()
        {
            AssertAssetExists("t:Model Low Poly Environment", "共享网格 FBX（Low Poly Environment.fbx）");
            AssertAssetExists("t:Material Colors_Mat", "共享材质 Colors_Mat");
            AssertAssetExists("t:Prefab Projectile", "Projectile 预制体");
        }

        private static void AssertAssetExists(string filter, string label)
        {
            var guids = AssetDatabase.FindAssets(filter);
            Assert.IsNotEmpty(guids, $"未找到{label}（AssetDatabase 查询：'{filter}'）");
        }

        // ---- 3. 工程里所有场景都能在 EditMode 下打开（不渲染，只加载对象图）----
        [Test]
        public void AllScenes_CanOpen()
        {
            var sceneGuids = AssetDatabase.FindAssets("t:Scene");
            Assert.IsNotEmpty(sceneGuids, "工程里应至少存在一个场景");

            foreach (var guid in sceneGuids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                Scene scene = default;
                Assert.DoesNotThrow(
                    () => scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single),
                    $"场景打开时抛出异常：{path}");
                Assert.IsTrue(scene.IsValid(), $"场景打开后无效：{path}");
            }
        }
    }
}
