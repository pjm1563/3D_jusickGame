using System;
using System.Collections.Generic;
using UnityEngine;

namespace StockHouse
{
    /// <summary>
    /// 10일마다 걸려오는 "의문의 브로커" 전화로 강화(증강)를 하나씩 장착한다.
    /// 기본 슬롯 5개, '증설 슬롯' 강화로 최대 7개까지 늘릴 수 있다.
    /// </summary>
    public class AugmentSystem : MonoBehaviour
    {
        public class Def
        {
            public string id, name, glyph, desc, colorHex;
            public int rarity;      // 0 일반, 1 희귀, 2 전설
            public int maxStacks;
            public float weight;
        }

        public static readonly List<Def> Pool = new List<Def>
        {
            new Def { id = "slot", name = "증설 슬롯", glyph = "✦", rarity = 2, maxStacks = 2, weight = 0.9f,
                desc = "강화 슬롯 최대치 +1.\n더 많은 강화를 동시에 장착할 수 있다." },
            new Def { id = "luck", name = "행운의 주사위", glyph = "♣", rarity = 0, maxStacks = 3, weight = 1.0f,
                desc = "날씨 운세(횡재) 확률 보정 +8%.\n불운 이벤트도 줄어든다." },
            new Def { id = "fee", name = "수수료 우대 카드", glyph = "％", rarity = 1, maxStacks = 2, weight = 0.7f,
                desc = "매수·매도 수수료 45% 할인.\n중첩하면 더 저렴해진다." },
            new Def { id = "dividend", name = "배당 귀족", glyph = "₩", rarity = 0, maxStacks = 3, weight = 1.0f,
                desc = "일일 배당률 +0.06%p.\n매일 아침 자산 운용 수익이 늘어난다." },
            new Def { id = "pcpower", name = "절전 설계", glyph = "⚡", rarity = 0, maxStacks = 2, weight = 0.9f,
                desc = "PC 전기세 -25%.\nPC를 켜둔 시간만큼 아끼는 금액이 커진다." },
            new Def { id = "insight", name = "내부자 단서", glyph = "◉", rarity = 1, maxStacks = 2, weight = 0.65f,
                desc = "뉴스 키워드 기사가 주가에 주는\n충격(등락률) +25%." },
            new Def { id = "delivery", name = "단골 식당", glyph = "♨", rarity = 0, maxStacks = 2, weight = 0.95f,
                desc = "배달비 -40%, 배고픔 감소 -20%.\n생활비 부담이 줄어든다." },
            new Def { id = "gamble", name = "도박사의 손", glyph = "♦", rarity = 1, maxStacks = 2, weight = 0.7f,
                desc = "운명의 동전 배당률 +0.08.\n승률은 그대로, 환수율이 오른다." },
            new Def { id = "hospital", name = "든든한 건강 보험", glyph = "✚", rarity = 0, maxStacks = 2, weight = 0.9f,
                desc = "병원비 -30%.\n기절해도 타격이 덜하다." },
            new Def { id = "news", name = "정보통", glyph = "☎", rarity = 1, maxStacks = 2, weight = 0.65f,
                desc = "키워드 기사 발행 빈도 +40%,\n호재 기사 확률 소폭 상승." },
            new Def { id = "shield", name = "서지 보호기", glyph = "◈", rarity = 2, maxStacks = 1, weight = 0.45f,
                desc = "정전이 발생해도 주가 충격과\n평가손익 변동이 절반으로 줄어든다." },
        };

        public readonly List<string> equipped = new List<string>();
        public event Action OnChanged;

        int _pendingCallDay;
        public int PendingCallDay => _pendingCallDay;

        System.Random _rng = new System.Random(7411);

        public int MaxSlots => 5 + Count("slot");

        public static Def DefOf(string id)
        {
            for (int i = 0; i < Pool.Count; i++) if (Pool[i].id == id) return Pool[i];
            return null;
        }

        public int Count(string id)
        {
            int n = 0;
            for (int i = 0; i < equipped.Count; i++) if (equipped[i] == id) n++;
            return n;
        }

        public bool Has(string id) => Count(id) > 0;

        public static string RarityName(int r) => r <= 0 ? "일반" : (r == 1 ? "희귀" : "전설");
        public static Color RarityColor(int r) =>
            r <= 0 ? UITheme.Dim : (r == 1 ? UITheme.Blue : UITheme.Gold);

        // ------------------------------------------------------------ effect values

