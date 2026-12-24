using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 一場的戰鬥統計（FR-10.6，純 C#）：命中率與連殺。
    /// 每次射擊只算一次（破壁者一次 5 顆也是）：打到怪物並造成傷害算命中；打到掩體、護盾或飛到消失算沒中。還在飛的不算，側彈不算。
    /// </summary>
    public sealed class RunTally
    {
        /// <summary>兩次擊敗相隔不超過這個秒數，就算同一串連殺。</summary>
        public const float StreakWindow = 3f;

        /// <summary>連殺到第幾隻開始縮短技能冷卻（FR-10.7）。</summary>
        public const int BonusStreak = 3;

        /// <summary>之後每擊敗一隻，Q、E、R 剩餘冷卻減少的秒數。</summary>
        public const float BonusSeconds = 0.5f;

        private float _left;

        public int Shots { get; private set; }

        public int Hits { get; private set; }

        /// <summary>目前的連殺數；中斷後為 0。</summary>
        public int Streak { get; private set; }

        public int BestStreak { get; private set; }

        public float Accuracy
        {
            get { return Shots > 0 ? (float)Hits / Shots : 0f; }
        }

        /// <summary>一次射擊有了結果。</summary>
        public void Resolve(bool hit)
        {
            Shots++;
            Hits += hit ? 1 : 0;
        }

        /// <summary>擊敗一隻，回傳這次是否達到冷卻加成。</summary>
        public bool Kill()
        {
            Streak++;
            _left = StreakWindow;
            BestStreak = Mathf.Max(BestStreak, Streak);
            return Streak >= BonusStreak;
        }

        /// <summary>deltaTime 為遊戲時間，暫停與選強化時不會倒數。</summary>
        public void Tick(float deltaTime)
        {
            if (Streak <= 0 || deltaTime <= 0f)
            {
                return;
            }

            _left -= deltaTime;
            if (_left <= 0f)
            {
                Streak = 0;
            }
        }

        /// <summary>結算畫面的一行文字。</summary>
        public string Describe()
        {
            string accuracy = Shots > 0 ? Mathf.RoundToInt(Accuracy * 100f) + "%" : "—";
            return "命中率 " + accuracy + "　最高連殺 " + BestStreak;
        }
    }

    /// <summary>一次射擊，由同時射出的幾顆子彈共用：任何一顆命中就算命中，全部落空才算沒中。</summary>
    public sealed class RunShot
    {
        private readonly RunTally _tally;
        private int _left;

        public RunShot(RunTally tally, int bullets)
        {
            _tally = tally;
            _left = bullets;
        }

        /// <summary>其中一顆子彈有了結果。</summary>
        public void Resolve(bool hit)
        {
            if (_left <= 0)
            {
                return; // 已經算過
            }

            _left = hit ? 0 : _left - 1;
            if (_left == 0)
            {
                _tally.Resolve(hit);
            }
        }
    }
}
