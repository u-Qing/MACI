namespace CyberInvasion
{
    /// <summary>
    /// Physics2D 圖層與碰撞規則（SRS §4.7、規格補充 A）。編號要與 Tags and Layers 一致。
    /// </summary>
    public static class GameLayers
    {
        public const int Player = 6;
        public const int Enemy = 7;
        public const int PlayerBullet = 8;
        public const int EnemyBullet = 9;
        public const int Environment = 10;
        public const int Pickup = 11;
        public const int Trigger = 12;
        /// <summary>破洞的範圍，不和任何圖層碰撞，只供找路與掉落判定查詢。</summary>
        public const int Pit = 13;

        /// <summary>圖層編號與名稱，順序同編號。</summary>
        public static readonly int[] All = { Player, Enemy, PlayerBullet, EnemyBullet, Environment, Pickup, Trigger, Pit };

        public static readonly string[] Names = { "Player", "Enemy", "PlayerBullet", "EnemyBullet", "Environment", "Pickup", "Trigger", "Pit" };

        /// <summary>會互相碰撞的組合；沒列出的組合一律不碰撞。</summary>
        private static readonly int[,] CollidingPairs =
        {
            { Player, Enemy },
            { Player, EnemyBullet },
            { Player, Environment },
            { Player, Pickup },
            { Player, Trigger },
            { Enemy, Enemy },
            { Enemy, PlayerBullet },
            { Enemy, Environment },
            { PlayerBullet, Environment },
            { EnemyBullet, Environment }
        };

        public static bool ShouldCollide(int a, int b)
        {
            for (int i = 0; i < CollidingPairs.GetLength(0); i++)
            {
                int x = CollidingPairs[i, 0];
                int y = CollidingPairs[i, 1];
                if ((x == a && y == b) || (x == b && y == a))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>怪物不能走的地方：牆、掩體、閘門與破洞。</summary>
        public static int Unwalkable
        {
            get { return (1 << Environment) | (1 << Pit); }
        }

        public static int Mask(int layer)
        {
            return 1 << layer;
        }
    }
}
