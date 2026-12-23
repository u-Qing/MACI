#if UNITY_EDITOR || CYBER_AUTOTEST
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 怪物機制量測（TC-ENM-02、TC-ENM-03，在 Sandbox 按 Play 後執行）：從怪物測試場的清單逐一生成特化、菁英與進階怪物，
    /// 用腳本操作玩家觸發機制，再用 SDD §3.4 的方式破解，結果寫到 Console。
    /// </summary>
    public class MonsterProbe : MonoBehaviour
    {
        private readonly ScriptInput _input = new ScriptInput();
        private EnemyBase[] _prefabs;
        private PlayerController _player;
        private Vector2 _home;
        private int _failed;
        private int _count;

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberInvasion/工具/怪物機制量測（TC-ENM-02、03，Sandbox 按 Play 後執行）")]
#endif
        public static void Run()
        {
            var lab = FindAnyObjectByType<MonsterLab>();
            if (!Application.isPlaying || lab == null || PlayerController.Instance == null)
            {
                Debug.LogWarning("[Enm] 請開啟 Sandbox 按 Play 後執行");
                return;
            }

            var probe = new GameObject("MonsterProbe").AddComponent<MonsterProbe>();
            probe._prefabs = (EnemyBase[])typeof(MonsterLab)
                .GetField("enemies", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(lab);
            probe.StartCoroutine(probe.All());
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(InputHandler.Source, _input))
            {
                InputHandler.Source = null;
            }
        }

        private IEnumerator All()
        {
            _player = PlayerController.Instance;
            foreach (TestTurret turret in FindObjectsByType<TestTurret>(FindObjectsSortMode.None))
            {
                turret.gameObject.SetActive(false);
            }

            _home = FindOpenSpot(_player.transform.position);
            InputHandler.Source = _input;
            _player.GetComponent<PlayerSkillController>().DebugUnlockAll = true;

            yield return Phishing();
            yield return Overfit();
            yield return Firewall();
            yield return Deadlock();
            yield return Nat();
            yield return RootGhost();
            yield return LogicBomb();
            yield return Apt();
            yield return Collector();
            yield return ZeroDay();
            yield return Sniper();
            yield return Clear();
            Debug.Log("[Enm] 完成：" + _count + " 項，" + (_failed == 0 ? "全部通過" : _failed + " 項不通過"));
            Destroy(gameObject);
        }

        // ---------------- 特化與菁英（TC-ENM-02）----------------

        private IEnumerator Phishing()
        {
            yield return Clear();
            EnemyBase enemy = Spawn("phishing_packet", 6f);
            HazardZone zone = null;
            yield return Until(8f, () => (zone = AnyZone()) != null);
            yield return new WaitForSeconds(0.7f);
            int hp = _player.Hp;
            if (zone != null)
            {
                _player.Teleport(zone.transform.position);
            }

            yield return new WaitForSeconds(0.1f);
            PlayerDebuffs debuffs = PlayerDebuffs.For(_player);
            int lost = hp - _player.Hp;
            bool inverted = debuffs.IsInverted;
            float start = Time.time;
            yield return Until(3f, () => !debuffs.IsInverted);
            float seconds = Time.time - start + 0.1f;
            yield return Until(6f, () => AnyZone() != null);
            enemy.Kill();
            yield return new WaitForSeconds(0.7f);
            bool gone = AnyZone() == null;
            Check("釣魚包", string.Format("踩到受傷 {0}、反向操作 {1:F1} 秒；擊敗本體後陷阱消失 {2}", lost, inverted ? seconds : 0f, gone),
                lost == 10 && inverted && seconds > 1.3f && seconds < 1.8f && gone);
        }

        private IEnumerator Overfit()
        {
            yield return Clear();
            EnemyBase enemy = Spawn("overfit_phantom", 7f);
            var dash = enemy.GetComponent<DashBehaviour>();
            int dashes = 0;
            int aligned = 0;
            int decoys = 0;
            bool was = false;
            float left = 14f;
            float firstEnd = -1f;
            while (left > 0f && (firstEnd < 0f || Time.time - firstEnd < 2.2f))
            {
                left -= Time.deltaTime;
                decoys = Mathf.Max(decoys, Decoys());
                if (dash.IsDashing && !was)
                {
                    dashes++;
                    firstEnd = Time.time;
                    yield return null;
                    Vector2 velocity = Rb2DCompat.GetVelocity(enemy.GetComponent<Rigidbody2D>());
                    float angle = Mathf.Repeat(VectorUtil.Angle(velocity), 45f);
                    aligned += angle < 2f || angle > 43f ? 1 : 0;
                }

                was = dash.IsDashing;
                _player.Heal(999);
                yield return null;
            }

            Check("過擬合幻影", "分身 " + decoys + " 個；一輪衝刺 " + dashes + " 次，其中 " + aligned + " 次對齊 8 方位",
                decoys == 2 && dashes == 3 && aligned == dashes);
        }

        private IEnumerator Firewall()
        {
            yield return Clear();
            EnemyBase enemy = Spawn("firewall_stalker", 5f);
            yield return new WaitForSeconds(1f);
            foreach (EnemyBehaviour behaviour in enemy.GetComponents<EnemyBehaviour>())
            {
                behaviour.enabled = false; // 固定位置，盾仍會轉向玩家
            }

            enemy.SetDesiredVelocity(Vector2.zero);
            yield return new WaitForSeconds(2.5f); // 等盾轉正
            var shield = enemy.GetComponentInChildren<ShieldBlocker>();
            int hp = enemy.Hp;
            int durability = shield.Durability;
            _input.Aim = enemy.Position;
            _input.Fire = true;
            yield return new WaitForSeconds(0.9f);
            _input.Fire = false;
            yield return new WaitForSeconds(0.4f);
            int blocked = durability - shield.Durability;
            bool frontSafe = enemy.Hp == hp;

            Vector2 behind = enemy.Position + (enemy.Position - (Vector2)_player.transform.position).normalized * 2.5f;
            _player.Teleport(Steering.ClampToWall(enemy.Position, behind));
            _input.Aim = enemy.Position;
            _input.Fire = true;
            yield return new WaitForSeconds(0.35f);
            _input.Fire = false;
            yield return new WaitForSeconds(0.3f);
            int back = hp - enemy.Hp;
            Check("防火牆穿透者", "正面被盾擋下（盾耐久 " + durability + "，扣 " + blocked + "），本體不受傷 " + frontSafe + "；從背後射擊扣 " + back,
                durability == 60 && blocked > 0 && frontSafe && back > 0);
        }

        private IEnumerator Deadlock()
        {
            yield return Clear();
            Spawn("deadlock_stalker", 6f);
            PlayerDebuffs debuffs = PlayerDebuffs.For(_player);
            int hp = _player.Hp;
            yield return Until(12f, () => debuffs.IsBound);
            bool bound = debuffs.IsBound;
            int lost = hp - _player.Hp;
            Vector2 from = _player.transform.position;
            _input.Direction = Vector2.up;
            float start = Time.time;
            yield return Until(3f, () => !debuffs.IsBound);
            float seconds = Time.time - start;
            float moved = Vector2.Distance(from, _player.transform.position);
            _input.Direction = Vector2.zero;
            _player.Teleport(_home);

            yield return Until(12f, () => debuffs.IsBound);
            yield return new WaitForSeconds(0.3f); // 受擊硬直 0.2 秒內不能閃避，和真人反應時間相近
            _input.Direction = Vector2.up;
            _input.Dodge = true;
            yield return null;
            _input.Dodge = false;
            yield return new WaitForSeconds(0.1f);
            bool freed = !debuffs.IsBound;
            _input.Direction = Vector2.zero;
            Check("無限迴圈死鎖", string.Format("受傷 {0}、定身 {1:F2} 秒（期間位移 {2:F2}）；按 Space 掙脫 {3}", lost, seconds, moved, freed),
                bound && lost == 10 && seconds > 1f && seconds < 1.4f && moved < 0.3f && freed);
        }

        private IEnumerator Nat()
        {
            yield return Clear();
            EnemyBase enemy = Spawn("nat_phantom", 7f);
            var swaps = new List<float>();
            Vector2 last = enemy.Position;
            int decoys = 0;
            yield return Until(17f, () =>
            {
                Vector2 now = enemy.Position;
                if (Vector2.Distance(now, last) > 1f)
                {
                    swaps.Add(Time.time);
                }

                last = now;
                decoys = Mathf.Max(decoys, Decoys());
                _player.Heal(999);
                return swaps.Count >= 3;
            });
            float gap = swaps.Count >= 2 ? swaps[1] - swaps[0] : 0f;
            Check("位址轉換幽靈", string.Format("分身 {0} 個；換位 {1} 次，間隔 {2:F1} 秒", decoys, swaps.Count, gap),
                decoys == 2 && swaps.Count >= 2 && gap > 4.5f && gap < 10.5f);
        }

        private IEnumerator RootGhost()
        {
            yield return Clear();
            EnemyBase enemy = Spawn("root_ghost", 7f);
            var escalate = enemy.GetComponent<EscalateBehaviour>();
            var beam = enemy.GetComponent<BeamBehaviour>();
            yield return Until(3f, () => enemy.IsActive);
            float start = Time.time;
            Vector3 scale = enemy.transform.localScale;
            bool beamBefore = beam.enabled;
            yield return Until(16f, () =>
            {
                _player.Heal(999);
                return escalate.Escalated;
            });
            float seconds = Time.time - start;
            Check("Root 幽靈", string.Format("存活 {0:F1} 秒後升級：體型 ×{1:F1}，雷射由{2}變{3}", seconds,
                    enemy.transform.localScale.x / scale.x, beamBefore ? "開" : "關", beam.enabled ? "開" : "關"),
                escalate.Escalated && seconds > 11.5f && seconds < 13f && !beamBefore && beam.enabled);
        }

        private IEnumerator LogicBomb()
        {
            yield return Clear();
            EnemyBase first = Spawn("logic_bomb", 4f);
            float start = Time.time;
            int hp = _player.Hp;
            yield return Until(13f, () => first == null || !first.IsAlive);
            float seconds = Time.time - start;
            yield return null;
            int lost = hp - _player.Hp;
            yield return Clear();
            EnemyBase second = Spawn("logic_bomb", 4f);
            yield return new WaitForSeconds(3f);
            hp = _player.Hp;
            second.TakeDamage(999);
            yield return new WaitForSeconds(8f);
            Check("邏輯炸彈引爆者", string.Format("{0:F1} 秒引爆、4 單位外受傷 {1}；先擊敗則受傷 {2}", seconds, lost, hp - _player.Hp),
                seconds > 8.5f && seconds < 11f && lost == 12 && hp == _player.Hp);
        }

        private IEnumerator Apt()
        {
            yield return Clear();
            EnemyBase enemy = Spawn("apt_stalker", 8f);
            var visual = enemy.GetComponent<CharacterVisual>();
            float hidden = 1f;
            bool atFeet = false;
            bool slowed = false;
            int hp = _player.Hp;
            yield return Until(10f, () =>
            {
                hidden = Mathf.Min(hidden, visual.Alpha);
                HazardZone zone = AnyZone();
                atFeet |= zone != null && Vector2.Distance(zone.transform.position, _player.transform.position) < 0.6f;
                slowed |= _player.DebuffMoveMultiplier < 0.9f && _player.DebuffMoveMultiplier > 0f;
                return atFeet && slowed && hidden < 0.2f && _player.Hp < hp;
            });
            Check("APT 幽靈特工", string.Format("隱形時透明度 {0:F2}；腳下放磁場 {1}，站在裡面減速 {2}、扣血 {3}", hidden, atFeet, slowed, hp - _player.Hp),
                hidden < 0.2f && atFeet && slowed && _player.Hp < hp);
        }

        private IEnumerator Collector()
        {
            yield return Clear();
            EnemyBase enemy = Spawn("garbage_collector", 8f);
            int zones = 0;
            yield return Until(7f, () =>
            {
                zones = Mathf.Max(zones, FindObjectsByType<HazardZone>(FindObjectsSortMode.None).Length);
                return zones >= 3;
            });
            HazardZone zone = AnyZone();
            int hp = _player.Hp;
            if (zone != null)
            {
                _player.Teleport(zone.transform.position);
            }

            yield return new WaitForSeconds(0.4f);
            int lost = hp - _player.Hp;
            Check("核心垃圾回收器", "走過處留下 " + zones + " 個危害區，踩到扣血 " + lost, enemy != null && zones >= 3 && lost > 0);
        }

        // ---------------- 進階機制（TC-ENM-03）----------------

        private IEnumerator ZeroDay()
        {
            yield return Clear();
            EnemyBase enemy = Spawn("zero_day", 8f);
            var visual = enemy.GetComponent<CharacterVisual>();
            var dash = enemy.GetComponent<DashBehaviour>();
            float hidden = 1f;
            bool dashed = false;
            float shown = 0f;
            yield return Until(12f, () =>
            {
                hidden = Mathf.Min(hidden, visual.Alpha);
                if (dash.IsDashing)
                {
                    dashed = true;
                    shown = visual.Alpha;
                }

                _player.Heal(999);
                return dashed;
            });
            Check("零日突擊兵", string.Format("隱形接近（透明度 {0:F2}），現身突刺 {1}（透明度 {2:F2}）", hidden, dashed, shown),
                hidden < 0.3f && dashed && shown > 0.6f);
        }

        private IEnumerator Sniper()
        {
            yield return Clear();
            Spawn("adversarial_sniper", 8f);
            var skills = _player.GetComponent<PlayerSkillController>();
            float before = 0f;
            float after = 0f;
            float last = skills.CooldownRemaining(0);
            int casts = 0;
            System.Action<Sfx> count = sound => casts += sound == Sfx.Shockwave || sound == Sfx.Shield || sound == Sfx.Overload ? 1 : 0;
            AudioManager.SfxPlayed += count;
            yield return Until(14f, () =>
            {
                float now = skills.CooldownRemaining(0);
                if (now > last + 1f)
                {
                    before = last;
                    after = now;
                    return true;
                }

                last = now;
                return false;
            });
            yield return new WaitForSeconds(0.2f);
            AudioManager.SfxPlayed -= count;
            Check("對抗性擾動狙擊手", string.Format("命中後技能冷卻 {0:F1} → {1:F1} 秒，誤播施放音效 {2} 次", before, after, casts),
                after - before > 1.3f && after - before < 1.7f && casts == 0);
        }

        // ---------------- 共用 ----------------

        private void Check(string name, string what, bool passed)
        {
            _count++;
            if (!passed)
            {
                _failed++;
            }

            Debug.Log("[Enm] " + (passed ? "通過" : "不通過") + "：" + name + "　" + what);
        }

        private EnemyBase Spawn(string id, float distance)
        {
            foreach (EnemyBase prefab in _prefabs)
            {
                if (prefab.Data.id == id)
                {
                    Vector2 position = Steering.ClampToWall(_home, _home + Vector2.right * distance);
                    return Instantiate(prefab, new Vector3(position.x, position.y, 0f), Quaternion.identity);
                }
            }

            throw new System.InvalidOperationException("怪物測試場沒有 " + id);
        }

        /// <summary>清掉怪物、危害區與子彈，玩家回到起點並補滿 HP。</summary>
        private IEnumerator Clear()
        {
            _input.Fire = false;
            _input.Direction = Vector2.zero;
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                Destroy(enemy.gameObject);
            }

            yield return new WaitForSeconds(0.8f);
            foreach (Projectile bullet in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                bullet.Despawn();
            }

            _player.Teleport(_home);
            yield return new WaitForSeconds(0.6f); // 受擊無敵結束
            _player.Heal(999);
        }

        private static IEnumerator Until(float seconds, System.Func<bool> done)
        {
            float left = seconds;
            while (left > 0f && !done())
            {
                left -= Time.deltaTime;
                yield return null;
            }
        }

        private static HazardZone AnyZone()
        {
            HazardZone[] zones = FindObjectsByType<HazardZone>(FindObjectsSortMode.None);
            return zones.Length > 0 ? zones[0] : null;
        }

        private static int Decoys()
        {
            int count = 0;
            foreach (Decoy decoy in FindObjectsByType<Decoy>(FindObjectsSortMode.None))
            {
                count += decoy.IsAlive ? 1 : 0;
            }

            return count;
        }

        /// <summary>找右側 9 單位內沒有牆的位置，讓怪物有空間活動。</summary>
        private static Vector2 FindOpenSpot(Vector2 start)
        {
            for (float y = 0f; y <= 8f; y += 1f)
            {
                foreach (float sign in new[] { 1f, -1f })
                {
                    for (float x = 0f; x <= 10f; x += 1f)
                    {
                        Vector2 spot = start + new Vector2(-x, y * sign);
                        if (Physics2D.OverlapCircle(spot, 0.6f, 1 << GameLayers.Environment) == null &&
                            Physics2D.CircleCast(spot, 0.6f, Vector2.right, 9f, 1 << GameLayers.Environment).collider == null)
                        {
                            return spot;
                        }
                    }
                }
            }

            return start;
        }
    }
}
#endif
