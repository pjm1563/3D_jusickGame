using UnityEngine;

namespace StockHouse
{
    /// <summary>책상 위 거래 단말기 → 거래창 열기.</summary>
    public class TradingPC : Interactable
    {
        public override void Interact()
        {
            if (GameManager.I != null) GameManager.I.OpenTrading();
        }
    }
}
