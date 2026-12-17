using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StockHouse
{
    /// <summary>
    /// 10일마다 걸려오는 "의문의 브로커" 전화 → 강화(증강) 선택 모달.
    /// 특이한 연출: 전화 수신 → 슬롯머신처럼 3개의 릴이 돌아가며 강화를 스캔하고
    /// 하나씩 "철컥" 멈춘 뒤, 1/2/3 키 또는 클릭으로 하나를 고른다.
    /// </summary>
    public class AugmentCallUI : MonoBehaviour
    {
        public bool IsOpen { get; private set; }

        enum Phase { Ringing, Spinning, Ready, Picking, Confirm, Replacing, Closing }

        Canvas _canvas;
        GameObject _root;
        CanvasGroup _group;
        Phase _phase;
        float _phaseT;
        float _spinClock, _spinStep;

        int _callDay;
        AugmentSystem _aug;
        readonly List<string> _offers = new List<string>();
        string _pendingId;
        int _pickedReel = -1;

        // ring
        GameObject _ring;
        RectTransform _ringRt;
        Text _ringTitle, _ringSub;

        // slot
        GameObject _slot;
        Text _title, _subtitle, _confirm, _skipLabel;
        Button _skipBtn;
        readonly RectTransform[] _reelRt = new RectTransform[3];
        readonly CanvasGroup[] _reelGroup = new CanvasGroup[3];
        readonly Image[] _reelBorder = new Image[3];
        readonly Text[] _reelGlyph = new Text[3];
        readonly Text[] _reelName = new Text[3];
        readonly Text[] _reelRarity = new Text[3];
        readonly Text[] _reelDesc = new Text[3];
        readonly Text[] _reelKey = new Text[3];
        readonly float[] _bump = new float[3];
        readonly bool[] _stopped = new bool[3];
        readonly float[] _stopAt = { 1.15f, 1.55f, 1.95f };
        static readonly float[] ReelX = { -392f, 0f, 392f };
        const float ReelY = 8f;
        float _confirmT;
        int _hoverReel = -1;

        // replace
        GameObject _replace;
        Text _repTitle, _repSub;
        RectTransform _repList;
        readonly List<GameObject> _repItems = new List<GameObject>();

        float _closeT;
        System.Random _rng = new System.Random(5511);

        static RectTransform CenterRect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = UITheme.Rect(parent, name, 0f, 0f, w, h);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            return rt;
        }

        void Awake()
        {
            Build();
            _root.SetActive(false);
        }

        // ================================================================ build

        void Build()
        {
            var canvasGo = new GameObject("AugmentCallCanvas");
            canvasGo.transform.SetParent(transform, false);
            UITheme.AddCanvas(canvasGo, 70);
            _canvas = canvasGo.GetComponent<Canvas>();
            _root = UITheme.Fill(canvasGo.transform, "CallRoot").gameObject;
            _group = _root.AddComponent<CanvasGroup>();

            var dim = UITheme.Fill(_root.transform, "Dim").gameObject.AddComponent<Image>();
            dim.color = new Color(0.01f, 0.015f, 0.035f, 0.86f);
            dim.raycastTarget = true;

            BuildRing();
            BuildSlot();
            BuildReplace();

            _root.SetActive(false);
        }

        void BuildRing()
        {
            _ringRt = CenterRect(_root.transform, "Ring", 0f, 0f, 680f, 360f);
            _ring = _ringRt.gameObject;
            var bg = _ring.AddComponent<Image>();
            var sp = UITheme.Pic("panels/panel_dark", 6f);
            if (sp != null) { bg.sprite = sp; bg.type = Image.Type.Sliced; }
            bg.color = new Color(0.80f, 0.88f, 1f, 0.98f);
            bg.raycastTarget = true;

            var edge = UITheme.Rect(_ringRt, "edge", 10f, 10f, 660f, 340f);
            var eimg = edge.gameObject.AddComponent<Image>();
            var esp = UITheme.Pic("panels/panel_inset", 6f);
            if (esp != null) { eimg.sprite = esp; eimg.type = Image.Type.Sliced; }
            eimg.color = new Color(1f, 1f, 1f, 0.55f);
            eimg.raycastTarget = false;

            UITheme.Label(UITheme.Rect(_ringRt, "tag", 0f, 34f, 680f, 24f), "◈  AUGMENT  SIGNAL  ◈", 15, UITheme.Blue, TextAnchor.MiddleCenter, FontStyle.Bold);
            _ringTitle = UITheme.Label(UITheme.Rect(_ringRt, "title", 0f, 84f, 680f, 66f), "☎  수신 전화", 48, UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _ringSub = UITheme.Label(UITheme.Rect(_ringRt, "sub", 0f, 156f, 680f, 28f), "", 17, UITheme.Ink, TextAnchor.MiddleCenter);
            UITheme.Label(UITheme.Rect(_ringRt, "hint", 0f, 190f, 680f, 24f), "발신자: 의문의 브로커  ·  6초 후 자동 연결", 12, UITheme.Dim, TextAnchor.MiddleCenter);

            UITheme.PixelButton(_ringRt, "answer", "받기", "buttons/btn_buy_normal", 220f, 240f, 240f, 64f, 26, Answer,
                "buttons/btn_buy_hover", "buttons/btn_buy_pressed");
            UITheme.Label(UITheme.Rect(_ringRt, "keyHint", 0f, 312f, 680f, 20f), "Enter / Space 로 받기", 11, UITheme.Dim, TextAnchor.MiddleCenter);
        }

        void BuildSlot()
        {
            var slotRt = UITheme.Fill(_root.transform, "Slot");
            _slot = slotRt.gameObject;

            // HUD(상단 LifeStrip/배너)와 겹치지 않도록 전체를 아래로 내린 레이아웃
            _title = UITheme.Label(CenterRect(slotRt, "title", 0f, 330f, 1200f, 56f), "AUGMENT  SIGNAL", 42, UITheme.Blue, TextAnchor.MiddleCenter, FontStyle.Bold);
            _subtitle = UITheme.Label(CenterRect(slotRt, "sub", 0f, 282f, 1200f, 28f), "", 17, UITheme.Ink, TextAnchor.MiddleCenter);

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var rt = CenterRect(slotRt, "Reel" + i, ReelX[i], ReelY, 340f, 420f);
                _reelRt[i] = rt;
                _reelGroup[i] = rt.gameObject.AddComponent<CanvasGroup>();

                var border = rt.gameObject.AddComponent<Image>();
                var bsp = UITheme.Pic("panels/panel_selected", 6f);
                if (bsp != null) { border.sprite = bsp; border.type = Image.Type.Sliced; }
                border.color = UITheme.Blue;
                border.raycastTarget = true;
                _reelBorder[i] = border;

                var inner = UITheme.Fill(rt, "inner", 4f);
                var innerImg = inner.gameObject.AddComponent<Image>();
                var isp = UITheme.Pic("panels/panel_dark", 6f);
                if (isp != null) { innerImg.sprite = isp; innerImg.type = Image.Type.Sliced; }
                innerImg.color = new Color(0.74f, 0.8f, 0.92f, 0.98f);
                innerImg.raycastTarget = false;

                _reelGlyph[i] = UITheme.Label(UITheme.Rect(inner, "glyph", 0f, 24f, 332f, 86f), "?", 64, UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                _reelName[i] = UITheme.Label(UITheme.Rect(inner, "name", 10f, 116f, 312f, 38f), "", 26, UITheme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                _reelRarity[i] = UITheme.Label(UITheme.Rect(inner, "rarity", 10f, 158f, 312f, 22f), "", 13, UITheme.Dim, TextAnchor.MiddleCenter, FontStyle.Bold);
                _reelDesc[i] = UITheme.LabelWrap(UITheme.Rect(inner, "desc", 24f, 194f, 284f, 132f), "", 15, UITheme.Hex("#D6E4F2"), TextAnchor.UpperCenter, FontStyle.Normal, 1.25f);
                var line = UITheme.Rect(inner, "line", 40f, 336f, 252f, 1f);
                line.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.14f);
                _reelKey[i] = UITheme.Label(UITheme.Rect(inner, "key", 0f, 348f, 332f, 30f), "선택  [ " + (i + 1) + " ]", 20, UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            }

            _confirm = UITheme.Label(CenterRect(_root.transform, "confirm", 0f, -230f, 1200f, 40f), "", 26, UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);

            _skipBtn = UITheme.PixelButton(slotRt, "skip", "이번 제안 거절하기", "buttons/btn_neutral_normal", 0f, 0f, 300f, 48f, 16, OnSkip);
            var srt = (RectTransform)_skipBtn.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0f, -318f);
            _skipLabel = _skipBtn.GetComponentInChildren<Text>();

            UITheme.Label(CenterRect(slotRt, "hint", 0f, -368f, 1200f, 24f),
                "1 / 2 / 3 키 또는 카드를 클릭해 강화를 장착하세요 · 슬롯이 가득 차면 교체", 13, UITheme.Dim, TextAnchor.MiddleCenter);
        }

        void BuildReplace()
        {
            var panelRt = CenterRect(_root.transform, "Replace", 0f, 0f, 900f, 640f);
            _replace = panelRt.gameObject;
            var bg = _replace.AddComponent<Image>();
            var sp = UITheme.Pic("panels/panel_dark", 6f);
            if (sp != null) { bg.sprite = sp; bg.type = Image.Type.Sliced; }
            bg.color = new Color(0.82f, 0.88f, 1f, 0.99f);
            bg.raycastTarget = true;

            _repTitle = UITheme.Label(UITheme.Rect(panelRt, "title", 0f, 18f, 900f, 40f), "슬롯이 가득 찼습니다", 28, UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _repSub = UITheme.Label(UITheme.Rect(panelRt, "sub", 0f, 62f, 900f, 26f), "", 15, UITheme.Ink, TextAnchor.MiddleCenter);

            _repList = UITheme.Rect(panelRt, "list", 0f, 100f, 900f, 440f);

            UITheme.PixelButton(panelRt, "cancel", "취소하고 다시 고르기", "buttons/btn_neutral_normal", 290f, 562f, 320f, 52f, 17, OnReplaceCancel);

            _replace.SetActive(false);
        }

        // ================================================================ flow

        public void BeginCall(int day, AugmentSystem aug)
        {
            if (IsOpen) return;
            var gm = GameManager.I;
            if (gm == null || aug == null) return;
            if (gm.IsUIOpen) gm.CloseAll();

            _aug = aug;
            _callDay = day;
            _offers.Clear();
            _offers.AddRange(aug.RollOffers(day));
            if (_offers.Count < 3) return;

            IsOpen = true;
            _root.SetActive(true);
            _group.alpha = 1f;
            _pickedReel = -1;
            _confirm.text = "";
            _confirm.gameObject.SetActive(true);
            _replace.SetActive(false);
            EnterRinging();

            gm.SetPlayerActive(false);
            gm.Toast("☎ 전화가 오고 있다… 의문의 브로커");
        }

        void EnterRinging()
        {
            _phase = Phase.Ringing;
            _phaseT = 0f;
            _ring.SetActive(true);
            _slot.SetActive(false);
            _replace.SetActive(false);
            _ringTitle.text = "☎  수신 전화";
            _ringSub.text = _callDay + "일차 · 의문의 브로커가 강화를 제안한다";
        }

        void Answer()
        {
            if (_phase != Phase.Ringing) return;
            _phase = Phase.Spinning;
            _phaseT = 0f;
            _spinClock = 0f;
            _spinStep = 0f;
            _ring.SetActive(false);
            _slot.SetActive(true);
            _confirm.text = "";
            _skipBtn.gameObject.SetActive(false);
            _subtitle.text = _callDay + "일차 · 신호를 스캔하는 중… 3개의 강화를 포착했다";

            for (int i = 0; i < 3; i++)
            {
                _stopped[i] = false;
                _bump[i] = 0f;
                _reelGroup[i].alpha = 1f;
                _reelRt[i].localScale = Vector3.one;
                _reelRt[i].localRotation = Quaternion.identity;
                _reelKey[i].text = "선택  [ " + (i + 1) + " ]";
                ShowReel(i, AugmentSystem.Pool[_rng.Next(AugmentSystem.Pool.Count)], true);
            }
        }

        void ShowReel(int i, AugmentSystem.Def def, bool fake)
        {
            var col = AugmentSystem.RarityColor(def.rarity);
            _reelBorder[i].color = fake ? Color.Lerp(col, new Color(1f, 1f, 1f, 1f), 0.35f) : col;
            _reelGlyph[i].text = def.glyph;
            _reelGlyph[i].color = col;
            _reelName[i].text = def.name;
            _reelName[i].color = fake ? UITheme.Dim : UITheme.Ink;
            _reelRarity[i].text = "[" + AugmentSystem.RarityName(def.rarity) + "]";
            _reelRarity[i].color = col;
            _reelDesc[i].text = fake ? "" : def.desc;
            _reelDesc[i].color = UITheme.Hex("#D6E4F2");
            _reelGlyph[i].rectTransform.localRotation = Quaternion.identity;
        }

        void OnSkip()
        {
            if (_phase != Phase.Ready) return;
            var gm = GameManager.I;
            if (gm != null) gm.Toast("이번 강화 제안을 거절했다. 10일 후 다시 전화가 온다.");
            BeginClose();
        }

        void Pick(int i)
        {
            if (_phase != Phase.Ready || i < 0 || i >= 3 || !_stopped[i]) return;
            _pickedReel = i;
            _pendingId = _offers[i];
            _phase = Phase.Picking;
            _phaseT = 0f;
            _skipBtn.gameObject.SetActive(false);
            _hoverReel = -1;
            var gm = GameManager.I;
            if (gm != null) gm.Toast("강화 선택: " + AugmentSystem.DefOf(_pendingId).name);
        }

        void AfterPick()
        {
            var def = AugmentSystem.DefOf(_pendingId);
            if (_aug.equipped.Count < _aug.MaxSlots)
            {
                _aug.Equip(_pendingId);
                ShowConfirm("✦  " + def.name + " 장착 완료!   (" + _aug.equipped.Count + " / " + _aug.MaxSlots + ")");
            }
            else
            {
                _phase = Phase.Replacing;
                _phaseT = 0f;
                ShowReplacePanel(def);
            }
        }

        void ShowConfirm(string text)
        {
            _phase = Phase.Confirm;
            _phaseT = 0f;
            _confirm.text = text;
            _confirm.color = UITheme.Gold;
            _slot.SetActive(false);
            _replace.SetActive(false);
            _confirm.gameObject.SetActive(true);
        }

        void ShowReplacePanel(AugmentSystem.Def newDef)
        {
            _repTitle.text = "슬롯이 가득 찼습니다  (" + _aug.equipped.Count + " / " + _aug.MaxSlots + ")";
            var nc = AugmentSystem.RarityColor(newDef.rarity);
            _repSub.text = "새 강화:  " + newDef.name + "  [" + AugmentSystem.RarityName(newDef.rarity) + "]   —   대체할 강화를 선택하세요";
            _repSub.color = nc;

            for (int i = 0; i < _repItems.Count; i++) if (_repItems[i] != null) Destroy(_repItems[i]);
            _repItems.Clear();

            int n = _aug.equipped.Count;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                var d = AugmentSystem.DefOf(_aug.equipped[i]);
                if (d == null) continue;
                float x = 30f + (i % 2) * 424f;
                float y = 12f + (i / 2) * 68f;
                string cap = d.glyph + "  " + d.name + "  [" + AugmentSystem.RarityName(d.rarity) + "]  ✕";
                var b = UITheme.PixelButton(_repList, "rep" + i, cap, "buttons/btn_sell_normal", x, y, 416f, 56f, 16,
                    () => OnReplacePick(idx), "buttons/btn_sell_hover", "buttons/btn_sell_pressed");
                _repItems.Add(b.gameObject);
            }

            _slot.SetActive(false);
            _confirm.gameObject.SetActive(false);
            _replace.SetActive(true);
        }

        void OnReplacePick(int index)
        {
            if (_phase != Phase.Replacing) return;
            var def = AugmentSystem.DefOf(_pendingId);
            if (def == null) { OnReplaceCancel(); return; }
            _aug.ReplaceAt(index, _pendingId);
            _replace.SetActive(false);
            ShowConfirm("✦  " + def.name + " 장착 완료!   (" + _aug.equipped.Count + " / " + _aug.MaxSlots + ")");
        }

        void OnReplaceCancel()
        {
            if (_phase != Phase.Replacing) return;
            _replace.SetActive(false);
            _slot.SetActive(true);
            _phase = Phase.Ready;
            _phaseT = 0f;
            _pickedReel = -1;
            _confirm.text = "";
            _confirm.gameObject.SetActive(true);
            _skipBtn.gameObject.SetActive(true);
            for (int i = 0; i < 3; i++)
            {
                _reelGroup[i].alpha = 1f;
                _reelRt[i].localScale = Vector3.one;
            }
        }

        void BeginClose()
        {
            if (_phase == Phase.Closing) return;
            _phase = Phase.Closing;
            _closeT = 0f;
            _skipBtn.gameObject.SetActive(false);
        }

        void Finish()
        {
            IsOpen = false;
            _root.SetActive(false);
            _group.alpha = 1f;
            _replace.SetActive(false);

            var gm = GameManager.I;
            if (gm == null || gm.IsGameOver || gm.IsSleeping || gm.IsUIOpen) return;
            gm.SetPlayerActive(true);
        }

        public void ForceClose()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _phase = Phase.Closing;
            _root.SetActive(false);
            _group.alpha = 1f;
        }

        // ================================================================ update

        void Update()
        {
            if (!IsOpen) return;
            float dt = Time.unscaledDeltaTime;
            _phaseT += dt;

            switch (_phase)
            {
                case Phase.Ringing: UpdateRinging(dt); break;
                case Phase.Spinning: UpdateSpinning(dt); break;
                case Phase.Ready: UpdateReady(dt); break;
                case Phase.Picking: UpdatePicking(dt); break;
                case Phase.Confirm:
                    if (_phaseT >= 1.05f) BeginClose();
                    break;
                case Phase.Replacing:
                    if (Input.GetKeyDown(KeyCode.Escape)) OnReplaceCancel();
                    break;
                case Phase.Closing:
                    _closeT += dt;
                    _group.alpha = Mathf.Clamp01(1f - _closeT / 0.3f);
                    if (_closeT >= 0.3f) Finish();
                    break;
            }
        }

        void UpdateRinging(float dt)
        {
            float s = 1f + 0.035f * Mathf.Sin(_phaseT * 9f);
            _ringRt.localScale = new Vector3(s, s, 1f);
            float pulse = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(_phaseT * 5f));
            _ringTitle.color = new Color(UITheme.Gold.r, UITheme.Gold.g, UITheme.Gold.b, pulse);

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
                Answer();
            else if (_phaseT >= 6.5f)
                Answer();
        }

        void UpdateSpinning(float dt)
        {
            _spinClock += dt;
            _spinStep += dt;

            // 제목 글리치
            bool flick = Mathf.FloorToInt(_phaseT * 12f) % 3 == 0;
            _title.text = flick ? "AUGMENT  S1GNAL" : "AUGMENT  SIGNAL";
            _title.color = flick ? UITheme.Down : UITheme.Blue;

            bool anyStopped = false;
            for (int i = 0; i < 3; i++)
            {
                if (!_stopped[i])
                {
                    if (_spinStep >= 0.055f)
                        ShowReel(i, AugmentSystem.Pool[_rng.Next(AugmentSystem.Pool.Count)], true);
                    // 빠르게 흔들리는 릴
                    _reelRt[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(_spinClock * (11f + i * 2f)) * 16f, 0f);
                    _reelRt[i].anchoredPosition = new Vector2(ReelX[i], ReelY + Mathf.Sin(_spinClock * 31f + i * 1.7f) * 7f);

                    if (_phaseT >= _stopAt[i])
                    {
                        _stopped[i] = true;
                        _bump[i] = 1f;
                        _reelRt[i].localRotation = Quaternion.identity;
                        _reelRt[i].anchoredPosition = new Vector2(ReelX[i], ReelY);
                        ShowReel(i, AugmentSystem.DefOf(_offers[i]), false);
                    }
                }
                else
                {
                    anyStopped = true;
                    if (_bump[i] > 0f) _bump[i] = Mathf.Max(0f, _bump[i] - dt * 3.2f);
                    float b = 1f + _bump[i] * 0.14f;
                    _reelRt[i].localScale = new Vector3(b, b, 1f);
                    _reelRt[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime * 1.8f + i * 1.3f) * 4f, 0f);
                }
            }
            if (_spinStep >= 0.055f) _spinStep = 0f;

            _subtitle.text = _callDay + "일차 · " + (anyStopped ? "신호 분석 중…" : "신호를 스캔하는 중…");

            if (_stopped[0] && _stopped[1] && _stopped[2] && _phaseT >= _stopAt[2] + 0.25f)
            {
                _phase = Phase.Ready;
                _phaseT = 0f;
                _title.text = "AUGMENT  SIGNAL";
                _title.color = UITheme.Blue;
                _subtitle.text = _callDay + "일차 · 하나를 선택하라  (1 / 2 / 3)";
                _skipBtn.gameObject.SetActive(true);
            }
        }

        void UpdateReady(float dt)
        {
            // 타이틀 미세한 색 흔들림
            float g = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.1f);
            _title.color = Color.Lerp(UITheme.Blue, UITheme.Hex("#B07CFF"), g);

            Vector3 mp = Input.mousePosition;
            int hover = -1;
            for (int i = 0; i < 3; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(_reelRt[i], mp, null)) hover = i;
            _hoverReel = hover;

            for (int i = 0; i < 3; i++)
            {
                bool hov = i == _hoverReel;
                if (_bump[i] > 0f) _bump[i] = Mathf.Max(0f, _bump[i] - dt * 3.2f);
                float target = hov ? 1.055f : 1f;
                float cur = _reelRt[i].localScale.x;
                float s = Mathf.Lerp(cur, target, 1f - Mathf.Exp(-dt * 14f)) + _bump[i] * 0.1f;
                _reelRt[i].localScale = new Vector3(s, s, 1f);
                _reelRt[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime * 1.8f + i * 1.3f) * 4f, 0f);

                var def = AugmentSystem.DefOf(_offers[i]);
                var col = AugmentSystem.RarityColor(def.rarity);
                _reelBorder[i].color = hov ? Color.Lerp(col, Color.white, 0.45f) : col;
                _reelGlyph[i].color = hov ? Color.Lerp(col, Color.white, 0.4f) : col;
                _reelGlyph[i].rectTransform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 4f + i));
            }

            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) { Pick(0); return; }
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) { Pick(1); return; }
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) { Pick(2); return; }
            if (Input.GetMouseButtonDown(0) && _hoverReel >= 0) Pick(_hoverReel);
        }

        // ---- 검증용 ----
        public void AnswerForTest() { Answer(); }
        public void PickForTest(int i) { Pick(i); }
        public void SkipForTest() { OnSkip(); }
        public string PhaseName => _phase.ToString();
        public void ReplaceForTest(int index) { OnReplacePick(index); }
        public bool IsReplacing => _phase == Phase.Replacing;

        void UpdatePicking(float dt)
        {
            for (int i = 0; i < 3; i++)
            {
                if (i == _pickedReel)
                {
                    float s = Mathf.Lerp(1f, 1.16f, Mathf.Clamp01(_phaseT / 0.22f));
                    _reelRt[i].localScale = new Vector3(s, s, 1f);
                    _reelRt[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_phaseT * 30f) * 1.6f * Mathf.Clamp01(1f - _phaseT / 0.4f));
                    _reelGroup[i].alpha = 1f;
                    _reelBorder[i].color = Color.Lerp(AugmentSystem.RarityColor(AugmentSystem.DefOf(_pendingId).rarity), Color.white,
                        0.5f + 0.5f * Mathf.Sin(_phaseT * 26f));
                }
                else
                {
                    _reelGroup[i].alpha = Mathf.Clamp01(1f - _phaseT / 0.3f);
                    _reelRt[i].localScale = Vector3.one * Mathf.Lerp(1f, 0.84f, Mathf.Clamp01(_phaseT / 0.3f));
                }
            }
            _subtitle.text = "신호 동기화 중…";

            if (_phaseT >= 0.58f) AfterPick();
        }
    }
}
