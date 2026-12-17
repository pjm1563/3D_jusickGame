using UnityEngine;

namespace StockHouse
{
    /// <summary>
    /// 게임 전체 상태. 씬의 "Game" 오브젝트에 붙는다.
    /// UI(거래창/모니터/스마트폰) 열림 상태, 커서 잠금, 자산 요약, PC 전원/게임오버를 관리한다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        public MarketSimulator market;
        public Portfolio portfolio;
        public HUDController hud;
        public TradingUI trading;
        public FirstPersonController player;
        public NewsFeed feed;
        public WeatherSystem weather;
        public MonitorUI monitorUI;
        public DayNightController dayNight;

        // ---- 생활/메타 시스템 ----
        public LifeSystem life;
        public AugmentSystem augments;
        public GamblingSystem gambling;
        public PhoneUI phoneUI;
        public PhoneService phone;                 // 문자함·연락처 전화 서비스
        public AugmentCallUI augmentCallUI;
        public GameOverUI gameOverUI;

        public bool IsUIOpen =>
            (trading != null && trading.IsOpen) ||
            (monitorUI != null && monitorUI.IsOpen) ||
            (phoneUI != null && phoneUI.IsOpen);

        public bool IsModalOpen => augmentCallUI != null && augmentCallUI.IsOpen;
        public bool IsGameOver { get; private set; }
        public string GameOverReason { get; private set; }
        public bool IsBlackout => weather != null && weather.IsBlackout;
        public bool PcOn => life == null || life.PcOn;

        /// <summary>모니터/거래 단말기에 전원이 들어오는 상태 (PC 켜짐 + 정전 아님).</summary>
        public bool Powered => PcOn && !IsBlackout;

        public bool IsSleeping => _sleeping;

        public const float StartCash = 5_000_000f;

        bool _sleeping;
        bool _uiWasOpen;

        void Awake()
        {
            I = this;

            // 보안 가드(난독화/치트 방지 런타임 훅) 부착
            if (FindObjectOfType<AntiCheatGuard>() == null)
            {
                var guard = new GameObject("~AntiCheatGuard");
                DontDestroyOnLoad(guard);
                guard.AddComponent<AntiCheatGuard>();
            }

            if (market == null) market = GetComponent<MarketSimulator>();
            if (market == null) market = gameObject.AddComponent<MarketSimulator>();

            portfolio = new Portfolio { cash = StartCash, tradeCount = 0 };

            hud = GetComponent<HUDController>();
            trading = GetComponent<TradingUI>();

            feed = GetComponent<NewsFeed>();
            if (feed == null) feed = gameObject.AddComponent<NewsFeed>();

            weather = GetComponent<WeatherSystem>();
            if (weather == null) weather = gameObject.AddComponent<WeatherSystem>();

            monitorUI = GetComponent<MonitorUI>();
            if (monitorUI == null) monitorUI = gameObject.AddComponent<MonitorUI>();

            dayNight = GetComponent<DayNightController>();
            if (dayNight == null) dayNight = gameObject.AddComponent<DayNightController>();

            player = FindObjectOfType<FirstPersonController>();

            // 생활/메타 시스템 (씬에 없어도 자동 부착)
            phone = GetComponent<PhoneService>();
            if (phone == null) phone = gameObject.AddComponent<PhoneService>();

            augments = GetComponent<AugmentSystem>();
            if (augments == null) augments = gameObject.AddComponent<AugmentSystem>();

            gambling = GetComponent<GamblingSystem>();
            if (gambling == null) gambling = gameObject.AddComponent<GamblingSystem>();

            phoneUI = GetComponent<PhoneUI>();
            if (phoneUI == null) phoneUI = gameObject.AddComponent<PhoneUI>();

            augmentCallUI = GetComponent<AugmentCallUI>();
            if (augmentCallUI == null) augmentCallUI = gameObject.AddComponent<AugmentCallUI>();

            life = GetComponent<LifeSystem>();
            if (life == null) life = gameObject.AddComponent<LifeSystem>();

            // ESC 일시정지 메뉴(씬에 없어도 동작)
            if (FindObjectOfType<PauseManager>() == null)
                gameObject.AddComponent<PauseManager>();
        }

