using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace StockHouse
{
    /// <summary>상단 자산 바 / 뉴스 / 상호작용 안내 / 토스트 / 배속 컨트롤 / 정전 연출.</summary>
    public class HUDController : MonoBehaviour
    {
        RectTransform _root;
        Text _day, _clock, _cash, _assets, _prompt, _toast, _news1, _news2, _news3, _weather;
        CanvasGroup _promptGroup, _toastGroup;
        Image _promptPanel;
        GameObject _blackoutRoot;
        Text _blackoutTitle, _blackoutSub;
        GameObject _sleepRoot;
        CanvasGroup _sleepGroup;
        Text _sleepTitle, _sleepSub;
        Coroutine _sleepRoutine;
        readonly List<string> _newsLines = new List<string>();
        float _toastTimer, _refreshTimer;
        MarketSimulator _market;
        NewsFeed _feed;

        void Awake()
        {
            Build();
        }

        void Start()
        {
            _market = GameManager.I != null ? GameManager.I.market : FindObjectOfType<MarketSimulator>();
            if (_market != null)
            {
                _market.OnNews += HandleNews;
                _market.OnDayStart += d => PushNews(d + "일차 장 시작 · 시장이 열렸다.");
            }

            var gm = GameManager.I;
            if (gm != null && gm.feed != null)
            {
                _feed = gm.feed;
                _feed.OnPost += HandlePost;
                for (int i = Mathf.Min(2, _feed.posts.Count - 1); i >= 0; i--)
                    PushNews(_feed.posts[i].title, _feed.posts[i].CatColor);
            }

            PushNews("오른쪽 모니터에서 뉴스·기사를 확인하고, 가운데 모니터로 거래하자.");

            if (GameManager.I != null) GameManager.I.SetHUD(this);
        }

        void OnDestroy()
        {
            if (_market != null)
            {
                _market.OnNews -= HandleNews;
            }
            if (_feed != null) _feed.OnPost -= HandlePost;
        }

        // ------------------------------------------------------------------ build

        void Build()
        {
            var canvasGo = new GameObject("HUDCanvas");
            UITheme.AddCanvas(canvasGo, 10);
            _root = UITheme.Fill(canvasGo.transform, "HudRoot");

            // 좌상단: 자산 바
            var bar = UITheme.Rect(_root, "StatBar", 20f, 20f, 860f, 66f);
            var barImg = bar.gameObject.AddComponent<Image>();
            var barSprite = UITheme.Pic("panels/panel_dark", 6f);
            if (barSprite != null) { barImg.sprite = barSprite; barImg.type = Image.Type.Sliced; }
            barImg.raycastTarget = false;

            UITheme.Icon(bar, "cal", "icons/icon_calendar", 14f, 21f, 24f, UITheme.Gold);
            _day = UITheme.Label(UITheme.Rect(bar, "day", 46f, 8f, 140f, 28f), "DAY 1", 22, UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            _clock = UITheme.Label(UITheme.Rect(bar, "clock", 46f, 35f, 160f, 22f), "06:00 · 아침", 12, UITheme.Dim);

            Divider(bar, 190f);

            UITheme.Icon(bar, "wallet", "icons/icon_wallet", 208f, 21f, 24f, UITheme.Blue);
            UITheme.Label(UITheme.Rect(bar, "cashCap", 240f, 9f, 200f, 20f), "보유 현금", 12, UITheme.Dim);
            _cash = UITheme.Label(UITheme.Rect(bar, "cash", 240f, 28f, 260f, 30f), "₩ 5,000,000", 21, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);

            Divider(bar, 520f);

            UITheme.Icon(bar, "star", "icons/icon_star", 538f, 21f, 24f, UITheme.Gold);
            UITheme.Label(UITheme.Rect(bar, "assetCap", 570f, 9f, 260f, 20f), "총 자산", 12, UITheme.Dim);
            _assets = UITheme.Label(UITheme.Rect(bar, "assets", 570f, 28f, 280f, 30f), "₩ 5,000,000", 21, UITheme.Up, TextAnchor.MiddleLeft, FontStyle.Bold);

            // 우상단: 배속
            BuildSpeedControls();

            // 좌상단 아래: 오늘 날씨 / 정전 위험
            var wc = UITheme.Rect(_root, "Weather", 20f, 92f, 520f, 32f);
            var wImg = wc.gameObject.AddComponent<Image>();
            var wSp = UITheme.Pic("panels/panel_inset", 6f);
            if (wSp != null) { wImg.sprite = wSp; wImg.type = Image.Type.Sliced; }
            wImg.color = new Color(1f, 1f, 1f, 0.9f);
            wImg.raycastTarget = false;
            _weather = UITheme.Label(UITheme.Fill(wc, "t", 10f), "", 12, UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);

            // 좌하단: 뉴스
            var news = RightBottom(_root, "News", 20f, 20f, 560f, 118f);
            news.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            var newsBg = UITheme.Panel(news, "NewsBg", "panels/panel_dark", Color.white, 6f);
            newsBg.color = new Color(1f, 1f, 1f, 0.95f);

            UITheme.Icon(news, "newsIcon", "icons/icon_news", 14f, 12f, 20f, UITheme.Gold);
            UITheme.Label(UITheme.Rect(news, "newsTitle", 40f, 9f, 200f, 22f), "시장 뉴스", 13, UITheme.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            _news1 = UITheme.Label(UITheme.Rect(news, "n1", 16f, 34f, 530f, 24f), "", 15, UITheme.Ink);
            _news2 = UITheme.Label(UITheme.Rect(news, "n2", 16f, 60f, 530f, 24f), "", 14, UITheme.Dim);
            _news3 = UITheme.Label(UITheme.Rect(news, "n3", 16f, 86f, 530f, 24f), "", 14, UITheme.Dim);

            // 중앙: 조준점
            var cross = UITheme.Rect(_root, "Cross", 0f, 0f, 5f, 5f);
            cross.anchorMin = cross.anchorMax = cross.pivot = new Vector2(0.5f, 0.5f);
            cross.anchoredPosition = Vector2.zero;
            var crossImg = cross.gameObject.AddComponent<Image>();
            crossImg.color = new Color(1f, 1f, 1f, 0.55f);
            crossImg.raycastTarget = false;

            // 하단 중앙: 상호작용 안내
            _promptPanel = UITheme.Panel(_root, "Prompt", "panels/panel_light", Color.white, 6f);
            var prt = (RectTransform)_promptPanel.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.anchoredPosition = new Vector2(0f, 180f);
            prt.sizeDelta = new Vector2(340f, 52f);
            _promptGroup = _promptPanel.gameObject.AddComponent<CanvasGroup>();
            _prompt = UITheme.Label(UITheme.Fill(_promptPanel.transform, "promptText", 10f), "", 18, UITheme.Hex("#0E141B"), TextAnchor.MiddleCenter, FontStyle.Bold);
            _promptPanel.gameObject.SetActive(false);

            // 중앙 상단: 토스트
            var toastRt = UITheme.Rect(_root, "Toast", 0f, 120f, 620f, 44f);
            toastRt.anchorMin = toastRt.anchorMax = new Vector2(0.5f, 1f);
            toastRt.pivot = new Vector2(0.5f, 1f);
            toastRt.anchoredPosition = new Vector2(0f, -120f);
            _toastGroup = toastRt.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toast = UITheme.Label(UITheme.Fill(toastRt, "toastText"), "", 17, UITheme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);

            // 우하단: 키 안내
            var help = UITheme.Rect(_root, "Help", 0f, 0f, 720f, 24f);
            help.anchorMin = help.anchorMax = new Vector2(1f, 0f);
            help.pivot = new Vector2(1f, 0f);
            help.anchoredPosition = new Vector2(-20f, 20f);
            //UITheme.Label(UITheme.Fill(help, "helpText"), "WASD 이동 · E 상호작용 · 왼쪽 시세 / 오른쪽 뉴스 · TAB 거래 · ESC 닫기", 12, UITheme.Dim, TextAnchor.MiddleRight);
            UITheme.Label(UITheme.Fill(help, "helpText"), "WASD 이동 · E 상호작용 · 왼쪽 시세 / 오른쪽 뉴스 · TAB 거래 / ESC 게임종료(임시)", 12, UITheme.Dim, TextAnchor.MiddleRight);
            BuildBlackout();
            BuildSleep();
        }

        void BuildSleep()
        {
            var dark = UITheme.Fill(_root, "SleepFade");
            var img = dark.gameObject.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 1f);
            img.raycastTarget = true;
            _sleepRoot = dark.gameObject;
            _sleepGroup = dark.gameObject.AddComponent<CanvasGroup>();
            _sleepGroup.alpha = 0f;
            _sleepGroup.blocksRaycasts = true;

            var t1 = UITheme.Rect(dark, "sleepTitle", 0f, 0f, 1200f, 90f);
            t1.anchorMin = t1.anchorMax = new Vector2(0.5f, 0.5f);
            t1.pivot = new Vector2(0.5f, 0.5f);
            t1.anchoredPosition = new Vector2(0f, 24f);
            _sleepTitle = UITheme.Label(t1, "잠자는 중…", 44, UITheme.Hex("#DCE6F2"), TextAnchor.MiddleCenter, FontStyle.Bold);

            var t2 = UITheme.Rect(dark, "sleepSub", 0f, 0f, 1200f, 60f);
            t2.anchorMin = t2.anchorMax = new Vector2(0.5f, 0.5f);
            t2.pivot = new Vector2(0.5f, 0.5f);
            t2.anchoredPosition = new Vector2(0f, -42f);
            _sleepSub = UITheme.Label(t2, "하루를 정리하고 있습니다", 16, UITheme.Dim, TextAnchor.MiddleCenter);

            _sleepRoot.SetActive(false);
        }

        /// <summary>침대에서 잘 때 화면을 검게 덮고, 완전히 어두워진 순간 하루를 넘긴다.</summary>
        public void PlaySleepTransition(System.Action duringBlack, System.Action onComplete, string nextDayText)
        {
            if (_sleepRoutine != null) return;
            _sleepRoutine = StartCoroutine(SleepRoutine(duringBlack, onComplete, nextDayText));
        }

        IEnumerator SleepRoutine(System.Action duringBlack, System.Action onComplete, string nextDayText)
        {
            _sleepRoot.SetActive(true);
            _sleepGroup.alpha = 0f;
            _sleepTitle.text = "잠자는 중…";
            _sleepSub.text = "하루를 정리하고 있습니다";
            _sleepTitle.color = UITheme.Hex("#DCE6F2");

            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / 0.85f;
                _sleepGroup.alpha = Mathf.Clamp01(t);
                yield return null;
            }
            _sleepGroup.alpha = 1f;

            if (duringBlack != null) duringBlack();
            _sleepTitle.text = string.IsNullOrEmpty(nextDayText) ? "새로운 아침" : nextDayText;
            _sleepSub.text = "새로운 장이 열립니다";
            yield return new WaitForSecondsRealtime(1.15f);

            float f = 1f;
            while (f > 0f)
            {
                f -= Time.unscaledDeltaTime / 0.95f;
                _sleepGroup.alpha = Mathf.Clamp01(f);
                yield return null;
            }

            _sleepRoot.SetActive(false);
            _sleepRoutine = null;
            if (onComplete != null) onComplete();
        }

        void BuildBlackout()
        {
            var dark = UITheme.Fill(_root, "Blackout");
            var img = dark.gameObject.AddComponent<Image>();
            img.color = new Color(0.01f, 0.015f, 0.02f, 0.86f);
            img.raycastTarget = false;
            _blackoutRoot = dark.gameObject;

            var t1 = UITheme.Rect(dark, "title", 0f, 0f, 1000f, 90f);
            t1.anchorMin = t1.anchorMax = new Vector2(0.5f, 0.5f);
            t1.pivot = new Vector2(0.5f, 0.5f);
            t1.anchoredPosition = new Vector2(0f, 40f);
            _blackoutTitle = UITheme.Label(t1, "정전 발생", 52, UITheme.Down, TextAnchor.MiddleCenter, FontStyle.Bold);

            var t2 = UITheme.Rect(dark, "sub", 0f, 0f, 1000f, 60f);
            t2.anchorMin = t2.anchorMax = new Vector2(0.5f, 0.5f);
            t2.pivot = new Vector2(0.5f, 0.5f);
            t2.anchoredPosition = new Vector2(0f, -34f);
            _blackoutSub = UITheme.Label(t2, "", 18, UITheme.Ink, TextAnchor.MiddleCenter);

            var t3 = UITheme.Rect(dark, "hint", 0f, 0f, 1000f, 40f);
            t3.anchorMin = t3.anchorMax = new Vector2(0.5f, 0.5f);
            t3.pivot = new Vector2(0.5f, 0.5f);
            t3.anchoredPosition = new Vector2(0f, -92f);
            UITheme.Label(t3, "거래 단말기 전원 차단 · 전력이 복구되면 다시 거래할 수 있습니다", 14, UITheme.Dim, TextAnchor.MiddleCenter);

            _blackoutRoot.SetActive(false);
        }

        public void ShowBlackout(BlackoutEvent ev)
        {
            if (_blackoutRoot == null) return;
            _blackoutRoot.SetActive(true);
            _blackoutTitle.text = ev != null ? "정전 발생 · " + ev.time : "정전 발생";
            _blackoutSub.text = ev != null ? ev.summary : "";
            _blackoutSub.color = ev != null && ev.damage >= 0f ? UITheme.Up : UITheme.Down;
        }

        public void HideBlackout()
        {
            if (_blackoutRoot != null) _blackoutRoot.SetActive(false);
        }

        static RectTransform RightBottom(Transform parent, string name, float right, float bottom, float w, float h)
        {
            var rt = UITheme.Rect(parent, name, 0f, 0f, w, h);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(right, bottom);
            return rt;
        }

        static void Divider(Transform parent, float x)
        {
            var d = UITheme.Rect(parent, "div", x, 14f, 1f, 38f);
            var img = d.gameObject.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.10f);
            img.raycastTarget = false;
        }

        void BuildSpeedControls()
        {
            var wrap = UITheme.Rect(_root, "Speed", 0f, 20f, 300f, 40f);
            wrap.anchorMin = wrap.anchorMax = new Vector2(1f, 1f);
            wrap.pivot = new Vector2(1f, 1f);
            wrap.anchoredPosition = new Vector2(-20f, -20f);

            string[] icons = { "icons/icon_pause", "icons/icon_play", "icons/icon_ff2", "icons/icon_ff4" };
            float[] speeds = { 0f, 1f, 2f, 4f };
            for (int i = 0; i < 4; i++)
            {
                var btn = UITheme.Rect(wrap, "spd" + i, 0f, 0f, 36f, 36f);
                btn.anchorMin = btn.anchorMax = new Vector2(1f, 1f);
                btn.pivot = new Vector2(1f, 1f);
                btn.anchoredPosition = new Vector2(-(3 - i) * 44f, 0f);

                var img = btn.gameObject.AddComponent<Image>();
                var sp = UITheme.Pic("panels/panel_inset", 6f);
                if (sp != null) { img.sprite = sp; img.type = Image.Type.Sliced; }

                var b = btn.gameObject.AddComponent<Button>();
                b.targetGraphic = img;
                float spd = speeds[i];
                b.onClick.AddListener(() => SetSpeed(spd));

                UITheme.Icon(btn, "icon", icons[i], 10f, 10f, 16f, UITheme.Ink);
            }
        }

        void SetSpeed(float s)
        {
            if (GameManager.I == null || GameManager.I.market == null) return;
            GameManager.I.market.speed = s;
            GameManager.I.market.paused = s <= 0f;
            Toast(s <= 0f ? "일시정지" : "배속 x" + s);
        }

        // ------------------------------------------------------------------ runtime

        void Update()
        {
            if (GameManager.I == null || GameManager.I.market == null) return;
            var m = GameManager.I.market;
            var p = GameManager.I.portfolio;

            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.1f;
                _day.text = m.day + "일차";
                _clock.text = m.ClockText() + " · " + m.PhaseName +
                    (m.paused || m.speed <= 0f ? " · 정지" : "");
                _cash.text = Money(p.cash);

                float assets = p.TotalAssets(m);
                _assets.text = Money(assets);
                float pct = (assets / GameManager.StartCash - 1f) * 100f;
                _assets.color = pct >= 0f ? UITheme.Up : UITheme.Down;

                if (_weather != null)
                {
                    var w = GameManager.I.weather != null ? GameManager.I.weather.today : null;
                    if (w == null) _weather.text = m.PhaseName + " · 날씨 정보 없음";
                    else
                    {
                        _weather.text = m.PhaseName +
                            "   |   " + w.shortName + " · 번개 " + w.LightningStars +
                            " · 정전 " + w.DailyBlackoutPct.ToString("0") + "%" +
                            "   |   운세 " + w.luckText;
                        _weather.color = w.luck > 0 ? UITheme.Up : (w.luck < 0 ? UITheme.Down : UITheme.Gold);
                    }
                }
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                _toastGroup.alpha = Mathf.Clamp01(_toastTimer * 1.5f);
            }
        }

        public static string Money(float v)
        {
            float a = Mathf.Abs(v);
            string sign = v < 0 ? "-" : "";
            if (a >= 1_0000_0000_0000f) return sign + string.Format("₩ {0:0.##}조", a / 1_0000_0000_0000f);
            if (a >= 100_000_000f) return sign + string.Format("₩ {0:0.##}억", a / 100_000_000f);
            if (a >= 10_000f) return sign + "₩ " + (a / 10000f).ToString("0.#") + "만";
            return sign + "₩ " + Mathf.RoundToInt(a).ToString("N0");
        }

        public void SetPrompt(string label)
        {
            if (_promptPanel == null) return;
            bool show = !string.IsNullOrEmpty(label);
            _promptPanel.gameObject.SetActive(show);
            if (show) _prompt.text = "[E]  " + label;
        }

        public void Toast(string msg)
        {
            if (_toast == null) return;
            _toast.text = msg;
            _toastTimer = 2.6f;
            _toastGroup.alpha = 1f;
        }

        void HandleNews(NewsItem n)
        {
            PushNews(n.headline, n.tone);
        }

        void HandlePost(NewsPost p)
        {
            if (p == null) return;
            PushNews((p.flash ? "[속보] " : "") + p.title, p.CatColor);
        }

        public void PushNews(string line) { PushNews(line, UITheme.Ink); }

        public void PushNews(string line, Color color)
        {
            _newsLines.Insert(0, line);
            while (_newsLines.Count > 3) _newsLines.RemoveAt(_newsLines.Count - 1);
            if (_news1 != null)
            {
                _news1.text = _newsLines.Count > 0 ? _newsLines[0] : "";
                _news2.text = _newsLines.Count > 1 ? _newsLines[1] : "";
                _news3.text = _newsLines.Count > 2 ? _newsLines[2] : "";
                _news1.color = color;
            }
        }
    }
}
