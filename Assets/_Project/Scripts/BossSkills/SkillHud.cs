using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>技能格上的狀態：被勒索加密鎖住、冷卻被擾動。需要時加到 HUD 的技能列，換場景跟著消失。</summary>
    public sealed class SlotMarks : MonoBehaviour
    {
        private static readonly string[] Names = { "SlotQ", "SlotE", "SlotR", "SlotExclusive" };
        private static SlotMarks _instance;

        private readonly Image[] _marks = new Image[4];
        private Sprite _lock;
        private Sprite _jam;
        private float _jamLeft;

        private static SlotMarks Get()
        {
            if (_instance == null)
            {
                GameObject bar = GameObject.Find("HUD/SkillBar");
                _instance = bar != null ? bar.AddComponent<SlotMarks>() : null;
            }

            return _instance;
        }

        /// <summary>有技能格被鎖住時呼叫；之後自己看 SkillLock 決定何時消失。</summary>
        public static void Watch()
        {
            Get();
        }

        public static void Jam(float seconds)
        {
            SlotMarks marks = Get();
            if (marks != null)
            {
                marks._jamLeft = Mathf.Max(marks._jamLeft, seconds);
            }
        }

        private void Awake()
        {
            _lock = SkillFx.Picture("ransom_slot_lock");
            _jam = SkillFx.Picture("slot_jam");
            for (int i = 0; i < Names.Length; i++)
            {
                Transform slot = transform.Find(Names[i]);
                if (slot == null)
                {
                    continue;
                }

                var icon = slot.Find("Icon") as RectTransform;
                var go = new GameObject("StatusMark", typeof(RectTransform));
                var rect = (RectTransform)go.transform;
                rect.SetParent(icon != null ? icon.parent : slot, false);
                if (icon != null)
                {
                    rect.anchorMin = icon.anchorMin;
                    rect.anchorMax = icon.anchorMax;
                    rect.pivot = icon.pivot;
                    rect.anchoredPosition = icon.anchoredPosition;
                    rect.sizeDelta = icon.sizeDelta;
                }
                else
                {
                    rect.sizeDelta = new Vector2(84f, 84f);
                }

                _marks[i] = go.AddComponent<Image>();
                _marks[i].raycastTarget = false;
                _marks[i].preserveAspect = true;
                _marks[i].enabled = false;
            }
        }

        private void Update()
        {
            _jamLeft = Mathf.Max(0f, _jamLeft - Time.deltaTime);
            PlayerController player = PlayerController.Instance;
            var skills = player != null ? player.GetComponent<PlayerSkillController>() : null;
            for (int i = 0; i < _marks.Length; i++)
            {
                if (_marks[i] == null)
                {
                    continue;
                }

                bool locked = _lock != null && SkillLock.IsLocked(i);
                bool jammed = !locked && _jam != null && _jamLeft > 0f && i < 3 && skills != null && skills.CanUse(i);
                _marks[i].enabled = locked || jammed;
                if (!_marks[i].enabled)
                {
                    continue;
                }

                _marks[i].sprite = locked ? _lock : _jam;
                _marks[i].color = new Color(1f, 1f, 1f, locked ? 0.95f : 0.85f);
                float shake = jammed ? 4f * Mathf.Sin(Time.time * 45f + i) : 0f;
                _marks[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, shake);
            }
        }
    }

    /// <summary>Boss 大技能的名稱條：展開、停一下、淡出。跨場景保留；沒有圖時回傳 false，改用一般提示。</summary>
    public sealed class SkillTitle : MonoBehaviour
    {
        private const float Open = 0.18f;
        private const float Stay = 0.75f;
        private const float Close = 0.3f;

        private static readonly Dictionary<string, string> Pictures = new Dictionary<string, string>
        {
            { "backpropagation", "title_neuro" }, { "ransom_lock", "title_ransom" }, { "consensus_vote", "title_byz" },
            { "event_horizon", "title_quantum" }, { "rm_rf", "title_root" }
        };

        private static SkillTitle _instance;
        private RectTransform _bar;
        private CanvasGroup _group;
        private Image _image;
        private TextMeshProUGUI _text;
        private float _age = 10f;

        public static bool Show(string skillId, string title)
        {
            if (skillId == "rm_rf" && SkillFx.Picture("root_terminal") != null)
            {
                return true; // 指令視窗會打出同樣的名稱
            }

            string key;
            Sprite sprite = Pictures.TryGetValue(skillId, out key) ? SkillFx.Picture(key) : null;
            if (sprite == null)
            {
                return false;
            }

            if (_instance == null)
            {
                var go = new GameObject("SkillTitle");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<SkillTitle>();
            }

            _instance.Begin(sprite, title);
            return true;
        }

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 19; // 在 HUD（20）下面，不擋血條
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;

            var bar = new GameObject("Bar", typeof(RectTransform));
            _bar = (RectTransform)bar.transform;
            _bar.SetParent(transform, false);
            _bar.anchorMin = new Vector2(0.5f, 1f);
            _bar.anchorMax = new Vector2(0.5f, 1f);
            _bar.anchoredPosition = new Vector2(0f, -272f); // 一般提示（−150 到 −214）的下面
            _bar.sizeDelta = new Vector2(600f, 112f);
            _image = bar.AddComponent<Image>();
            _image.raycastTarget = false;

            var label = new GameObject("Name", typeof(RectTransform));
            var rect = (RectTransform)label.transform;
            rect.SetParent(_bar, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _text = label.AddComponent<TextMeshProUGUI>();
            _text.alignment = TextAlignmentOptions.Center;
            _text.fontSize = 36f;
            _text.color = Color.white;
            _text.raycastTarget = false;
        }

        private void Begin(Sprite sprite, string title)
        {
            TMP_FontAsset font = UiKit.SceneFont();
            if (font != null)
            {
                _text.font = font;
            }

            _image.sprite = sprite;
            _text.text = title;
            _age = 0f;
            Apply();
        }

        private void Update()
        {
            if (_age >= Open + Stay + Close)
            {
                return;
            }

            GameStateManager states = GameStateManager.Instance;
            if (states != null && states.State != GameState.Gameplay && states.State != GameState.Pause)
            {
                _age = 10f; // 結算或離開關卡
            }
            else
            {
                _age += Time.deltaTime;
            }

            Apply();
        }

        private void Apply()
        {
            _bar.localScale = new Vector3(Mathf.Clamp01(_age / Open), 1f, 1f);
            _group.alpha = Mathf.Clamp01((Open + Stay + Close - _age) / Close);
        }
    }
}
