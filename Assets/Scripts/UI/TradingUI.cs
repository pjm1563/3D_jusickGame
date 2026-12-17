using UnityEngine;
using UnityEngine.UI;

namespace StockHouse
{
    /// <summary>책상 PC로 여는 모의투자 거래창.</summary>
    public class TradingUI : MonoBehaviour
    {
        public bool IsOpen { get; private set; }

        class Row
        {
            public Image bg;
            public Image logo;
            public Text name, sector, price, chg;
        }

        GameObject _panel;
        RectTransform _panelRt;
        Canvas _canvas;
        Row[] _rows;
        int _selected;
        int _qty = 1;

        const int PerPage = 8;
        int _page;
        Text _pageLabel;
        Button _prevBtn, _nextBtn;

        Text _sub, _dayLabel, _hName, _hCode, _hPrice, _hChg, _qtyText, _orderValue,
             _holdInfo, _msg, _cash, _assets, _return, _holdSummary;
        Image _hLogo;
        ChartWidget _chart;
        MarketSimulator _market;
        Portfolio _portfolio;

        void Start()
        {
            var gm = GameManager.I;
            if (gm != null)
            {
                _market = gm.market;
                _portfolio = gm.portfolio;
                gm.SetTrading(this);
            }
            if (_market == null) _market = FindObjectOfType<MarketSimulator>();
            if (_market != null) _market.OnTick += OnTick;
            if (_portfolio != null) _portfolio.OnChanged += RefreshFooter;
            Build();
            _panel.SetActive(false);
        }

        void OnDestroy()
        {
            if (_market != null) _market.OnTick -= OnTick;
            if (_portfolio != null) _portfolio.OnChanged -= RefreshFooter;
        }

        // ------------------------------------------------------------------ open/close

        public void Open() { Open(null); }

        public void Open(Transform source)
        {
            if (_market == null && GameManager.I != null) { _market = GameManager.I.market; _portfolio = GameManager.I.portfolio; }
            IsOpen = true;
            _panel.SetActive(true);
            if (source != null && _canvas != null) MonitorZoom.I.Play(_panelRt, source, _canvas, 0.45f, null);
            else if (_panelRt != null) MonitorZoom.I.Pop(_panelRt, 0.16f, null);
            _qty = 1;
            Select(_selected);
            RefreshPrices();
            RefreshFooter();
            ShowMsg("종목을 선택하고 수량을 정해 주문하세요.");
        }

        public void Close()
        {
            IsOpen = false;
            _panel.SetActive(false);
        }

        void OnTick()
        {
            if (!IsOpen) return;
            RefreshPrices();
            RefreshFooter();
        }

        void Update()
        {
            if (!IsOpen) return;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Buy();
        }

        // ------------------------------------------------------------------ build

