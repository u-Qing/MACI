using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// 把分層動畫套到玩家、怪物與 Boss 的 prefab，由選單 CyberInvasion/7（ArtInstaller）呼叫。
    /// 每個角色：Body（影格）→ Cracks（Boss）→ Face（看向目標）→ Flash（受擊閃白），根物件加 Shadow 與 SortingGroup。
    /// 圖檔命名：{名稱}.png、_move_0–5、_face、_charge、_flash。重複執行只會更新，不會重複加。
    /// </summary>
    internal static class CharacterInstaller
    {
        private const string Game = Paths.Art + "/Game";
        private const int MoveFrames = 6;

        internal static DeathGhost EnsureGhostPrefab(StringBuilder report)
        {
            const string path = Paths.Prefabs + "/FX_DeathGhost.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && existing.GetComponent<DeathGhost>() != null)
            {
                return existing.GetComponent<DeathGhost>();
            }

            var root = new GameObject("FX_DeathGhost");
            EditorKit.AddSprite(root, null, Color.white, 29);
            root.AddComponent<DeathGhost>();
            GameObject prefab = EditorKit.SavePrefab(root, path);
            report.AppendLine("✔ FX_DeathGhost");
            return prefab.GetComponent<DeathGhost>();
        }

        internal static void SetupPlayer(GameObject root)
        {
            const string file = Game + "/Player/player";
            const float ppu = 150f;
            PlayerVisual visual = Setup<PlayerVisual>(root, file, ppu, 10, Color.white, new Vector2(0.04f, 0.03f), -0.5f, 0.85f);
            EditorKit.SetRef(visual, "dodgeSprite", ArtInstaller.Import(file + "_dodge.png", ppu));
            EditorKit.SetRef(visual, "downSprite", ArtInstaller.Import(file + "_down.png", ppu));

            SpriteRenderer gun = ArtInstaller.Replace(root.transform, "AimPivot/Gun",
                ArtInstaller.Import(Game + "/Player/gun.png", 300f), Color.white);
            gun.sortingOrder = 13;
            gun.transform.localScale = Vector3.one;
            gun.transform.localPosition = new Vector3(0.42f, 0f, 0f);
            EditorKit.SetRef(visual, "gun", gun);

            Transform pivot = root.transform.Find("AimPivot");
            SpriteRenderer muzzle = Layer(pivot, "MuzzleFlash", ArtInstaller.Import(Game + "/Combat/muzzle_flash.png", 200f), 14, Color.white);
            muzzle.transform.localPosition = new Vector3(1f, 0f, 0f);
            muzzle.enabled = false;
            EditorKit.SetRef(visual, "muzzleFlash", muzzle);
        }

        internal static void SetupEnemy(GameObject root, string file, float ppu, Color tint, Vector2 look, float foot, DeathGhost ghost,
            float shadowWidth = 0.95f)
        {
            EnemyVisual visual = Setup<EnemyVisual>(root, Game + "/Enemies/" + file, ppu, 8, tint, look, foot, shadowWidth);
            EditorKit.SetRef(visual, "ghostPrefab", ghost);
        }

        internal static void SetupBoss(GameObject root, string file, float ppu, Color tint, string[] parts, string partFile)
        {
            string path = Game + "/Boss/" + file;
            BossVisual visual = Setup<BossVisual>(root, path, ppu, 8, tint, new Vector2(0.045f, 0.02f), -1.7f, 3f);
            SpriteRenderer cracks = Layer(root.transform.Find("Body"), "Cracks", ArtInstaller.Import(path + "_cracks.png", ppu), 9, Color.white);
            cracks.enabled = false;
            EditorKit.SetRef(visual, "cracks", cracks);
            SetFloat(visual, "framesPerSecond", 7f);
            SetFloat(visual, "breathe", 0.012f);

            const float partPpu = 187f;
            Sprite whole = ArtInstaller.Import(Game + "/Boss/" + partFile + ".png", partPpu);
            Sprite broken = ArtInstaller.Import(Game + "/Boss/" + partFile + "_broken.png", partPpu);
            Sprite white = ArtInstaller.Import(Game + "/Boss/" + partFile + "_flash.png", partPpu);
            foreach (string name in parts)
            {
                SpriteRenderer renderer = ArtInstaller.Replace(root.transform, name, whole, tint);
                renderer.sortingOrder = 13;
                SpriteRenderer flash = Layer(renderer.transform, "Flash", white, 14, Color.white);
                flash.enabled = false;
                var partVisual = Ensure<BodyPartVisual>(renderer.gameObject);
                EditorKit.SetRef(partVisual, "partRenderer", renderer);
                EditorKit.SetRef(partVisual, "flash", flash);
                EditorKit.SetRef(partVisual, "brokenSprite", broken);
            }
        }

        private static T Setup<T>(GameObject root, string file, float ppu, int order, Color tint, Vector2 look, float foot,
            float shadowWidth) where T : CharacterVisual
        {
            Sprite idle = ArtInstaller.Import(file + ".png", ppu);
            SpriteRenderer body = ArtInstaller.Replace(root.transform, "Body", idle, tint);
            body.transform.localRotation = Quaternion.identity;
            body.sortingOrder = order;

            Sprite normal = ArtInstaller.Import(file + "_face.png", ppu);
            string chargePath = file + "_charge.png";
            bool hasCharge = AssetImporter.GetAtPath(chargePath) != null;
            Sprite charge = hasCharge ? ArtInstaller.Import(chargePath, ppu) : normal;
            // Boss 的裂痕（order + 1）在臉的後面
            SpriteRenderer face = Layer(body.transform, "Face", normal, order + 2, Color.white);
            SpriteRenderer flash = Layer(body.transform, "Flash", ArtInstaller.Import(file + "_flash.png", ppu), order + 2, Color.white);
            face.sortingOrder = order + 1 + (typeof(T) == typeof(BossVisual) ? 1 : 0);
            flash.sortingOrder = face.sortingOrder + 1;
            flash.enabled = false;

            var frames = new Object[MoveFrames];
            for (int i = 0; i < MoveFrames; i++)
            {
                frames[i] = ArtInstaller.Import(file + "_move_" + i + ".png", ppu);
            }

            SpriteRenderer shadow = Layer(root.transform, "Shadow", ArtInstaller.Import(Game + "/Combat/shadow.png", 128f), 1, Color.white);
            shadow.transform.localPosition = new Vector3(0f, foot, 0f);
            shadow.transform.localScale = new Vector3(shadowWidth, shadowWidth, 1f);

            Ensure<SortingGroup>(root);
            T visual = Ensure<T>(root);
            EditorKit.SetRef(visual, "body", body);
            EditorKit.SetRef(visual, "face", face);
            EditorKit.SetRef(visual, "flash", flash);
            EditorKit.SetRef(visual, "idleSprite", idle);
            EditorKit.SetRefs(visual, "moveSprites", frames);
            EditorKit.SetRef(visual, "faceNormal", normal);
            EditorKit.SetRef(visual, "faceCharge", charge);
            SetFloat(visual, "footOffset", foot);
            var serialized = new SerializedObject(visual);
            serialized.FindProperty("lookRange").vector2Value = look;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return visual;
        }

        private static SpriteRenderer Layer(Transform parent, string name, Sprite sprite, int order, Color color)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject
                : EditorKit.Child(parent.gameObject, name, Vector2.zero, Vector2.one);
            var renderer = go.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                renderer = go.AddComponent<SpriteRenderer>();
            }

            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static T Ensure<T>(GameObject go) where T : Component
        {
            var component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        private static void SetFloat(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
