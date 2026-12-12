using UnityEngine;
using UnityEngine.UI;

namespace StockHouse
{
    /// <summary>책상 모니터를 "확대"해서 보여주는 화면. 왼쪽=시세, 오른쪽=뉴스.</summary>
    public class MonitorUI : MonoBehaviour
    {
        public bool IsOpen { get; private set; }

        Canvas _canvas;
        GameObject _panel;
        RectTransform _panelRt;
        Image _backdrop;
        float _bdAlpha, _bdTarget;

        GameObject _marketRoot, _newsRoot;
        MarketView _marketView;
        NewsView _newsView;

        Text _title, _subtitle, _clock, _weather;
        MonitorKind _kind;
        int _openedFrame;

        public static MonitorUI Create(Transform parent)
        {
            var go = new GameObject("MonitorUI");
            go.transform.SetParent(parent, false);
            return go.AddComponent<MonitorUI>();
        }

        void Awake()
        {
            EnsureBuilt();
        }

        void EnsureBuilt()
        {
            if (_panel != null) return;

            var canvasGo = new GameObject("MonitorCanvas");
            canvasGo.transform.SetParent(transform, false);
            UITheme.AddCanvas(canvasGo, 15);
            _canvas = canvasGo.GetComponent<Canvas>();
            var root = UITheme.Fill(canvasGo.transform, "MonitorRoot");

            _backdrop = UITheme.Fill(root, "Backdrop").gameObject.AddComponent<Image>();
            _backdrop.color = new Color(0f, 0f, 0f, 0f);
            _backdrop.raycastTarget = true;

            _panel = new GameObject("Screen", typeof(RectTransform));
            _panelRt = (RectTransform)_panel.transform;
            _panelRt.SetParent(root, false);
            _panelRt.anchorMin = _panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            _panelRt.pivot = new Vector2(0.5f, 0.5f);
            _panelRt.anchoredPosition = Vector2.zero;
            _panelRt.sizeDelta = new Vector2(1240f, 720f);
            _panelRt.localScale = Vector3.one;

            var bg = _panel.AddComponent<Image>();
            var bgSp = UITheme.Pic("panels/panel_dark", 6f);
            if (bgSp != null) { bg.sprite = bgSp; bg.type = Image.Type.Sliced; }
            bg.color = new Color(0.88f, 0.92f, 0.97f, 1f);
            bg.raycastTarget = true;

            _title = UITheme.Label(UITheme.Rect(_panelRt, "title", 28f, 8f, 460f, 28f), "", 21, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _subtitle = UITheme.Label(UITheme.Rect(_panelRt, "sub", 28f, 36f, 520f, 22f), "", 12, UITheme.Dim);

            _weather = UITheme.Label(UITheme.Rect(_panelRt, "weather", 466f, 14f, 430f, 24f), "", 12, UITheme.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            _clock = UITheme.Label(UITheme.Rect(_panelRt, "clock", 900f, 14f, 280f, 24f), "", 12, UITheme.Dim, TextAnchor.MiddleRight);

            UITheme.PixelButton(_panelRt, "close", "X", "buttons/btn_neutral_normal", 1192f, 12f, 34f, 34f, 16,
                () => { if (GameManager.I != null) GameManager.I.CloseAll(); else Close(); });

            var body = UITheme.Rect(_panelRt, "Body", 0f, 72f, 1240f, 644f);
            _marketView = new MarketView(body);
            _newsView = new NewsView(body);
            _marketRoot = _marketView.Root;
            _newsRoot = _newsView.Root;
            _marketRoot.SetActive(false);
            _newsRoot.SetActive(false);

            _panel.SetActive(false);
            _backdrop.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!IsOpen) return;

            if (_bdAlpha < _bdTarget)
            {
                _bdAlpha = Mathf.MoveTowards(_bdAlpha, _bdTarget, Time.unscaledDeltaTime * 2.6f);
                _backdrop.color = new Color(0f, 0f, 0f, _bdAlpha);
            }

            // 열린 프레임에 눌린 E 로 바로 닫히지 않도록 1프레임 무시
            if (Time.frameCount > _openedFrame + 1 &&
                (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Tab)))
            {
                if (GameManager.I != null) GameManager.I.CloseAll();
                else Close();
                return;
            }

            if (_kind == MonitorKind.Market) _marketView.Tick();
            else _newsView.Tick();
            UpdateHeader();
        }

        public void Open(MonitorKind kind, Transform source)
        {
            EnsureBuilt();
            _kind = kind;
            _openedFrame = Time.frameCount;

            bool market = kind == MonitorKind.Market;
            _marketRoot.SetActive(market);
            _newsRoot.SetActive(!market);

            if (market)
            {
                _title.text = "왼쪽 모니터 · 시세 보드";
                _subtitle.text = "지수와 전 종목 차트를 확인한다 · 거래는 가운데 모니터";
                _marketView.Refresh(true);
            }
            else
            {
                _title.text = "오른쪽 모니터 · 뉴스 · 기사";
                _subtitle.text = "키워드 조합 기사가 실제 주가를 흔든다 · 기사는 E 또는 ESC 로 닫기";
                _newsView.Open(GameManager.I != null ? GameManager.I.feed : null);
            }

            UpdateHeader();
            IsOpen = true;
            _panel.SetActive(true);
            _backdrop.gameObject.SetActive(true);
            _bdAlpha = 0f;
            _bdTarget = 0.66f;
            _backdrop.color = new Color(0f, 0f, 0f, 0f);

            MonitorZoom.I.Play(_panelRt, source, _canvas, 0.45f, null);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (_panel != null) _panel.SetActive(false);
            if (_backdrop != null) _backdrop.gameObject.SetActive(false);
        }

        void UpdateHeader()
        {
            var gm = GameManager.I;
            if (gm == null || gm.market == null) return;
            var m = gm.market;
            _clock.text = m.day + "일차 · " + m.ClockText() + " · " + m.PhaseName +
                (m.paused || m.speed <= 0f ? " · 정지" : "");

            var w = gm.weather != null ? gm.weather.today : null;
            if (w == null) { _weather.text = ""; return; }
            _weather.text = w.shortName + " · 번개 " + w.LightningStars + "  |  정전 " +
                w.blackoutPct.ToString("0.#") + "%  |  운세 " + w.luckText;
            _weather.color = w.luck > 0 ? UITheme.Up : (w.luck < 0 ? UITheme.Down : UITheme.Gold);
        }
    }
}
