using System;
using System.Collections.Generic;
using UnityEngine;

namespace StockHouse
{
    /// <summary>스마트폰 문자 한 통.</summary>
    public class SmsMessage
    {
        public string sender, body, glyph;
        public int day;
        public bool read;
        public Color tone;
    }

    /// <summary>전화 통화 결과(대사 + 가능한 즉시 실행 버튼).</summary>
    public class CallResult
    {
        public int contactId;
        public string text = "";
        public string actionLabel;
        public int actionId = -1;    // 0 = 전화로 세금 납부, 1 = 전화로 배달 주문
        public bool actionDone;
    }

    /// <summary>
    /// GTA 스타일 스마트폰의 "통신 서비스": 문자함(수신/읽음)과 연락처 전화 통화.
    /// · 국세청: 세금/연체료 안내 + 전화 즉시 납부
    /// · 배달 앱: 오늘의 메뉴 안내 + 전화 주문
    /// · 의문의 브로커: 다음 강화 전화 안내
    /// · 엄마: 5일에 한 번 용돈(₩10만) + 안부
    /// · 한빛 증권: 오늘의 관심 종목 힌트
    /// </summary>
    [DefaultExecutionOrder(-45)]
    public class PhoneService : MonoBehaviour
    {
        public static PhoneService I { get; private set; }

        public readonly List<SmsMessage> messages = new List<SmsMessage>(48);
        public event Action OnChanged;

        public const int C_Tax = 0, C_Delivery = 1, C_Broker = 2, C_Mom = 3, C_Brokerage = 4;
        public const int ContactCount = 5;

        public static readonly string[] ContactNames =
        {
            "국세청 세금 상담", "배달 앱 고객센터", "의문의 브로커", "엄마", "한빛 증권 상담"
        };
        public static readonly string[] ContactSubs =
        {
            "세금·체납·연체료 안내", "배달 주문 · 오늘의 메뉴", "강화 제안 전화 안내", "용돈 · 안부 전화", "시장 힌트 · 추천 종목"
        };
        public static readonly string[] ContactGlyphs = { "₩", "♨", "☎", "♥", "▲" };

        readonly int[] _lastCallDay = { -1, -1, -1, -1, -1 };
        int _lastMomGiftDay = -20;
        public const float MomGiftAmount = 100_000f;

