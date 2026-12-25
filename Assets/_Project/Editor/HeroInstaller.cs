using System.IO;
using System.Text;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// 角色圖片的匯入設定（選單 7 執行）：遊戲中的圖和特務一樣是 150 PPU，大小才會相同；
    /// 槍與近戰武器 300 PPU，子彈和原本的子彈一樣長。動作總圖（acts_*）整張匯入，遊戲執行時才切格。
    /// </summary>
    internal static class HeroInstaller
    {
        private const float GamePpu = 150f;
        private const float WeaponPpu = 300f; // 和原本的 gun.png 相同
        private const float UiPpu = 100f;

        internal static void Import(StringBuilder report)
        {
            int count = 0;
            foreach (Hero hero in HeroRoster.All)
            {
                string folder = Paths.Resources + "/" + HeroSkin.Folder + hero.Id;
                if (!Directory.Exists(folder))
                {
                    throw new FileNotFoundException("找不到角色圖片：" + folder);
                }

                foreach (string file in Directory.GetFiles(folder, "*.png"))
                {
                    string name = Path.GetFileNameWithoutExtension(file);
                    string path = folder + "/" + name + ".png";
                    if (IsSheet(name))
                    {
                        ImportSheet(path);
                    }
                    else
                    {
                        ArtInstaller.Import(path, PpuOf(name, path));
                    }

                    count++;
                }
            }

            foreach (HeroSkill skill in HeroSkills.All)
            {
                count += ImportIcon(skill.Node.id);
            }

            foreach (Hero hero in HeroRoster.All)
            {
                count += ImportIcon(hero.Id + "_gun") + ImportIcon(hero.Id + "_melee") + ImportIcon(HeroKits.InfoOf(hero).SkillId);
            }

            report.AppendLine("✔ 角色圖片與技能圖示 " + count + " 張（" + HeroRoster.All.Count + " 名角色）");
        }

        internal static bool IsSheet(string name)
        {
            return name.StartsWith("acts_");
        }

        /// <summary>總圖很大（3840×3456），壓縮後記憶體約四分之一；用完整矩形網格，匯入比較快。</summary>
        internal static void ImportSheet(string path)
        {
            ArtInstaller.Import(path, GamePpu, 0f, true);
            ExtraArtInstaller.Compress(path);
        }

        private static float PpuOf(string name, string path)
        {
            if (name.StartsWith("player"))
            {
                return GamePpu;
            }

            if (name == "gun" || name == "melee")
            {
                return WeaponPpu;
            }

            return name == "bullet" || name == "sync" || name == "aimed" ? ExtraArtInstaller.BulletPpu(path) : UiPpu;
        }

        private static int ImportIcon(string id)
        {
            string path = Paths.Resources + "/SkillIcons/" + id + ".png";
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("找不到技能圖示：" + path);
            }

            ArtInstaller.Import(path, UiPpu);
            ExtraArtInstaller.Compress(path);
            return 1;
        }
    }
}
