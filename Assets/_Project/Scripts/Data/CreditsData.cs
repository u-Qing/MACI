using System;
using UnityEngine;

namespace CyberInvasion
{
    [Serializable]
    public class CreditsSection
    {
        public string heading = "企劃・程式・美術";
        [TextArea(1, 6)] public string[] lines = new string[0];
    }

    /// <summary>
    /// 製作群名單（FR-7.3、SDD §3.13）。外部素材的來源與授權寫在這裡（NFR-8），
    /// 新增素材時記得同步 docs/ASSETS.md。
    /// </summary>
    [CreateAssetMenu(menuName = "CyberInvasion/Credits", fileName = "Credits")]
    public class CreditsData : ScriptableObject
    {
        public string title = "怪物討伐：賽博入侵";
        public string subtitle = "輔仁大學 軟體工程概論 第 14 組";
        public CreditsSection[] sections = new CreditsSection[0];

        /// <summary>組成 TMP 富文字，給 CreditsUI 顯示。</summary>
        public string ToRichText()
        {
            var builder = new System.Text.StringBuilder();
            builder.Append("<size=140%><b>").Append(title).Append("</b></size>\n");
            if (!string.IsNullOrEmpty(subtitle))
            {
                builder.Append("<color=#7FE9FF>").Append(subtitle).Append("</color>\n");
            }

            if (sections == null)
            {
                return builder.ToString();
            }

            foreach (CreditsSection section in sections)
            {
                if (section == null)
                {
                    continue;
                }

                builder.Append("\n<color=#B07CFF><b>").Append(section.heading).Append("</b></color>\n");
                if (section.lines == null)
                {
                    continue;
                }

                foreach (string line in section.lines)
                {
                    builder.Append(line).Append('\n');
                }
            }

            return builder.ToString();
        }
    }
}
