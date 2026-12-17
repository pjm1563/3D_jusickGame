using UnityEngine;

namespace StockHouse
{
    /// <summary>책상 위 스마트폰 소품. E로 스마트폰 UI(배달/청구서/도박/강화)를 연다.</summary>
    public class PhoneProp : Interactable
    {
        public override void Interact()
        {
            var gm = GameManager.I;
            if (gm != null) gm.OpenPhone(0);
        }
    }
}