        void Start()
        {
            if (feed != null) feed.Init(market);
            if (weather != null)
            {
                weather.Init(market, feed, portfolio);
                weather.OnBlackout += HandleBlackout;
                weather.OnBlackoutEnd += HandleBlackoutEnd;
                weather.OnLuck += HandleLuck;
            }
        }

        void OnDestroy()
        {
            if (weather != null)
            {
                weather.OnBlackout -= HandleBlackout;
                weather.OnBlackoutEnd -= HandleBlackoutEnd;
                weather.OnLuck -= HandleLuck;
            }
        }

        void Update()
        {
            if (_sleeping) return;

            // 어떤 경로로든 UI 가 닫히면(닫기 버튼 포함) 조작/커서를 반드시 복구한다.
            bool ui = IsUIOpen;
            if (_uiWasOpen && !ui && !IsModalOpen && !IsGameOver && !PauseManager.IsPaused &&
                (life == null || !life.IsFainting))
                SetPlayerActive(true);
            _uiWasOpen = ui;

            if (IsGameOver || IsModalOpen || PauseManager.IsPaused) return;
            if (life != null && life.IsFainting) return;

            if (Input.GetKeyDown(KeyCode.Tab))
            {
                if (IsUIOpen) CloseAll();
                else OpenTrading(null);
            }

            if (Input.GetKeyDown(KeyCode.F))
            {
                if (phoneUI != null && phoneUI.IsOpen) ClosePhone();
                else if (!IsUIOpen) OpenPhone(0);
            }
            // ESC는 PauseManager가 단독 처리(창 닫기/일시정지 메뉴) - 중복 처리 시 화면 잠김 버그 발생
        }

        public void SetHUD(HUDController h) { hud = h; }
        public void SetTrading(TradingUI t) { trading = t; }

        public void OpenTrading() { OpenTrading(null); }

        public void OpenTrading(Transform source)
        {
            if (trading == null || IsGameOver) return;
            if (!PcOn) { Toast("PC가 꺼져 있어 거래 단말기가 켜지지 않는다. 책상 옆 PC 본체를 E로 켜자."); return; }
            if (IsBlackout) { Toast("정전으로 거래 단말기가 꺼졌다. 전력이 돌아오길 기다리자."); return; }
            if (monitorUI != null) monitorUI.Close();
            if (phoneUI != null) phoneUI.Close();
            trading.Open(source);
            SetPlayerActive(false);
        }

        public void OpenMonitor(MonitorKind kind, Transform screen)
        {
            if (IsGameOver) return;
            if (!PcOn) { Toast("PC가 꺼져 있어 모니터가 켜지지 않는다. PC 본체를 E로 켜자."); return; }
            if (IsBlackout) { Toast("정전으로 모니터가 꺼졌다."); return; }
            if (kind == MonitorKind.Terminal) { OpenTrading(screen); return; }
            if (monitorUI == null) return;
            if (trading != null) trading.Close();
            if (phoneUI != null) phoneUI.Close();
            monitorUI.Open(kind, screen);
            SetPlayerActive(false);
        }

        public void OpenPhone(int tab = 0)
        {
            if (phoneUI == null || IsGameOver || IsModalOpen) return;
            if (trading != null) trading.Close();
            if (monitorUI != null) monitorUI.Close();
            phoneUI.Open(tab);
            SetPlayerActive(false);
        }

        public void ClosePhone()
        {
            if (phoneUI != null) phoneUI.Close();
            if (!IsUIOpen) SetPlayerActive(true);
        }

