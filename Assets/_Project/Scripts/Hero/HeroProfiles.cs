namespace CyberInvasion
{
    /// <summary>角色頁的一份人物資料。</summary>
    public sealed class HeroProfile
    {
        public string Id;
        public string RealName;
        public int HeightCm;

        /// <summary>全身圖裡身體占的高度；舉過頭的武器不算身高。</summary>
        public float BodyRatio = 1f;

        public string Job;
        public string Age;
        public string Body;
        public string Likes;
        public string Dislikes;
        public string Habit;
        public string Fear;
        public string Goal;
        public string Story;
        public string Bonds;
        public string Style;
        public string Strength;
        public string Weakness;
    }

    /// <summary>四名角色的人物設定（擴充版，主選單「角色」頁）。內容同專案文件「角色設定」。</summary>
    public static class HeroProfiles
    {
        public static readonly HeroProfile[] All =
        {
            new HeroProfile
            {
                Id = "agent", RealName = "陸澄", HeightCm = 178,
                Job = "核心值班工程師，最後一個還能登入的人",
                Age = "24 歲，10 月 24 日生", Body = "178 cm／66 kg",
                Likes = "深夜的機房、冰美式、沒有警報的一天",
                Dislikes = "半夜的警報、沒寫註解的程式",
                Habit = "緊張時會把方塊拋起來再接住",
                Fear = "按下確認鍵之後才發現按錯",
                Goal = "把其他三人的帳號救回來，再把漏洞補好。",
                Story = "事發那晚值班的只有他。所有人的帳號一個個被鎖，他的手剛好按在實體金鑰上，才沒被踢出去；代價是整個手掌和系統同步，再也分不開。金鑰變成的資料方塊，從此一直浮在他手上。",
                Bonds = "幻影：每年都被他攻進來一次，也每年都補得更好。\n破壁者：同一個機房的前輩，欠他很多次便當。\n獵手：看得懂彼此的紀錄，不太需要說話。",
                Style = "什麼距離都能打，靠專屬技能把一塊地方變安全。",
                Strength = "沒有明顯弱點，清敵方子彈最快",
                Weakness = "沒有特別突出的傷害，要靠走位和時機"
            },
            new HeroProfile
            {
                Id = "phantom", RealName = "季遙", HeightCm = 174,
                Job = "滲透測試員，專找沒人注意的漏洞",
                Age = "22 歲，4 月 1 日生", Body = "174 cm／60 kg",
                Likes = "解謎、貓、惡作劇",
                Dislikes = "無聊、排隊、強制更新",
                Habit = "說話時手指會在空中敲鍵盤",
                Fear = "被關在沒有後門的地方",
                Goal = "搞清楚是誰留的陷阱，然後設計一個更好的還回去。",
                Story = "事發時他正在做年度滲透測試，比誰都早發現那個帳號。他想從後門繞過去關掉它，一腳踩進陷阱，那隻腳就變成了數據。後來發現數據腳能穿過很多東西，乾脆拿來加速。",
                Bonds = "特務：最喜歡的對手，每年都給他留一個小驚喜。\n獵手：曾被他追了三個月，現在常拿這件事鬧他。\n破壁者：弄壞的門都是他修的，所以不敢太過分。",
                Style = "貼著子彈閃過去再反擊，站著不動就輸了。",
                Strength = "最快，閃避冷卻最短，反擊傷害最高",
                Weakness = "HP 最低，兩顆子彈都要打中才有完整火力"
            },
            new HeroProfile
            {
                Id = "breaker", RealName = "石磊", HeightCm = 191, BodyRatio = 0.91f,
                Job = "機房搶修員，門打不開就拆",
                Age = "29 歲，7 月 31 日生", Body = "191 cm／92 kg",
                Likes = "大份便當、修好東西的瞬間",
                Dislikes = "「請稍後再試」、丟下隊友",
                Habit = "開工前一定先吃飽，工具用完會擦乾淨",
                Fear = "門後面還有人，自己卻晚了一步",
                Goal = "下次不用再撐，直接把牆打穿。",
                Story = "事發時機房的防火牆整面倒下來，裡面還有三個人。他徒手撐了四分鐘，等人都出來才放手，那隻手臂和一隻眼睛就留在了火牆的資料裡。後來他把防火牆碎片打成一把大劍，說這樣比較好開門。",
                Bonds = "特務：當弟弟在顧，會盯他有沒有吃飯。\n幻影：罵歸罵，門還是會幫他修好。\n獵手：兩人搭檔最久，一個開門、一個守後面。",
                Style = "扛著傷害衝進去，把護盾和部位拆光。",
                Strength = "HP 最高、近距離傷害最高、最會破盾",
                Weakness = "移動最慢，遠的打不到"
            },
            new HeroProfile
            {
                Id = "hunter", RealName = "殷朔", HeightCm = 183,
                Job = "威脅獵捕分析師，從日誌追蹤入侵者",
                Age = "26 歲，11 月 30 日生", Body = "183 cm／72 kg",
                Likes = "安靜的高處、整齊的紀錄",
                Dislikes = "被刪掉的日誌、有人擋住視線",
                Habit = "無聊時會整理辮子；記得每個人說過的話",
                Fear = "追到最後，發現紀錄是假的",
                Goal = "補完那一頁被刪掉的日誌，看清楚最初是誰建立了那個帳號。",
                Story = "他是第一個追到 root_genesis 位置的人，也因此第一個被強制斷線。他沒有全部退出來，髮尾留在了網路裡，到現在還會跟著訊號飄動，成了他感應敵人位置的天線。",
                Bonds = "幻影：追過他三個月，承認他是最難抓的一個。\n破壁者：放心把背後交給他。\n特務：欣賞他寫的註解。",
                Style = "保持距離、先標記再收掉，被貼近就用雙刀脫身。",
                Strength = "射程最遠、單發傷害最高、能打穿小怪",
                Weakness = "射速慢，被包圍時很吃力"
            }
        };

        public static HeroProfile Find(string id)
        {
            foreach (HeroProfile profile in All)
            {
                if (profile.Id == id)
                {
                    return profile;
                }
            }

            return null;
        }
    }
}
