using TMPro;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>岔路開放時浮在門口的說明文字，選定路線後淡出。</summary>
    public class RouteSign : MonoBehaviour
    {
        private const float SideDistance = 3.8f;
        private const float FrontDistance = 2.2f;
        private const float FadeSeconds = 0.4f;

        private TextMeshPro _text;
        private float _alpha;
        private bool _hiding;

        /// <param name="gate">說明的門。</param>
        /// <param name="room">玩家所在房間的中心；文字放在門的這一側。</param>
        public static RouteSign Create(Transform parent, Transform gate, Vector2 room, string text, Color color)
        {
            var go = new GameObject("RouteSign");
            go.transform.SetParent(parent, false);
            go.transform.position = Place(gate.position, room, Mathf.Abs(gate.up.x) > 0.5f);
            var sign = go.AddComponent<RouteSign>();
            var label = go.AddComponent<TextMeshPro>();
            TMP_FontAsset font = UiKit.SceneFont();
            if (font != null)
            {
                label.font = font;
            }

            label.rectTransform.sizeDelta = new Vector2(7f, 2f);
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 4.6f;
            label.fontStyle = FontStyles.Bold;
            label.text = text;
            label.color = new Color(color.r, color.g, color.b, 0f);
            go.GetComponent<MeshRenderer>().sortingOrder = 124;
            sign._text = label;
            return sign;
        }

        /// <summary>上下通行的門放在正前方；左右通行的門往旁邊多退一點，文字才不會蓋住門。</summary>
        public static Vector2 Place(Vector2 gate, Vector2 room, bool vertical)
        {
            return vertical
                ? gate + new Vector2(0f, Mathf.Sign(room.y - gate.y) * FrontDistance)
                : gate + new Vector2(Mathf.Sign(room.x - gate.x) * SideDistance, 0f);
        }

        public void Hide()
        {
            _hiding = true;
        }

        private void Update()
        {
            _alpha = Mathf.MoveTowards(_alpha, _hiding ? 0f : 1f, Time.deltaTime / FadeSeconds);
            Color color = _text.color;
            color.a = _alpha * (_hiding ? 1f : 0.85f + 0.15f * Mathf.Sin(Time.time * 3f));
            _text.color = color;
            if (_hiding && _alpha <= 0f)
            {
                Destroy(gameObject);
            }
        }
    }
}
