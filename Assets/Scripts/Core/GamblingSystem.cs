using System.Collections.Generic;
using UnityEngine;

namespace StockHouse
{
    /// <summary>
    /// 스마트폰 앱 "운명의 동전". 앞/뒷면을 맞히면 판돈의 배당률만큼 돌려받는다.
    /// 기본 배당률 1.92배(환수율 96%), '도박사의 손' 강화로 배당률이 오른다.
    /// </summary>
    public class GamblingSystem : MonoBehaviour
    {
        public class FlipRecord
        {
            public int day;
            public string pickName;
            public bool win;
            public float bet;
            public float delta;
        }

        public int wins, losses;
        public float net;
        public readonly List<FlipRecord> history = new List<FlipRecord>(8);

        System.Random _rng = new System.Random(20261217);
        float _staked;

        public float Payout
        {
            get
            {
                var aug = GameManager.I != null ? GameManager.I.augments : null;
                return 1.92f + (aug != null ? aug.GamblePayoutBonus : 0f);
            }
        }

        public int TotalPlays => wins + losses;
        public float WinRate => TotalPlays <= 0 ? 0f : wins / (float)TotalPlays;

        /// <summary>판돈을 먼저 차감하고 베팅을 시작한다.</summary>
        public bool BeginBet(float bet)
        {
            var gm = GameManager.I;
            if (gm == null || gm.portfolio == null) return false;
            if (_staked > 0f) return false;
            if (bet < 10_000f) return false;
            if (gm.portfolio.cash + 0.01f < bet) return false;
            gm.portfolio.AddCash(-bet);
            _staked = bet;
            return true;
        }

        /// <summary>동전 결과 판정. pick: 0=앞면, 1=뒷면. 승리 시 판돈×배당률을 지급한다.</summary>
        public FlipRecord Resolve(int pick)
        {
            var gm = GameManager.I;
            if (gm == null || gm.portfolio == null || _staked <= 0f) return null;

            float bet = _staked;
            _staked = 0f;
            bool win = _rng.NextDouble() < 0.5;
            float delta;
            if (win)
            {
                float credit = Mathf.Round(bet * Payout);
                gm.portfolio.AddCash(credit);
                delta = credit - bet;
                wins++;
            }
            else
            {
                delta = -bet;
                losses++;
            }
            net += delta;

            var rec = new FlipRecord
            {
                day = gm.market != null ? gm.market.day : 0,
                pickName = pick == 0 ? "앞면" : "뒷면",
                win = win,
                bet = bet,
                delta = delta
            };
            history.Insert(0, rec);
            if (history.Count > 8) history.RemoveAt(history.Count - 1);
            return rec;
        }

        public void CancelBet()
        {
            // 진행 중 취소(씬 이탈 등) 시 판돈 환불
            var gm = GameManager.I;
            if (_staked > 0f && gm != null && gm.portfolio != null) gm.portfolio.AddCash(_staked);
            _staked = 0f;
        }

        void OnDestroy() { if (_staked > 0f) _staked = 0f; }
    }
}
