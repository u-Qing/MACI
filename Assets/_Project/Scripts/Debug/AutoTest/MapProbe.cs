#if UNITY_EDITOR || CYBER_AUTOTEST
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 主題地圖量測（只在編輯器與測試版）：五關背景與場地齊全；玩家掉落、閃避越洞；
    /// 小怪被推下去算擊敗、菁英停在洞邊；怪物繞過斷橋；子彈可以飛過破洞。
    /// </summary>
    public sealed class MapProbe : ProbeBase
    {
        private static readonly Vector2 AbovePit = new Vector2(5.6f, -29.4f); // 第 1 關第一區的破洞北側
        private const float CrackLeft = 46.4f;

        protected override string Prefix
        {
            get { return "[Map]"; }
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberInvasion/工具/主題地圖量測（Play 中執行）")]
#endif
        public static void Run()
        {
            Launch<MapProbe>();
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberInvasion/工具/主題地圖截圖（Play 中執行）")]
#endif
        public static void RunShots()
        {
            _shotsOnly = true;
            Launch<MapProbe>();
        }

        private static bool _shotsOnly;

        /// <summary>每一區拍兩張，間隔 0.7 秒，用來看動態光效；圖在 Logs/lights。</summary>
        private IEnumerator Shots()
        {
            System.IO.Directory.CreateDirectory("Logs/lights");
            for (int level = 1; level <= 5; level++)
            {
                yield return Go("Level" + level);
                Player.Invulnerable = true;
                var lights = FindAnyObjectByType<MapLights>();
                // 最後一張是北側：看得到城市、飛行車、倒數螢幕與終端機
                var north = new[] { new Vector2(44f, -3.4f), new Vector2(76f, -23.6f), new Vector2(20f, -3.4f), new Vector2(19f, -3.4f), new Vector2(46f, -7.4f) };
                for (int zone = 0; zone <= lights.ZoneCount; zone++)
                {
                    Player.Teleport(zone < lights.ZoneCount ? lights.ZoneCenter(zone) : north[level - 1]);
                    yield return new WaitForSecondsRealtime(1.6f);
                    for (int i = 0; i < 2; i++)
                    {
                        ScreenCapture.CaptureScreenshot("Logs/lights/L" + level + "_" + zone + "_" + i + ".png");
                        yield return new WaitForSecondsRealtime(0.7f);
                    }
                }
            }
        }

        protected override IEnumerator Steps()
        {
            if (_shotsOnly)
            {
                _shotsOnly = false;
                yield return Shots();
                yield break;
            }

            for (int level = 5; level >= 1; level--)
            {
                yield return Go("Level" + level);
                ParallaxCity city = FindAnyObjectByType<ParallaxCity>();
                Check("背景 " + level, city == null ? "沒有城市背景" : "城市 " + city.LoadedLayers + "／" + city.LayerCount + " 層",
                    city != null && city.LayerCount > 40 && city.LoadedLayers == city.LayerCount);
                var lights = FindAnyObjectByType<MapLights>();
                Check("光效 " + level, lights == null ? "沒有動態光效" : lights.ZoneCount + " 區，畫面中 " + lights.Vertices + " 個頂點",
                    lights != null && lights.enabled && lights.ZoneCount > 3 && lights.Vertices > 0);
                int missing = 0;
                int parts = 0;
                foreach (SpriteRenderer part in GameObject.Find("Level" + level + "_Map/Floor").GetComponentsInChildren<SpriteRenderer>())
                {
                    parts++;
                    missing += part.sprite == null ? 1 : 0;
                }

                Check("場地 " + level, "切塊 " + parts + " 張，缺圖 " + missing, parts > 10 && missing == 0);
            }

            yield return PlayerFalls();
            yield return EnemyFalls();
            yield return Crack();
        }

        private IEnumerator PlayerFalls()
        {
            var pits = FindAnyObjectByType<PitZone>();
            Player.Teleport(AbovePit + Vector2.up * 1.5f);
            yield return new WaitForSeconds(0.5f);
            int hp = Player.Hp;
            Script.Direction = Vector2.down;
            float limit = 3f;
            while (pits.PlayerFalls == 0 && limit > 0f)
            {
                limit -= Time.deltaTime;
                yield return null;
            }

            Script.Release();
            yield return new WaitForSeconds(1f);
            Check("玩家掉落", "HP " + hp + " → " + Player.Hp + "，位置 " + (Vector2)Player.transform.position,
                pits.PlayerFalls == 1 && Player.Hp == hp - 10 && !Footing.IsOverPit(Player.transform.position) &&
                Mathf.Approximately(Player.transform.localScale.x, 1f) && !Player.Invulnerable);

            yield return new WaitForSeconds(1.5f);
            hp = Player.Hp;
            Player.Teleport(AbovePit);
            yield return new WaitForSeconds(0.2f);
            Script.Direction = Vector2.down;
            Script.Dodge = true;
            yield return null;
            yield return null;
            Script.Dodge = false;
            yield return new WaitForSeconds(0.25f);
            Script.Release();
            yield return new WaitForSeconds(0.6f);
            Check("閃避越過小破洞", "停在 y " + Player.transform.position.y.ToString("F2"),
                pits.PlayerFalls == 1 && Player.Hp == hp && Player.transform.position.y < -32f);
        }

        private IEnumerator EnemyFalls()
        {
            var pits = FindAnyObjectByType<PitZone>();
            Player.Teleport(new Vector2(5f, -25f));
            Player.Invulnerable = true;
            EnemyBase prefab = LevelManager.Instance.Level.sectors[0].waves[0].entries[0].prefab;
            Vector2 offset = AbovePit - (Vector2)Player.transform.position;

            EnemyBase small = Spawn(prefab, offset, true);
            yield return new WaitForSeconds(1.2f);
            small.Affect().Shove(Vector2.down, 1.6f);
            yield return new WaitForSeconds(1f);
            Check("小怪被推下去", "掉落 " + pits.EnemyFalls + " 隻", pits.EnemyFalls == 1 && (small == null || !small.IsAlive));

            FieldInfo limit = typeof(PitZone).GetField("smallMaxHp", Hidden);
            object usual = limit.GetValue(pits);
            limit.SetValue(pits, 1); // 當成菁英
            EnemyBase elite = Spawn(prefab, offset, true);
            yield return new WaitForSeconds(1.2f);
            elite.Affect().Shove(Vector2.down, 1.6f);
            yield return new WaitForSeconds(1f);
            Check("菁英停在洞邊", elite == null ? "不見了" : "位置 " + elite.Position,
                pits.EnemyFalls == 1 && elite != null && elite.IsAlive && !Footing.IsOverPit(elite.Position));
            limit.SetValue(pits, usual);
            if (elite != null)
            {
                Destroy(elite.gameObject);
            }
        }

        private IEnumerator Crack()
        {
            var pits = FindAnyObjectByType<PitZone>();
            EnemyBase prefab = LevelManager.Instance.Level.sectors[0].waves[0].entries[0].prefab;
            Player.Teleport(new Vector2(53.5f, -4f));
            yield return ClearArea(Area(SectorType.Encounter));
            yield return new WaitForSeconds(1f);
            Player.Invulnerable = true;
            Player.Teleport(new Vector2(53.5f, -4f));
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                enemy.Kill(); // 這一區的怪會擋到子彈
            }

            yield return new WaitForSeconds(0.3f);

            var bullet = (Projectile)typeof(PlayerController).GetField("bulletPrefab", Hidden).GetValue(Player);
            Projectile shot = Instantiate(bullet);
            shot.Launch(new Vector2(44f, -3.4f), Vector2.right, 8f, 5, 5f, Player.transform, null);
            yield return new WaitForSeconds(1.05f);
            Check("子彈飛過斷橋", "x " + shot.transform.position.x.ToString("F1"), shot.IsFlying && shot.transform.position.x > 51.9f);

            EnemyBase walker = Spawn(prefab, new Vector2(43f, -4f) - (Vector2)Player.transform.position, false);
            bool overPit = false;
            bool onPlate = false;
            float time = 0f;
            var trace = new System.Text.StringBuilder();
            float nextTrace = 0f;
            while (time < 20f && walker != null && walker.IsAlive && Vector2.Distance(walker.Position, Player.transform.position) > 3f)
            {
                if (time >= nextTrace)
                {
                    nextTrace += 1f;
                    trace.Append(walker.Position.ToString("F1")).Append(' ');
                }

                time += Time.deltaTime;
                overPit |= Footing.IsOverPit(walker.Position);
                onPlate |= walker.Position.x > CrackLeft && walker.Position.x < 51.5f;
                yield return null;
            }

            Check("怪物走臨時通道過來", "用了 " + time.ToString("F1") + " 秒，掉落 " + (pits.EnemyFalls - 1) + " 隻",
                time < 20f && onPlate && !overPit && pits.EnemyFalls == 1);
            Debug.Log("[Map] 路線 " + trace + "過橋 " + onPlate + "，踩到洞 " + overPit);
            Player.Invulnerable = false;
        }
    }
}
#endif
