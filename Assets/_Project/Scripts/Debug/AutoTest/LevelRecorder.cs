#if UNITY_EDITOR || CYBER_AUTOTEST
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 關卡紀錄器（只在編輯器與測試版）：只觀察、不介入，把每一區的閘門、波次、怪物種類與數量、
    /// 波次間隔、受傷次數與 Boss 事件寫到 Console，供 TC-LVL-01、TC-LVL-03、TC-ENM-01、TC-BRK 使用。
    /// 另外記錄小地圖的顏色與箭頭（TC-LVL-06）、Boss 兩個階段的出招間隔與音樂（TC-BRK-05）、播放過的音效（TC-AUD-02）。
    /// </summary>
    public class LevelRecorder : MonoBehaviour
    {
        private sealed class Track
        {
            public Sector Sector;
            public Gate[] Gates;
            public Sector.Phase Phase;
            public int Wave;
            public int Alive;
            public float LastKill = -1f;
            public float WaveStart;
            public bool Reported;
        }

        private readonly List<Track> _tracks = new List<Track>();
        private readonly Dictionary<string, int> _kinds = new Dictionary<string, int>();
        private LevelManager _level;
        private BossController _boss;
        private int _hits;
        private int _damage;
        private readonly int[] _sfx = new int[Enum.GetValues(typeof(Sfx)).Length];
        private readonly List<float>[] _gaps = { new List<float>(), new List<float>() };
        private string _attack = string.Empty;
        private float _attackStart = -1f;
        private int _phase;
        private MinimapUI _minimap;
        private float _mapCheck = -1f;
        private bool _mapRecheck;
        private int _mapGood;
        private int _mapBad;
        private bool _bossSeen;
        private bool _ended;

        /// <summary>目前關卡的紀錄器；場景切換時跟著消失。</summary>
        public static LevelRecorder Attach()
        {
            LevelManager level = LevelManager.Instance;
            if (level == null)
            {
                return null;
            }

            var recorder = level.gameObject.GetComponent<LevelRecorder>();
            return recorder != null ? recorder : level.gameObject.AddComponent<LevelRecorder>();
        }

        private void OnEnable()
        {
            CombatSystem.PlayerDamaged += HandleDamage;
            AudioManager.SfxPlayed += CountSfx;
        }

        private void OnDisable()
        {
            CombatSystem.PlayerDamaged -= HandleDamage;
            AudioManager.SfxPlayed -= CountSfx;
        }

        private void CountSfx(Sfx sound)
        {
            _sfx[(int)sound]++;
        }

        private void HandleDamage(int amount)
        {
            _hits++;
            _damage += amount;
        }

        private void Start()
        {
            _level = LevelManager.Instance;
            _boss = _level.Boss;
            _minimap = FindAnyObjectByType<MinimapUI>();
            FieldInfo gates = typeof(Sector).GetField("lockGates", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (Sector sector in FindObjectsByType<Sector>(FindObjectsSortMode.None))
            {
                _tracks.Add(new Track { Sector = sector, Gates = (Gate[])gates.GetValue(sector) ?? new Gate[0] });
            }

            _tracks.Sort((a, b) => a.Sector.Index.CompareTo(b.Sector.Index));
            if (_boss != null)
            {
                _boss.OnPartBroken += part => Debug.Log("[Rec] 破壞部位「" + part.DisplayName + "」，Boss 總 HP " + _boss.Hp + "／" + _boss.MaxHp);
            }

            Debug.Log("[Rec] " + _level.Level.levelId + " 開始，" + _tracks.Count + " 區");
        }

        private void Update()
        {
            foreach (Track track in _tracks)
            {
                Watch(track);
            }

            if (_boss != null && _boss.IsActivated && !_bossSeen)
            {
                _bossSeen = true;
                Debug.Log("[Rec] Boss「" + _boss.Data.displayName + "」啟動，總 HP " + _boss.Hp + "，部位 " + _boss.TotalParts);
            }

            WatchPhases();
            WatchMinimap();
            LevelResult result = _level.LastResult;
            if (!_ended && _level.Ended && result != null)
            {
                _ended = true;
                Debug.Log(string.Format("[Rec] 結束：{0}，評級 {1}，時間 {2}，傷害比 {3:P0}（受傷 {4} 次、{5} HP），部位 {6}/{7}，核心 +{8}",
                    result.Victory ? "通關" : "失敗", result.Victory ? result.Rank.ToString() : "—",
                    LevelResult.FormatTime(result.Seconds), result.DamageRatio, _hits, _damage,
                    result.PartsBroken, result.TotalParts, result.Victory ? result.CoresGained : 0) +
                          "，晶片 +" + (result.Victory ? result.ChipsGained : 0) + "（部位 " + result.ChipsFromParts + "、評級 " + result.ChipsFromRank + "）");
                Debug.Log("[Rec] 小地圖檢查：正確 " + _mapGood + " 次、錯誤 " + _mapBad + " 次");
                for (int phase = 0; phase < 2; phase++)
                {
                    if (_gaps[phase].Count > 0)
                    {
                        Debug.Log("[Rec] 第 " + (phase + 1) + " 階段：出招 " + _gaps[phase].Count + " 次，間隔平均 " + Average(_gaps[phase]).ToString("F2") + " 秒");
                    }
                }

                var played = new StringBuilder();
                for (int i = 0; i < _sfx.Length; i++)
                {
                    if (_sfx[i] > 0)
                    {
                        played.Append(played.Length > 0 ? "、" : string.Empty).Append((Sfx)i).Append(' ').Append(_sfx[i]);
                    }
                }

                Debug.Log("[Rec] 播放過的音效：" + played);
            }
        }

        private static float Average(List<float> values)
        {
            float sum = 0f;
            foreach (float value in values)
            {
                sum += value;
            }

            return sum / values.Count;
        }

        /// <summary>記錄兩次出招開始之間的時間，以及進入第二階段時的數值與音樂。</summary>
        private void WatchPhases()
        {
            if (_boss == null || !_boss.IsActivated || !_boss.IsAlive)
            {
                return;
            }

            string attack = _boss.CurrentAttackId ?? string.Empty;
            if (attack != _attack && attack.Length > 0)
            {
                if (_attackStart >= 0f && _boss.PhaseIndex < _gaps.Length)
                {
                    _gaps[_boss.PhaseIndex].Add(Time.time - _attackStart);
                }

                _attackStart = Time.time;
            }

            _attack = attack;
            if (_boss.PhaseIndex != _phase)
            {
                _phase = _boss.PhaseIndex;
                _attackStart = -1f;
                BossPhaseData data = _boss.CurrentPhase;
                Debug.Log("[Rec] 進入第 " + (_phase + 1) + " 階段：總 HP " + _boss.Hp + "，出招間隔設定 " + data.attackInterval + "，移速 " + data.moveSpeed);
                StartCoroutine(ReportMusic());
            }
        }

        private System.Collections.IEnumerator ReportMusic()
        {
            yield return new WaitForSeconds(0.2f);
            if (AudioManager.Instance != null)
            {
                Debug.Log("[Rec] 目前音樂：" + AudioManager.Instance.CurrentTrack);
            }
        }

        /// <summary>每 0.5 秒比對一次小地圖：已清除為綠色、戰鬥中顯示「清除敵人」、其他時候箭頭指向閘門或下一區並顯示距離。</summary>
        private void WatchMinimap()
        {
            if (_minimap == null || !_minimap.isActiveAndEnabled || _level.Ended || Time.time < _mapCheck)
            {
                return;
            }

            bool first = _mapCheck < 0f;
            bool recheck = _mapRecheck;
            _mapRecheck = false;
            _mapCheck = Time.time + 0.5f;
            if (first)
            {
                return;
            }

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var nodes = (List<UnityEngine.UI.Image>)typeof(MinimapUI).GetField("_nodes", flags).GetValue(_minimap);
            var arrow = (RectTransform)typeof(MinimapUI).GetField("arrow", flags).GetValue(_minimap);
            var distance = (TMPro.TMP_Text)typeof(MinimapUI).GetField("distanceText", flags).GetValue(_minimap);
            bool good = nodes.Count == _tracks.Count;
            int current = -1;
            for (int i = 0; good && i < _tracks.Count; i++)
            {
                Color color = nodes[i].color;
                bool green = color.g > 0.95f && color.r < 0.35f && color.b < 0.65f;
                bool cleared = _tracks[i].Sector.State == Sector.Phase.Cleared;
                good &= green == cleared;
                if (!cleared && current < 0)
                {
                    current = i;
                    good &= color.b > 0.95f; // 目前區域：藍到白閃爍
                }
            }

            if (good && current >= 0)
            {
                bool fighting = _tracks[current].Sector.State == Sector.Phase.Running;
                good = arrow.gameObject.activeSelf != fighting;
                if (good && !fighting && PlayerController.Instance != null)
                {
                    Vector2 from = PlayerController.Instance.transform.position;
                    Vector2 pointing = arrow.up;
                    Vector2 entry = _tracks[current].Sector.EntryPoint.position;
                    Transform gate = current > 0 ? _tracks[current - 1].Sector.ExitPoint : null;
                    float toEntry = Vector2.Angle(pointing, entry - from);
                    float toGate = gate != null ? Vector2.Angle(pointing, (Vector2)gate.position - from) : 180f;
                    good = Mathf.Min(toEntry, toGate) < 3f && distance.text.StartsWith("下一區");
                }
                else if (good)
                {
                    good = distance.text == "清除敵人";
                }
            }

            if (good)
            {
                _mapGood++;
            }
            else if (!recheck)
            {
                _mapRecheck = true; // 小地圖文字每 0.15 秒更新一次，狀態剛切換時再確認一次
                _mapCheck = Time.time + 0.2f;
            }
            else
            {
                _mapBad++;
                Debug.Log("[Rec] 小地圖不一致：目前第 " + (current + 1) + " 區（" + (current >= 0 ? _tracks[current].Sector.State.ToString() : "-") +
                          "），文字「" + distance.text + "」，箭頭顯示 " + arrow.gameObject.activeSelf);
            }
        }

        private void Watch(Track track)
        {
            Sector sector = track.Sector;
            float now = Time.time;
            if (sector.State != track.Phase)
            {
                track.Phase = sector.State;
                if (sector.State == Sector.Phase.Running)
                {
                    Debug.Log("[Rec] 第 " + (sector.Index + 1) + " 區「" + sector.DisplayName + "」啟動（" + sector.Type + "），閘門 " + Describe(track.Gates));
                }
                else if (sector.State == Sector.Phase.Cleared)
                {
                    Debug.Log("[Rec] 第 " + (sector.Index + 1) + " 區清除，共 " + track.Wave + " 波，閘門 " + Describe(track.Gates));
                }
            }

            int alive = sector.AliveCount;
            if (alive < track.Alive)
            {
                track.LastKill = now;
            }

            if (sector.CurrentWave != track.Wave)
            {
                track.Wave = sector.CurrentWave;
                track.Reported = false;
            }

            if (!track.Reported && track.Wave > 0 && alive > 0)
            {
                track.Reported = true;
                float gap = track.Wave > 1 && track.LastKill >= 0f ? now - track.LastKill : -1f;
                Debug.Log("[Rec] 第 " + (sector.Index + 1) + " 區第 " + track.Wave + "/" + sector.WaveCount + " 波：" + alive + " 隻（" +
                          Kinds() + "）" + (gap >= 0f ? "，距上一波清光 " + gap.ToString("F2") + " 秒" : string.Empty));
            }

            track.Alive = alive;
        }

        private string Kinds()
        {
            _kinds.Clear();
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                if (!enemy.IsAlive || enemy.Data == null)
                {
                    continue;
                }

                int count;
                _kinds.TryGetValue(enemy.Data.displayName, out count);
                _kinds[enemy.Data.displayName] = count + 1;
            }

            var text = new StringBuilder();
            foreach (KeyValuePair<string, int> pair in _kinds)
            {
                text.Append(text.Length > 0 ? "、" : string.Empty).Append(pair.Key).Append(' ').Append(pair.Value);
            }

            return text.ToString();
        }

        private static string Describe(Gate[] gates)
        {
            if (gates.Length == 0)
            {
                return "無";
            }

            var text = new StringBuilder();
            foreach (Gate gate in gates)
            {
                text.Append(text.Length > 0 ? "、" : string.Empty).Append(gate.IsOpen ? "開" : "關");
            }

            return text.ToString();
        }
    }
}
#endif
