using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 岔路（FR-11.3）：前一區清光後打開第二扇門，玩家自己選一條路走，另一條隨即關閉。
    /// - 一般路線：原本的區域，內容不變。
    /// - 岔路：封鎖戰，怪物較多；清光後通關時多得晶片、投下修復包，並和一般路線一樣可以選一次強化。
    /// 由選單 7 依地圖檔的 4、i、R、T 建立。岔路的 Sector 在開門前是停用的，所以區域清單與量測工具都不會算到它；
    /// 自動測試操作玩家時不開門（Extras.Active），那扇門就和牆一樣。
    /// </summary>
    public class RouteFork : MonoBehaviour
    {
        /// <summary>等三選一強化選完再提示。</summary>
        private const float NoticeDelay = 1.3f;
        private const float RoomMargin = 2.5f;

        [Tooltip("分岔前的區域。")]
        [SerializeField] private Sector before;
        [Tooltip("一般路線的區域，走岔路時跳過。")]
        [SerializeField] private Sector main;
        [Tooltip("兩條路會合的區域。")]
        [SerializeField] private Sector next;
        [SerializeField] private Sector branch;
        [SerializeField] private Gate entry;
        [Tooltip("通往會合區域的門；使用傳送點的關卡留空。")]
        [SerializeField] private Gate exit;
        [SerializeField] private RoutePortal portal;

        private RouteConfig _config;
        private RouteSign _mainSign;
        private RouteSign _branchSign;
        private Vector2 _half;

        public static RouteFork Instance { get; private set; }

        public RoutePhase Phase { get; private set; }

        public Sector Branch
        {
            get { return branch; }
        }

        /// <summary>岔路的入口。</summary>
        public Gate Entry
        {
            get { return entry; }
        }

        /// <summary>被取代的區域在 LevelManager.Sectors 的索引。</summary>
        public int ReplacedIndex
        {
            get { return main.Index; }
        }

        /// <summary>正在岔路裡戰鬥。</summary>
        public bool Fighting
        {
            get { return Phase == RoutePhase.Taken && branch.State == Sector.Phase.Running; }
        }

        /// <summary>離開岔路要走到的位置。</summary>
        public Transform Way
        {
            get { return exit != null ? exit.transform : portal != null ? portal.transform : branch.transform; }
        }

        private void Awake()
        {
            Instance = this;
            _half = branch.GetComponent<BoxCollider2D>().size * 0.5f + Vector2.one * RoomMargin;
        }

        private void Start()
        {
            LevelManager manager = LevelManager.Instance;
            _config = manager != null && manager.Level != null ? manager.Level.route : null;
        }

        private void OnDestroy()
        {
            branch.Cleared -= HandleCleared;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (_config == null || !_config.Exists)
            {
                return;
            }

            if (Phase == RoutePhase.Closed)
            {
                if (Extras.Routes && Extras.Active && before.State == Sector.Phase.Cleared && Untouched(main) && Untouched(next))
                {
                    Open();
                }
            }
            else if (Phase == RoutePhase.Open)
            {
                if (branch.State != Sector.Phase.Waiting)
                {
                    Take();
                }
                else if (!Untouched(main) || !Untouched(next))
                {
                    Skip();
                }
            }
            else if (Phase == RoutePhase.Taken && exit != null && exit.IsOpen && next.State == Sector.Phase.Running)
            {
                exit.Close(); // 會合區開打後，和它原本的閘門一起關
            }
        }

        /// <summary>這一區會停電，在門口先說明，讓玩家自己選。</summary>
        private static bool IsDark(Sector sector)
        {
            return Extras.Blackout && Blackout.SectorOf(LevelManager.Instance.Level.levelId) == sector.Index;
        }

        private static bool Untouched(Sector sector)
        {
            return sector.State == Sector.Phase.Waiting;
        }

        /// <summary>這個位置在岔路的房間裡（小地圖箭頭用）。</summary>
        public bool Contains(Vector2 position)
        {
            Vector2 offset = position - (Vector2)branch.transform.position;
            return Mathf.Abs(offset.x) <= _half.x && Mathf.Abs(offset.y) <= _half.y;
        }

        // ---------------- 流程 ----------------

        private void Open()
        {
            Phase = RoutePhase.Open;
            branch.gameObject.SetActive(true);
            branch.Cleared += HandleCleared;
            LevelManager.Instance.Track(branch);
            entry.Open();
            Vector2 center = before.transform.position;
            _branchSign = RouteSign.Create(transform, entry.transform, center,
                "岔路　" + _config.sector.displayName + "\n<size=75%>怪物較多　晶片 +" + _config.bonusChips + "</size>", new Color(1f, 0.68f, 0.28f, 1f));
            if (before.ExitPoint != null)
            {
                _mainSign = RouteSign.Create(transform, before.ExitPoint, center,
                    "一般路線\n<size=75%>" + main.DisplayName + (IsDark(main) ? "　停電" : string.Empty) + "</size>", new Color(0.4f, 0.95f, 1f, 1f));
            }

            Debug.Log("[Route] 岔路「" + _config.sector.displayName + "」開放");
            StartCoroutine(Announce());
        }

        private IEnumerator Announce()
        {
            yield return new WaitForSeconds(NoticeDelay);
            if (Phase == RoutePhase.Open)
            {
                Toast("前方有兩條路", "橘色的門是岔路，怪物較多，獎勵也較多；只能選一條", 4f);
                AudioManager.PlaySfx(Sfx.RouteOpen);
            }
        }

        private void Take()
        {
            Phase = RoutePhase.Taken;
            main.Bypass();
            HideSigns();
            Debug.Log("[Route] 選擇岔路，跳過「" + main.DisplayName + "」");
            Toast(_config.sector.displayName, "岔路封鎖戰：清光怪物，才能前往下一區", 3f);
        }

        private void Skip()
        {
            Phase = RoutePhase.Skipped;
            branch.Bypass();
            entry.Close();
            HideSigns();
            Debug.Log("[Route] 選擇一般路線，岔路關閉");
        }

        private void HandleCleared(Sector sector)
        {
            PlayerController player = PlayerController.Instance;
            if (player == null || !player.IsAlive)
            {
                return;
            }

            player.Modifiers.BonusChips += _config.bonusChips;
            bool repair = !RunRules.Has(RunRule.NoRepair);
            if (repair)
            {
                RepairPickup.Spawn(SpawnPlanner.FindFreePosition(sector.transform.position, 0.45f, new List<Vector2>(), SpawnPlanner.BlockingMask));
            }

            if (portal != null)
            {
                portal.Activate(next.EntryPoint);
            }

            if (PerkPicker.Instance != null)
            {
                PerkPicker.Instance.Offer();
            }

            Toast("岔路清除", "通關時多得 " + _config.bonusChips + " 個晶片" + (repair ? "，修復包已投下" : string.Empty) + (portal != null ? "；傳送點已開啟" : string.Empty), 3.5f);
        }

        private void HideSigns()
        {
            if (_mainSign != null)
            {
                _mainSign.Hide();
            }

            if (_branchSign != null)
            {
                _branchSign.Hide();
            }
        }

        private static void Toast(string title, string text, float seconds)
        {
            if (LevelOverlayUI.Instance != null)
            {
                LevelOverlayUI.Instance.ShowToast(title, text, seconds);
            }
        }
    }
}
