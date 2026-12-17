using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StockHouse
{
    /// <summary>
    /// 책상 위 모니터의 "실제 화면". 확대 UI와 별개로, 3D 모니터 유리에
    /// 주식 단말기 / 시세 보드 / 뉴스 화면이 항상 흐르고 있게 만든다.
    /// </summary>
    public class MonitorDisplay : MonoBehaviour
    {
        public MonitorKind kind;
        public Transform glass;

        const float W = 340f;
        const float H = 189f;

        static readonly Color Bg = UITheme.Hex("#04080E");
        static readonly Color Panel = UITheme.Hex("#0A1622");
        static readonly Color Panel2 = UITheme.Hex("#0D1C2B");
        static readonly Color Line = UITheme.Hex("#173049");
        static readonly Color Accent = UITheme.Hex("#5CB8FF");
        static readonly Color Amber = UITheme.Hex("#FFC24D");

        Canvas _canvas;
        Text _clock, _ticker, _pageLabel, _mIndex, _mIndexChg;
        float _refresh, _pageT;
        int _page, _sel;

        // 시세 보드
        readonly Text[] _mName = new Text[6];
        readonly Text[] _mPrice = new Text[6];
        readonly Text[] _mPct = new Text[6];
        readonly Image[] _mRowBg = new Image[6];
        readonly Image[,] _mSpark = new Image[6, 6];
        readonly List<float> _idxHist = new List<float>();
        readonly Image[] _idxBar = new Image[12];

        // 거래 단말기
        readonly Text[] _tName = new Text[5];
        readonly Text[] _tPrice = new Text[5];
        readonly Image[] _tRowBg = new Image[5];
        Text _tTitle, _tPriceBig, _tChange, _tQty, _tBtnBuy, _tBtnSell;
        readonly Image[] _chart = new Image[16];
        readonly Image[] _grid = new Image[3];
        readonly Text[] _axis = new Text[3];
        readonly Image[] _vol = new Image[10];

        // 뉴스
        readonly Text[] _nTitle = new Text[5];
        readonly Text[] _nCat = new Text[5];
        readonly Image[] _nChip = new Image[5];
        readonly Text[] _nTime = new Text[5];
        Text _nFeatureTitle, _nFeatureCat, _nFeatureTime;
        Image _nFeatureChip;

        void Start()
        {
            Build();
            Refresh(true);
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null) return;

            if (_canvas != null)
            {
                bool power = gm.Powered; // PC 전원이 꺼져 있거나 정전이면 모니터도 꺼진다
                if (_canvas.enabled != power) _canvas.enabled = power;
                if (!power) return;
            }

            _refresh -= Time.unscaledDeltaTime;
            _pageT += Time.unscaledDeltaTime;
            if (_refresh <= 0f)
            {
                _refresh = 0.5f;
                Refresh(false);
            }
        }

        // ================================================================ build

        void Build()
        {
            if (glass == null)
            {
                var t = transform.Find("Screen");
                glass = t != null ? t : transform;
            }

            // 화면은 로컬 -z(플레이어/방 안쪽)를 향한다. WorldCanvas 의 UI는 캔버스 로컬 -z 쪽에서
            // 읽히므로, 회전 없이(identity) 부착해야 거래 단말기 글자가 좌우 반전되지 않는다.
            _canvas = ScreenKit.WorldCanvas(glass,
                new Vector3(0f, 0f, -0.78f),
                Quaternion.identity, W, H, out var root);

            ScreenKit.Bar(root, 0f, 0f, W, H, Bg);
            ScreenKit.Bar(root, 0f, 0f, W, 20f, Panel);
            ScreenKit.Bar(root, 0f, 20f, W, 1f, Line);
            ScreenKit.Bar(root, 0f, 171f, W, 18f, Panel);
            ScreenKit.Bar(root, 0f, 170f, W, 1f, Line);

            _clock = ScreenKit.Txt(root, 200f, 1f, 132f, 18f, "", 9, UITheme.Dim, TextAnchor.MiddleRight);
            _ticker = ScreenKit.Txt(root, 8f, 172f, 324f, 16f, "", 8, Amber);

            switch (kind)
            {
                case MonitorKind.Market: BuildMarket(root); break;
                case MonitorKind.Terminal: BuildTerminal(root); break;
                default: BuildNews(root); break;
            }
        }

        // ---------------------------------------------------------------- market

        void BuildMarket(RectTransform root)
        {
            ScreenKit.Txt(root, 8f, 1f, 190f, 18f, "MARKET  WATCH", 11, Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            _pageLabel = ScreenKit.Txt(root, 150f, 1f, 46f, 18f, "", 8, UITheme.Dim, TextAnchor.MiddleRight);

            ScreenKit.Txt(root, 8f, 24f, 40f, 16f, "KOSPI", 9, UITheme.Dim);
            _mIndex = ScreenKit.Txt(root, 50f, 22f, 110f, 18f, "2,684.12", 14, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _mIndexChg = ScreenKit.Txt(root, 164f, 25f, 72f, 14f, "", 9, UITheme.Up);

            for (int i = 0; i < _idxBar.Length; i++)
                _idxBar[i] = ScreenKit.Bar(root, "ib" + i, 246f + i * 7f, 26f, 5f, 10f, Accent);

            ScreenKit.Txt(root, 8f, 43f, 80f, 12f, "종목", 8, UITheme.Dim);
            ScreenKit.Txt(root, 98f, 43f, 100f, 12f, "현재가", 8, UITheme.Dim, TextAnchor.MiddleRight);
            ScreenKit.Txt(root, 206f, 43f, 56f, 12f, "등락", 8, UITheme.Dim, TextAnchor.MiddleRight);

            for (int i = 0; i < 6; i++)
            {
                float y = 56f + i * 18f;
                _mRowBg[i] = ScreenKit.Bar(root, "row" + i, 4f, y - 1f, W - 8f, 17f,
                    i % 2 == 0 ? Panel2 : new Color(0f, 0f, 0f, 0f));
                _mName[i] = ScreenKit.Txt(root, "n" + i, 8f, y, 92f, 15f, "", 10, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                _mPrice[i] = ScreenKit.Txt(root, "p" + i, 98f, y, 100f, 15f, "", 10, UITheme.Ink, TextAnchor.MiddleRight);
                _mPct[i] = ScreenKit.Txt(root, "c" + i, 206f, y, 56f, 15f, "", 9, UITheme.Up, TextAnchor.MiddleRight);

                for (int b = 0; b < 6; b++)
                {
                    _mSpark[i, b] = ScreenKit.Bar(root, "s" + i + "_" + b,
                        272f + b * 9f, y + 3f, 5f, 8f, UITheme.Up);
                }
            }
        }

        // -------------------------------------------------------------- terminal

        void BuildTerminal(RectTransform root)
        {
            ScreenKit.Txt(root, 8f, 1f, 250f, 18f, "TRADING  TERMINAL", 11, Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            ScreenKit.Txt(root, 6f, 23f, 120f, 12f, "관심 종목", 8, UITheme.Dim);

            for (int i = 0; i < 5; i++)
            {
                float y = 36f + i * 22f;
                _tRowBg[i] = ScreenKit.Bar(root, "trow" + i, 4f, y - 2f, 124f, 21f,
                    i == 0 ? new Color(0.16f, 0.29f, 0.42f, 0.55f) : new Color(0f, 0f, 0f, 0f));
                _tName[i] = ScreenKit.Txt(root, "tn" + i, 8f, y, 72f, 17f, "", 9, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                _tPrice[i] = ScreenKit.Txt(root, "tp" + i, 78f, y, 46f, 17f, "", 8, UITheme.Dim, TextAnchor.MiddleRight);
            }

            ScreenKit.Bar(root, 132f, 24f, 202f, 142f, Panel2);
            ScreenKit.Bar(root, 132f, 24f, 202f, 1f, Line);

            _tTitle = ScreenKit.Txt(root, 138f, 26f, 150f, 15f, "", 10, Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            _tPriceBig = ScreenKit.Txt(root, 138f, 38f, 190f, 28f, "", 20, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _tChange = ScreenKit.Txt(root, 138f, 66f, 190f, 13f, "", 9, UITheme.Up);

            for (int i = 0; i < 16; i++)
                _chart[i] = ScreenKit.Bar(root, "chart" + i, 138f + i * 12f, 94f, 9f, 8f, UITheme.Up);

            _tQty = ScreenKit.Txt(root, 138f, 132f, 190f, 12f, "", 8, UITheme.Dim);

            ScreenKit.Bar(root, 132f, 146f, 100f, 20f, UITheme.Up);
            _tBtnBuy = ScreenKit.Txt(root, 134f, 147f, 96f, 18f, "매수", 9, UITheme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            ScreenKit.Bar(root, 234f, 146f, 100f, 20f, UITheme.Down);
            _tBtnSell = ScreenKit.Txt(root, 236f, 147f, 96f, 18f, "매도", 9, UITheme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        // ------------------------------------------------------------------ news

        static readonly string[] Fallback =
        {
            "한빛전자, 차세대 반도체 공정 공개",
            "은하반도체 수주잔고 사상 최대",
            "전력 수요 급증, 청솔에너지 강세",
            "바다물류, 물류센터 자동화 투자",
            "봄날뷰티, 신제품 출시에 매출 기대"
        };

        void BuildNews(RectTransform root)
        {
            ScreenKit.Txt(root, 8f, 1f, 200f, 18f, "LIVE  NEWS", 11, UITheme.Down, TextAnchor.MiddleLeft, FontStyle.Bold);
            ScreenKit.Bar(root, 88f, 6f, 7f, 7f, UITheme.Down);

            for (int i = 0; i < 5; i++)
            {
                float y = 26f + i * 27f;
                if (i % 2 == 0) ScreenKit.Bar(root, 4f, y - 1f, W - 8f, 25f, Panel2);
                _nChip[i] = ScreenKit.Bar(root, "chip" + i, 8f, y + 3f, 30f, 13f, Accent);
                _nCat[i] = ScreenKit.Txt(root, "cat" + i, 8f, y + 2f, 30f, 13f, "", 7,
                    UITheme.Hex("#04121E"), TextAnchor.MiddleCenter, FontStyle.Bold);
                _nTitle[i] = ScreenKit.Txt(root, "nt" + i, 44f, y, 240f, 20f, "", 9, UITheme.Ink);
                _nTime[i] = ScreenKit.Txt(root, "ntime" + i, 286f, y, 48f, 20f, "", 8, UITheme.Dim, TextAnchor.MiddleRight);
            }
        }

        // =============================================================== refresh

        void Refresh(bool force)
        {
            var gm = GameManager.I;
            if (gm == null || gm.market == null || gm.market.stocks.Count == 0) return;
            var m = gm.market;

            if (_clock != null) _clock.text = m.day + "일차 · " + m.ClockText();

            switch (kind)
            {
                case MonitorKind.Market: RefreshMarket(gm, force); break;
                case MonitorKind.Terminal: RefreshTerminal(gm, force); break;
                default: RefreshNews(gm); break;
            }
        }

        void RefreshMarket(GameManager gm, bool force)
        {
            var stocks = gm.market.stocks;
            int total = stocks.Count;
            int rows = 6;
            int pages = Mathf.Max(1, Mathf.CeilToInt(total / (float)rows));

            if (!force && _pageT > 6f)
            {
                _pageT = 0f;
                _page = (_page + 1) % pages;
            }
            if (_page >= pages) _page = 0;
            if (_pageLabel != null) _pageLabel.text = (_page + 1) + "/" + pages;

            float avg = 0f;
            int up = 0;
            Stock best = null, worst = null;
            for (int i = 0; i < total; i++)
            {
                var s = stocks[i];
                avg += s.ChangePct;
                if (s.ChangePct > 0f) up++;
                if (best == null || s.ChangePct > best.ChangePct) best = s;
                if (worst == null || s.ChangePct < worst.ChangePct) worst = s;
            }
            avg /= Mathf.Max(1, total);
            float index = 2684.12f * (1f + avg / 100f);

            if (_mIndex != null) _mIndex.text = index.ToString("N2");
            if (_mIndexChg != null)
            {
                _mIndexChg.text = ScreenKit.SignedPct(avg);
                _mIndexChg.color = avg >= 0f ? UITheme.Up : UITheme.Down;
            }

            int start = _page * rows;
            for (int i = 0; i < rows; i++)
            {
                int idx = start + i;
                bool has = idx < total;
                var s = has ? stocks[idx] : null;

                if (_mName[i] != null) _mName[i].text = has ? s.name : "";
                if (_mPrice[i] != null) _mPrice[i].text = has ? ScreenKit.Price(s.price) : "";
                if (_mPct[i] != null)
                {
                    _mPct[i].text = has ? ScreenKit.SignedPct(s.ChangePct) : "";
                    _mPct[i].color = has ? (s.ChangePct >= 0f ? UITheme.Up : UITheme.Down) : UITheme.Dim;
                }
                if (_mRowBg[i] != null && i % 2 != 0)
                    _mRowBg[i].color = new Color(0f, 0f, 0f, 0f);

                if (has) RefreshSpark(i, s);
            }

            if (_ticker != null && best != null && worst != null)
            {
                _ticker.text = "▲ " + ScreenKit.Fit(best.name, 8) + " " + best.ChangePct.ToString("+0.0;-0.0") +
                    "%    ▼ " + ScreenKit.Fit(worst.name, 8) + " " + worst.ChangePct.ToString("+0.0;-0.0") +
                    "%    상승 " + up + "/" + total;
            }
        }

        void RefreshSpark(int row, Stock s)
        {
            int n = 6;
            int have = Mathf.Min(n, s.history.Count);
            float min = float.MaxValue, max = float.MinValue;
            for (int k = 0; k < have; k++)
            {
                float v = s.history[s.history.Count - have + k];
                if (v < min) min = v;
                if (v > max) max = v;
            }
            float span = Mathf.Max(0.0001f, max - min);
            for (int b = 0; b < n; b++)
            {
                var img = _mSpark[row, b];
                if (img == null) continue;
                if (b >= have)
                {
                    img.enabled = false;
                    continue;
                }
                img.enabled = true;
                float v = s.history[s.history.Count - have + b];
                float t = (v - min) / span;
                float h = 3f + t * 10f;
                var rt = img.rectTransform;
                rt.sizeDelta = new Vector2(5f, h);
                rt.anchoredPosition = new Vector2(272f + b * 9f, -(70f + row * 18f - h));
                img.color = s.ChangePct >= 0f ? UITheme.Up : UITheme.Down;
            }
        }

        void RefreshTerminal(GameManager gm, bool force)
        {
            var stocks = gm.market.stocks;
            int total = stocks.Count;
            if (!force && _pageT > 4f)
            {
                _pageT = 0f;
                _sel = (_sel + 1) % total;
            }
            if (_sel >= total) _sel = 0;

            for (int i = 0; i < 5; i++)
            {
                int idx = (_sel + i) % total;
                var s = stocks[idx];
                if (_tName[i] != null) _tName[i].text = ScreenKit.Fit(s.name, 6);
                if (_tPrice[i] != null) _tPrice[i].text = ScreenKit.Price(s.price);
                if (_tRowBg[i] != null)
                    _tRowBg[i].color = i == 0 ? new Color(0.16f, 0.29f, 0.42f, 0.55f) : new Color(0f, 0f, 0f, 0f);
                if (_tName[i] != null) _tName[i].color = i == 0 ? UITheme.Ink : UITheme.Dim;
            }

            var sel = stocks[_sel];
            if (_tTitle != null) _tTitle.text = sel.code + "  " + sel.sector;
            if (_tPriceBig != null) _tPriceBig.text = ScreenKit.Price(sel.price);
            if (_tChange != null)
            {
                _tChange.text = ScreenKit.SignedPct(sel.ChangePct) + "   " + ScreenKit.SignedWon(sel.price - sel.prevClose);
                _tChange.color = sel.ChangePct >= 0f ? UITheme.Up : UITheme.Down;
            }
            if (_tQty != null)
            {
                int q = gm.portfolio != null ? gm.portfolio.Qty(sel.code) : 0;
                _tQty.text = "보유 " + q + "주 · 최대 " + (gm.portfolio != null ? gm.portfolio.MaxBuyable(sel) : 0) + "주";
            }

            RefreshChart(sel);

            if (_ticker != null)
            {
                float totalAssets = gm.portfolio != null ? gm.portfolio.TotalAssets(gm.market) : 0f;
                float pnl = gm.portfolio != null ? gm.portfolio.UnrealizedPnl(gm.market, out _) : 0f;
                _ticker.text = "현금 " + ScreenKit.Won(gm.portfolio != null ? gm.portfolio.cash : 0f) +
                    "   총자산 " + ScreenKit.Won(totalAssets) +
                    "   평가 " + ScreenKit.SignedWon(pnl);
            }
        }

        void RefreshChart(Stock s)
        {
            int n = _chart.Length;
            int have = Mathf.Min(n, s.history.Count);
            float min = float.MaxValue, max = float.MinValue;
            for (int k = 0; k < have; k++)
            {
                float v = s.history[s.history.Count - have + k];
                if (v < min) min = v;
                if (v > max) max = v;
            }
            float span = Mathf.Max(0.0001f, max - min);
            for (int i = 0; i < n; i++)
            {
                var img = _chart[i];
                if (img == null) continue;
                if (i >= have) { img.enabled = false; continue; }
                img.enabled = true;
                float v = s.history[s.history.Count - have + i];
                float t = (v - min) / span;
                float h = 4f + t * 44f;
                var rt = img.rectTransform;
                rt.sizeDelta = new Vector2(9f, h);
                rt.anchoredPosition = new Vector2(138f + i * 12f, -(130f - h));
                bool up = i == 0 || v >= s.history[s.history.Count - have + i - 1];
                img.color = up ? UITheme.Up : UITheme.Down;
            }
        }

        void RefreshNews(GameManager gm)
        {
            var posts = gm.feed != null ? gm.feed.posts : null;
            for (int i = 0; i < 5; i++)
            {
                string title;
                string cat;
                Color color;
                string time;

                if (posts != null && i < posts.Count)
                {
                    var p = posts[i];
                    title = p.flash ? "속보 · " + p.title : p.title;
                    cat = p.CatName;
                    color = p.CatColor;
                    time = p.time;
                }
                else
                {
                    title = Fallback[i % Fallback.Length];
                    cat = "주식";
                    color = UITheme.Blue;
                    time = "--:--";
                }

                if (_nTitle[i] != null) _nTitle[i].text = ScreenKit.Fit(title, 30);
                if (_nCat[i] != null) _nCat[i].text = cat;
                if (_nChip[i] != null) _nChip[i].color = color;
                if (_nTime[i] != null) _nTime[i].text = time;
            }

            if (_ticker != null)
            {
                var top = posts != null && posts.Count > 0 ? posts[0] : null;
                _ticker.text = top != null
                    ? "속보 · " + ScreenKit.Fit(top.title, 46)
                    : "속보 · 오늘의 시장 뉴스를 기다리는 중";
            }
        }

    }
}
