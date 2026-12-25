using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 把 HUD 的技能列從四格變成六格：閃避、右鍵近戰、F 專屬技能、Q、E、R，並換成目前角色的圖示（FR-12.4）。
    /// 複製原本的格子，所以外觀相同；找不到技能列時不做任何事。
    /// </summary>
    internal sealed class KitHud
    {
        private const float Spacing = 134f;
        private const string SeenPrefix = "kit_";

        private sealed class Slot
        {
            public Image Icon;
            public Image Mask;
            public Image Frame;
            public TMP_Text Seconds;
            public TMP_Text Label;
            public float Flash;
            public bool Ready = true;
            public int Shown = -1;
        }

        private readonly PlayerKit _kit;
        private Slot _melee;
        private Slot _exclusive;
        private int _charges = 1;
        private float _introAfter = 3f;

        private KitHud(PlayerKit kit)
        {
            _kit = kit;
        }

        public static KitHud Create(PlayerKit kit)
        {
            GameObject bar = GameObject.Find("HUD/SkillBar");
            Transform source = bar != null ? bar.transform.Find("SlotQ") : null;
            if (source == null)
            {
                return null;
            }

            var hud = new KitHud(kit);
            hud._melee = Copy(source, "SlotMelee", "右鍵", 64f, kit.Info.MeleeName, kit.Hero.Id + "_melee");
            hud._exclusive = Copy(source, "SlotExclusive", "F", 36f, kit.Info.SkillName, kit.Info.SkillId);
            string[] order = { "SlotDodge", "SlotMelee", "SlotExclusive", "SlotQ", "SlotE", "SlotR" };
            for (int i = 0; i < order.Length; i++)
            {
                var rect = bar.transform.Find(order[i]) as RectTransform;
                if (rect != null)
                {
                    rect.anchoredPosition = new Vector2((i - 2.5f) * Spacing, rect.anchoredPosition.y);
                }
            }

            foreach (SkillNodeData node in HeroSkills.NodesOf(kit.Hero))
            {
                if (node.type == SkillType.Active)
                {
                    DressSlot(bar.transform.Find("Slot" + SkillNodeData.SlotKey(node.slot)), node, kit);
                }
            }

            return hud;
        }

        private static void DressSlot(Transform slot, SkillNodeData node, PlayerKit kit)
        {
            Image icon = slot != null ? Part<Image>(slot, "Icon") : null;
            if (icon != null)
            {
                bool usable = kit.Skills != null && kit.Skills.IsUsable(node);
                Show(icon, node.id, usable ? Color.white : new Color(0.45f, 0.5f, 0.62f, 0.55f));
            }
        }

        private static Slot Copy(Transform source, string name, string key, float keyWidth, string label, string icon)
        {
            GameObject go = Object.Instantiate(source.gameObject, source.parent);
            go.name = name;
            Transform root = go.transform;
            var slot = new Slot
            {
                Icon = Part<Image>(root, "Icon"),
                Mask = Part<Image>(root, "Cooldown"),
                Frame = Part<Image>(root, "Ready"),
                Seconds = Part<TMP_Text>(root, "Seconds"),
                Label = Part<TMP_Text>(root, "Key")
            };
            if (slot.Label != null)
            {
                slot.Label.text = label;
            }

            if (slot.Seconds != null)
            {
                slot.Seconds.text = string.Empty;
            }

            if (slot.Mask != null)
            {
                slot.Mask.fillAmount = 0f;
            }

            if (slot.Icon != null)
            {
                Show(slot.Icon, icon, Color.white);
            }

            var cap = root.Find("Cap") as RectTransform;
            TMP_Text text = cap != null ? cap.GetComponentInChildren<TMP_Text>(true) : null;
            if (text != null)
            {
                cap.sizeDelta = new Vector2(keyWidth, cap.sizeDelta.y);
                text.rectTransform.sizeDelta = new Vector2(keyWidth, text.rectTransform.sizeDelta.y);
                text.text = key;
            }

            return slot;
        }

        private static T Part<T>(Transform root, string name) where T : Component
        {
            Transform child = root.Find(name);
            return child != null ? child.GetComponent<T>() : null;
        }

        private static void Show(Image image, string icon, Color color)
        {
            Sprite sprite = HeroKits.Icon(icon);
            if (sprite != null)
            {
                image.sprite = sprite;
                image.preserveAspect = true;
            }

            image.enabled = image.sprite != null;
            image.color = color;
        }

        // ---------------- 每幀 ----------------

        public void Tick(float dt)
        {
            // 近戰沒有冷卻；蓄力時用遮罩顯示進度
            if (_melee.Mask != null)
            {
                _melee.Mask.fillAmount = _kit.Melee.Charge > 0.05f ? 1f - _kit.Melee.Charge : 0f;
            }

            float left = _kit.ExclusiveLeft;
            if (_exclusive.Mask != null)
            {
                _exclusive.Mask.fillAmount = Mathf.Clamp01(left / Mathf.Max(0.1f, _kit.ExclusiveCooldown));
            }

            bool ready = left <= 0f;
            if (ready && !_exclusive.Ready)
            {
                _exclusive.Flash = 1f;
            }

            _exclusive.Ready = ready;
            _exclusive.Flash = Mathf.MoveTowards(_exclusive.Flash, 0f, dt * 2.2f);
            if (_exclusive.Frame != null)
            {
                _exclusive.Frame.color = new Color(0.62f, 0.98f, 1f, _exclusive.Flash);
            }

            int tenths = Mathf.CeilToInt(left * 10f);
            if (_exclusive.Seconds != null && tenths != _exclusive.Shown)
            {
                _exclusive.Shown = tenths;
                _exclusive.Seconds.text = HudExtras.CooldownText(left);
            }

            if (_kit.Ready != _charges && _exclusive.Label != null)
            {
                _charges = _kit.Ready;
                _exclusive.Label.text = _charges > 1 ? _kit.Info.SkillName + " ×" + _charges : _kit.Info.SkillName;
            }

            TickIntro(dt);
        }

        /// <summary>第一次用這名角色進關卡時，說明右鍵與 F。教學或其他提示還在顯示時先等。</summary>
        private void TickIntro(float dt)
        {
            if (_introAfter <= 0f)
            {
                return;
            }

            _introAfter -= dt;
            SaveData save = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            LevelOverlayUI overlay = LevelOverlayUI.Instance;
            if (_introAfter > 0f || save == null || overlay == null)
            {
                return;
            }

            string key = SeenPrefix + _kit.Hero.Id;
            if (save.HasSeen(key))
            {
                return;
            }

            if (overlay.HintBusy)
            {
                _introAfter = 2f;
                return;
            }

            save.MarkSeen(key); // 跟著下一次存檔寫入
            overlay.ShowHint("hint_fire", "按住右鍵：" + _kit.Info.MeleeName + "　｜　F：" + _kit.Info.SkillName, string.Empty, 6f);
        }
    }
}
