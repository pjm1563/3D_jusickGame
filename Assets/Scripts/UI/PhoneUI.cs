using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace StockHouse
{
    /// <summary>
    /// GTA 스타일 스마트폰 (F 키 또는 책상 위 스마트폰 E).
    /// 화면 오른쪽에 휴대폰이 슬라이드로 나타나고, 홈 화면의 앱 아이콘으로 실행한다.
    /// 앱: 배달 · 세금/청구서 · 전화(통화) · 문자(SMS) · 도박(운명의 동전) · 강화(증강 관리)
    /// </summary>
    public class PhoneUI : MonoBehaviour
    {
        public enum App { Home = 0, Delivery = 1, Bills = 2, Calls = 3, Messages = 4, Gamble = 5, Augment = 6 }

        public bool IsOpen { get; private set; }
        /// <summary>하위 호환용 탭 번호: 0 홈/배달, 1 청구서, 2 도박, 3 강화, 4 전화, 5 문자.</summary>
        public int Tab { get; private set; }
        public App CurrentApp => _app;

        Canvas _canvas;
        GameObject _root;
        RectTransform _frameRt;
        Text _statusLeft, _statusRight, _appTitle, _cash;
        Button _homeBtn;
        Button _closeBtn;

        App _app = App.Home;
        readonly GameObject[] _appRoots = new GameObject[7];
        float _slideT = 1f;

        // ---------------- home (app grid)
        readonly Text[] _tileBadge = new Text[6];
        Text _homeSummary;

        // ---------------- delivery
        Image _hungerFill;
        RectTransform _hungerFillRt;
        Text _hungerText, _ateText, _menuText, _deliveryCost, _deliveryLabel, _pcText, _stageText, _nextText, _homeMsg;
        Button _deliveryBtn;

        // ---------------- bills
        Text _bStatus, _bIssue, _bElecNote, _bTotal, _bMsg, _bHist, _payLabel;
        readonly Text[] _bName = new Text[5];
        readonly Text[] _bVal = new Text[5];
        Button _payBtn;
        static readonly string[] BillItemNames = { "월세", "전기세", "식비", "카드값", "보험료" };

        // ---------------- calls
        GameObject _callList, _callView;
        readonly Button[] _contactBtns = new Button[PhoneService.ContactCount];
        readonly Text[] _contactMeta = new Text[PhoneService.ContactCount];
        Text _cvGlyph, _cvName, _cvStatus, _cvText, _cvActionLabel;
        Button _cvActionBtn, _callEndBtn;
        int _callId = -1;
        int _callState;            // 0 없음, 1 연결 중, 2 통화 중
        float _callT;
        CallResult _callRes;

        // ---------------- messages
        readonly GameObject[] _msgCards = new GameObject[6];
        readonly Text[] _msgGlyph = new Text[6];
        readonly Text[] _msgSender = new Text[6];
        readonly Text[] _msgDay = new Text[6];
        readonly Text[] _msgBody = new Text[6];
        Text _msgEmpty;

        // ---------------- gambling
        Text _gPayout, _gBetText, _gCoin, _gResult, _gStats, _gHist;
        Button _flipFront, _flipBack;
        readonly Image[] _chipImgs = new Image[5];
        readonly Button[] _chipBtns = new Button[5];
        static readonly float[] ChipValues = { 100_000f, 500_000f, 1_000_000f, 5_000_000f, -1f };
        static readonly string[] ChipNames = { "10만", "50만", "100만", "500만", "전액" };
        float _bet = 100_000f;
        bool _flipping;
        float _flipT, _flipTick;
        int _flipPick;
        bool _coinAlt;

        // ---------------- augment
        Text _aSlots, _aNext, _aInfo;
        readonly GameObject[] _aRows = new GameObject[7];
        readonly Text[] _aNames = new Text[7];
        readonly Text[] _aDescs = new Text[7];

        float _refresh;

        void Awake()
        {
            Build();
            _root.SetActive(false);
        }

        // ================================================================ build

        static readonly Vector2 FrameHome = new Vector2(560f, 0f);
        static readonly Vector2 FrameOffscreen = new Vector2(1080f, 0f);

        static RectTransform CenterRect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = UITheme.Rect(parent, name, 0f, 0f, w, h);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            return rt;
        }

        static Image Card(Transform parent, string name, float x, float y, float w, float h, string sprite = "panels/panel_inset")
        {
            var rt = UITheme.Rect(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            var sp = UITheme.Pic(sprite, 6f);
            if (sp != null) { img.sprite = sp; img.type = Image.Type.Sliced; }
            img.raycastTarget = false;
            return img;
        }

        static Button MakeTileButton(RectTransform rt, Image img, System.Action onClick)
        {
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.84f, 0.91f, 1f, 1f);
            colors.pressedColor = new Color(0.70f, 0.79f, 0.93f, 1f);
            colors.fadeDuration = 0.06f;
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        static Text BtnLabel(Button b) => b != null ? b.GetComponentInChildren<Text>() : null;

        static string AppTitle(App a)
        {
            switch (a)
            {
                case App.Delivery: return "배달";
                case App.Bills: return "세금 · 청구서";
                case App.Calls: return "전화";
                case App.Messages: return "문자";
                case App.Gamble: return "도박";
                case App.Augment: return "강화";
                default: return "STOCK PHONE";
            }
        }

        static int LegacyTab(App a)
        {
            switch (a)
            {
                case App.Bills: return 1;
                case App.Gamble: return 2;
                case App.Augment: return 3;
                case App.Calls: return 4;
                case App.Messages: return 5;
                default: return 0;
            }
        }

        static Color ContactAccent(int id)
        {
            switch (id)
            {
                case PhoneService.C_Tax: return UITheme.Up;
                case PhoneService.C_Delivery: return UITheme.Gold;
                case PhoneService.C_Mom: return UITheme.Down;
                case PhoneService.C_Brokerage: return UITheme.Blue;
                default: return UITheme.Gold;
            }
        }

        void Build()
        {
            var canvasGo = new GameObject("PhoneCanvas");
            canvasGo.transform.SetParent(transform, false);
            UITheme.AddCanvas(canvasGo, 30);
            _canvas = canvasGo.GetComponent<Canvas>();
            _root = UITheme.Fill(canvasGo.transform, "PhoneRoot").gameObject;

            // GTA처럼 화면 전체를 어둡게 하지 않고, 폰 뒤로 클릭이 새지 않도록 투명 차단막만 둔다.
            var blocker = UITheme.Fill(_root.transform, "Blocker").gameObject.AddComponent<Image>();
            blocker.color = new Color(0f, 0f, 0f, 0f);
            blocker.raycastTarget = true;

            // ---- 기기 프레임 (화면 오른쪽)
            _frameRt = CenterRect(_root.transform, "Phone", FrameHome.x, FrameHome.y, 440f, 850f);
            var frame = _frameRt;
            var frameImg = frame.gameObject.AddComponent<Image>();
            var fsp = UITheme.Pic("panels/panel_dark", 6f);
            if (fsp != null) { frameImg.sprite = fsp; frameImg.type = Image.Type.Sliced; }
            frameImg.color = new Color(0.86f, 0.92f, 1f, 0.985f);
            frameImg.raycastTarget = true;

            // 스피커(노치)
            var notch = UITheme.Rect(frame, "notch", 165f, 7f, 110f, 6f);
            var nImg = notch.gameObject.AddComponent<Image>();
            nImg.color = new Color(0f, 0f, 0f, 0.72f);
            nImg.raycastTarget = false;

            // 상태바: 일차/시계 · 배터리/신호
            _statusLeft = UITheme.Label(UITheme.Rect(frame, "statusL", 20f, 16f, 240f, 18f), "", 11, UITheme.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            _statusRight = UITheme.Label(UITheme.Rect(frame, "statusR", 240f, 16f, 182f, 18f), "", 11, UITheme.Gold, TextAnchor.MiddleRight, FontStyle.Bold);

            // 헤더: 앱 제목 + 현금/자산 + 닫기
            _appTitle = UITheme.Label(UITheme.Rect(frame, "title", 20f, 38f, 300f, 26f), "STOCK PHONE", 17, UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            _closeBtn = UITheme.PixelButton(frame, "close", "✕", "buttons/btn_neutral_normal", 386f, 34f, 34f, 34f, 15,
                () => { if (GameManager.I != null) GameManager.I.ClosePhone(); else Close(); });
            _cash = UITheme.Label(UITheme.Rect(frame, "cash", 20f, 64f, 400f, 22f), "", 14, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            var topLine = UITheme.Rect(frame, "line1", 0f, 92f, 440f, 1f);
            topLine.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.10f);

            // ---- 콘텐츠 영역
            var content = UITheme.Rect(frame, "Content", 20f, 98f, 400f, 620f);

            BuildHomeApp(content);
            BuildDelivery(content);
            BuildBills(content);
            BuildCalls(content);
            BuildMessages(content);
            BuildGambling(content);
            BuildAugment(content);

            // ---- 독(홈 버튼) + 안내
            _homeBtn = UITheme.PixelButton(frame, "homeDock", "◀  홈", "buttons/btn_neutral_normal", 20f, 726f, 400f, 52f, 17,
                () => OpenApp(App.Home));
            UITheme.Label(UITheme.Rect(frame, "foot", 0f, 782f, 440f, 18f),
                "F / ESC 닫기  ·  홈으로 가려면 ◀ 홈", 11, UITheme.Dim, TextAnchor.MiddleCenter);
            UITheme.LabelWrap(UITheme.Rect(frame, "foot2", 26f, 802f, 388f, 40f),
                "세금은 기한 내 납부! 기한을 넘기면 다음 날 세금 징수원이 방문해\n연체 횟수별 5% → 8% → 10% → 15% 연체료를 붙여 징수합니다.",
                10, UITheme.Dim, TextAnchor.UpperCenter, FontStyle.Normal, 1.15f);
        }

        // ---------------------------------------------------------------- home (app grid)

        Button BuildTile(Transform parent, int idx, float x, float y, string glyph, Color accent, string title, string sub, System.Action onClick)
        {
            var rt = UITheme.Rect(parent, "tile" + idx, x, y, 194f, 150f);
            var img = rt.gameObject.AddComponent<Image>();
            var sp = UITheme.Pic("panels/panel_inset", 6f);
            if (sp != null) { img.sprite = sp; img.type = Image.Type.Sliced; }
            img.color = Color.white;
            var btn = MakeTileButton(rt, img, onClick);

            var strip = UITheme.Rect(rt, "strip", 0f, 14f, 5f, 122f);
            var si = strip.gameObject.AddComponent<Image>();
            si.color = accent;
            si.raycastTarget = false;

            UITheme.Label(UITheme.Rect(rt, "glyph", 0f, 12f, 194f, 62f), glyph, 46, accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            UITheme.Label(UITheme.Rect(rt, "name", 8f, 78f, 178f, 26f), title, 17, UITheme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            UITheme.Label(UITheme.Rect(rt, "sub", 8f, 106f, 178f, 20f), sub, 11, UITheme.Dim, TextAnchor.MiddleCenter);
            _tileBadge[idx] = UITheme.Label(UITheme.Rect(rt, "badge", 86f, 8f, 98f, 18f), "", 11, UITheme.Down, TextAnchor.MiddleRight, FontStyle.Bold);
            return btn;
        }

        void BuildHomeApp(Transform content)
        {
            var root = UITheme.Rect(content, "Home", 0f, 0f, 400f, 620f);
            _appRoots[(int)App.Home] = root.gameObject;

            UITheme.Label(UITheme.Rect(root, "hi", 2f, 0f, 396f, 26f), "무엇을 할까?", 18, UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UITheme.Label(UITheme.Rect(root, "hiSub", 2f, 27f, 396f, 20f), "아이콘을 눌러 앱을 실행하세요", 12, UITheme.Dim, TextAnchor.MiddleLeft);

            float[] xs = { 0f, 206f };
            float[] ys = { 56f, 216f, 376f };
            int k = 0;
            BuildTile(root, k, xs[k % 2], ys[k / 2], "♨", UITheme.Gold, "배달", "배고픔 회복 · 하루 1회", () => OpenApp(App.Delivery)); k++;
            BuildTile(root, k, xs[k % 2], ys[k / 2], "₩", UITheme.Up, "세금·청구서", "월세·공과금 납부", () => OpenApp(App.Bills)); k++;
            BuildTile(root, k, xs[k % 2], ys[k / 2], "☎", UITheme.Blue, "전화", "세무서·배달·증권·브로커", () => OpenApp(App.Calls)); k++;
            BuildTile(root, k, xs[k % 2], ys[k / 2], "✉", UITheme.Blue, "문자", "청구·연체·생활 소식", () => OpenApp(App.Messages)); k++;
            BuildTile(root, k, xs[k % 2], ys[k / 2], "♠", UITheme.Down, "도박", "운명의 동전", () => OpenApp(App.Gamble)); k++;
            BuildTile(root, k, xs[k % 2], ys[k / 2], "✦", UITheme.Gold, "강화", "장착 강화 관리", () => OpenApp(App.Augment)); k++;

            var sum = Card(root, "summary", 0f, 540f, 400f, 78f);
            _homeSummary = UITheme.LabelWrap(UITheme.Rect(sum.transform, "t", 14f, 8f, 372f, 64f), "", 12, UITheme.Ink, TextAnchor.UpperLeft, FontStyle.Normal, 1.25f);
        }

        // ---------------------------------------------------------------- delivery

        void BuildDelivery(Transform content)
        {
            var root = UITheme.Rect(content, "Delivery", 0f, 0f, 400f, 620f);
            _appRoots[(int)App.Delivery] = root.gameObject;

            var c1 = Card(root, "mealCard", 0f, 0f, 400f, 250f);
            UITheme.Label(UITheme.Rect(c1.transform, "cap", 16f, 10f, 300f, 22f), "오늘의 식사", 14, UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            _hungerText = UITheme.Label(UITheme.Rect(c1.transform, "hunger", 16f, 36f, 240f, 30f), "배고픔 100%", 22, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _ateText = UITheme.Label(UITheme.Rect(c1.transform, "ate", 230f, 42f, 154f, 22f), "", 13, UITheme.Gold, TextAnchor.MiddleRight, FontStyle.Bold);

            var barBg = Card(c1.transform, "barBg", 16f, 74f, 368f, 14f, "");
            barBg.color = new Color(0f, 0f, 0f, 0.5f);
            _hungerFill = Card(c1.transform, "barFill", 16f, 74f, 368f, 14f, "");
            _hungerFillRt = _hungerFill.rectTransform;
            _hungerFill.color = UITheme.Up;

            _menuText = UITheme.Label(UITheme.Rect(c1.transform, "menu", 16f, 100f, 368f, 22f), "", 13, UITheme.Dim);
            _deliveryCost = UITheme.Label(UITheme.Rect(c1.transform, "cost", 16f, 126f, 368f, 22f), "", 14, UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);

            _deliveryBtn = UITheme.PixelButton(c1.transform, "order", "배달 주문하기", "buttons/btn_buy_normal", 16f, 160f, 368f, 56f, 20, OnOrderDelivery,
                "buttons/btn_buy_hover", "buttons/btn_buy_pressed");
            _deliveryLabel = BtnLabel(_deliveryBtn);
            _homeMsg = UITheme.Label(UITheme.Rect(c1.transform, "msg", 16f, 222f, 368f, 20f), "", 12, UITheme.Dim, TextAnchor.MiddleLeft);

            var c2 = Card(root, "pcCard", 0f, 262f, 400f, 160f);
            UITheme.Label(UITheme.Rect(c2.transform, "cap", 16f, 10f, 300f, 22f), "PC · 전기세", 14, UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            _pcText = UITheme.LabelWrap(UITheme.Rect(c2.transform, "pc", 16f, 36f, 368f, 52f), "", 14, UITheme.Ink, TextAnchor.UpperLeft, FontStyle.Normal, 1.2f);
            UITheme.LabelWrap(UITheme.Rect(c2.transform, "note", 16f, 94f, 368f, 56f),
                "PC를 켜둔 시간만큼 전기세가 늘어납니다. 책상 옆 PC 본체(PCTower)를 E로 끄면 모니터·거래 단말기·뉴스 알림이 꺼지고 전기세가 절약됩니다.",
                11, UITheme.Dim, TextAnchor.UpperLeft, FontStyle.Normal, 1.15f);

            var c3 = Card(root, "infoCard", 0f, 430f, 400f, 172f);
            UITheme.Label(UITheme.Rect(c3.transform, "cap", 16f, 10f, 300f, 22f), "생활 정보", 14, UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            _stageText = UITheme.Label(UITheme.Rect(c3.transform, "stage", 16f, 38f, 368f, 22f), "", 14, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _nextText = UITheme.LabelWrap(UITheme.Rect(c3.transform, "next", 16f, 66f, 368f, 44f), "", 13, UITheme.Dim, TextAnchor.UpperLeft, FontStyle.Normal, 1.2f);
            UITheme.LabelWrap(UITheme.Rect(c3.transform, "note", 16f, 114f, 368f, 52f),
                "청구서는 20일마다 월세·전기세·식비·카드값·보험료로 발행됩니다. 기한을 넘기면 다음 날 세금 징수원이 찾아와 연체료를 붙여 징수합니다!",
                11, UITheme.Dim, TextAnchor.UpperLeft, FontStyle.Normal, 1.15f);
        }

        void OnOrderDelivery()
        {
            var gm = GameManager.I;
            if (gm == null || gm.life == null) return;
            bool wasAte = gm.life.ateToday;
            float cost = gm.life.DeliveryCost;
            bool ok = gm.life.OrderDelivery();
            if (_homeMsg != null)
            {
                if (ok) { _homeMsg.text = "배달 도착! 배고픔을 가득 채웠다 (" + HUDController.Money(cost) + ")"; _homeMsg.color = UITheme.Up; }
                else if (wasAte) { _homeMsg.text = "오늘은 이미 식사했다. 내일 또 주문하자."; _homeMsg.color = UITheme.Gold; }
                else { _homeMsg.text = "현금이 부족해 주문하지 못했다. (필요 " + HUDController.Money(cost) + ")"; _homeMsg.color = UITheme.Down; }
            }
            RefreshNow();
        }

        // ---------------------------------------------------------------- bills (세금 · 청구서)

        void BuildBills(Transform content)
        {
            var root = UITheme.Rect(content, "Bills", 0f, 0f, 400f, 620f);
            _appRoots[(int)App.Bills] = root.gameObject;

            var c0 = Card(root, "statusCard", 0f, 0f, 400f, 96f);
            _bStatus = UITheme.Label(UITheme.Rect(c0.transform, "status", 16f, 10f, 368f, 32f), "", 21, UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            _bIssue = UITheme.LabelWrap(UITheme.Rect(c0.transform, "issue", 16f, 44f, 368f, 46f), "", 12, UITheme.Dim, TextAnchor.UpperLeft, FontStyle.Normal, 1.15f);

            var c1 = Card(root, "itemsCard", 0f, 104f, 400f, 288f);
            for (int i = 0; i < 5; i++)
            {
                _bName[i] = UITheme.Label(UITheme.Rect(c1.transform, "bn" + i, 18f, 16f + i * 36f, 160f, 26f), BillItemNames[i], 15, UITheme.Dim, TextAnchor.MiddleLeft);
                _bVal[i] = UITheme.Label(UITheme.Rect(c1.transform, "bv" + i, 180f, 16f + i * 36f, 202f, 26f), "-", 16, UITheme.Ink, TextAnchor.MiddleRight, FontStyle.Bold);
            }
            var line = UITheme.Rect(c1.transform, "line", 16f, 202f, 368f, 1f);
            line.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
            UITheme.Label(UITheme.Rect(c1.transform, "totCap", 18f, 212f, 140f, 30f), "합계", 17, UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            _bTotal = UITheme.Label(UITheme.Rect(c1.transform, "total", 130f, 210f, 252f, 34f), "-", 22, UITheme.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            _bElecNote = UITheme.Label(UITheme.Rect(c1.transform, "elecNote", 18f, 256f, 364f, 20f), "", 11, UITheme.Dim);

            _payBtn = UITheme.PixelButton(root, "pay", "전액 납부", "buttons/btn_buy_normal", 0f, 402f, 400f, 60f, 22, OnPayBill,
                "buttons/btn_buy_hover", "buttons/btn_buy_pressed");
            _payLabel = BtnLabel(_payBtn);
            _bMsg = UITheme.Label(UITheme.Rect(root, "msg", 0f, 470f, 400f, 22f), "", 13, UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);

            var c2 = Card(root, "histCard", 0f, 500f, 400f, 100f);
            UITheme.Label(UITheme.Rect(c2.transform, "cap", 14f, 8f, 300f, 20f), "최근 청구 · 연체 이력", 12, UITheme.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            _bHist = UITheme.LabelWrap(UITheme.Rect(c2.transform, "hist", 14f, 30f, 372f, 64f), "", 12, UITheme.Ink, TextAnchor.UpperLeft, FontStyle.Normal, 1.2f);
        }

        void OnPayBill()
        {
            var gm = GameManager.I;
            if (gm == null || gm.life == null) return;
            var b = gm.life.UnpaidBill;
            if (b == null)
            {
                _bMsg.text = "납부할 청구서가 없습니다."; _bMsg.color = UITheme.Dim;
            }
            else if (gm.portfolio != null && gm.portfolio.cash + 0.01f < b.AmountDue)
            {
                _bMsg.text = "현금 부족! 필요 " + HUDController.Money(b.AmountDue) + " · 보유 " + HUDController.Money(gm.portfolio.cash);
                _bMsg.color = UITheme.Down;
                gm.Toast("현금이 부족해 청구서를 낼 수 없다.");
            }
            else
            {
                float amount = b.AmountDue;
                bool late = b.penalty > 0f;
                bool ok = gm.life.PayCurrentBill();
                _bMsg.text = ok ? (late ? "연체료 포함 납부 완료! " : "납부 완료! ") + HUDController.Money(amount) + " 결제" : "납부에 실패했습니다.";
                _bMsg.color = ok ? UITheme.Up : UITheme.Down;
            }
            RefreshNow();
        }

        // ---------------------------------------------------------------- calls (전화)

        void BuildCalls(Transform content)
        {
            var root = UITheme.Rect(content, "Calls", 0f, 0f, 400f, 620f);
            _appRoots[(int)App.Calls] = root.gameObject;

            // --- 연락처 목록
            _callList = UITheme.Rect(root, "CallList", 0f, 0f, 400f, 620f).gameObject;
            for (int i = 0; i < PhoneService.ContactCount; i++)
            {
                int idx = i;
                var rt = UITheme.Rect(_callList.transform, "contact" + i, 0f, i * 100f, 400f, 92f);
                var img = rt.gameObject.AddComponent<Image>();
                var sp = UITheme.Pic("panels/panel_inset", 6f);
                if (sp != null) { img.sprite = sp; img.type = Image.Type.Sliced; }
                img.color = Color.white;
                var btn = MakeTileButton(rt, img, () => OnContact(idx));
                _contactBtns[i] = btn;

                Color accent = ContactAccent(i);
                UITheme.Label(UITheme.Rect(rt, "glyph", 8f, 14f, 58f, 60f), PhoneService.ContactGlyphs[i], 34, accent, TextAnchor.MiddleCenter, FontStyle.Bold);
                UITheme.Label(UITheme.Rect(rt, "name", 72f, 14f, 250f, 28f), PhoneService.ContactNames[i], 17, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                UITheme.Label(UITheme.Rect(rt, "sub", 72f, 44f, 250f, 22f), PhoneService.ContactSubs[i], 12, UITheme.Dim, TextAnchor.MiddleLeft);
                _contactMeta[i] = UITheme.Label(UITheme.Rect(rt, "meta", 292f, 30f, 96f, 24f), "통화 ›", 12, UITheme.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            }
            var info = Card(_callList.transform, "callInfo", 0f, 506f, 400f, 110f);
            UITheme.LabelWrap(UITheme.Rect(info.transform, "t", 14f, 10f, 372f, 92f),
                "통화는 연락처마다 하루 한 번 가능합니다.\n· 국세청: 세금·연체료 안내 및 전화 즉시 납부\n· 배달 앱: 오늘의 메뉴 안내 및 전화 주문\n· 의문의 브로커 / 엄마 / 한빛 증권: 강화·용돈·종목 힌트",
                11, UITheme.Dim, TextAnchor.UpperLeft, FontStyle.Normal, 1.25f);

            // --- 통화 중 화면
            _callView = UITheme.Rect(root, "CallView", 0f, 0f, 400f, 620f).gameObject;
            var card = Card(_callView.transform, "card", 0f, 0f, 400f, 468f);
            _cvGlyph = UITheme.Label(UITheme.Rect(card.transform, "glyph", 0f, 20f, 400f, 76f), "☎", 56, UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _cvName = UITheme.Label(UITheme.Rect(card.transform, "name", 0f, 100f, 400f, 30f), "", 21, UITheme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            _cvStatus = UITheme.Label(UITheme.Rect(card.transform, "status", 0f, 136f, 400f, 22f), "", 12, UITheme.Dim, TextAnchor.MiddleCenter, FontStyle.Bold);
            var ln = UITheme.Rect(card.transform, "line", 24f, 166f, 352f, 1f);
            ln.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
            _cvText = UITheme.LabelWrap(UITheme.Rect(card.transform, "text", 24f, 180f, 352f, 270f), "", 15, UITheme.Ink, TextAnchor.UpperLeft, FontStyle.Normal, 1.32f);

            _cvActionBtn = UITheme.PixelButton(_callView.transform, "action", "", "buttons/btn_buy_normal", 20f, 482f, 360f, 58f, 16,
                OnCallAction, "buttons/btn_buy_hover", "buttons/btn_buy_pressed");
            _cvActionLabel = BtnLabel(_cvActionBtn);
            _callEndBtn = UITheme.PixelButton(_callView.transform, "end", "통화 종료", "buttons/btn_neutral_normal", 20f, 552f, 360f, 52f, 16, OnEndCall);
            _callView.SetActive(false);
        }

        void OnContact(int id)
        {
            var svc = PhoneService.I;
            var gm = GameManager.I;
            if (svc == null || gm == null) return;
            if (!svc.CanCallToday(id))
            {
                gm.Toast("오늘은 이미 이 번호로 통화했다. 내일 다시 걸어보자.");
                return;
            }
            _callId = id;
            _callState = 1;
            _callT = 0f;
            _callRes = null;
            _callList.SetActive(false);
            _callView.SetActive(true);
            _cvGlyph.text = PhoneService.ContactGlyphs[id];
            _cvGlyph.color = ContactAccent(id);
            _cvName.text = PhoneService.ContactNames[id];
            _cvStatus.text = "연결 중.";
            _cvStatus.color = UITheme.Dim;
            _cvText.text = "";
            _cvText.color = UITheme.Ink;
            _cvActionBtn.gameObject.SetActive(false);
            RefreshNow();
        }

        void UpdateCall(float dt)
        {
            if (_callState == 1)
            {
                _callT += dt;
                int dots = 1 + (Mathf.FloorToInt(_callT * 3f) % 3);
                _cvStatus.text = "연결 중" + new string('.', dots);
                _cvStatus.color = UITheme.Dim;
                if (_callT >= 1.15f)
                {
                    var svc = PhoneService.I;
                    _callRes = svc != null ? svc.Call(_callId) : null;
                    _callState = 2;
                    ApplyCallResult();
                    RefreshNow();
                }
            }
        }

        void ApplyCallResult()
        {
            if (_callRes == null) return;
            _cvStatus.text = "통화 중";
            _cvStatus.color = UITheme.Up;
            _cvText.text = _callRes.text;
            bool showAction = _callRes.actionId >= 0 && !_callRes.actionDone;
            _cvActionBtn.gameObject.SetActive(showAction);
            if (showAction) _cvActionLabel.text = _callRes.actionLabel ?? "실행";
        }

        void OnCallAction()
        {
            if (_callRes == null || _callState != 2) return;
            var svc = PhoneService.I;
            if (svc == null) return;
            svc.InvokeAction(_callRes);
            ApplyCallResult();
            RefreshNow();
        }

        void OnEndCall()
        {
            EndCallSilent();
            RefreshNow();
        }

        void EndCallSilent()
        {
            _callId = -1;
            _callState = 0;
            _callRes = null;
            if (_callList != null) _callList.SetActive(true);
            if (_callView != null) _callView.SetActive(false);
        }

        void RefreshCalls(GameManager gm, MarketSimulator m)
        {
            var svc = gm.phone;
            if (svc == null) return;
            for (int i = 0; i < PhoneService.ContactCount; i++)
            {
                if (_contactMeta[i] == null) continue;
                bool can = svc.CanCallToday(i);
                bool active = _callState != 0 && _callId == i;
                _contactMeta[i].text = active ? "통화 중" : (can ? "통화 ›" : "오늘 완료");
                _contactMeta[i].color = active ? UITheme.Up : (can ? UITheme.Gold : UITheme.Dim);
            }
        }

        // ---------------------------------------------------------------- messages (문자)

        void BuildMessages(Transform content)
        {
            var root = UITheme.Rect(content, "Messages", 0f, 0f, 400f, 620f);
            _appRoots[(int)App.Messages] = root.gameObject;

            for (int i = 0; i < 6; i++)
            {
                var card = Card(root, "msg" + i, 0f, i * 103f, 400f, 97f);
                _msgCards[i] = card.gameObject;
                _msgGlyph[i] = UITheme.Label(UITheme.Rect(card.transform, "g", 8f, 8f, 34f, 26f), "✉", 20, UITheme.Blue, TextAnchor.MiddleCenter, FontStyle.Bold);
                _msgSender[i] = UITheme.Label(UITheme.Rect(card.transform, "s", 44f, 8f, 250f, 24f), "", 14, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                _msgDay[i] = UITheme.Label(UITheme.Rect(card.transform, "d", 296f, 8f, 92f, 24f), "", 11, UITheme.Dim, TextAnchor.MiddleRight);
                _msgBody[i] = UITheme.LabelWrap(UITheme.Rect(card.transform, "b", 14f, 33f, 372f, 60f), "", 11, UITheme.Ink, TextAnchor.UpperLeft, FontStyle.Normal, 1.14f);
            }
            _msgEmpty = UITheme.Label(UITheme.Rect(root, "empty", 0f, 240f, 400f, 60f), "받은 문자가 없습니다.", 15, UITheme.Dim, TextAnchor.MiddleCenter);
        }

        void RefreshMessages(GameManager gm, MarketSimulator m)
        {
            var svc = gm.phone;
            int n = svc != null ? svc.messages.Count : 0;
            if (_msgEmpty != null) _msgEmpty.gameObject.SetActive(n == 0);
            for (int i = 0; i < 6; i++)
            {
                bool has = i < n;
                if (_msgCards[i] != null) _msgCards[i].SetActive(has);
                if (!has) continue;
                var msg = svc.messages[i];
                _msgGlyph[i].text = string.IsNullOrEmpty(msg.glyph) ? "✉" : msg.glyph;
                _msgGlyph[i].color = msg.tone;
                _msgSender[i].text = msg.sender;
                _msgSender[i].color = msg.tone;
                _msgDay[i].text = msg.day + "일차";
                _msgBody[i].text = msg.body;
                _msgBody[i].color = UITheme.Ink;
            }
        }

        // ---------------------------------------------------------------- gambling

        void BuildGambling(Transform content)
        {
            var root = UITheme.Rect(content, "Gamble", 0f, 0f, 400f, 620f);
            _appRoots[(int)App.Gamble] = root.gameObject;

            UITheme.Label(UITheme.Rect(root, "title", 0f, 2f, 300f, 28f), "운명의 동전", 20, UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            _gPayout = UITheme.Label(UITheme.Rect(root, "payout", 0f, 32f, 400f, 20f), "", 12, UITheme.Dim);

            var coinBox = Card(root, "coinBox", 0f, 58f, 400f, 136f);
            _gCoin = UITheme.Label(UITheme.Rect(coinBox.transform, "coin", 0f, 10f, 400f, 116f), "앞", 58, UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);

            _gResult = UITheme.Label(UITheme.Rect(root, "result", 0f, 200f, 400f, 30f), "동전을 던져라!", 18, UITheme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);

            var betCard = Card(root, "betCard", 0f, 240f, 400f, 124f);
            _gBetText = UITheme.Label(UITheme.Rect(betCard.transform, "bet", 14f, 8f, 372f, 24f), "", 15, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                var b = UITheme.PixelButton(betCard.transform, "chip" + i, ChipNames[i], "buttons/btn_neutral_normal",
                    12f + i * 75f, 40f, 68f, 44f, 13, () => OnChip(idx));
                _chipBtns[i] = b;
                _chipImgs[i] = b.GetComponent<Image>();
            }
            UITheme.Label(UITheme.Rect(betCard.transform, "hint", 14f, 92f, 372f, 20f), "칩을 골라 판돈을 정한 뒤 앞면/뒷면을 선택하세요.", 11, UITheme.Dim);

            _flipFront = UITheme.PixelButton(root, "front", "앞면", "buttons/btn_buy_normal", 0f, 374f, 194f, 82f, 24, () => OnFlip(0),
                "buttons/btn_buy_hover", "buttons/btn_buy_pressed");
            _flipBack = UITheme.PixelButton(root, "back", "뒷면", "buttons/btn_sell_normal", 206f, 374f, 194f, 82f, 24, () => OnFlip(1),
                "buttons/btn_sell_hover", "buttons/btn_sell_pressed");

            _gStats = UITheme.Label(UITheme.Rect(root, "stats", 0f, 468f, 400f, 24f), "", 14, UITheme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            _gHist = UITheme.Label(UITheme.Rect(root, "hist", 0f, 496f, 400f, 22f), "", 12, UITheme.Dim, TextAnchor.MiddleCenter);
            UITheme.LabelWrap(UITheme.Rect(root, "note", 0f, 528f, 400f, 44f),
                "동전은 공정하게 50% 확률로 앞/뒤가 나오지만 배당률은 100% 미만(하우스 엣지)입니다.\n'도박사의 손' 강화를 장착하면 배당률이 올라갑니다.",
                11, UITheme.Dim, TextAnchor.UpperCenter, FontStyle.Normal, 1.15f);
        }

        float SelectedBet()
        {
            var gm = GameManager.I;
            var p = gm != null ? gm.portfolio : null;
            if (p == null) return 0f;
            if (_bet < 0f) return Mathf.Max(0f, Mathf.Floor(p.cash / 10000f) * 10000f);
            return _bet;
        }

        void OnChip(int i)
        {
            if (_flipping) return;
            _bet = ChipValues[i];
            var gm = GameManager.I;
            if (gm != null && gm.portfolio != null)
            {
                float bet = SelectedBet();
                if (bet < 10_000f) { _gResult.text = "보유 현금이 부족해 베팅할 수 없다."; _gResult.color = UITheme.Down; }
            }
            RefreshNow();
        }

        void OnFlip(int pick)
        {
            if (_flipping) return;
            var gm = GameManager.I;
            if (gm == null || gm.gambling == null || gm.portfolio == null) return;
            float bet = SelectedBet();
            if (bet < 10_000f) { _gResult.text = "판돈이 부족합니다."; _gResult.color = UITheme.Down; RefreshNow(); return; }
            if (!gm.gambling.BeginBet(bet))
            {
                _gResult.text = "현금이 부족합니다! (판돈 " + HUDController.Money(bet) + ")";
                _gResult.color = UITheme.Down;
                RefreshNow();
                return;
            }
            _flipping = true;
            _flipT = 0f;
            _flipTick = 0f;
            _flipPick = pick;
            _gResult.text = (pick == 0 ? "앞면" : "뒷면") + "에 " + HUDController.Money(bet) + " 베팅! 동전이 튀어오른다…";
            _gResult.color = UITheme.Gold;
            _coinAlt = false;
            RefreshNow();
        }

        void FinishFlip()
        {
            _flipping = false;
            var gm = GameManager.I;
            if (_gCoin != null) _gCoin.rectTransform.localScale = Vector3.one;
            if (gm == null || gm.gambling == null) return;
            var rec = gm.gambling.Resolve(_flipPick);
            if (rec == null) { _gResult.text = "베팅이 취소되었습니다."; _gResult.color = UITheme.Dim; return; }

            _gCoin.text = rec.win ? "승" : "패";
            _gCoin.color = rec.win ? UITheme.Up : UITheme.Down;
            _gResult.text = rec.win
                ? "승리! +" + HUDController.Money(rec.delta)
                : "패배… -" + HUDController.Money(-rec.delta);
            _gResult.color = rec.win ? UITheme.Up : UITheme.Down;
            if (rec.win) gm.Toast("운명의 동전 승리! +" + HUDController.Money(rec.delta));
            RefreshNow();
        }

        // ---------------------------------------------------------------- augment

        void BuildAugment(Transform content)
        {
            var root = UITheme.Rect(content, "Augment", 0f, 0f, 400f, 604f);
            _appRoots[(int)App.Augment] = root.gameObject;

            UITheme.Label(UITheme.Rect(root, "cap", 0f, 4f, 220f, 24f), "장착 중인 강화", 16, UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            _aSlots = UITheme.Label(UITheme.Rect(root, "slots", 200f, 4f, 200f, 24f), "", 16, UITheme.Ink, TextAnchor.MiddleRight, FontStyle.Bold);

            for (int i = 0; i < 7; i++)
            {
                var row = Card(root, "arow" + i, 0f, 36f + i * 54f, 400f, 48f);
                _aNames[i] = UITheme.Label(UITheme.Rect(row.transform, "an" + i, 12f, 3f, 376f, 22f), "", 14, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                _aDescs[i] = UITheme.Label(UITheme.Rect(row.transform, "ad" + i, 12f, 24f, 376f, 20f), "", 11, UITheme.Dim, TextAnchor.MiddleLeft);
                _aRows[i] = row.gameObject;
                _aRows[i].SetActive(false);
            }

            _aNext = UITheme.Label(UITheme.Rect(root, "next", 0f, 424f, 400f, 24f), "", 14, UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            _aInfo = UITheme.LabelWrap(UITheme.Rect(root, "info", 0f, 454f, 400f, 90f),
                "10일마다 의문의 브로커가 전화를 걸어 강화 3종을 제안합니다.\n슬롯이 가득 차면 장착 중인 강화 하나를 교체해야 합니다.\n'증설 슬롯' 강화를 장착하면 최대 슬롯이 1개 늘어납니다. (기본 5개)",
                12, UITheme.Dim, TextAnchor.UpperLeft, FontStyle.Normal, 1.25f);
        }

        // ================================================================ open / close / apps

        /// <summary>하위 호환: 0 홈, 1 청구서, 2 도박, 3 강화, 4 전화, 5 문자.</summary>
        public void Open(int tab = 0)
        {
            IsOpen = true;
            _root.SetActive(true);
            _flipping = false;
            EndCallSilent();

            App a = App.Home;
            switch (tab)
            {
                case 1: a = App.Bills; break;
                case 2: a = App.Gamble; break;
                case 3: a = App.Augment; break;
                case 4: a = App.Calls; break;
                case 5: a = App.Messages; break;
                case 6: a = App.Delivery; break;
                default: a = App.Home; break;
            }
            _slideT = 0f;
            if (_frameRt != null) _frameRt.anchoredPosition = FrameOffscreen;
            SetApp(a);
        }

        public void OpenApp(App a)
        {
            if (!IsOpen) return;
            SetApp(a);
        }

        void SetApp(App a)
        {
            if (_callState != 0 && a != App.Calls) EndCallSilent();
            _app = a;
            Tab = LegacyTab(a);
            for (int i = 0; i < _appRoots.Length; i++)
                if (_appRoots[i] != null) _appRoots[i].SetActive(i == (int)a);
            if (_homeBtn != null) _homeBtn.gameObject.SetActive(a != App.Home);
            if (_appTitle != null) _appTitle.text = AppTitle(a);
            if (a == App.Messages && GameManager.I != null && GameManager.I.phone != null)
                GameManager.I.phone.MarkAllRead();
            if (_bMsg != null && a != App.Bills) _bMsg.text = "";
            RefreshNow();
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (_flipping)
            {
                var gm = GameManager.I;
                if (gm != null && gm.gambling != null) gm.gambling.CancelBet();
                _flipping = false;
            }
            EndCallSilent();
            IsOpen = false;
            if (_root != null) _root.SetActive(false);
        }

        void Update()
        {
            if (!IsOpen) return;
            float dt = Time.unscaledDeltaTime;

            // 슬라이드 인 연출
            if (_slideT < 1f)
            {
                _slideT = Mathf.Min(1f, _slideT + dt / 0.22f);
                float e = 1f - Mathf.Pow(1f - _slideT, 3f);
                if (_frameRt != null) _frameRt.anchoredPosition = new Vector2(Mathf.Lerp(FrameOffscreen.x, FrameHome.x, e), FrameHome.y);
            }

            if (_app == App.Calls) UpdateCall(dt);

            if (_flipping)
            {
                _flipT += dt;
                _flipTick += dt;
                if (_flipTick >= 0.07f)
                {
                    _flipTick = 0f;
                    _coinAlt = !_coinAlt;
                    if (_gCoin != null) _gCoin.text = _coinAlt ? "앞" : "뒤";
                }
                if (_gCoin != null)
                    _gCoin.rectTransform.localScale = Vector3.one * (1f + 0.10f * Mathf.Abs(Mathf.Sin(_flipT * 17f)));
                if (_flipT >= 1.15f) FinishFlip();
            }

            _refresh -= dt;
            if (_refresh <= 0f)
            {
                _refresh = 0.15f;
                RefreshNow();
            }
        }

        // ================================================================ refresh

        void RefreshNow()
        {
            var gm = GameManager.I;
            if (gm == null || gm.market == null || gm.portfolio == null) return;
            var m = gm.market;
            var p = gm.portfolio;

            if (_statusLeft != null) _statusLeft.text = m.day + "일차 · " + m.ClockText() + " · " + m.PhaseName;
            if (_statusRight != null)
            {
                int batt = Mathf.RoundToInt(Mathf.Lerp(100f, 42f, Mathf.Clamp01(m.DayProgress)));
                _statusRight.text = "LTE ▮▮▮  " + batt + "%";
            }
            if (_cash != null) _cash.text = "현금 " + HUDController.Money(p.cash) + "  ·  총자산 " + HUDController.Money(p.TotalAssets(m));

            if (gm.life == null) return;
            switch (_app)
            {
                case App.Home: RefreshHomeApp(gm, m); break;
                case App.Delivery: RefreshDelivery(gm, m); break;
                case App.Bills: RefreshBills(gm, m); break;
                case App.Calls: RefreshCalls(gm, m); break;
                case App.Messages: RefreshMessages(gm, m); break;
                case App.Gamble: RefreshGamble(gm); break;
                default: RefreshAugment(gm, m); break;
            }
        }

        static int NextCallDay(int day) => (day / 10 + 1) * 10;

        void SetBadge(int i, string text, Color c)
        {
            if (_tileBadge[i] == null) return;
            _tileBadge[i].text = text ?? "";
            _tileBadge[i].color = c;
        }

        void RefreshHomeApp(GameManager gm, MarketSimulator m)
        {
            var life = gm.life;
            var aug = gm.augments;
            var svc = gm.phone;
            var b = life.UnpaidBill;

            SetBadge(0, life.ateToday ? "완료" : (life.hunger < 35f ? "배고픔!" : ""), life.ateToday ? UITheme.Up : UITheme.Down);
            if (b != null) SetBadge(1, b.collectorVisited ? "체납!" : (m.day >= b.dueDay ? "오늘!" : "미납"), b.collectorVisited || m.day >= b.dueDay ? UITheme.Down : UITheme.Gold);
            else SetBadge(1, "", UITheme.Down);
            SetBadge(2, (b != null && svc != null && svc.CanCallToday(PhoneService.C_Tax)) ? "세금" : "", UITheme.Gold);
            int unread = svc != null ? svc.UnreadCount : 0;
            SetBadge(3, unread > 0 ? unread + "통" : "", UITheme.Down);
            SetBadge(4, "", UITheme.Down);
            SetBadge(5, (m.day % 10 == 0) ? "오늘" : "", UITheme.Gold);

            if (_homeSummary != null)
            {
                string billLine;
                if (b == null)
                    billLine = "다음 청구: " + life.NextBillDay + "일차 (D-" + Mathf.Max(0, life.NextBillDay - m.day) + ") · 예상 " + HUDController.Money(life.EstimatedTotal);
                else if (b.collectorVisited)
                    billLine = "체납! 연체료 " + Mathf.RoundToInt(b.penaltyRate * 100f) + "% 포함 " + HUDController.Money(b.AmountDue) + " · 오늘 안에 납부!";
                else
                    billLine = "청구서 " + HUDController.Money(b.AmountDue) + " · " + b.dueDay + "일차까지 (D-" + Mathf.Max(0, b.dueDay - m.day + 1) + ")";

                int callD = NextCallDay(m.day);
                string augLine = "다음 강화 전화: " + callD + "일차 (D-" + Mathf.Max(0, callD - m.day) + ") · 장착 " +
                    (aug != null ? aug.equipped.Count + "/" + aug.MaxSlots : "-");
                string taxLine = "연체 " + life.lateCount + "회 · 다음 연체료율 " + Mathf.RoundToInt(life.LateRate * 100f) + "%";
                _homeSummary.text = billLine + "\n" + augLine + "\n" + taxLine;
                _homeSummary.color = (b != null && (b.collectorVisited || m.day >= b.dueDay)) ? UITheme.Down : UITheme.Ink;
            }
        }

        void RefreshDelivery(GameManager gm, MarketSimulator m)
        {
            var life = gm.life;
            float h = Mathf.Clamp01(life.hunger / LifeSystem.HungerMax);
            if (_hungerFillRt != null) _hungerFillRt.sizeDelta = new Vector2(Mathf.Max(0f, 368f * h), 12f);
            if (_hungerFill != null) _hungerFill.color = h > 0.5f ? UITheme.Up : (h > 0.25f ? UITheme.Gold : UITheme.Down);

            _hungerText.text = "배고픔 " + Mathf.RoundToInt(life.hunger) + "%";
            _hungerText.color = h > 0.25f ? UITheme.Ink : UITheme.Down;
            _ateText.text = life.ateToday ? "오늘 식사 완료" : "오늘 식사 전";
            _ateText.color = life.ateToday ? UITheme.Up : UITheme.Gold;
            _menuText.text = "오늘의 배달 메뉴 · " + life.TodayDeliveryMenu;
            _deliveryCost.text = "주문 금액 " + HUDController.Money(life.DeliveryCost) + "  ·  배달은 하루 한 번, 배고픔 100% 회복";

            bool can = life.CanOrderDelivery && gm.portfolio.cash + 0.01f >= life.DeliveryCost;
            _deliveryBtn.interactable = life.CanOrderDelivery;
            _deliveryLabel.text = life.ateToday ? "오늘 주문 완료" : (gm.portfolio.cash + 0.01f < life.DeliveryCost ? "현금 부족 · " + HUDController.Money(life.DeliveryCost) : "배달 주문하기 (" + HUDController.Money(life.DeliveryCost) + ")");
            _deliveryLabel.color = can ? UITheme.Ink : UITheme.Dim;

            _pcText.text = "PC 상태: " + (life.PcOn ? "켜짐 (모니터·거래 단말기·뉴스 알림 작동)" : "꺼짐 (모니터 꺼짐 · 뉴스 알림 중지 · 전기세 절약 중)") +
                "\n이번 달 PC 사용 " + life.PcHoursThisPeriod.ToString("0.0") + "시간 · 예상 전기세 " + HUDController.Money(life.CurrentElectricity);
            _pcText.color = life.PcOn ? UITheme.Ink : UITheme.Gold;

            _stageText.text = "거주지: Lv." + (life.StageIndex + 1) + " " + life.StageName + "  ·  일일 배당 " + (life.DividendRate * 100f).ToString("0.00") + "%";

            int billD = Mathf.Max(0, life.NextBillDay - m.day);
            int callD = NextCallDay(m.day);
            int callWait = Mathf.Max(0, callD - m.day);
            int total = gm.augments != null ? gm.augments.equipped.Count : 0;
            int max = gm.augments != null ? gm.augments.MaxSlots : 5;
            _nextText.text = "다음 청구일: " + life.NextBillDay + "일차 (D-" + billD + ")   ·   다음 강화 전화: " + callD + "일차 (D-" + callWait + ")\n장착 강화: " + total + " / " + max + "   ·   오늘 " + m.day + "일차";
        }

        void RefreshBills(GameManager gm, MarketSimulator m)
        {
            var life = gm.life;
            var b = life.currentBill;
            int ratePct = Mathf.RoundToInt(life.LateRate * 100f);
            float[] vals;

            if (b == null)
            {
                _bStatus.text = "발행된 청구서 없음";
                _bStatus.color = UITheme.Ink;
                _bIssue.text = "다음 청구일: " + life.NextBillDay + "일차 (D-" + Mathf.Max(0, life.NextBillDay - m.day) +
                    ") · 20일마다 발행\n기한 내 납부 시 연체료 0% · 연체 시 다음 날 세금 징수원 방문";
                vals = new[] { life.EstimatedRent, life.CurrentElectricity, life.EstimatedFood, life.EstimatedCard, life.EstimatedInsurance };
                for (int i = 0; i < 5; i++) { _bName[i].text = BillItemNames[i]; _bVal[i].text = HUDController.Money(vals[i]); _bVal[i].color = UITheme.Dim; }
                _bTotal.text = "예상 " + HUDController.Money(life.EstimatedTotal);
                _bTotal.color = UITheme.Dim;
                _bElecNote.text = "PC 사용 " + life.PcHoursThisPeriod.ToString("0.0") + "시간 · 전기세 기본료 포함";
            }
            else
            {
                vals = new[] { b.rent, b.electricity, b.food, b.card, b.insurance };
                for (int i = 0; i < 5; i++)
                {
                    _bName[i].text = BillItemNames[i];
                    _bVal[i].text = HUDController.Money(vals[i]);
                    _bVal[i].color = b.paid ? UITheme.Dim : UITheme.Ink;
                }
                _bTotal.text = HUDController.Money(b.AmountDue);
                _bTotal.color = b.paid ? UITheme.Up : (b.collectorVisited ? UITheme.Down : UITheme.Gold);

                string pen = "연체료 " + Mathf.RoundToInt(b.penaltyRate * 100f) + "%(" + HUDController.Money(b.penalty) + ")";
                if (b.paid)
                {
                    _bStatus.text = (b.paidLate ? "연체 납부 완료 · " : "납부 완료 · ") + (b.paidDay > 0 ? b.paidDay + "일차" : "결제됨");
                    _bStatus.color = b.paidLate ? UITheme.Gold : UITheme.Up;
                    _bIssue.text = "청구일 " + b.issueDay + "일차 · 기한 " + b.dueDay + "일차" +
                        (b.penalty > 0f ? " · " + pen + " 포함" : "") + " · PC 사용 " + b.pcHours.ToString("0.0") + "시간";
                }
                else if (b.collectorVisited)
                {
                    _bStatus.text = "체납! 세금 징수원 방문 · 오늘 마감";
                    _bStatus.color = UITheme.Down;
                    _bIssue.text = pen + " 가산됨 · 오늘(" + (b.dueDay + 1) + "일차) 안에 납부하지 않으면 압류(게임 오버)!\n지금 바로 아래 버튼으로 납부하세요.";
                }
                else if (m.day >= b.dueDay)
                {
                    _bStatus.text = "납부 기한일 · D-" + Mathf.Max(0, b.dueDay - m.day + 1);
                    _bStatus.color = UITheme.Down;
                    _bIssue.text = "청구일 " + b.issueDay + "일차 · 기한 " + b.dueDay + "일차 · 오늘 내지 않으면 내일 세금 징수원이 방문하며 연체료 " + ratePct + "%가 가산됩니다!";
                }
                else
                {
                    _bStatus.text = "납부 대기 · D-" + Mathf.Max(0, b.dueDay - m.day + 1);
                    _bStatus.color = UITheme.Gold;
                    _bIssue.text = "청구일 " + b.issueDay + "일차 · 기한 " + b.dueDay + "일차 · 미납 시 연체료 " + ratePct + "% + 세금 징수원 방문";
                }
                _bElecNote.text = "전기 = 기본료 + PC " + b.pcHours.ToString("0.0") + "h × " + HUDController.Money(life.ElectricityRatePerHour) + "/h" +
                    (b.penalty > 0f ? " · " + pen : "");
            }

            bool canPay = b != null && !b.paid;
            _payBtn.interactable = canPay;
            _payLabel.text = b == null ? "납부할 청구서 없음" : (b.paid ? "납부 완료" : "전액 납부  (" + HUDController.Money(b.AmountDue) + ")");
            _payLabel.color = canPay ? UITheme.Ink : UITheme.Dim;

            // 최근 청구 내역 + 연체 이력
            var sb = new StringBuilder();
            sb.Append("연체 ").Append(life.lateCount).Append("회 · 다음 연체료율 ").Append(ratePct).Append("%");
            if (life.bills.Count == 0) sb.Append("\n아직 청구 이력이 없습니다.");
            else
            {
                int shown = 0;
                for (int i = life.bills.Count - 1; i >= 0 && shown < 2; i--, shown++)
                {
                    var hb = life.bills[i];
                    string state = hb.paid ? (hb.paidLate ? "연체납부" : "납부완료")
                        : (hb.collectorVisited ? "체납(오늘 마감)" : (m.day > hb.dueDay ? "체납" : "납부대기"));
                    sb.Append('\n').Append(hb.issueDay).Append("일차 · ").Append(HUDController.Money(hb.AmountDue)).Append(" · ").Append(state);
                    if (hb.penalty > 0f) sb.Append(" (+").Append(Mathf.RoundToInt(hb.penaltyRate * 100f)).Append("%)");
                }
            }
            _bHist.text = sb.ToString();
        }

        void RefreshGamble(GameManager gm)
        {
            var g = gm.gambling;
            var p = gm.portfolio;
            if (g == null) return;

            _gPayout.text = "배당률 ×" + g.Payout.ToString("0.00") + " · 확률 50% · 환수율 " + Mathf.RoundToInt(g.Payout * 50f) + "%";

            float bet = SelectedBet();
            _gBetText.text = "판돈: " + HUDController.Money(bet) + (_bet < 0f ? "  (전액)" : "");

            for (int i = 0; i < 5; i++)
            {
                bool sel = Mathf.Abs(_bet - ChipValues[i]) < 1f && ChipValues[i] >= 0f;
                if (_chipImgs[i] != null) _chipImgs[i].color = sel ? new Color(1f, 0.80f, 0.42f, 1f) : Color.white;
                bool affordable = ChipValues[i] < 0f ? p.cash >= 10_000f : p.cash + 0.01f >= ChipValues[i];
                if (_chipBtns[i] != null) _chipBtns[i].interactable = affordable && !_flipping;
            }

            bool canFlip = !_flipping && bet >= 10_000f && p.cash + 0.01f >= bet;
            if (_flipFront != null) _flipFront.interactable = canFlip;
            if (_flipBack != null) _flipBack.interactable = canFlip;

            _gStats.text = "전적 " + g.wins + "승 " + g.losses + "패  ·  순손익 " + (g.net >= 0f ? "+" : "-") + HUDController.Money(Mathf.Abs(g.net));
            _gStats.color = g.net > 0f ? UITheme.Up : (g.net < 0f ? UITheme.Down : UITheme.Ink);

            if (g.history.Count == 0) _gHist.text = "최근 전적 없음";
            else
            {
                var sb = new StringBuilder("최근: ");
                for (int i = 0; i < g.history.Count && i < 6; i++)
                {
                    if (i > 0) sb.Append(" · ");
                    sb.Append(g.history[i].win ? "승" : "패");
                }
                _gHist.text = sb.ToString();
            }
        }

        void RefreshAugment(GameManager gm, MarketSimulator m)
        {
            var aug = gm.augments;
            if (aug == null) return;

            _aSlots.text = aug.equipped.Count + " / " + aug.MaxSlots;
            _aSlots.color = aug.equipped.Count >= aug.MaxSlots ? UITheme.Gold : UITheme.Ink;

            for (int i = 0; i < 7; i++)
            {
                bool has = i < aug.equipped.Count;
                if (_aRows[i] != null) _aRows[i].SetActive(has);
                if (!has) continue;
                var def = AugmentSystem.DefOf(aug.equipped[i]);
                if (def == null) continue;
                _aNames[i].text = def.glyph + "  " + def.name + "   [" + AugmentSystem.RarityName(def.rarity) + "]";
                _aNames[i].color = AugmentSystem.RarityColor(def.rarity);
                _aDescs[i].text = def.desc.Replace("\n", " ");
            }

            int callD = NextCallDay(m.day);
            _aNext.text = "다음 강화 전화: " + callD + "일차 (D-" + Mathf.Max(0, callD - m.day) + ")";
        }

        // ---- 검증용 ----
        public void FlipForTest(int pick) { if (IsOpen && !_flipping && _app == App.Gamble) OnFlip(pick); }
        public float BetForTest { get { return _bet; } set { _bet = value; } }
        public void OpenAppForTest(int app) { if (IsOpen) SetApp((App)Mathf.Clamp(app, 0, 6)); }
        public void CallContactForTest(int id) { if (IsOpen) { SetApp(App.Calls); OnContact(id); } }
        public bool CallConnectedForTest => _callState == 2 && _callRes != null;
        public string CallTextForTest => _callRes != null ? _callRes.text : "";
        public bool CallHasActionForTest => _callRes != null && _callRes.actionId >= 0 && !_callRes.actionDone;
        public void InvokeCallActionForTest() { OnCallAction(); }
        public void EndCallForTest() { OnEndCall(); }
    }
}
