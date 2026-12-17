using UnityEngine;

namespace StockHouse
{
    /// <summary>벽에 걸린 보조 모니터(청구서 화면). E로 스마트폰의 청구서 탭을 바로 연다.</summary>
    public class BillMonitorHit : Interactable
    {
        public override void Interact()
        {
            var gm = GameManager.I;
            if (gm != null) gm.OpenPhone(1);
        }
    }
}
