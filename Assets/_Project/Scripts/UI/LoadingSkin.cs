using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 載入畫面的外觀（FR-1.5）：背景圖、外框、轉圈圖示，以及一句遊戲提示。掛在 _Systems，和 SceneLoader 同一個物件。
    /// 載入畫面由 SceneLoader 在第一次載入時建立，這裡只換圖片與文字，不影響載入流程。
    /// </summary>
    [RequireComponent(typeof(SceneLoader))]
    public class LoadingSkin : MonoBehaviour
    {
        [SerializeField] private Sprite background;
        [SerializeField] private Sprite spinner;
        [SerializeField] private Sprite barFill;
        [SerializeField] private Sprite barLine;
        [SerializeField] private TMP_FontAsset font;

        public static readonly string[] Tips =
        {
            "看到地上的圓圈就先退開，那是爆炸或登場的範圍。",
            "分身沒有影子，打有影子的那一隻。",
            "被束縛光束定住時，按 Space 可以掙脫。",
            "防火牆穿透者只擋正面，繞到背後或用範圍技能。",
            "破壞 Boss 的部位，會停住 1.5 秒並少一種招式。",
            "零日突擊兵會隱形，注意地上的影子。",
            "Root 幽靈活超過 12 秒會變強，先打倒牠。",
            "護盾吸收的傷害，不會影響評級。",
            "暫停的時間不計入評級。",
            "想拿 S，要又快又少受傷，還要破壞全部部位。",
            "晶片來自 Boss 部位與更高的評級，可以升級技能。",
            "第五關的守關者每次都不一樣。",
            "畫面邊緣變紅，代表 HP 只剩三成以下。",
            "前四關的封鎖戰清光後會留下修復包，走過去就能回復 HP。",
            "暫停時可以直接調整音量。",
            "打倒過的怪物會收進主選單的資料庫，裡面有破解方式。",
            "快被打中時才閃避，會觸發精準閃避：慢動作，接著 2 秒傷害 +50%。",
            "清完一區可以選一項強化，只在這一場有效。",
            "通關過的關卡可以調高威脅等級，晶片會更多。",
            "關卡選擇可以換角色，通關前三關會各開放一名。",
            "封鎖戰之後可能有岔路，橘色的門怪物較多，晶片也較多。",
            "Boss 的部位被打壞後會硬直 1.5 秒，這段時間傷害 +50%。",
            "每個成就送 1 個晶片，可以用來升級技能。",
            "通關過的關卡可以加上挑戰規則，每項規則第一次通關都有晶片。",
            "每日挑戰每天換一次，第一次通關給 3 個晶片。",
            "拿到 S 之後，零受傷再快一點就是 SS。",
            "每一關有三項任務，在關卡選擇可以看到內容。",
            "通關第五關後，會開放無盡模式與 Boss 連戰。",
            "按住右鍵可以近戰，按 F 使用角色的專屬技能，兩個都不用解鎖。",
            "近戰每打中一下，專屬技能的冷卻就少 0.3 秒。",
            "每名角色有自己的技能樹；重置會全額退還，可以放心試。",
            "特務每第 5 發是同步彈，傷害較高，還能打穿一隻小怪。",
            "特務的「權限接管」會清掉範圍內的子彈，彈幕很密時丟在腳下。",
            "特務的方塊鎚第三下會砸地，讓身邊的小怪暈一下。",
            "幻影一次射出兩發，越靠近越容易全中。",
            "幻影用「後門」離開後，再按一次 F 可以和分身換回來。",
            "幻影連續踢中會越跑越快，停手 2 秒後恢復。",
            "破壁者的大劍揮過的地方，敵方子彈會消失。",
            "破壁者的「開門」打護盾兩倍傷害，遇到擋路的盾就撞過去。",
            "破壁者站得越近，散彈打中越多；離太遠會打不到。",
            "獵手停火 1.2 秒後，下一發是傷害兩倍的瞄準彈，槍口會出現細線。",
            "獵手「鎖定」後子彈會自己轉向目標，可以專心走位。",
            "獵手的雙刀對 HP 低於 30% 的敵人更痛。"
        };

        private Transform _overlay;
        private TMP_Text _tip;
        private bool _wasActive;
        private int _lastTip = -1;

        // SceneLoader 在同一幀建立畫面，LateUpdate 換好外觀後才會顯示
        private void LateUpdate()
        {
            if (_overlay == null)
            {
                _overlay = transform.Find("LoadingOverlay");
                if (_overlay == null)
                {
                    return;
                }

                Build();
            }

            bool active = _overlay.gameObject.activeSelf;
            if (active && !_wasActive)
            {
                _lastTip = NextTip(_lastTip, Random.Range(0, Tips.Length));
                _tip.text = "提示：" + Tips[_lastTip];
            }

            _wasActive = active;
        }

        /// <summary>避免連續兩次出現同一句。</summary>
        public static int NextTip(int last, int candidate)
        {
            return candidate == last ? (candidate + 1) % Tips.Length : candidate;
        }

        private void Build()
        {
            Image back = Find("Background");
            if (back != null && background != null)
            {
                back.color = new Color(0.02f, 0.02f, 0.06f, 1f);
                Image art = Add(_overlay, "Art", background, new Color(0.75f, 0.75f, 0.8f, 1f));
                art.transform.SetSiblingIndex(back.transform.GetSiblingIndex() + 1);
                var fitter = art.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectRatio = background.rect.width / background.rect.height;
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            }

            Image bar = Find("Bar");
            if (bar != null)
            {
                bar.color = new Color(0.02f, 0.05f, 0.12f, 0.9f);
                Place(bar.rectTransform, -60f, 900f, 26f);
                Image line = Add(bar.transform, "Line", barLine, new Color(0.24f, 0.92f, 1f, 0.8f));
                line.type = Image.Type.Sliced;
                line.pixelsPerUnitMultiplier = 4.6f;
                Stretch(line.rectTransform, -4f);
                Transform fill = bar.transform.Find("Fill");
                Image fillImage = fill != null ? fill.GetComponent<Image>() : null;
                if (fillImage != null)
                {
                    fillImage.sprite = barFill;
                    fillImage.color = new Color(0.24f, 0.92f, 1f, 1f);
                }
            }

            Image ring = Find("Spinner");
            if (ring != null && spinner != null)
            {
                ring.sprite = spinner;
                ring.color = new Color(1f, 0.24f, 0.55f, 1f);
                Place(ring.rectTransform, 90f, 170f, 170f);
            }

            Transform label = _overlay.Find("Label");
            if (label != null)
            {
                Place((RectTransform)label, -112f, 900f, 50f);
                UseFont(label.GetComponent<TMP_Text>());
            }

            var tip = new GameObject("Tip", typeof(RectTransform));
            tip.transform.SetParent(_overlay, false);
            _tip = tip.AddComponent<TextMeshProUGUI>();
            _tip.alignment = TextAlignmentOptions.Center;
            _tip.fontSize = 30f;
            _tip.color = new Color(1f, 0.82f, 0.29f, 1f);
            _tip.raycastTarget = false;
            UseFont(_tip);
            Place((RectTransform)tip.transform, -330f, 1500f, 60f);
        }

        private void UseFont(TMP_Text text)
        {
            if (text != null && font != null)
            {
                text.font = font;
            }
        }

        private Image Find(string childName)
        {
            Transform child = _overlay.Find(childName);
            return child != null ? child.GetComponent<Image>() : null;
        }

        private static Image Add(Transform parent, string objectName, Sprite sprite, Color color)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void Stretch(RectTransform rect, float padding)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        private static void Place(RectTransform rect, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
