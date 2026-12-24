using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 關卡選擇右側的預覽：地圖、Boss、區域、怪物、評級時間、最佳紀錄、「進入關卡」、威脅等級、挑戰規則與每日挑戰。
    /// 內容讀 LevelData 與存檔，怪物頭像在 Resources/Portraits/{怪物 id}。鎖定的關卡只顯示剪影。
    /// </summary>
    public class LevelPreviewUI : MonoBehaviour
    {
        [SerializeField] private LevelSelectUI owner;
        [SerializeField] private RectTransform cardRoot;
        [SerializeField] private Image mapImage;
        [SerializeField] private Image bossImage;
        [SerializeField] private TMP_Text bossText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text recordText;
        [SerializeField] private TMP_Text sectorText;
        [SerializeField] private Image[] mobImages = new Image[0];
        [SerializeField] private TMP_Text[] mobTexts = new TMP_Text[0];
        [SerializeField] private TMP_Text[] timeTexts = new TMP_Text[0];
        [SerializeField] private Button enterButton;
        [SerializeField] private Sprite guardianIcon;
        [Tooltip("各關 Boss 的 id 與名稱，依關卡編號排列。")]
        [SerializeField] private string[] bossIds = new string[0];
        [SerializeField] private string[] bossNames = new string[0];

        private static readonly Color Silhouette = new Color(0.05f, 0.08f, 0.16f, 1f);

        private TMP_Text _enterLabel;
        private ThreatPicker _threat;
        private ChallengeUI _challenge;
        private LevelCardView _shown;

        public static LevelPreviewUI Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            if (enterButton != null)
            {
                _enterLabel = enterButton.GetComponentInChildren<TMP_Text>(true);
                enterButton.onClick.AddListener(Enter);
            }
        }

        private void Start()
        {
            HeroPicker.Create(transform.parent);
            _threat = ThreatPicker.Create(transform.parent);
            _threat.Show(_shown != null ? _shown.Level : null, _shown != null && _shown.Unlocked);
            _challenge = ChallengeUI.Create(transform.parent, owner); // 最後建立，視窗才會疊在最上面
            _challenge.Show(_shown != null ? _shown.Level : null, _shown != null && _shown.Unlocked);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private bool _defaultChosen;

        private void LateUpdate()
        {
            if (_defaultChosen || cardRoot == null)
            {
                return;
            }

            // 卡片由 LevelSelectUI.Start 建立；預設選最後一個已解鎖的關卡
            LevelCardView last = null;
            foreach (LevelCardView card in cardRoot.GetComponentsInChildren<LevelCardView>())
            {
                if (card.Unlocked)
                {
                    last = card;
                }
            }

            if (last == null)
            {
                return;
            }

            _defaultChosen = true;
            if (last.Button != null)
            {
                last.Button.Select();
            }

            Show(last);
        }

        public void Enter()
        {
            if (_shown != null && _shown.Unlocked && owner != null)
            {
                owner.Play(_shown.Level);
            }
        }

        public void Show(LevelCardView card)
        {
            if (card == null || card.Level == null || card == _shown)
            {
                return;
            }

            SetSelected(_shown, false);
            _shown = card;
            SetSelected(_shown, true);

            LevelData level = card.Level;
            bool unlocked = card.Unlocked;
            SetText(titleText, "第 " + level.levelNumber + " 關　" + level.displayName);
            SetText(recordText, Record(level, unlocked));
            SetText(sectorText, unlocked ? SectorLine(level) : "通關前一關後解鎖");
            SetSprite(mapImage, Resources.Load<Sprite>("LevelMaps/" + level.levelId), unlocked);

            int index = level.levelNumber - 1;
            string bossId = index >= 0 && index < bossIds.Length ? bossIds[index] : string.Empty;
            string bossName = index >= 0 && index < bossNames.Length ? bossNames[index] : string.Empty;
            SetSprite(bossImage, Portrait(bossId), unlocked);
            SetText(bossText, unlocked ? bossName : "？？？");
            ShowMobs(level, unlocked);
            ShowTimes(level);

            if (enterButton != null)
            {
                enterButton.interactable = unlocked;
            }

            SetText(_enterLabel, unlocked ? "進入關卡" : "尚未解鎖");
            if (_threat != null)
            {
                _threat.Show(level, unlocked);
            }

            if (_challenge != null)
            {
                _challenge.Show(level, unlocked);
            }
        }

        private void ShowMobs(LevelData level, bool unlocked)
        {
            List<EnemyData> mobs = Roster(level);
            bool guardians = level.guardianPool != null && level.guardianPool.Length > 0;
            for (int i = 0; i < mobImages.Length; i++)
            {
                bool isGuardian = guardians && i == mobs.Count;
                bool used = i < mobs.Count || isGuardian;
                Sprite sprite = isGuardian ? guardianIcon : used ? Portrait(mobs[i].id) : null;
                SetSprite(mobImages[i], sprite, unlocked);
                if (isGuardian && unlocked && mobImages[i] != null)
                {
                    mobImages[i].color = new Color(1f, 0.82f, 0.29f, 1f);
                }

                if (i < mobTexts.Length)
                {
                    SetText(mobTexts[i], !used ? string.Empty : !unlocked ? "？？？" : isGuardian ? "守關者（隨機 Boss）" : mobs[i].displayName);
                }
            }
        }

        private void ShowTimes(LevelData level)
        {
            float[] times = { level.t1, level.t2, level.t3 };
            for (int i = 0; i < timeTexts.Length && i < times.Length; i++)
            {
                SetText(timeTexts[i], LevelResult.FormatTime(times[i]) + " 內");
            }
        }

        private static string Record(LevelData level, bool unlocked)
        {
            SaveData save = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            Rank rank;
            if (!unlocked || save == null || !save.TryGetBestRank(level.levelId, out rank))
            {
                return unlocked ? "尚未通關" : string.Empty;
            }

            int seconds;
            string time = save.playerData.bestTimeSec != null && save.playerData.bestTimeSec.TryGetValue(level.levelId, out seconds)
                ? LevelResult.FormatTime(seconds) : "--:--";
            int threat = ThreatLevel.Best(save, level.levelId);
            return "最佳 " + rank + "　" + time + (threat > 0 ? "　威脅 " + threat : string.Empty);
        }

        /// <summary>這一關會出現的怪物，依出場順序、不重複。</summary>
        public static List<EnemyData> Roster(LevelData level)
        {
            var list = new List<EnemyData>();
            if (level == null || level.sectors == null)
            {
                return list;
            }

            foreach (SectorConfig sector in level.sectors)
            {
                foreach (WaveConfig wave in sector.waves)
                {
                    foreach (WaveEntry entry in wave.entries)
                    {
                        EnemyData data = entry.prefab != null ? entry.prefab.Data : null;
                        if (data != null && !list.Contains(data))
                        {
                            list.Add(data);
                        }
                    }
                }
            }

            return list;
        }

        /// <summary>區域名稱串成一行，例如「冷卻樓層 → 權限閘道 → …」。</summary>
        public static string SectorLine(LevelData level)
        {
            var names = new List<string>();
            for (int i = 0; i < level.sectors.Length; i++)
            {
                SectorConfig sector = level.sectors[i];
                bool fork = level.route != null && level.route.Exists && level.route.replaces == i;
                names.Add(sector.type == SectorType.Boss ? "Boss"
                    : sector.displayName + (fork ? "／岔路：" + level.route.sector.displayName : string.Empty));
            }

            return string.Join(" → ", names.ToArray());
        }

        private static Sprite Portrait(string id)
        {
            return string.IsNullOrEmpty(id) ? null : Resources.Load<Sprite>("Portraits/" + id);
        }

        private static void SetSelected(LevelCardView card, bool selected)
        {
            LevelMapThumb thumb = card != null ? card.GetComponent<LevelMapThumb>() : null;
            if (thumb != null)
            {
                thumb.SetSelected(selected);
            }
        }

        private static void SetSprite(Image image, Sprite sprite, bool visible)
        {
            if (image == null)
            {
                return;
            }

            image.sprite = sprite;
            image.enabled = sprite != null;
            image.color = visible ? Color.white : Silhouette;
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null)
            {
                text.text = value;
            }
        }
    }
}