        public int UnreadCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < messages.Count; i++) if (!messages[i].read) n++;
                return n;
            }
        }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        int Today => GameManager.I != null && GameManager.I.market != null ? GameManager.I.market.day : 1;

        /// <summary>문자 한 통 추가(최신이 맨 앞). notify=true면 토스트도 띄운다.</summary>
        public void Send(string sender, string body, Color tone, string glyph = "✉", bool notify = false)
        {
            messages.Insert(0, new SmsMessage
            {
                sender = sender, body = body, glyph = glyph, day = Today, read = false, tone = tone
            });
            if (messages.Count > 40) messages.RemoveAt(messages.Count - 1);
            if (OnChanged != null) OnChanged();
            if (notify && GameManager.I != null) GameManager.I.Toast("✉ 새 문자 · " + sender);
        }

        public int MarkAllRead()
        {
            int n = 0;
            for (int i = 0; i < messages.Count; i++)
                if (!messages[i].read) { messages[i].read = true; n++; }
            if (n > 0 && OnChanged != null) OnChanged();
            return n;
        }

        public void Clear()
        {
            messages.Clear();
            for (int i = 0; i < _lastCallDay.Length; i++) _lastCallDay[i] = -1;
            _lastMomGiftDay = -20;
            if (OnChanged != null) OnChanged();
        }

        public bool CanCallToday(int id)
        {
            if (id < 0 || id >= ContactCount) return false;
            return _lastCallDay[id] != Today;
        }

        public CallResult Call(int id)
        {
            var res = new CallResult { contactId = id };
            var gm = GameManager.I;
            if (gm == null || gm.life == null || gm.portfolio == null)
            {
                res.text = "통신 상태가 불량해 연결되지 않는다.";
                return res;
            }
            if (id < 0 || id >= ContactCount) { res.text = "없는 번호입니다."; return res; }
            if (!CanCallToday(id))
            {
                res.text = "오늘은 이미 이 번호로 통화했다.\n내일 다시 걸어보자.";
                return res;
            }

            _lastCallDay[id] = Today;
            var life = gm.life;
            var p = gm.portfolio;
            int day = Today;

            switch (id)
            {
                case C_Tax:
                {
                    var b = life.UnpaidBill;
                    if (b == null)
                    {
                        res.text = "국세청입니다. 현재 미납된 세금이 없습니다.\n" +
                            "다음 청구는 " + life.NextBillDay + "일차에 발행됩니다.\n" +
                            "지금까지 연체 " + life.lateCount + "회 · 다음 연체 시 연체료 " +
                            Mathf.RoundToInt(life.LateRate * 100f) + "%가 부과됩니다.";
                    }
                    else
                    {
                        string body = "국세청입니다. " + b.issueDay + "일차 청구서 " +
                            HUDController.Money(b.AmountDue) + "이(가) 미납 상태입니다.";
                        if (b.collectorVisited)
                        {
                            body += "\n세금 징수원 방문 후 연체료 " + Mathf.RoundToInt(b.penaltyRate * 100f) + "%(" +
                                HUDController.Money(b.penalty) + ")가 가산되었습니다.\n오늘(" + (b.dueDay + 1) +
                                "일차) 안에 납부하지 않으면 압류됩니다!";
                        }
                        else
                        {
                            body += "\n납부 기한은 " + b.dueDay + "일차입니다.\n기한을 넘기면 다음 날 세금 징수원이 방문하며 연체료 " +
                                Mathf.RoundToInt(life.LateRate * 100f) + "%(현재 연체 " + life.lateCount + "회 기준)가 가산됩니다.";
                        }
                        if (p.cash + 0.01f >= b.AmountDue)
                        {
                            body += "\n보유 현금으로 지금 바로 전화 납부가 가능합니다.";
                            res.actionLabel = "전화로 즉시 납부 (" + HUDController.Money(b.AmountDue) + ")";
                            res.actionId = 0;
                        }
                        else
                        {
                            body += "\n보유 현금이 부족합니다. (필요 " + HUDController.Money(b.AmountDue) +
                                " / 보유 " + HUDController.Money(p.cash) + ")";
                        }
                        res.text = body;
                    }
                    break;
                }
                case C_Delivery:
                {
                    if (life.ateToday)
                        res.text = "배달 앱 고객센터입니다.\n오늘은 이미 주문하셨습니다. 내일 다시 주문해 주세요.";
                    else if (!life.CanOrderDelivery)
                        res.text = "지금은 주문을 받을 수 없습니다.\n잠시 후 다시 걸어주세요.";
                    else
                    {
                        res.text = "배달 앱 고객센터입니다.\n오늘의 추천 메뉴는 '" + life.TodayDeliveryMenu + "'입니다.\n배달비 포함 " +
                            HUDController.Money(life.DeliveryCost) + " · 주문 즉시 배고픔 100% 회복!";
                        if (p.cash + 0.01f >= life.DeliveryCost)
                        {
                            res.actionLabel = "전화로 주문하기 (" + HUDController.Money(life.DeliveryCost) + ")";
                            res.actionId = 1;
                        }
                        else res.text += "\n현금이 부족합니다. (보유 " + HUDController.Money(p.cash) + ")";
                    }
                    break;
                }
                case C_Broker:
                {
                    int next = (day / 10 + 1) * 10;
                    var aug = gm.augments;
                    string eq = aug != null ? aug.equipped.Count + " / " + aug.MaxSlots : "-";
                    res.text = "…의문의 브로커다.\n강화 제안 전화는 " + next + "일차에 다시 걸겠다. (D-" +
                        Mathf.Max(0, next - day) + ")\n현재 장착 슬롯 " + eq + ". 준비가 되면 받아라.";
                    break;
                }
                case C_Mom:
                {
                    bool gift = day - _lastMomGiftDay >= 5;
                    if (gift)
                    {
                        _lastMomGiftDay = day;
                        p.AddCash(MomGiftAmount);
                        res.text = "밥은 먹었니? 엄마다.\n용돈 조금 보냈어 (" + HUDController.Money(MomGiftAmount) +
                            ").\n무리하지 말고 꼭 챙겨 먹어!";
                        Send("엄마", "용돈 " + HUDController.Money(MomGiftAmount) + " 보냈어. 밥 꼭 챙겨 먹고 무리하지 마.",
                            UITheme.Up, "♥");
                        gm.Toast("엄마에게서 용돈 " + HUDController.Money(MomGiftAmount) + "을 받았다!");
                        if (gm.hud != null)
                            gm.hud.PushNews("[가족] 엄마가 용돈 " + HUDController.Money(MomGiftAmount) + "을 보내줬다.", UITheme.Up);
                    }
                    else
                    {
                        res.text = "밥은 먹었니? 무리하지 말고 밥 잘 챙겨 먹어.\n(용돈은 5일에 한 번만 보내줄 수 있단다. " +
                            Mathf.Max(0, 5 - (day - _lastMomGiftDay)) + "일 뒤에 또 줄게.)";
                    }
                    break;
                }
                default:
                {
                    var m = gm.market;
                    if (m != null && m.stocks.Count > 0)
                    {
                        Stock pick = null;
                        float best = -999f;
                        for (int i = 0; i < m.stocks.Count; i++)
                        {
                            var s = m.stocks[i];
                            float gap = s.fair > 0f ? (s.fair - s.price) / s.fair : 0f;
                            float score = gap - s.ChangePct * 0.004f;
                            if (score > best) { best = score; pick = s; }
                        }
                        if (pick != null)
                        {
                            res.text = "한빛 증권 상담센터입니다.\n오늘의 관심 종목: " + pick.name + " (" + pick.code + ")\n현재가 " +
                                ScreenKit.Price(pick.price) + " · 전일 대비 " + ScreenKit.SignedPct(pick.ChangePct) + "\n" +
                                "추정 공정가치 대비 " + (best >= 0f ? "저평가" : "고평가") + " 구간입니다.\n투자 판단은 본인 책임!";
                            Send("한빛 증권", "오늘의 관심 종목: " + pick.name + " (" + pick.code + ") · " +
                                ScreenKit.Price(pick.price) + " (" + ScreenKit.SignedPct(pick.ChangePct) + ")",
                                UITheme.Blue, "▲");
                        }
                        else res.text = "한빛 증권 상담센터입니다. 지금은 안내할 종목이 없습니다.";
                    }
                    else res.text = "한빛 증권 상담센터입니다. 시장 정보를 불러오지 못했습니다.";
                    break;
                }
            }
            return res;
        }

        /// <summary>통화 중 화면의 실행 버튼 처리.</summary>
        public void InvokeAction(CallResult res)
        {
            if (res == null || res.actionId < 0 || res.actionDone) return;
            var gm = GameManager.I;
            if (gm == null || gm.life == null) return;

            if (res.actionId == 0)
            {
                var b = gm.life.UnpaidBill;
                if (b == null)
                {
                    res.text = "이미 납부가 완료되었습니다.";
                    res.actionDone = true;
                    return;
                }
                float amount = b.AmountDue;
                bool ok = gm.life.PayCurrentBill();
                if (ok)
                {
                    res.text = "전화 납부 완료!\n" + HUDController.Money(amount) +
                        "이 결제되었습니다.\n이용해 주셔서 감사합니다.";
                    res.actionDone = true;
                    Send("국세청", "세금 " + HUDController.Money(amount) + " 전화 납부가 정상 처리되었습니다.", UITheme.Up, "₩");
                }
                else
                {
                    res.text = "결제에 실패했습니다.\n보유 현금을 확인해 주세요.";
                }
            }
            else if (res.actionId == 1)
            {
                bool ok = gm.life.OrderDelivery();
                if (ok)
                {
                    res.text = "주문 완료!\n'" + gm.life.TodayDeliveryMenu + "'이(가) 곧 도착합니다.\n맛있게 드세요!";
                    res.actionDone = true;
                    Send("배달 앱", "주문하신 '" + gm.life.TodayDeliveryMenu + "' 배달이 접수되었습니다. 곧 도착합니다!",
                        UITheme.Gold, "♨");
                }
                else res.text = "주문에 실패했습니다.\n이미 식사했거나 현금이 부족합니다.";
            }
        }
    }
}