        public void CloseTrading()
        {
            if (trading != null) trading.Close();
            if (!IsUIOpen) SetPlayerActive(true);
        }

        public void CloseMonitor()
        {
            if (monitorUI != null) monitorUI.Close();
            if (!IsUIOpen) SetPlayerActive(true);
        }

        public void CloseAll()
        {
            bool wasOpen = IsUIOpen;
            if (trading != null) trading.Close();
            if (monitorUI != null) monitorUI.Close();
            if (phoneUI != null) phoneUI.Close();
            if (wasOpen && !IsUIOpen && !IsModalOpen && !_sleeping && !IsGameOver &&
                (life == null || !life.IsFainting))
                SetPlayerActive(true);
        }

        public void SetPlayerActive(bool active)
        {
            if (player == null) player = FindObjectOfType<FirstPersonController>();
            if (player == null) return;
            player.canMove = active;
            player.SetCursor(active);
        }

        public void Toast(string msg) { if (hud != null) hud.Toast(msg); }

        /// <summary>밀린 청구서 유예기간 초과 등으로 게임 오버.</summary>
        public void GameOver(string reason)
        {
            if (IsGameOver) return;
            IsGameOver = true;
            GameOverReason = reason;
            _sleeping = false;

            if (market != null) { market.paused = true; market.speed = 0f; }
            if (trading != null) trading.Close();
            if (monitorUI != null) monitorUI.Close();
            if (phoneUI != null) phoneUI.Close();
            if (augmentCallUI != null && augmentCallUI.IsOpen) augmentCallUI.ForceClose();
            if (life != null && life.IsFainting) { /* 기절 연출은 끝까지 두지 않고 오버레이가 덮는다 */ }
            RuntimeProps.SetCollectorVisible(false);

            SetPlayerActive(false);
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            if (gameOverUI == null) gameOverUI = gameObject.AddComponent<GameOverUI>();
            float assets = portfolio != null && market != null ? portfolio.TotalAssets(market) : 0f;
            gameOverUI.Show(reason, market != null ? market.day : 1, assets);
            Debug.Log("[Game] GAME OVER day=" + (market != null ? market.day : 0) + " reason=" + reason);
        }

        void HandleBlackout(BlackoutEvent ev)
        {
            CloseAll();
            if (hud != null) hud.ShowBlackout(ev);
            if (ev != null)
            {
                string dmg = Mathf.Abs(ev.damage) < 1f
                    ? "보유 종목 영향 없음"
                    : (ev.damage >= 0 ? "+" : "-") + HUDController.Money(Mathf.Abs(ev.damage));
                Toast("정전 발생! " + dmg);
            }
        }

        void HandleBlackoutEnd()
        {
            if (hud != null) hud.HideBlackout();
            Toast("전력 복구. 다시 거래할 수 있다.");
        }

        void HandleLuck(LuckEvent ev)
        {
            if (ev == null) return;
            Toast((ev.good ? "횡재! " : "불운… ") + ev.title + "  " + ev.AmountText);
        }

        /// <summary>침대에서 자기: 화면을 검게 덮은 뒤 하루를 넘긴다.</summary>
        public void Sleep()
        {
            if (_sleeping || market == null || IsGameOver) return;
            if (life != null && life.IsFainting) return;
            _sleeping = true;
            SetPlayerActive(false);

            int nextDay = market.day + 1;
            if (weather != null) weather.suppressed = true;
            System.Action during = () => market.SkipToNextDay();
            System.Action done = () =>
            {
                if (weather != null) weather.suppressed = false;
                _sleeping = false;
                if (!IsGameOver) Toast("푹 잤다. " + market.day + "일차 아침이 밝았다.");
                if (!IsUIOpen && !IsModalOpen && !IsGameOver) SetPlayerActive(true);
            };

            if (hud != null) hud.PlaySleepTransition(during, done, nextDay + "일차 아침");
            else { during(); done(); }
        }
    }
}
