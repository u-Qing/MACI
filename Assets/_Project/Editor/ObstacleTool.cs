using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// 活動障礙物的放置工具（P3，不列入驗收）：在關卡 1「斷裂橋面」（遭遇戰，不關閘門）放一台失控車輛。
    /// 放在自己的根物件底下，重跑選單 7 重建地圖時不會被刪掉；再執行一次會先移除舊的。
    /// </summary>
    internal static class ObstacleTool
    {
        private const string RootName = "MovingObstacles";

        // level1.txt 第 4 列（從 0 起算）中間的空車道：第 17 格到第 24 格，沒有掩體、生成點與閘門
        private static readonly Vector2 Start = new Vector2(35f, -9f);
        private static readonly Vector2 Travel = new Vector2(14f, 0f);

        [MenuItem("CyberInvasion/工具/活動障礙物：放入關卡 1")]
        private static void Add()
        {
            Run(PlaceCar);
        }

        /// <summary>重建地圖時一起重放，沿用新的車輛圖。</summary>
        internal static void Place(StringBuilder report)
        {
            ArtInstaller.EditScene("Level1", report, PlaceCar);
        }

        private static bool PlaceCar(Scene scene)
        {
            Remove(scene);
            var root = new GameObject(RootName);
            TestSceneBuilder.AddToScene(root, scene);
            GameObject car = EditorKit.Child(root, "RunawayCar", Start, Vector2.one);
            car.layer = GameLayers.Environment;
            EditorKit.AddBody(car, RigidbodyType2D.Kinematic);
            var box = car.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.8f, 1.2f);
            box.offset = new Vector2(0f, -0.35f);

            // 和不會動的廢車同一張圖，染成橘色區分
            GameObject visual = EditorKit.Child(car, "Visual", new Vector2(0f, MapBuilder.CoverLift), Vector2.one);
            SpriteRenderer renderer = EditorKit.AddSprite(visual, MapTheme.CoverSprite(1, "car"), new Color(1f, 0.72f, 0.45f, 1f), 5);
            EditorKit.SetFloat(visual.AddComponent<YSort>(), "footOffset", MapBuilder.CoverFoot - MapBuilder.CoverLift);
            var obstacle = car.AddComponent<MovingObstacle>();
            SetTravel(obstacle);
            EditorKit.SetRef(obstacle, "visual", renderer);
            return true;
        }

        [MenuItem("CyberInvasion/工具/活動障礙物：從關卡 1 移除")]
        private static void Clear()
        {
            Run(Remove);
        }

        private static bool Remove(Scene scene)
        {
            GameObject old = TestSceneBuilder.FindRoot(scene, RootName);
            if (old == null)
            {
                return false;
            }

            Object.DestroyImmediate(old);
            return true;
        }

        private static void SetTravel(MovingObstacle obstacle)
        {
            var serialized = new SerializedObject(obstacle);
            serialized.FindProperty("travel").vector2Value = Travel;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Run(System.Func<Scene, bool> edit)
        {
            if (EditorApplication.isPlaying)
            {
                EditorKit.Dialog("請先停止播放", "停止 Play Mode 後再執行。", "確定");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var report = new StringBuilder();
            ArtInstaller.EditScene("Level1", report, edit);
            Debug.Log("[Obstacle] " + report.ToString().Trim());
        }
    }
}
