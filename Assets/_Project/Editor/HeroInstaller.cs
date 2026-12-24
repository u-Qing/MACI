using System.IO;
using System.Text;

namespace CyberInvasion.EditorTools
{
    /// <summary>角色圖片的匯入設定（選單 7 執行）：遊戲中的圖和特務一樣是 150 PPU，大小才會相同。</summary>
    internal static class HeroInstaller
    {
        private const float GamePpu = 150f;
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
                    ArtInstaller.Import(folder + "/" + name + ".png", name.StartsWith("player") ? GamePpu : UiPpu);
                    count++;
                }
            }

            report.AppendLine("✔ 角色圖片 " + count + " 張（" + HeroRoster.All.Count + " 名角色）");
        }
    }
}
