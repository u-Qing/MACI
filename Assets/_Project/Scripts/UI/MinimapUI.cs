using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 線性小地圖（FR-1.8、SDD §3.13、TC-LVL-06），放在 HUD 右上角。
    /// 一個節點是一個區域：綠 = 已清除、藍 = 目前、灰 = 尚未到達，最後一個菱形是 Boss。
    /// 戰鬥中顯示「清除敵人」；清光後下方箭頭指向下一道閘門，並顯示距離。遭遇戰沒清光就往前走時，跳過的區域維持灰色。
    /// </summary>
    public class MinimapUI : MonoBehaviour
    {
        [SerializeField] private RectTransform nodeRoot;
        [SerializeField] private TMP_Text label;
        [SerializeField] private RectTransform arrow;
        [SerializeField] private TMP_Text distanceText;
        [SerializeField, Min(20f)] private float spacing = 62f;

        private static readonly Color Cleared = new Color(0.3f, 1f, 0.6f, 1f);
        private static readonly Color Current = new Color(0.25f, 0.9f, 1f, 1f);
        private static readonly Color Upcoming = new Color(0.4f, 0.44f, 0.58f, 1f);
        private static readonly Color RouteColor = new Color(1f, 0.65f, 0.25f, 1f);
        private static readonly Color BossColor = new Color(1f, 0.35f, 0.45f, 1f);

        private readonly List<Image> _nodes = new List<Image>();
        private readonly List<Image> _links = new List<Image>();
        private readonly List<Sector.Phase> _states = new List<Sector.Phase>();
        private IReadOnlyList<Sector> _sectors;
        private float _textTimer;

        private void Start()
        {
            LevelManager manager = LevelManager.Instance;
            _sectors = manager != null ? manager.Sectors : null;
            if (_sectors == null || _sectors.Count == 0 || nodeRoot == null)
            {
                gameObject.SetActive(false); // Sandbox 沒有關卡
                return;
            }

            float start = -(_sectors.Count - 1) * spacing * 0.5f;
            for (int i = 1; i < _sectors.Count; i++)
            {
                _links.Add(MakeImage("Link" + i, new Vector2(start + (i - 0.5f) * spacing, 0f), new Vector2(spacing - 30f, 5f)));
            }

            for (int i = 0; i < _sectors.Count; i++)
            {
                Image node = MakeImage("Node" + i, new Vector2(start + i * spacing, 0f), new Vector2(24f, 24f));
                if (_sectors[i].Type == SectorType.Boss)
                {
                    node.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                }

                _nodes.Add(node);
                _states.Add(Sector.Phase.Waiting);
            }
        }

        private Image MakeImage(string objectName, Vector2 position, Vector2 size)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(nodeRoot, false);
            var rect = (RectTransform)go.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = go.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private void Update()
        {
            if (_sectors == null || _nodes.Count == 0)
            {
                return;
            }

            for (int i = 0; i < _nodes.Count; i++)
            {
                _states[i] = _sectors[i].State;
            }

            // 走岔路時，被取代的那一個節點變成橘色，代表岔路（FR-11.3）
            RouteFork fork = RouteFork.Instance;
            bool taken = fork != null && fork.Phase == RoutePhase.Taken;
            int current = taken && fork.Fighting ? fork.ReplacedIndex : MinimapMath.CurrentIndex(_states);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 5f);
            for (int i = 0; i < _nodes.Count; i++)
            {
                Color color = taken && i == fork.ReplacedIndex ? RouteColor
                    : _states[i] == Sector.Phase.Cleared ? Cleared
                    : i == current ? Color.Lerp(Current, Color.white, pulse * 0.5f)
                    : _sectors[i].Type == SectorType.Boss ? BossColor * 0.7f : Upcoming;
                color.a = 1f;
                _nodes[i].color = color;
                _nodes[i].transform.localScale = Vector3.one * (i == current ? 1.15f + 0.1f * pulse : 1f);
            }

            for (int i = 0; i < _links.Count; i++)
            {
                _links[i].color = _states[i] == Sector.Phase.Cleared ? Cleared : Upcoming;
            }

            // 文字每 0.15 秒更新一次，避免每幀配置字串
            _textTimer -= Time.deltaTime;
            bool refreshText = _textTimer <= 0f;
            if (refreshText)
            {
                _textTimer = 0.15f;
                UpdateTexts(current);
            }

            UpdateArrow(current, refreshText);
        }

        private void UpdateTexts(int current)
        {
            if (label == null)
            {
                return;
            }

            bool side = RouteFork.Instance != null && RouteFork.Instance.Fighting;
            Sector sector = side ? RouteFork.Instance.Branch : _sectors[current];
            string text = (side ? "岔路" : "區域 " + (current + 1) + "/" + _sectors.Count) + "　" + sector.DisplayName;
            if (sector.InGuardianWave)
            {
                text += "　守關者";
            }
            else if (sector.State == Sector.Phase.Running && sector.WaveCount > 1)
            {
                text += "　第 " + Mathf.Clamp(sector.CurrentWave, 1, sector.WaveCount) + "/" + sector.WaveCount + " 波";
            }

            if (ArenaDirector.Instance != null)
            {
                text = ArenaDirector.Instance.Status;
            }

            if (label.text != text)
            {
                label.text = text;
            }
        }

        private void UpdateArrow(int current, bool refreshText)
        {
            PlayerController player = PlayerController.Instance;
            bool show = arrow != null && player != null && _states[current] == Sector.Phase.Waiting;
            if (arrow != null && arrow.gameObject.activeSelf != show)
            {
                arrow.gameObject.SetActive(show);
            }

            if (!show)
            {
                if (distanceText != null && refreshText)
                {
                    bool fighting = _states[current] == Sector.Phase.Running || RouteFork.Instance != null && RouteFork.Instance.Fighting;
                    distanceText.text = fighting ? "清除敵人" : string.Empty;
                }

                return;
            }

            // 還沒走到門口時先指向閘門，穿過之後指向區域入口
            Vector2 from = player.transform.position;
            Transform gate = current > 0 ? _sectors[current - 1].ExitPoint : null;
            Vector2 entry = _sectors[current].EntryPoint.position;
            Vector2 target = gate != null && Vector2.Distance(from, entry) > Vector2.Distance(gate.position, entry)
                ? (Vector2)gate.position : entry;
            RouteFork fork = RouteFork.Instance;
            if (fork != null && fork.Phase == RoutePhase.Taken)
            {
                target = fork.Contains(from) ? (Vector2)fork.Way.position : entry;
            }

            arrow.localRotation = Quaternion.Euler(0f, 0f, MinimapMath.ArrowAngle(from, target));
            if (distanceText != null && refreshText)
            {
                distanceText.text = "下一區 " + Mathf.CeilToInt(Vector2.Distance(from, target)) + " m";
            }
        }
    }
}
