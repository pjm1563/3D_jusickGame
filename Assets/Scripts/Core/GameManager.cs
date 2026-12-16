using UnityEngine;

namespace StockHouse
{
    /// <summary>
    /// 게임 전체 상태. 씬의 "Game" 오브젝트에 붙는다.
    /// UI(거래창/모니터) 열림 상태, 커서 잠금, 자산 요약을 관리한다.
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

        public bool IsUIOpen => (trading != null && trading.IsOpen) || (monitorUI != null && monitorUI.IsOpen);
        public bool IsBlackout => weather != null && weather.IsBlackout;
        public bool IsSleeping => _sleeping;

        public const float StartCash = 5_000_000f;

        bool _sleeping;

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
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                if (IsUIOpen) CloseAll();
                else OpenTrading(null);
            }
            // ESC는 PauseManager가 단독 처리(창 닫기/일시정지 메뉴) - 중복 처리 시 화면 잠김 버그 발생
        }

        public void SetHUD(HUDController h) { hud = h; }
        public void SetTrading(TradingUI t) { trading = t; }

        public void OpenTrading() { OpenTrading(null); }

        public void OpenTrading(Transform source)
        {
            if (trading == null) return;
            if (IsBlackout) { Toast("정전으로 거래 단말기가 꺼졌다. 전력이 돌아오길 기다리자."); return; }
            if (monitorUI != null) monitorUI.Close();
            trading.Open(source);
            SetPlayerActive(false);
        }

        public void OpenMonitor(MonitorKind kind, Transform screen)
        {
            if (IsBlackout) { Toast("정전으로 모니터가 꺼졌다."); return; }
            if (kind == MonitorKind.Terminal) { OpenTrading(screen); return; }
            if (monitorUI == null) return;
            if (trading != null) trading.Close();
            monitorUI.Open(kind, screen);
            SetPlayerActive(false);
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
            if (trading != null) trading.Close();
            if (monitorUI != null) monitorUI.Close();
            SetPlayerActive(true);
        }

        void SetPlayerActive(bool active)
        {
            if (player == null) player = FindObjectOfType<FirstPersonController>();
            if (player == null) return;
            player.canMove = active;
            player.SetCursor(active);
        }

        public void Toast(string msg) { if (hud != null) hud.Toast(msg); }

        void HandleBlackout(BlackoutEvent ev)
        {
            CloseAll();
            if (hud != null) hud.ShowBlackout(ev);
            if (ev != null)
            {
                string dmg = Mathf.Abs(ev.damage) < 1f
                    ? "보유 종목 영향 없음"
                    : (ev.damage >= 0 ? "+" : "-") + "₩" + Mathf.RoundToInt(Mathf.Abs(ev.damage)).ToString("N0");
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
            if (_sleeping || market == null) return;
            _sleeping = true;
            SetPlayerActive(false);

            int nextDay = market.day + 1;
            if (weather != null) weather.suppressed = true;
            System.Action during = () => market.SkipToNextDay();
            System.Action done = () =>
            {
                if (weather != null) weather.suppressed = false;
                Toast("푹 잤다. " + market.day + "일차 아침이 밝았다.");
                SetPlayerActive(true);
                _sleeping = false;
            };

            if (hud != null) hud.PlaySleepTransition(during, done, nextDay + "일차 아침");
            else { during(); done(); }
        }
    }
}
