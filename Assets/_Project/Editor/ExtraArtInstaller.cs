using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// 新增圖片的匯入設定（選單 7 執行）：外觀、按鈕與規則圖示、強化圖示、掩體痕跡。
    /// 資料夾不存在就略過，遊戲會用原本的圖代替；裝上圖片後要再執行一次選單 7。
    /// </summary>
    internal static class ExtraArtInstaller
    {
        private const float GamePpu = 150f; // 和角色圖相同
        private const float UiPpu = 100f;
        private const float FxPpu = 128f;
        private const float BladePpu = 420f; // 殘影飛刃當作子彈，約 1.2 單位長
        private const float OriginalBulletPpu = 68f;
        private const string OriginalBullet = Paths.Art + "/Game/Combat/bullet_player.png";

        /// <summary>Resources 裡各資料夾的音效數量（含環境音），製作群用。</summary>
        internal static int SoundCount
        {
            get
            {
                int count = 0;
                foreach (string name in new[] { "Sfx", "HeroSfx", "EnemySfx", "BossSfx", "Ambience" })
                {
                    string folder = Paths.Resources + "/" + name;
                    count += Directory.Exists(folder) ? Directory.GetFiles(folder, "*.wav").Length : 0;
                }

                return count;
            }
        }

        internal static void Import(StringBuilder report)
        {
            int count = 0;
            string look = Paths.Resources + "/Cosmetics";
            foreach (string path in Pngs(look, "*.png"))
            {
                ArtInstaller.Import(path, BulletPpu(path));
                count++;
            }

            foreach (Cosmetic suit in Cosmetics.Suits)
            {
                foreach (Hero hero in HeroRoster.All)
                {
                    foreach (string path in Pngs(look + "/" + suit.Id + "/" + hero.Id, "*.png"))
                    {
                        if (HeroInstaller.IsSheet(Path.GetFileName(path)))
                        {
                            HeroInstaller.ImportSheet(path);
                        }
                        else
                        {
                            ArtInstaller.Import(path, Path.GetFileName(path).StartsWith("player") ? GamePpu : UiPpu);
                            Compress(path); // 配色的圖很多，壓縮後約四分之一大小
                        }

                        count++;
                    }
                }
            }

            foreach (string path in Pngs(Paths.Resources + "/UI", "ex_*.png"))
            {
                ArtInstaller.Import(path, UiPpu);
                count++;
            }

            foreach (string path in Pngs(Paths.Resources + "/PerkIcons", "*.png"))
            {
                ArtInstaller.Import(path, UiPpu);
                count++;
            }

            foreach (string path in Pngs(Paths.Resources + "/Fx", "*.png"))
            {
                ArtInstaller.Import(path, path.EndsWith("/phantom_blade.png") ? BladePpu : FxPpu);
                Compress(path);
                count++;
            }

            report.AppendLine(count > 0 ? "✔ 外觀、圖示與特效圖片 " + count + " 張" : "・沒有新增圖片（n7），外觀功能不會出現");
        }

        private static string[] Pngs(string folder, string pattern)
        {
            if (!Directory.Exists(folder))
            {
                return new string[0];
            }

            string[] files = Directory.GetFiles(folder, pattern);
            for (int i = 0; i < files.Length; i++)
            {
                files[i] = files[i].Replace('\\', '/');
            }

            return files;
        }

        /// <summary>換色的子彈在遊戲中要和原本的一樣長。</summary>
        internal static float BulletPpu(string path)
        {
            var original = AssetDatabase.LoadAssetAtPath<Texture2D>(OriginalBullet);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            return original != null && texture != null ? OriginalBulletPpu * texture.width / original.width : OriginalBulletPpu;
        }

        internal static void Compress(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }
    }
}
