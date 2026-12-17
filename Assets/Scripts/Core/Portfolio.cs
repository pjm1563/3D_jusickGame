using System;
using System.Collections.Generic;
using UnityEngine;

namespace StockHouse
{
    /// <summary>현금 + 보유 종목. 수수료/거래세 포함.</summary>
    public class Portfolio
    {
        public const float FeeRate = 0.0015f;   // 매수/매도 수수료 0.15%
        public const float TaxRate = 0.0018f;   // 매도 거래세 0.18%

        public float cash = 5_000_000f;
        public readonly Dictionary<string, int> qty = new Dictionary<string, int>();
        public readonly Dictionary<string, float> avgCost = new Dictionary<string, float>();
        public int tradeCount;
        /// <summary>수수료 배율(강화 '수수료 우대 카드'로 1 미만이 된다).</summary>
        public float feeMult = 1f;

        public event Action OnChanged;

        public int Qty(string code) => qty.TryGetValue(code, out var q) ? q : 0;
        public float Avg(string code) => avgCost.TryGetValue(code, out var a) ? a : 0f;

        public float BuyCost(Stock s, int n) => n <= 0 ? 0f : s.price * n * (1f + FeeRate * feeMult);

        public float SellProceeds(Stock s, int n) => n <= 0 ? 0f : s.price * n * (1f - FeeRate * feeMult - TaxRate);

        public int MaxBuyable(Stock s)
        {
            if (s == null || s.price <= 0.01f) return 0;
            return Mathf.FloorToInt(cash / (s.price * (1f + FeeRate * feeMult)));
        }

        public bool Buy(Stock s, int n)
        {
            if (s == null || n <= 0) return false;
            float cost = BuyCost(s, n);
            if (cost > cash) return false;

            int oldQty = Qty(s.code);
            float oldAvg = Avg(s.code);
            cash -= cost;
            qty[s.code] = oldQty + n;
            avgCost[s.code] = (oldAvg * oldQty + s.price * n) / Mathf.Max(1, oldQty + n);
            tradeCount++;
            OnChanged?.Invoke();
            return true;
        }

        public bool Sell(Stock s, int n)
        {
            if (s == null || n <= 0) return false;
            int have = Qty(s.code);
            if (have < n) return false;

            cash += SellProceeds(s, n);
            int left = have - n;
            if (left <= 0) { qty.Remove(s.code); avgCost.Remove(s.code); }
            else qty[s.code] = left;
            tradeCount++;
            OnChanged?.Invoke();
            return true;
        }

        public float HoldingsValue(MarketSimulator market)
        {
            float sum = 0f;
            foreach (var kv in qty)
            {
                var s = market.Get(kv.Key);
                if (s != null) sum += s.price * kv.Value;
            }
            return sum;
        }

        public float TotalAssets(MarketSimulator market) => cash + HoldingsValue(market);

        /// <summary>운세/이벤트 등으로 현금을 즉시 증감시킨다.</summary>
        public void AddCash(float delta)
        {
            cash = Mathf.Max(0f, cash + delta);
            OnChanged?.Invoke();
        }

        public float UnrealizedPnl(MarketSimulator market, out float cost)
        {
            float pnl = 0f;
            cost = 0f;
            foreach (var kv in qty)
            {
                var s = market.Get(kv.Key);
                if (s == null) continue;
                float c = Avg(kv.Key) * kv.Value;
                cost += c;
                pnl += s.price * kv.Value - c;
            }
            return pnl;
        }
    }
}
