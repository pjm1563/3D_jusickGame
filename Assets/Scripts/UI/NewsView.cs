using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StockHouse
{
    /// <summary>오른쪽 모니터: 뉴스/기사 목록 + 기사 상세(키워드·예상 주가 영향).</summary>
    public class NewsView
    {
        public GameObject Root { get; private set; }

        NewsFeed _feed;
        MarketSimulator _market;

        readonly List<NewsPost> _filtered = new List<NewsPost>();
        NewsPost _selected;

        int _filter;      // -1 전체, 0 주식, 1 생활, 2 사건, 3 날씨
        int _page;
        const int PerPage = 7;

        Image[] _filterBg;
        static readonly string[] FilterNames = { "전체", "주식", "생활", "사건", "날씨" };

        // 목록
        Image[] _rowBg;
        Text[] _rowCat, _rowTitle, _rowTime;
        Image[] _rowDot, _rowCatBg;
        Text _pageLabel;
        Button _prevBtn, _nextBtn;

        // 상세
        Image _dCatBg;
        Text _dCat, _dFlash, _dTitle, _dMeta, _dBody;
        Text[] _tagText;
        Image[] _tagBg;
        Text _impactCap, _impactValue, _impactStock, _impactNote;
        Image _impactBg;

        float _refresh;

        public NewsView(RectTransform parent)
        {
            Root = UITheme.Fill(parent, "NewsView").gameObject;
            var rt = (RectTransform)Root.transform;
            Build(rt);
        }

        // ------------------------------------------------------------------ build

        void Build(RectTransform rt)
        {
            // 필터
            _filterBg = new Image[FilterNames.Length];
            for (int i = 0; i < FilterNames.Length; i++)
            {
                int f = i - 1;
                var b = UITheme.PixelButton(rt, "f" + i, FilterNames[i], "buttons/btn_neutral_normal",
                    24f + i * 112f, 6f, 104f, 34f, 13, () => SetFilter(f));
                _filterBg[i] = b.targetGraphic as Image;
            }

            // 목록 패널
            var list = UITheme.Rect(rt, "ListPanel", 24f, 50f, 392f, 588f);
            Panel(list, "panels/panel_inset", new Color(1f, 1f, 1f, 0.92f));

            _rowBg = new Image[PerPage];
            _rowCatBg = new Image[PerPage];
            _rowCat = new Text[PerPage];
            _rowTitle = new Text[PerPage];
            _rowTime = new Text[PerPage];
            _rowDot = new Image[PerPage];

            for (int i = 0; i < PerPage; i++)
            {
                int idx = i;
                var row = UITheme.Rect(list, "row" + i, 6f, 6f + i * 74f, 380f, 70f);
                _rowBg[i] = Panel(row, "panels/panel_inset", new Color(1f, 1f, 1f, 0.9f));
                _rowBg[i].raycastTarget = true;

                var btn = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = _rowBg[i];
                btn.onClick.AddListener(() => ClickRow(idx));

                _rowCatBg[i] = tiny(row, 8f, 8f, 62f, 18f, UITheme.Blue);
                _rowCat[i] = UITheme.Label(UITheme.Fill(_rowCatBg[i].rectTransform, "t"), "", 10, new Color(0.04f, 0.07f, 0.10f), TextAnchor.MiddleCenter, FontStyle.Bold);

                _rowTitle[i] = UITheme.LabelWrap(UITheme.Rect(row, "title", 8f, 28f, 356f, 38f), "", 13, UITheme.Ink, TextAnchor.UpperLeft, FontStyle.Bold, 1.05f);
                _rowTime[i] = UITheme.Label(UITheme.Rect(row, "time", 268f, 50f, 104f, 16f), "", 10, UITheme.Dim, TextAnchor.MiddleRight);

                _rowDot[i] = tiny(row, 364f, 8f, 8f, 8f, UITheme.Gold);
            }

            // 페이지
            _prevBtn = UITheme.PixelButton(list, "prev", "<", "buttons/btn_neutral_normal", 8f, 548f, 34f, 30f, 16, () => SetPage(_page - 1));
            _nextBtn = UITheme.PixelButton(list, "next", ">", "buttons/btn_neutral_normal", 350f, 548f, 34f, 30f, 16, () => SetPage(_page + 1));
            _pageLabel = UITheme.Label(UITheme.Rect(list, "page", 48f, 548f, 296f, 30f), "1 / 1", 12, UITheme.Dim, TextAnchor.MiddleCenter);

            // 상세 패널
            var detail = UITheme.Rect(rt, "DetailPanel", 432f, 6f, 784f, 632f);
            Panel(detail, "panels/panel_inset", new Color(1f, 1f, 1f, 0.94f));

            _dCatBg = tiny(detail, 16f, 14f, 92f, 26f, UITheme.Blue);
            _dCat = UITheme.Label(UITheme.Fill(_dCatBg.rectTransform, "t"), "", 12, new Color(0.04f, 0.07f, 0.10f), TextAnchor.MiddleCenter, FontStyle.Bold);
            _dFlash = UITheme.Label(UITheme.Rect(detail, "flash", 116f, 14f, 240f, 26f), "", 12, UITheme.Down, TextAnchor.MiddleLeft, FontStyle.Bold);

            _dTitle = UITheme.LabelWrap(UITheme.Rect(detail, "title", 16f, 48f, 752f, 76f), "기사를 선택하세요", 23, UITheme.Ink, TextAnchor.UpperLeft, FontStyle.Bold, 1.08f);
            _dMeta = UITheme.Label(UITheme.Rect(detail, "meta", 16f, 126f, 752f, 20f), "", 11, UITheme.Dim);

            // 태그 칩 4개
            _tagBg = new Image[4];
            _tagText = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                _tagBg[i] = tiny(detail, 16f + i * 128f, 154f, 118f, 26f, UITheme.Hex("#25313F"));
                _tagText[i] = UITheme.Label(UITheme.Fill(_tagBg[i].rectTransform, "t"), "", 11, UITheme.Ink, TextAnchor.MiddleCenter);
            }

            var line = UITheme.Rect(detail, "line", 16f, 194f, 752f, 1f);
            var lineImg = line.gameObject.AddComponent<Image>();
            lineImg.color = new Color(1f, 1f, 1f, 0.10f);
            lineImg.raycastTarget = false;

            _dBody = UITheme.LabelWrap(UITheme.Rect(detail, "body", 16f, 204f, 752f, 276f), "", 15, UITheme.Ink, TextAnchor.UpperLeft, FontStyle.Normal, 1.22f);

            // 영향 카드
            var imp = UITheme.Rect(detail, "Impact", 16f, 494f, 752f, 120f);
            _impactBg = Panel(imp, "panels/panel_inset", new Color(1f, 1f, 1f, 0.95f));

            _impactCap = UITheme.Label(UITheme.Rect(imp, "cap", 16f, 12f, 300f, 20f), "예상 주가 영향", 12, UITheme.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            _impactValue = UITheme.Label(UITheme.Rect(imp, "v", 500f, 8f, 236f, 44f), "-", 32, UITheme.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            _impactStock = UITheme.Label(UITheme.Rect(imp, "s", 16f, 40f, 460f, 26f), "", 15, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _impactNote = UITheme.Label(UITheme.Rect(imp, "n", 16f, 72f, 700f, 34f), "", 11, UITheme.Dim, TextAnchor.UpperLeft);
        }

        static Image tiny(RectTransform parent, float x, float y, float w, float h, Color c)
        {
            var rt = UITheme.Rect(parent, "chip", x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            return img;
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

        // ------------------------------------------------------------------ data

        public void Open(NewsFeed feed)
        {
            _feed = feed;
            _market = GameManager.I != null ? GameManager.I.market : null;
            _page = 0;
            if (_selected == null && _feed != null && _feed.posts.Count > 0) _selected = _feed.posts[0];
            if (_selected != null && _feed != null) _feed.MarkRead(_selected);
            RefreshList();
            ShowDetail(_selected);
            UpdateFilterColors();
        }

        public void Tick()
        {
            if (!Root.activeInHierarchy) return;
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.3f;
            var gm = GameManager.I;
            _market = gm != null ? gm.market : null;
            RefreshList();
            if (_selected != null) UpdateImpact();
        }

        void SetFilter(int f)
        {
            _filter = f;
            _page = 0;
            UpdateFilterColors();
            RefreshList();
            if (_filtered.Count > 0) Select(_filtered[0]);
        }

        void UpdateFilterColors()
        {
            if (_filterBg == null) return;
            for (int i = 0; i < _filterBg.Length; i++)
            {
                if (_filterBg[i] == null) continue;
                bool on = (i - 1) == _filter;
                _filterBg[i].color = on ? UITheme.Hex("#5CB8FF") : Color.white;
            }
        }

        void SetPage(int p)
        {
            int pages = Mathf.Max(1, Mathf.CeilToInt(_filtered.Count / (float)PerPage));
            _page = Mathf.Clamp(p, 0, pages - 1);
            RefreshList();
            if (_filtered.Count > 0) Select(_filtered[Mathf.Min(_page * PerPage, _filtered.Count - 1)]);
        }

        bool Matches(NewsPost p)
        {
            if (p == null) return false;
            if (_filter < 0) return true;
            return (int)p.cat == _filter;
        }

        void RefreshList()
        {
            if (_feed == null) return;

            _filtered.Clear();
            for (int i = 0; i < _feed.posts.Count; i++)
                if (Matches(_feed.posts[i])) _filtered.Add(_feed.posts[i]);

            int pages = Mathf.Max(1, Mathf.CeilToInt(_filtered.Count / (float)PerPage));
            _page = Mathf.Clamp(_page, 0, pages - 1);
            _pageLabel.text = (_page + 1) + " / " + pages;

            if (_prevBtn != null) _prevBtn.interactable = _page > 0;
            if (_nextBtn != null) _nextBtn.interactable = _page < pages - 1;

            for (int i = 0; i < PerPage; i++)
            {
                int fi = _page * PerPage + i;
                bool has = fi < _filtered.Count;
                var p = has ? _filtered[fi] : null;

                _rowBg[i].gameObject.SetActive(has);
                if (!has) continue;

                bool sel = p == _selected;
                _rowBg[i].color = sel ? new Color(0.24f, 0.38f, 0.54f, 0.98f) : new Color(1f, 1f, 1f, 0.9f);
                _rowCatBg[i].color = p.CatColor;
                _rowCat[i].text = p.CatName;
                _rowTitle[i].text = p.title;
                _rowTime[i].text = p.day + "일차 " + p.time;
                _rowDot[i].enabled = !p.read;
            }
        }

        void ClickRow(int i)
        {
            int fi = _page * PerPage + i;
            if (fi < 0 || fi >= _filtered.Count) return;
            Select(_filtered[fi]);
        }

        void Select(NewsPost p)
        {
            if (p == null) return;
            _selected = p;
            if (_feed != null) _feed.MarkRead(p);
            ShowDetail(p);
            RefreshList();
        }

        void ShowDetail(NewsPost p)
        {
            if (p == null)
            {
                _dTitle.text = "표시할 기사가 없습니다.";
                _dBody.text = "";
                _dMeta.text = "";
                _dFlash.text = "";
                _impactValue.text = "-";
                _impactStock.text = "";
                _impactNote.text = "";
                for (int i = 0; i < _tagBg.Length; i++) _tagBg[i].gameObject.SetActive(false);
                return;
            }

            _dCatBg.color = p.CatColor;
            _dCat.text = p.CatName;
            _dFlash.text = p.flash ? "[속보] 시장 급변" : "";
            _dTitle.text = p.title;
            _dMeta.text = p.day + "일차 " + p.time + "  ·  " + (p.flash ? "속보" : "일반 기사") +
                (!string.IsNullOrEmpty(p.code) ? "  ·  " + p.code : "");

            for (int i = 0; i < _tagBg.Length; i++)
            {
                bool has = i < p.tags.Count;
                _tagBg[i].gameObject.SetActive(has);
                if (has) _tagText[i].text = p.tags[i];
            }

            _dBody.text = p.body;
            UpdateImpact();
        }

        void UpdateImpact()
        {
            var p = _selected;
            if (p == null) return;

            if (string.IsNullOrEmpty(p.code))
            {
                _impactCap.text = "시장 영향";
                _impactValue.text = "전반";
                _impactValue.color = UITheme.Gold;
                _impactStock.text = "특정 종목보다 시장 전체 분위기에 영향을 줍니다.";
                _impactNote.text = "생활·사건·날씨 뉴스는 재미 요소이며, 일부만 종목에 반영됩니다.";
                _impactBg.color = new Color(1f, 1f, 1f, 0.95f);
                return;
            }

            var s = _market != null ? _market.Get(p.code) : null;
            _impactCap.text = "예상 주가 영향 (기사 발행 시 반영)";
            _impactValue.text = p.ImpactText;
            _impactValue.color = p.impact >= 0f ? UITheme.Up : UITheme.Down;

            if (s != null)
            {
                _impactStock.text = s.name + " (" + s.code + ")  ·  현재 ₩" + Mathf.RoundToInt(s.price).ToString("N0") +
                    "  ·  " + (s.ChangePct >= 0f ? "+" : "") + s.ChangePct.ToString("0.00") + "%";
                _impactStock.color = s.ChangePct >= 0f ? UITheme.Up : UITheme.Down;
            }
            else
            {
                _impactStock.text = p.stockName + " (" + p.code + ")";
            }

            _impactNote.text = "제목의 키워드 조합이 실제 시세에 반영됩니다. 급변동 기사일수록 폭이 큽니다. " +
                "거래는 가운데 모니터에서 하세요.";
            _impactBg.color = new Color(1f, 1f, 1f, 0.95f);
        }
    }
}