        void Build()
        {
            var canvasGo = new GameObject("TradingCanvas");
            UITheme.AddCanvas(canvasGo, 20);
            _canvas = canvasGo.GetComponent<Canvas>();
            var root = UITheme.Fill(canvasGo.transform, "TradingRoot");

            _panel = new GameObject("Panel", typeof(RectTransform));
            _panelRt = (RectTransform)_panel.transform;
            var prt = _panelRt;
            prt.SetParent(root, false);
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = Vector2.zero;
            prt.sizeDelta = new Vector2(1240f, 720f);

            var bg = _panel.AddComponent<Image>();
            var bgSp = UITheme.Pic("panels/panel_dark", 6f);
            if (bgSp != null) { bg.sprite = bgSp; bg.type = Image.Type.Sliced; }
            bg.color = new Color(0.86f, 0.90f, 0.96f, 1f);

            // 헤더
            UITheme.Label(UITheme.Rect(_panel.transform, "title", 24f, 8f, 460f, 26f),
                "모의투자 단말기", 20, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _sub = UITheme.Label(UITheme.Rect(_panel.transform, "sub", 24f, 34f, 520f, 18f),
                "가상 시장 · 수수료 0.15% · 매도 거래세 0.18%", 12, UITheme.Dim);

            _dayLabel = UITheme.Label(UITheme.Rect(_panel.transform, "day", 760f, 20f, 400f, 22f), "DAY 1", 14, UITheme.Gold, TextAnchor.MiddleRight, FontStyle.Bold);

            // 닫기 버튼도 반드시 GameManager 경유(플레이어 조작/커서 복구 보장)
            UITheme.PixelButton(_panel.transform, "close", "✕", "buttons/btn_neutral_normal", 1192f, 12f, 34f, 34f, 16,
                () => { if (GameManager.I != null) GameManager.I.CloseTrading(); else Close(); });
            HLine(_panel.transform, 58f, 1240f);

            // 좌측 종목 목록
            UITheme.Label(UITheme.Rect(_panel.transform, "listCap", 24f, 68f, 200f, 20f), "종목", 13, UITheme.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);

            _pageLabel = UITheme.Label(UITheme.Rect(_panel.transform, "listPage", 262f, 66f, 72f, 24f), "1 / 3", 12, UITheme.Dim, TextAnchor.MiddleCenter);
            _prevBtn = UITheme.PixelButton(_panel.transform, "listPrev", "<", "buttons/btn_neutral_normal", 338f, 64f, 30f, 26f, 14, () => SetPage(_page - 1));
            _nextBtn = UITheme.PixelButton(_panel.transform, "listNext", ">", "buttons/btn_neutral_normal", 372f, 64f, 30f, 26f, 14, () => SetPage(_page + 1));

            _rows = new Row[8];
            for (int i = 0; i < 8; i++)
            {
                int idx = i;
                var rt = UITheme.Rect(_panel.transform, "row" + i, 24f, 92f + i * 56f, 424f, 52f);
                var row = new Row();
                row.bg = rt.gameObject.AddComponent<Image>();
                var sp = UITheme.Pic("panels/panel_inset", 6f);
                if (sp != null) { row.bg.sprite = sp; row.bg.type = Image.Type.Sliced; }
                row.bg.color = new Color(1f, 1f, 1f, 0.9f);

                var btn = rt.gameObject.AddComponent<Button>();
                btn.targetGraphic = row.bg;
                btn.onClick.AddListener(() => Select(_page * PerPage + idx));

                row.logo = UITheme.Icon(rt, "logo", "logos/logo_hanbit_electronics", 8f, 10f, 32f, Color.white);
                row.name = UITheme.Label(UITheme.Rect(rt, "name", 48f, 6f, 190f, 22f), "", 16, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                row.sector = UITheme.Label(UITheme.Rect(rt, "sector", 48f, 27f, 190f, 18f), "", 11, UITheme.Dim);
                row.price = UITheme.Label(UITheme.Rect(rt, "price", 214f, 6f, 110f, 22f), "", 15, UITheme.Ink, TextAnchor.MiddleRight);
                row.chg = UITheme.Label(UITheme.Rect(rt, "chg", 326f, 6f, 92f, 22f), "", 14, UITheme.Ink, TextAnchor.MiddleRight, FontStyle.Bold);
                _rows[i] = row;
            }

            UITheme.Label(UITheme.Rect(_panel.transform, "holdCap", 24f, 552f, 300f, 20f), "보유 종목", 13, UITheme.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            _holdSummary = UITheme.Label(UITheme.Rect(_panel.transform, "holdSum", 24f, 574f, 424f, 58f), "", 13, UITheme.Ink);

            // 우측 상세
            _hLogo = UITheme.Icon(_panel.transform, "hLogo", "logos/logo_hanbit_electronics", 480f, 72f, 44f, Color.white);
            _hName = UITheme.Label(UITheme.Rect(_panel.transform, "hName", 536f, 70f, 340f, 26f), "", 22, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _hCode = UITheme.Label(UITheme.Rect(_panel.transform, "hCode", 536f, 98f, 340f, 18f), "", 12, UITheme.Dim);
            _hPrice = UITheme.Label(UITheme.Rect(_panel.transform, "hPrice", 880f, 64f, 336f, 34f), "", 26, UITheme.Ink, TextAnchor.MiddleRight, FontStyle.Bold);
            _hChg = UITheme.Label(UITheme.Rect(_panel.transform, "hChg", 880f, 98f, 336f, 20f), "", 15, UITheme.Ink, TextAnchor.MiddleRight, FontStyle.Bold);

            var chartBg = UITheme.Rect(_panel.transform, "chartBg", 480f, 136f, 736f, 254f);
            var chartImg = chartBg.gameObject.AddComponent<Image>();
            var inset = UITheme.Pic("panels/panel_inset", 6f);
            if (inset != null) { chartImg.sprite = inset; chartImg.type = Image.Type.Sliced; }
            chartImg.color = new Color(1f, 1f, 1f, 0.9f);

            var rawRt = UITheme.Fill(chartBg, "chart", 8f);
            var raw = rawRt.gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            raw.color = Color.white;
            _chart = chartBg.gameObject.AddComponent<ChartWidget>();
            _chart.target = raw;

            StatColumn(480f, "시가", out Text stOpen);
            StatColumn(664f, "고가", out Text stHigh);
            StatColumn(848f, "저가", out Text stLow);
            StatColumn(1032f, "전일 종가", out Text stPrev);

            HLine(_panel.transform, 452f, 736f, 480f);

            UITheme.Label(UITheme.Rect(_panel.transform, "orderCap", 480f, 458f, 200f, 20f), "주문", 13, UITheme.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);

            UITheme.Label(UITheme.Rect(_panel.transform, "qtyCap", 480f, 482f, 44f, 42f), "수량", 14, UITheme.Dim);

            var minusRt = UITheme.Rect(_panel.transform, "minus", 528f, 480f, 44f, 44f);
            var minusImg = minusRt.gameObject.AddComponent<Image>();
            var neu = UITheme.Pic("buttons/btn_neutral_normal", 4f);
            if (neu != null) { minusImg.sprite = neu; minusImg.type = Image.Type.Sliced; }
            var minusBtn = minusRt.gameObject.AddComponent<Button>();
            minusBtn.targetGraphic = minusImg;
            minusBtn.onClick.AddListener(() => ChangeQty(-1));
            UITheme.Icon(minusRt, "ic", "icons/icon_minus", 12f, 12f, 20f, UITheme.Ink);

            var qtyRt = UITheme.Rect(_panel.transform, "qtyBox", 576f, 480f, 120f, 44f);
            var qtyImg = qtyRt.gameObject.AddComponent<Image>();
            var ins2 = UITheme.Pic("panels/panel_inset", 6f);
            if (ins2 != null) { qtyImg.sprite = ins2; qtyImg.type = Image.Type.Sliced; }
            _qtyText = UITheme.Label(UITheme.Fill(qtyRt, "v"), "1", 20, UITheme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);

            var plusRt = UITheme.Rect(_panel.transform, "plus", 700f, 480f, 44f, 44f);
            var plusImg = plusRt.gameObject.AddComponent<Image>();
            if (neu != null) { plusImg.sprite = neu; plusImg.type = Image.Type.Sliced; }
            var plusBtn = plusRt.gameObject.AddComponent<Button>();
            plusBtn.targetGraphic = plusImg;
            plusBtn.onClick.AddListener(() => ChangeQty(1));
            UITheme.Icon(plusRt, "ic", "icons/icon_plus", 12f, 12f, 20f, UITheme.Ink);

            UITheme.PixelButton(_panel.transform, "q1", "1", "buttons/btn_neutral_normal", 756f, 480f, 68f, 44f, 15, () => SetQty(1));
            UITheme.PixelButton(_panel.transform, "q10", "10", "buttons/btn_neutral_normal", 828f, 480f, 68f, 44f, 15, () => SetQty(10));
            UITheme.PixelButton(_panel.transform, "qmax", "최대", "buttons/btn_neutral_normal", 900f, 480f, 84f, 44f, 15, () => SetQty(MaxQty()));

            _orderValue = UITheme.Label(UITheme.Rect(_panel.transform, "orderVal", 996f, 480f, 220f, 44f), "", 15, UITheme.Gold, TextAnchor.MiddleRight, FontStyle.Bold);

            UITheme.PixelButton(_panel.transform, "sell", "매도", "buttons/btn_sell_normal", 480f, 532f, 360f, 60f, 22, Sell,
                "buttons/btn_sell_hover", "buttons/btn_sell_pressed");
            UITheme.PixelButton(_panel.transform, "buy", "매수", "buttons/btn_buy_normal", 856f, 532f, 360f, 60f, 22, Buy,
                "buttons/btn_buy_hover", "buttons/btn_buy_pressed");

            _holdInfo = UITheme.Label(UITheme.Rect(_panel.transform, "holdInfo", 480f, 598f, 520f, 20f), "", 13, UITheme.Dim);
            _msg = UITheme.Label(UITheme.Rect(_panel.transform, "msg", 480f, 618f, 736f, 18f), "", 12, UITheme.Gold, TextAnchor.MiddleLeft);

            HLine(_panel.transform, 636f, 1240f);

            _cash = FooterStat("현금", 24f);
            _assets = FooterStat("총자산", 320f);
            _return = FooterStat("수익률", 616f);

            UITheme.Label(UITheme.Rect(_panel.transform, "footNote", 900f, 672f, 316f, 20f),
                "TAB / ESC 닫기 · ENTER 매수", 12, UITheme.Dim, TextAnchor.MiddleRight);
        }

        Text FooterStat(string caption, float x)
        {
            UITheme.Label(UITheme.Rect(_panel.transform, caption + "Cap", x, 648f, 280f, 18f), caption, 11, UITheme.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            return UITheme.Label(UITheme.Rect(_panel.transform, caption, x, 666f, 280f, 26f), "", 17, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        void StatColumn(float x, string caption, out Text value)
        {
            UITheme.Label(UITheme.Rect(_panel.transform, caption + "Cap", x, 400f, 180f, 16f), caption, 11, UITheme.Dim);
            value = UITheme.Label(UITheme.Rect(_panel.transform, caption, x, 416f, 180f, 22f), "-", 15, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (caption == "시가") _stOpen = value;
            else if (caption == "고가") _stHigh = value;
            else if (caption == "저가") _stLow = value;
            else _stPrev = value;
        }

        Text _stOpen, _stHigh, _stLow, _stPrev;

        static void HLine(Transform parent, float y, float w, float x = 0f)
        {
            var rt = UITheme.Rect(parent, "line", x, y, w, 1f);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.08f);
            img.raycastTarget = false;
        }

        // ------------------------------------------------------------------ refresh

        Stock Current => _market != null && _market.stocks.Count > _selected ? _market.stocks[_selected] : null;

        void Select(int index)
        {
            if (_market == null) return;
            _selected = Mathf.Clamp(index, 0, _market.stocks.Count - 1);
            int pages = Mathf.Max(1, Mathf.CeilToInt(_market.stocks.Count / (float)PerPage));
            _page = Mathf.Clamp(_selected / PerPage, 0, pages - 1);

            var s = Current;
            if (s == null) return;

            for (int i = 0; i < _rows.Length; i++)
            {
                int si = _page * PerPage + i;
                bool on = si == _selected;
                var sp = UITheme.Pic(on ? "panels/panel_selected" : "panels/panel_inset", 6f);
                if (sp != null) { _rows[i].bg.sprite = sp; _rows[i].bg.type = Image.Type.Sliced; }
                _rows[i].bg.color = on ? new Color(1f, 1f, 1f, 1f) : new Color(1f, 1f, 1f, 0.9f);
            }

            _hLogo.sprite = UITheme.Pic("logos/" + s.logo, 0f);
            _hName.text = s.name;
            _hCode.text = s.code + " · " + s.sector;
            _qty = 1;
            if (_qtyText != null) _qtyText.text = "1";
            DrawChart();
            RefreshPrices();
        }

        void SetPage(int p)
        {
            if (_market == null) return;
            int pages = Mathf.Max(1, Mathf.CeilToInt(_market.stocks.Count / (float)PerPage));
            _page = Mathf.Clamp(p, 0, pages - 1);
            RefreshPrices();
        }

        void RefreshPrices()
        {
            if (_market == null) return;

            if (_dayLabel != null)
                _dayLabel.text = _market.day + "일차 · " + _market.PhaseName + " · " + _market.ClockText();

            int pages = Mathf.Max(1, Mathf.CeilToInt(_market.stocks.Count / (float)PerPage));
            _page = Mathf.Clamp(_page, 0, pages - 1);
            if (_pageLabel != null) _pageLabel.text = (_page + 1) + " / " + pages;
            if (_prevBtn != null) _prevBtn.interactable = _page > 0;
            if (_nextBtn != null) _nextBtn.interactable = _page < pages - 1;

            for (int i = 0; i < _rows.Length; i++)
            {
                int si = _page * PerPage + i;
                bool has = si < _market.stocks.Count;
                _rows[i].bg.gameObject.SetActive(has);
                if (!has) continue;

                var s = _market.stocks[si];
                var r = _rows[i];
                r.logo.sprite = UITheme.Pic("logos/" + s.logo, 0f);
                r.name.text = s.name;
                r.sector.text = s.sector;
                r.price.text = ScreenKit.Price(s.price);
                float pct = s.ChangePct;
                r.chg.text = (pct >= 0f ? "▲ " : "▼ ") + Mathf.Abs(pct).ToString("0.00") + "%";
                r.chg.color = pct >= 0f ? UITheme.Up : UITheme.Down;

                bool on = si == _selected;
                var sp = UITheme.Pic(on ? "panels/panel_selected" : "panels/panel_inset", 6f);
                if (sp != null) { r.bg.sprite = sp; r.bg.type = Image.Type.Sliced; }
                r.bg.color = on ? new Color(1f, 1f, 1f, 1f) : new Color(1f, 1f, 1f, 0.9f);
            }

            var cur = Current;
            if (cur != null)
            {
                _hPrice.text = HUDController.Money(cur.price);
                float pct = cur.ChangePct;
                _hChg.text = (pct >= 0f ? "+" : "") + pct.ToString("0.00") + "%  (전일 대비)";
                _hChg.color = pct >= 0f ? UITheme.Up : UITheme.Down;
                _hPrice.color = pct >= 0f ? UITheme.Up : UITheme.Down;

                _stOpen.text = ScreenKit.Price(cur.open);
                _stHigh.text = ScreenKit.Price(cur.high);
                _stLow.text = ScreenKit.Price(cur.low);
                _stPrev.text = ScreenKit.Price(cur.prevClose);

                int q = _portfolio.Qty(cur.code);
                float avg = _portfolio.Avg(cur.code);
                float pnl = q > 0 ? (cur.price - avg) * q : 0f;
                _holdInfo.text = "보유 " + q + "주" + (q > 0
                    ? "  ·  평단 " + HUDController.Money(avg) + "  ·  평가손익 " + SignedMoney(pnl)
                    : "  ·  아직 보유하지 않은 종목입니다");
                _holdInfo.color = q == 0 ? UITheme.Dim : (pnl >= 0 ? UITheme.Up : UITheme.Down);

                _qtyText.text = Mathf.Max(0, _qty).ToString();
                _orderValue.text = "주문금액  " + HUDController.Money(cur.price * Mathf.Max(0, _qty));
            }

            RefreshFooter();
        }

        void RefreshFooter()
        {
            if (_market == null || _portfolio == null) return;
            _cash.text = HUDController.Money(_portfolio.cash);
            float assets = _portfolio.TotalAssets(_market);
            _assets.text = HUDController.Money(assets);
            float pct = (assets / GameManager.StartCash - 1f) * 100f;
            _return.text = (pct >= 0f ? "+" : "") + pct.ToString("0.00") + "%";
            _return.color = pct >= 0f ? UITheme.Up : UITheme.Down;
            _assets.color = UITheme.Ink;

            if (_sub != null)
                _sub.text = "가상 시장 · 수수료 " + (0.15f * _portfolio.feeMult).ToString("0.###") + "% · 매도 거래세 0.18%" +
                    (_portfolio.feeMult < 0.999f ? " (강화 할인 적용)" : "");

            var sb = new System.Text.StringBuilder();
            int n = 0;
            foreach (var kv in _portfolio.qty)
            {
                var s = _market.Get(kv.Key);
                if (s == null) continue;
                float pnl = (s.price - _portfolio.Avg(kv.Key)) * kv.Value;
                sb.AppendLine(s.name + "  " + kv.Value + "주   " + SignedMoney(pnl));
                if (++n >= 4) break;
            }
            if (n == 0) sb.Append("아직 보유한 종목이 없습니다.");
            if (_holdSummary != null) _holdSummary.text = sb.ToString();
        }

        public static string SignedMoney(float v)
        {
            return (v >= 0f ? "+" : "-") + HUDController.Money(Mathf.Abs(v));
        }

        void DrawChart()
        {
            var s = Current;
            if (s == null || _chart == null) return;
            _chart.Draw(s.history, s.prevClose);
        }

        // ------------------------------------------------------------------ actions

        void ChangeQty(int delta) => SetQty(_qty + delta);

        void SetQty(int q)
        {
            _qty = Mathf.Max(0, q);
            var s = Current;
            if (_qtyText != null) _qtyText.text = _qty.ToString();
            if (s != null && _orderValue != null) _orderValue.text = "주문금액  " + HUDController.Money(s.price * _qty);
        }

        int MaxQty() => _portfolio != null && Current != null ? Mathf.Max(1, _portfolio.MaxBuyable(Current)) : 1;

        void Buy()
        {
            var s = Current;
            if (s == null || _portfolio == null) return;
            if (GameManager.I != null && !GameManager.I.PcOn) { ShowMsg("PC가 꺼져 거래 단말기가 작동하지 않습니다."); return; }
            if (GameManager.I != null && GameManager.I.IsBlackout) { ShowMsg("정전으로 단말기가 꺼졌습니다."); return; }
            if (_qty <= 0) { ShowMsg("수량을 1주 이상으로 설정하세요."); return; }
            if (_portfolio.Buy(s, _qty))
            {
                ShowMsg(s.name + " " + _qty + "주 매수 완료 · " + HUDController.Money(_portfolio.BuyCost(s, _qty)));
                if (GameManager.I != null) GameManager.I.Toast(s.name + " " + _qty + "주 매수");
                RefreshPrices();
            }
            else ShowMsg("현금이 부족합니다. (필요 " + HUDController.Money(_portfolio.BuyCost(s, _qty)) + ")");
        }

        void Sell()
        {
            var s = Current;
            if (s == null || _portfolio == null) return;
            if (GameManager.I != null && !GameManager.I.PcOn) { ShowMsg("PC가 꺼져 거래 단말기가 작동하지 않습니다."); return; }
            if (GameManager.I != null && GameManager.I.IsBlackout) { ShowMsg("정전으로 단말기가 꺼졌습니다."); return; }
            if (_qty <= 0) { ShowMsg("수량을 1주 이상으로 설정하세요."); return; }
            if (_portfolio.Sell(s, _qty))
            {
                ShowMsg(s.name + " " + _qty + "주 매도 완료 · " + HUDController.Money(_portfolio.SellProceeds(s, _qty)));
                if (GameManager.I != null) GameManager.I.Toast(s.name + " " + _qty + "주 매도");
                RefreshPrices();
            }
            else ShowMsg("보유 수량이 부족합니다. (보유 " + _portfolio.Qty(s.code) + "주)");
        }

        void ShowMsg(string msg)
        {
            if (_msg != null) _msg.text = msg;
        }

        // ---- 자동 검증용 (AutoShots) ----
        public void SelectForTest(int index) { Select(index); }
        public void BuyForTest(int qty) { SetQty(qty); Buy(); }
    }
}
