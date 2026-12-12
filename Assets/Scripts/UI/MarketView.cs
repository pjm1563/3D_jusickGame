using UnityEngine;
using UnityEngine.UI;

namespace StockHouse
{
    /// <summary>왼쪽 모니터: 시세 보드(지수/차트/전 종목/자산).</summary>
    public class MarketView
    {
        public GameObject Root { get; private set; }

        MarketSimulator _market;
        Portfolio _portfolio;

        Text _index, _indexChg, _indexSub;
        Text _cash, _assets, _ret;
        Text[] _name, _price, _chg, _sector;
        Image[] _rowBg, _logo;
        ChartWidget _chart;
        RawImage _chartRaw;
        Text _chartName, _chartPrice, _chartChg;
        int _selected;
        float _refresh;

        const int PerPage = 10;
        int _page;
        Text _pageLabel;
        Button _prevBtn, _nextBtn;

        public MarketView(RectTransform parent)
        {
            Root = UITheme.Fill(parent, "MarketView").gameObject;
            var rt = (RectTransform)Root.transform;
            Build(rt);
        }

        void Build(RectTransform rt)
        {
            // ---- 지수 카드
            var idx = UITheme.Rect(rt, "IndexCard", 24f, 8f, 360f, 118f);
            Panel(idx, "panels/panel_inset", Color.white);
            UITheme.Label(UITheme.Rect(idx, "cap", 18f, 10f, 200f, 20f), "종합지수", 12, UITheme.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            _index = UITheme.Label(UITheme.Rect(idx, "v", 18f, 32f, 320f, 42f), "1,000.00", 30, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _indexChg = UITheme.Label(UITheme.Rect(idx, "c", 18f, 76f, 160f, 24f), "+0.00%", 15, UITheme.Up, TextAnchor.MiddleLeft, FontStyle.Bold);
            _indexSub = UITheme.Label(UITheme.Rect(idx, "s", 170f, 78f, 176f, 22f), "8종목 평균", 11, UITheme.Dim, TextAnchor.MiddleRight);

            // ---- 차트
            var box = UITheme.Rect(rt, "ChartBox", 24f, 136f, 760f, 320f);
            Panel(box, "panels/panel_inset", Color.white);

            _chartName = UITheme.Label(UITheme.Rect(box, "cn", 16f, 8f, 340f, 24f), "", 15, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _chartPrice = UITheme.Label(UITheme.Rect(box, "cp", 470f, 6f, 270f, 28f), "", 20, UITheme.Ink, TextAnchor.MiddleRight, FontStyle.Bold);
            _chartChg = UITheme.Label(UITheme.Rect(box, "cc", 520f, 34f, 220f, 20f), "", 13, UITheme.Ink, TextAnchor.MiddleRight, FontStyle.Bold);

            var rawRt = UITheme.Rect(box, "chart", 16f, 58f, 728f, 246f);
            _chartRaw = rawRt.gameObject.AddComponent<RawImage>();
            _chartRaw.raycastTarget = false;
            _chartRaw.color = Color.white;
            _chart = box.gameObject.AddComponent<ChartWidget>();
            _chart.target = _chartRaw;

            // ---- 자산 카드
            _cash = StatCard(rt, "현금", 24f, 470f, UITheme.Ink);
            _assets = StatCard(rt, "총자산", 274f, 470f, UITheme.Ink);
            _ret = StatCard(rt, "수익률", 524f, 470f, UITheme.Up);

            UITheme.Label(UITheme.Rect(rt, "foot", 24f, 586f, 760f, 24f),
                "숫자를 클릭하면 왼쪽 차트가 바뀝니다. 거래는 가운데 모니터에서.", 12, UITheme.Dim);

            // ---- 종목 리스트
            UITheme.Label(UITheme.Rect(rt, "listCap", 812f, 8f, 300f, 20f), "전 종목 시세", 13, UITheme.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);

            _prevBtn = UITheme.PixelButton(rt, "listPrev", "<", "buttons/btn_neutral_normal", 1040f, 6f, 34f, 26f, 14, () => SetPage(_page - 1));
            _nextBtn = UITheme.PixelButton(rt, "listNext", ">", "buttons/btn_neutral_normal", 1142f, 6f, 34f, 26f, 14, () => SetPage(_page + 1));
            _pageLabel = UITheme.Label(UITheme.Rect(rt, "listPage", 1076f, 6f, 64f, 26f), "1 / 2", 12, UITheme.Dim, TextAnchor.MiddleCenter);

            _name = new Text[PerPage];
            _price = new Text[PerPage];
            _chg = new Text[PerPage];
            _sector = new Text[PerPage];
            _rowBg = new Image[PerPage];
            _logo = new Image[PerPage];

            for (int i = 0; i < PerPage; i++)
            {
                int idx2 = i;
                var row = UITheme.Rect(rt, "row" + i, 812f, 34f + i * 55f, 404f, 50f);
                _rowBg[i] = Panel(row, "panels/panel_inset", new Color(1f, 1f, 1f, 0.9f));
                _rowBg[i].raycastTarget = true;

                var btn = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = _rowBg[i];
                btn.onClick.AddListener(() => Select(_page * PerPage + idx2));

                _logo[i] = UITheme.Icon(row, "logo", "logos/logo_hanbit_electronics", 6f, 8f, 30f, Color.white);
                _name[i] = UITheme.Label(UITheme.Rect(row, "n", 44f, 4f, 180f, 20f), "", 14, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                _price[i] = UITheme.Label(UITheme.Rect(row, "p", 230f, 4f, 90f, 20f), "", 13, UITheme.Ink, TextAnchor.MiddleRight);
                _chg[i] = UITheme.Label(UITheme.Rect(row, "c", 322f, 4f, 74f, 20f), "", 12, UITheme.Ink, TextAnchor.MiddleRight, FontStyle.Bold);
                _sector[i] = UITheme.Label(UITheme.Rect(row, "s", 44f, 26f, 180f, 18f), "", 9, UITheme.Dim);
            }
        }

        static Image Panel(RectTransform rt, string sprite, Color tint)
        {
            var img = rt.gameObject.AddComponent<Image>();
            var sp = UITheme.Pic(sprite, 6f);
            if (sp != null) { img.sprite = sp; img.type = Image.Type.Sliced; }
            img.color = tint;
            img.raycastTarget = false;
            return img;
        }

        static Text StatCard(RectTransform rt, string caption, float x, float y, Color color)
        {
            var card = UITheme.Rect(rt, caption + "Card", x, y, 232f, 104f);
            Panel(card, "panels/panel_inset", Color.white);
            UITheme.Label(UITheme.Rect(card, "cap", 16f, 10f, 200f, 20f), caption, 11, UITheme.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            return UITheme.Label(UITheme.Rect(card, "v", 16f, 34f, 200f, 34f), "-", 22, color, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        // ------------------------------------------------------------------ data

        void Bind()
        {
            var gm = GameManager.I;
            if (gm == null) return;
            _market = gm.market;
            _portfolio = gm.portfolio;
        }

        Stock Current => _market != null && _market.stocks.Count > _selected ? _market.stocks[_selected] : null;

        void Select(int index)
        {
            Bind();
            if (_market == null) return;
            _selected = Mathf.Clamp(index, 0, _market.stocks.Count - 1);
            Refresh(true);
        }

        void SetPage(int p)
        {
            Bind();
            int pages = Mathf.Max(1, Mathf.CeilToInt((_market != null ? _market.stocks.Count : 0) / (float)PerPage));
            _page = Mathf.Clamp(p, 0, pages - 1);
            Refresh(true);
        }

        public void Tick()
        {
            if (!Root.activeInHierarchy) return;
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.12f;
            Refresh(false);
        }

        public void Refresh(bool force)
        {
            Bind();
            if (_market == null) return;

            _index.text = _market.IndexValue().ToString("N2");
            float ip = _market.IndexChangePct;
            _indexChg.text = (ip >= 0f ? "▲ +" : "▼ ") + ip.ToString("0.00") + "%";
            _indexChg.color = ip >= 0f ? UITheme.Up : UITheme.Down;
            if (_indexSub != null) _indexSub.text = _market.stocks.Count + "종목 평균";

            int pages = Mathf.Max(1, Mathf.CeilToInt(_market.stocks.Count / (float)PerPage));
            _page = Mathf.Clamp(_page, 0, pages - 1);
            if (_pageLabel != null) _pageLabel.text = (_page + 1) + " / " + pages;
            if (_prevBtn != null) _prevBtn.interactable = _page > 0;
            if (_nextBtn != null) _nextBtn.interactable = _page < pages - 1;

            for (int i = 0; i < PerPage; i++)
            {
                int si = _page * PerPage + i;
                bool has = si < _market.stocks.Count;
                _rowBg[i].gameObject.SetActive(has);
                if (!has) continue;

                var s = _market.stocks[si];
                _logo[i].sprite = UITheme.Pic("logos/" + s.logo, 0f);
                _name[i].text = s.name;
                _sector[i].text = s.code + " · " + s.sector;
                _price[i].text = Mathf.RoundToInt(s.price).ToString("N0");
                float pct = s.ChangePct;
                _chg[i].text = (pct >= 0f ? "▲" : "▼") + Mathf.Abs(pct).ToString("0.00") + "%";
                _chg[i].color = pct >= 0f ? UITheme.Up : UITheme.Down;
                _price[i].color = pct >= 0f ? UITheme.Up : UITheme.Down;
                _rowBg[i].color = si == _selected ? new Color(0.28f, 0.42f, 0.58f, 0.95f) : new Color(1f, 1f, 1f, 0.9f);
            }

            var cur = Current;
            if (cur != null)
            {
                _chartName.text = cur.name + "  " + cur.code + " · " + cur.sector;
                _chartPrice.text = "₩ " + Mathf.RoundToInt(cur.price).ToString("N0");
                float pct = cur.ChangePct;
                _chartChg.text = (pct >= 0f ? "+" : "") + pct.ToString("0.00") + "%";
                _chartChg.color = pct >= 0f ? UITheme.Up : UITheme.Down;
                _chartPrice.color = pct >= 0f ? UITheme.Up : UITheme.Down;
                if (_chart != null) _chart.Draw(cur.history, cur.prevClose);
            }

            if (_portfolio != null)
            {
                _cash.text = HUDController.Money(_portfolio.cash);
                float total = _portfolio.TotalAssets(_market);
                _assets.text = HUDController.Money(total);
                float rp = (total / GameManager.StartCash - 1f) * 100f;
                _ret.text = (rp >= 0f ? "+" : "") + rp.ToString("0.00") + "%";
                _ret.color = rp >= 0f ? UITheme.Up : UITheme.Down;
            }
        }
    }
}
