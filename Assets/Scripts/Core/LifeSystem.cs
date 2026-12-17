using System.Collections.Generic;
using UnityEngine;

namespace StockHouse
{
    /// <summary>한 번 발행된 청구서(월세 + 전기세 + 식비 + 카드값 + 보험료).</summary>
    public class Bill
    {
        public int issueDay;
        public int dueDay;
        public float rent, electricity, food, card, insurance;
        public float pcHours;
        public bool paid;
        public int paidDay;
        public bool delinquentNotified;
        public bool collectorVisited;   // 기한 초과 → 세금 징수원 방문 여부
        public float penaltyRate;       // 이 청구서에 적용된 연체료율 (0.05 / 0.08 / 0.10 / 0.15)
        public float penalty;           // 가산된 연체료 금액
        public bool paidLate;

        public float Total => rent + electricity + food + card + insurance;
        /// <summary>연체료까지 포함한 최종 납부액.</summary>
        public float AmountDue => Total + penalty;
        public bool IsOverdue => !paid && collectorVisited;
    }

    /// <summary>
    /// 집에서의 생활 시스템.
    /// · PC 전원(전기세 누적), 배고픔(배달 주문/기절/병원비)
    /// · 20일마다 청구서 발행, 5일 유예 후 미납이면 게임 오버
    /// · 자산에 따른 거주지(단계) 성장 + 일일 배당
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public class LifeSystem : MonoBehaviour
    {
        public const float HungerMax = 100f;

        // ---- 거주지 단계(자산 기준, 한 번 올라가면 유지) ----
        static readonly float[] StageThresholds = { 6_000_000f, 9_000_000f, 15_000_000f, 30_000_000f };
        static readonly string[] StageNames =
        {
            "오피스텔 원룸", "신축 투룸", "한강뷰 아파트", "펜트하우스", "최고급 저택"
        };
        static readonly float[] DividendRates = { 0.009f, 0.0115f, 0.0145f, 0.018f, 0.022f };
        static readonly float[] DeliveryBase = { 18_000f, 28_000f, 45_000f, 80_000f, 150_000f };

        static readonly string[] DeliveryMenus =
        {
            "바삭 후라이드 치킨", "불향 고기 피자", "모둠 초밥 세트", "매콤 제육덮밥",
            "진한 돈코츠 라멘", "수제 왕돈까스", "매운 떡볶이 세트", "고소한 족발 보쌈"
        };

        // ---- 상태 ----
        public float hunger = HungerMax;
        public bool ateToday;
        public bool PcOn = true;
        public int StageIndex { get; private set; }
        public Bill currentBill;                   // 가장 최근에 발행된 청구서
        public readonly List<Bill> bills = new List<Bill>();

        // ---- 연체(세금 징수원) 규칙 ----
        // 납부가 늦은 횟수에 따라 다음 연체에 적용되는 가산율이 올라간다: 5% → 8% → 10% → 15%
        static readonly float[] LateRates = { 0.05f, 0.08f, 0.10f, 0.15f };

        // ---- 진행 수치 ----
        float _pcHoursThisPeriod;                  // 이번 청구 기간에 PC를 켜둔 게임 시간
        int _nextBillDay = 20;
        float _warnTimer;
        bool _fainting;
        bool _faintPending;
        bool _subscribed;

        public int lateCount { get; private set; }          // 지금까지 납부가 늦어진 횟수
        public bool CollectorOutside { get; private set; }  // 세금 징수원이 집 앞에 와 있는지

        public bool IsFainting => _fainting;
        public int NextBillDay => _nextBillDay;
        public float PcHoursThisPeriod => _pcHoursThisPeriod;

        public static float LateRateFor(int count) => LateRates[Mathf.Clamp(count, 0, LateRates.Length - 1)];
        /// <summary>다음에 연체할 때 적용될 연체료율 (현재 연체 횟수 기준).</summary>
        public float LateRate => LateRateFor(lateCount);

        // 기한 전 예상 청구액(강화 할인 반영)
        public float EstimatedRent => Round1000(380_000f * BillMult * BillAugMult);
        public float EstimatedFood => Round1000(190_000f * BillMult * BillAugMult);
        public float EstimatedCard => Round1000(130_000f * BillMult * BillAugMult);
        public float EstimatedInsurance => Round1000(90_000f * BillMult * BillAugMult);
        public float EstimatedTotal => EstimatedRent + CurrentElectricity + EstimatedFood + EstimatedCard + EstimatedInsurance;

        public Bill UnpaidBill =>
            currentBill != null && !currentBill.paid ? currentBill : null;

        public string StageName => StageNames[Mathf.Clamp(StageIndex, 0, StageNames.Length - 1)];
        public float DividendRate
        {
            get
            {
                float r = DividendRates[Mathf.Clamp(StageIndex, 0, DividendRates.Length - 1)];
                var aug = GameManager.I != null ? GameManager.I.augments : null;
                if (aug != null) r += aug.DividendBonus;
                return r;
            }
        }

        /// <summary>운세(횡재/불운) 보정. WeatherSystem에서 사용.</summary>
        public float LuckBonus
        {
            get
            {
                var aug = GameManager.I != null ? GameManager.I.augments : null;
                return (aug != null ? aug.LuckBonus : 0f) + StageIndex * 0.01f;
            }
        }

        public float BillMult => 1f + StageIndex * 0.55f;
        float BillAugMult
        {
            get
            {
                var aug = GameManager.I != null ? GameManager.I.augments : null;
                return aug != null ? aug.BillMult : 1f;
            }
        }
        float ElectricityAugMult
        {
            get
            {
                var aug = GameManager.I != null ? GameManager.I.augments : null;
                return aug != null ? aug.ElectricityMult : 1f;
            }
        }

        public float ElectricityBase => 45_000f * BillMult * ElectricityAugMult;
        public float ElectricityRatePerHour => 600f * BillMult * ElectricityAugMult;

        /// <summary>이번 청구 기간에 지금까지 쌓인 예상 전기세(기본료 + PC 사용량).</summary>
        public float CurrentElectricity =>
            Round1000(45_000f * BillMult * ElectricityAugMult * BillAugMult + _pcHoursThisPeriod * ElectricityRatePerHour * BillAugMult);

        public float DeliveryCost
        {
            get
            {
                float c = DeliveryBase[Mathf.Clamp(StageIndex, 0, DeliveryBase.Length - 1)];
                var aug = GameManager.I != null ? GameManager.I.augments : null;
                if (aug != null) c *= aug.DeliveryMult;
                return Round100(c);
            }
        }

        public float HospitalCost
        {
            get
            {
                float c = 300_000f * BillMult;
                var aug = GameManager.I != null ? GameManager.I.augments : null;
                if (aug != null) c *= aug.HospitalMult;
                return Round1000(c);
            }
        }

        public string TodayDeliveryMenu => DeliveryMenus[Mathf.Abs((GameManager.I != null && GameManager.I.market != null ? GameManager.I.market.day : 1) * 5 + 3) % DeliveryMenus.Length];

        static float Round100(float v) => Mathf.Round(v / 100f) * 100f;
        static float Round1000(float v) => Mathf.Round(v / 1000f) * 1000f;

        // ================================================================ lifecycle

        void Awake()
        {
            RuntimeProps.EnsureAll();
        }

        void Start()
        {
            Subscribe();
            CollectorOutside = false;
            RuntimeProps.SetCollectorVisible(false);
            if (GameManager.I != null && GameManager.I.market != null)
            {
                int d = GameManager.I.market.day;
                _nextBillDay = ((d / 20) + 1) * 20;
                if (d % 20 == 0) _nextBillDay = d + 20;
            }
        }

        void Subscribe()
        {
            if (_subscribed) return;
            var gm = GameManager.I;
            if (gm == null || gm.market == null) return;
            gm.market.OnTick += OnTick;
            gm.market.OnDayStart += OnDayStart;
            _subscribed = true;
        }

        void OnDestroy()
        {
            var gm = GameManager.I;
            if (_subscribed && gm != null && gm.market != null)
            {
                gm.market.OnTick -= OnTick;
                gm.market.OnDayStart -= OnDayStart;
            }
        }

        void Update()
        {
            if (_warnTimer > 0f) _warnTimer -= Time.unscaledDeltaTime;
            if (!_subscribed) Subscribe();

            // 수면 중 배고픔이 바닥나면 깨어난 직후 기절 처리
            if (_faintPending)
            {
                var gm = GameManager.I;
                if (gm == null || gm.IsGameOver) { _faintPending = false; return; }
                if (gm.IsSleeping || gm.IsModalOpen || gm.IsUIOpen || _fainting) return;
                _faintPending = false;
                Faint();
            }
        }

        // ================================================================ ticks

        void OnTick()
        {
            var gm = GameManager.I;
            if (gm == null || gm.market == null || gm.portfolio == null) return;
            if (gm.IsGameOver) return;

            // PC 전원이 켜져 있는 동안 전기 사용 시간 누적 (1틱 = 8분)
            // 잠자는 동안에도 PC를 켜두면 전기세가 쌓인다.
            if (PcOn)
            {
                _pcHoursThisPeriod += 8f / 60f;
                if (_pcHoursThisPeriod > 24f * 25f) _pcHoursThisPeriod = 24f * 25f;
            }

            if (_fainting) return;

            // 배고픔 감소 (하루를 건너뛰며 자도 배고픔은 그대로 줄어든다)
            float drain = 100f / (Mathf.Max(1, gm.market.ticksPerDay) * 1.15f);
            var aug = gm.augments;
            if (aug != null) drain *= aug.HungerDrainMult;
            hunger = Mathf.Max(0f, hunger - drain);

            if (hunger <= 0.0001f)
            {
                if (gm.IsSleeping) { _faintPending = true; return; }
                Faint();
                return;
            }
            if (gm.IsSleeping) return; // 경고/단계 판정은 깨어 있을 때만

            if (hunger < 28f && _warnTimer <= 0f)
            {
                _warnTimer = 12f;
                gm.Toast("배가 고프다… 스마트폰(F)으로 배달을 주문하자!");
            }

            // 거주지 단계 상승 판정
            float assets = gm.portfolio.TotalAssets(gm.market);
            int want = 0;
            for (int i = 0; i < StageThresholds.Length; i++)
                if (assets >= StageThresholds[i]) want = i + 1;
            if (want > StageIndex)
            {
                StageIndex = Mathf.Min(want, StageNames.Length - 1);
                OnStageUp(gm);
            }
        }

        void OnDayStart(int day)
        {
            var gm = GameManager.I;
            if (gm == null || gm.market == null || gm.portfolio == null) return;
            if (gm.IsGameOver) return;

            ateToday = false;
            _warnTimer = 0f;

            // 1) 미납 청구서 점검 (기한 내 납부 → 통과, 기한 초과 시 세금 징수원 방문)
            if (!HandleBillCycle(day, gm)) return;
            if (gm.IsGameOver) return;

            // 2) 새 청구서 발행 (20일마다)
            if (day >= _nextBillDay && UnpaidBill == null)
                IssueBill(day, gm);

            // 3) 일일 배당 지급
            float assets = gm.portfolio.TotalAssets(gm.market);
            float div = Round100(assets * DividendRate);
            if (div > 0f)
            {
                gm.portfolio.AddCash(div);
                if (gm.hud != null)
                {
                    gm.Toast("일일 배당 +" + HUDController.Money(div));
                    gm.hud.PushNews("[배당] " + day + "일차 자산 수익 +" + HUDController.Money(div) +
                        " (" + (DividendRate * 100f).ToString("0.00") + "%)", UITheme.Up);
                }
            }
        }

        /// <summary>
        /// 청구서 납부 기한 관리.
        /// · 기한(dueDay)까지 내면 연체 없음.
        /// · 기한 다음 날(dueDay+1): 세금 징수원이 방문 → 연체 횟수에 따른 가산율(5/8/10/15%)을 붙여 징수.
        ///     - 현금이 충분하면 가산된 금액을 강제 징수하고 종료.
        ///     - 현금이 부족하면 가산된 금액을 청구서에 확정하고 그날 하루 안에 납부할 마지막 기회를 준다.
        /// · 그다음 날(dueDay+2)까지도 미납이면 압류 → 게임 오버.
        /// </summary>
        bool HandleBillCycle(int day, GameManager gm)
        {
            var b = UnpaidBill;
            if (b == null)
            {
                CollectorOutside = false;
                RuntimeProps.SetCollectorVisible(false);
                return true;
            }

            int visitDay = b.dueDay + 1;

            // 마지막 유예일(징수원 방문 다음 날)마저 넘기면 압류 = 게임 오버
            if (day > visitDay)
            {
                gm.GameOver("세금과 집세를 끝내 내지 못했다.\n세금 징수원이 집을 압류하고 말았다…");
                return false;
            }

            // 징수원 방문일
            if (day == visitDay && !b.collectorVisited)
            {
                b.collectorVisited = true;
                float rate = LateRate;                 // 이번 연체에 적용되는 가산율
                b.penaltyRate = rate;
                b.penalty = Round1000(b.Total * rate);
                lateCount++;                           // 연체 1회 확정 → 다음 가산율 인상
                CollectorOutside = true;
                RuntimeProps.SetCollectorVisible(true);
                gm.hud?.Toast("문을 두드리는 소리가 들렸다… 세금 징수원이 찾아왔다!");

                float due = b.AmountDue;
                string pct = Mathf.RoundToInt(rate * 100f) + "%";

                if (gm.portfolio.cash + 0.01f >= due)
                {
                    // 현금이 있으면 그 자리에서 가산금까지 강제 징수
                    gm.portfolio.AddCash(-due);
                    b.paid = true;
                    b.paidLate = true;
                    b.paidDay = day;
                    CollectorOutside = false;
                    RuntimeProps.SetCollectorVisible(false);

                    string em = HUDController.Money(due);
                    if (gm.hud != null)
                    {
                        gm.hud.ShowBanner("세금 징수원 방문 · 징수 완료",
                            "연체료 " + pct + " 포함 " + em + " 강제 징수 · 누적 연체 " + lateCount + "회");
                        gm.hud.PushNews("[징수] 세금 징수원 방문 · 연체료 " + pct + " 포함 " + em + " 징수 (연체 " + lateCount + "회)", UITheme.Gold);
                    }
                    gm.Toast("세금 징수원이 연체료 " + pct + "를 붙여 " + em + "을 징수해 갔다.");
                    Sms("국세청",
                        "체납 세금 " + HUDController.Money(b.Total) + " + 연체료 " + pct + "(" + HUDController.Money(b.penalty) +
                        ") = " + em + "이 징수되었습니다. (누적 연체 " + lateCount + "회 · 다음 연체료율 " +
                        Mathf.RoundToInt(LateRate * 100f) + "%)", UITheme.Up, "₩");
                    Debug.Log("[Tax] collector collected due=" + Mathf.RoundToInt(due) + " rate=" + rate + " lateCount=" + lateCount);
                }
                else
                {
                    // 현금 부족 → 가산금만 확정하고 마지막 납부 기회(오늘 하루) 부여
                    string em = HUDController.Money(due);
                    if (gm.hud != null)
                    {
                        gm.hud.ShowBanner("세금 징수원 방문 · 체납",
                            "연체료 " + pct + " 가산 " + em + " · 오늘 안에 내지 않으면 압류!");
                        gm.hud.PushNews("[체납] 세금 징수원 방문 · 연체료 " + pct + " 가산 " + em + " · 오늘 안에 납부하지 않으면 압류", UITheme.Down);
                    }
                    Sms("국세청",
                        "체납 세금에 연체료 " + pct + "(" + HUDController.Money(b.penalty) + ")가 가산되었습니다.\n오늘(" + day +
                        "일차) 안에 " + em + "을 납부하지 않으면 집이 압류됩니다.\n스마트폰 [세금·청구서] 앱 또는 국세청 전화로 납부하세요.",
                        UITheme.Down, "₩");
                    Debug.Log("[Tax] collector visit insufficient due=" + Mathf.RoundToInt(due) + " rate=" + rate + " lateCount=" + lateCount);
                }
                return true;
            }

            if (b.collectorVisited)
            {
                // 징수원이 다녀갔지만 아직 미납 → 오늘이 마지막 날
                gm.Toast("체납 경고! 오늘 안에 " + HUDController.Money(b.AmountDue) + "을 내지 않으면 압류된다.");
            }
            else if (day == b.dueDay)
            {
                // 기한 당일 아침 알림
                gm.Toast("오늘은 청구서 납부 기한일이다! " + HUDController.Money(b.AmountDue) +
                    " · 내일부터 연체료 " + Mathf.RoundToInt(LateRate * 100f) + "%");
                Sms("국세청", "오늘은 " + b.issueDay + "일차 청구서(" + HUDController.Money(b.AmountDue) +
                    ") 납부 기한일입니다. 내일부터 연체료 " + Mathf.RoundToInt(LateRate * 100f) +
                    "%와 함께 세금 징수원이 방문합니다.", UITheme.Gold, "₩");
            }
            else if (day == b.dueDay - 1 && !b.delinquentNotified)
            {
                // 기한 하루 전 예고 문자
                b.delinquentNotified = true;
                Sms("국세청", b.issueDay + "일차 청구서 " + HUDController.Money(b.AmountDue) + " 납부 기한이 내일(" +
                    b.dueDay + "일차)까지입니다. 기한을 넘기면 연체료 " + Mathf.RoundToInt(LateRate * 100f) +
                    "%와 함께 세금 징수원이 방문합니다.", UITheme.Gold, "₩");
                gm.Toast("청구서 납부 기한이 하루 남았다. (스마트폰 F → 세금·청구서)");
            }
            return true;
        }

        void IssueBill(int day, GameManager gm)
        {
            var b = new Bill
            {
                issueDay = day,
                dueDay = day + 5,
                pcHours = _pcHoursThisPeriod
            };
            float bm = BillMult * BillAugMult;
            b.rent = Round1000(380_000f * bm);
            b.electricity = Round1000((45_000f * BillMult * ElectricityAugMult + _pcHoursThisPeriod * ElectricityRatePerHour) * BillAugMult);
            b.food = Round1000(190_000f * bm);
            b.card = Round1000(130_000f * bm);
            b.insurance = Round1000(90_000f * bm);

            bills.Add(b);
            if (bills.Count > 24) bills.RemoveAt(0);
            currentBill = b;
            _pcHoursThisPeriod = 0f;
            _nextBillDay += 20;

            if (gm.hud != null)
            {
                gm.hud.ShowBanner("청구서 도착", "합계 " + HUDController.Money(b.Total) +
                    " · " + b.dueDay + "일차까지 납부 (미납 시 다음 날 징수원 방문)");
                gm.hud.PushNews("[청구서] " + day + "일차 발행 · 합계 " + HUDController.Money(b.Total) +
                    " · 기한 " + b.dueDay + "일차", UITheme.Gold);
            }
            gm.Toast("새 청구서가 발행됐다. 스마트폰(F) 또는 보조 모니터에서 확인하자.");
            Sms("국세청",
                day + "일차 청구서가 발행되었습니다.\n합계 " + HUDController.Money(b.Total) + " · 납부 기한 " + b.dueDay + "일차\n" +
                "기한을 넘기면 다음 날 세금 징수원이 방문하며 연체료 " + Mathf.RoundToInt(LateRate * 100f) +
                "%(누적 연체 " + lateCount + "회 기준)가 가산됩니다.",
                UITheme.Gold, "₩");
        }

        void Sms(string sender, string body, Color tone, string glyph = "✉")
        {
            var gm = GameManager.I;
            if (gm != null && gm.phone != null) gm.phone.Send(sender, body, tone, glyph);
        }

        void OnStageUp(GameManager gm)
        {
            if (gm.hud != null)
            {
                gm.hud.ShowBanner("이사 완료 · " + StageName,
                    "더 좋은 집으로 이사했다! 일일 배당 " + (DividendRate * 100f).ToString("0.00") +
                    "% · 청구서 규모 상승");
                gm.hud.PushNews("[이사] " + StageName + "(으)로 이사! 일일 배당 " +
                    (DividendRate * 100f).ToString("0.00") + "%", UITheme.Gold);
            }
            gm.Toast("축하한다! " + StageName + "(으)로 이사했다.");
        }

        // ================================================================ economy actions

        public bool CanOrderDelivery => !ateToday && !_fainting;

        public bool OrderDelivery()
        {
            var gm = GameManager.I;
            if (gm == null || gm.portfolio == null) return false;
            if (ateToday)
            {
                gm.Toast("오늘은 이미 배달을 주문했다. 내일 또 주문하자.");
                return false;
            }
            float cost = DeliveryCost;
            if (gm.portfolio.cash + 0.01f < cost)
            {
                gm.Toast("현금이 부족해 배달을 주문할 수 없다. (필요 " + HUDController.Money(cost) + ")");
                return false;
            }
            gm.portfolio.AddCash(-cost);
            ateToday = true;
            hunger = HungerMax;
            string menu = TodayDeliveryMenu;
            gm.Toast("배달 도착! " + menu + " · " + HUDController.Money(cost));
            if (gm.hud != null)
                gm.hud.PushNews("[생활] 배달 주문 · " + menu + " (" + HUDController.Money(cost) + ")", UITheme.Ink);
            return true;
        }

        public bool PayCurrentBill()
        {
            var gm = GameManager.I;
            if (gm == null || gm.portfolio == null) return false;
            var b = UnpaidBill;
            if (b == null)
            {
                gm.Toast("납부할 청구서가 없다.");
                return false;
            }
            float total = b.AmountDue;                 // 연체료가 붙었다면 포함해서 납부
            if (gm.portfolio.cash + 0.01f < total)
            {
                gm.Toast("현금이 부족하다! (필요 " + HUDController.Money(total) + ")");
                return false;
            }
            gm.portfolio.AddCash(-total);
            b.paid = true;
            b.paidDay = gm.market != null ? gm.market.day : 0;
            b.paidLate = b.collectorVisited;
            CollectorOutside = false;
            RuntimeProps.SetCollectorVisible(false);
            gm.Toast("청구서 납부 완료 · " + HUDController.Money(total));
            if (gm.hud != null)
            {
                gm.hud.ShowBanner(b.penalty > 0f ? "연체료 포함 납부 완료" : "납부 완료",
                    (b.penalty > 0f ? "연체료 " + Mathf.RoundToInt(b.penaltyRate * 100f) + "% 포함 · " : "청구서 ") +
                    HUDController.Money(total) + " 납부 · 한 달 더 버틴다");
                gm.hud.PushNews("[납부] 청구서 " + HUDController.Money(total) + " 납부 완료" +
                    (b.penalty > 0f ? " (연체료 포함)" : ""), UITheme.Up);
            }
            return true;
        }

        public void TogglePc()
        {
            var gm = GameManager.I;
            if (_fainting || gm == null || gm.IsGameOver) return;
            PcOn = !PcOn;
            if (!PcOn)
            {
                if (gm.IsUIOpen) gm.CloseAll();
                gm.Toast("PC 전원을 껐다. 모니터가 꺼지고 뉴스 알림이 멈춘다 · 전기세 절약");
            }
            else
            {
                gm.Toast("PC 전원을 켰다. 모니터와 거래 단말기가 다시 켜진다.");
            }
        }

        // ================================================================ faint / hospital

        void Faint()
        {
            var gm = GameManager.I;
            if (gm == null || gm.portfolio == null || _fainting) return;
            if (gm.IsGameOver || gm.IsSleeping || gm.IsModalOpen) { _faintPending = true; return; }
            _fainting = true;

            float cost = HospitalCost;
            gm.portfolio.AddCash(-cost);
            hunger = 55f;
            ateToday = false;
            if (gm.IsUIOpen) gm.CloseAll();
            gm.SetPlayerActive(false);

            string after = "병원비 " + HUDController.Money(cost) + " 청구 · 겨우 정신을 차렸다";
            System.Action done = () =>
            {
                _fainting = false;
                if (gm == null || gm.IsGameOver) return;
                if (!gm.IsUIOpen && !gm.IsModalOpen && !gm.IsSleeping) gm.SetPlayerActive(true);
                gm.Toast("배고파서 쓰러졌다… 꼭 배달을 주문하자!");
                if (gm.hud != null)
                    gm.hud.PushNews("[건강] 영양실조로 기절 · 병원비 " + HUDController.Money(cost) + " 지출", UITheme.Down);
            };

            Debug.Log("[Life] 기절! 병원비 " + Mathf.RoundToInt(cost));
            if (gm.hud != null) gm.hud.PlayFadeTransition("기절했다…", "영양실조로 쓰러져 병원에 실려갔다", after, null, done);
            else done();
        }

        // ---- 검증용 ----
        public void SetHungerForTest(float v) { hunger = Mathf.Clamp(v, 0f, HungerMax); }
        public void SetPcHoursForTest(float h) { _pcHoursThisPeriod = Mathf.Max(0f, h); }
        public void IssueBillForTest()
        {
            var gm = GameManager.I;
            if (gm != null && gm.market != null) IssueBill(gm.market.day, gm);
        }
        /// <summary>현재 날짜로 하루 시작 처리를 즉시 실행(징수원 방문/게임오버 테스트용).</summary>
        public void TriggerDayStartForTest()
        {
            var gm = GameManager.I;
            if (gm != null && gm.market != null) OnDayStart(gm.market.day);
        }
        public void SetLateCountForTest(int n) { lateCount = Mathf.Max(0, n); }
    }
}