        public float LuckBonus => Count("luck") * 0.08f;
        public float FeeMult => Mathf.Pow(0.55f, Count("fee"));
        public float DividendBonus => Count("dividend") * 0.0006f;
        public float ElectricityMult => Mathf.Pow(0.75f, Count("pcpower"));
        public float DeliveryMult => Mathf.Pow(0.60f, Count("delivery"));
        public float HungerDrainMult => Mathf.Pow(0.80f, Count("delivery"));
        public float HospitalMult => Mathf.Pow(0.70f, Count("hospital"));
        public float BillMult => 1f; // 청구서 배율 훅(향후 할인 강화 확장용)
        public float GamblePayoutBonus => Count("gamble") * 0.08f;
        public float NewsImpactMult => 1f + Count("insight") * 0.25f;
        public float NewsFreqMult => 1f + Count("news") * 0.40f;
        public float NewsGoodBonus => Count("news") * 0.035f;
        public float BlackoutShockScale => Mathf.Pow(0.5f, Count("shield"));

        // ------------------------------------------------------------ lifecycle

        void Start()
        {
            var gm = GameManager.I;
            if (gm != null && gm.market != null)
            {
                gm.market.OnDayStart += OnDayStart;
                SyncDerived();
            }
        }

        void OnDestroy()
        {
            var gm = GameManager.I;
            if (gm != null && gm.market != null) gm.market.OnDayStart -= OnDayStart;
        }

        void OnDayStart(int day)
        {
            if (day > 0 && day % 10 == 0) _pendingCallDay = day;
        }

        void Update()
        {
            if (_pendingCallDay <= 0) return;
            var gm = GameManager.I;
            if (gm == null || gm.market == null) return;
            if (gm.IsSleeping || gm.IsGameOver || gm.IsModalOpen) return;
            if (gm.augmentCallUI == null) return;

            int day = _pendingCallDay;
            _pendingCallDay = 0;
            gm.augmentCallUI.BeginCall(day, this);
        }

        void SyncDerived()
        {
            var gm = GameManager.I;
            if (gm != null && gm.portfolio != null) gm.portfolio.feeMult = FeeMult;
        }

        // ------------------------------------------------------------ offers & equip

        /// <summary>이번 전화에서 제시할 강화 3종을 뽑는다.</summary>
        public List<string> RollOffers(int day)
        {
            var result = new List<string>();
            var cands = new List<Def>();
            for (int i = 0; i < Pool.Count; i++)
            {
                var d = Pool[i];
                if (Count(d.id) >= d.maxStacks) continue;
                cands.Add(d);
            }
            if (cands.Count < 3)
            {
                for (int i = 0; i < Pool.Count && cands.Count < 3; i++)
                    if (!cands.Contains(Pool[i])) cands.Add(Pool[i]);
            }

            var used = new HashSet<string>();
            for (int pick = 0; pick < 3 && cands.Count > 0; pick++)
            {
                float total = 0f;
                for (int i = 0; i < cands.Count; i++)
                {
                    var d = cands[i];
                    if (used.Contains(d.id)) continue;
                    total += d.weight * (d.rarity == 0 ? 1f : (d.rarity == 1 ? 0.62f : 0.3f));
                }
                if (total <= 0f) break;
                float roll = (float)_rng.NextDouble() * total;
                Def chosen = null;
                for (int i = 0; i < cands.Count; i++)
                {
                    var d = cands[i];
                    if (used.Contains(d.id)) continue;
                    float w = d.weight * (d.rarity == 0 ? 1f : (d.rarity == 1 ? 0.62f : 0.3f));
                    roll -= w;
                    if (roll <= 0f) { chosen = d; break; }
                }
                if (chosen == null) chosen = cands[cands.Count - 1];
                used.Add(chosen.id);
                result.Add(chosen.id);
            }
            return result;
        }

        public bool Equip(string id)
        {
            if (string.IsNullOrEmpty(id) || DefOf(id) == null) return false;
            if (equipped.Count >= MaxSlots) return false;
            equipped.Add(id);
            SyncDerived();
            OnChanged?.Invoke();
            return true;
        }

        public bool ReplaceAt(int index, string id)
        {
            if (index < 0 || index >= equipped.Count) return false;
            if (string.IsNullOrEmpty(id) || DefOf(id) == null) return false;
            equipped[index] = id;
            SyncDerived();
            OnChanged?.Invoke();
            return true;
        }

        public void SkipCall() { /* 표시용: 호출 측에서 닫기만 한다 */ }

        // ---- 검증용 ----
        public void GrantForTest(string id) { Equip(id); }
        public void ForceCallForTest(int day) { _pendingCallDay = day; }
    }
}
