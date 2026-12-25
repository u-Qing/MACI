using System.Collections.Generic;

namespace CyberInvasion
{
    public sealed class StoryPage
    {
        /// <summary>Resources/Story 底下的檔名。</summary>
        public readonly string Image;
        public readonly string Title;
        public readonly string Text;

        public StoryPage(string image, string title, string text)
        {
            Image = image;
            Title = title;
            Text = text;
        }
    }

    /// <summary>開場與結局（FR-9.6）。文字與圖片都在這裡對應，改劇情只要改這個檔案。</summary>
    public static class Story
    {
        public const string OpeningKey = "opening";
        public const string EndingKey = "ending";

        public static readonly StoryPage[] Opening =
        {
            new StoryPage("story_open_1", "同一張網路", "整座城市接在同一個核心上。\n電梯、路燈、醫院，都聽它的指令。"),
            new StoryPage("story_open_2", "沒有人建立的帳號", "某天深夜，核心裡多了一個帳號：root_genesis。\n從那之後，程式錯誤開始長出身體。"),
            new StoryPage("story_open_3", "賽博入侵", "怪物從高架橋一路佔領到伺服器塔。\n牠們每一隻，都是一種真實的資安攻擊。"),
            new StoryPage("story_open_4", "最後一個連線", "其他三個人的帳號都被鎖住了，只剩你還能登入。\n把權限一關一關搶回來，再把他們接回來。")
        };

        public static readonly StoryPage[] Ending =
        {
            new StoryPage("story_end_1", "連線中斷", "Root Genesis 停止回應。\n核心安靜下來，城市的燈一盞一盞亮起。"),
            new StoryPage("story_end_2", "只剩紀錄", "怪物散成一行行的錯誤訊息，\n留在沒有人會再打開的日誌裡。"),
            new StoryPage("story_end_3", "登出", "離開之前，你在最後一行留下註解：\n「漏洞已修補。記得更新。」")
        };

        public static IList<StoryPage> Pages(string key)
        {
            return key == EndingKey ? Ending : Opening;
        }

        /// <summary>第一次按「開始遊戲」才播開場；已經通關過關卡的舊存檔不播。</summary>
        public static bool ShouldPlayOpening(SaveData save)
        {
            return save != null && !save.HasSeen(OpeningKey) && save.progress.levelsCleared == 0;
        }

        /// <summary>通關第五關後才能看結局。</summary>
        public static bool EndingUnlocked(SaveData save)
        {
            return save != null && save.HasCleared("level5");
        }
    }
}
