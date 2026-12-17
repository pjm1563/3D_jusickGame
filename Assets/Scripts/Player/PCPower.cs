using UnityEngine;

namespace StockHouse
{
    /// <summary>PC 본체(PCTower)를 바라보고 E로 전원을 켜고 끈다.</summary>
    public class PCPower : Interactable
    {
        public override void Interact()
        {
            var gm = GameManager.I;
            if (gm != null && gm.life != null) gm.life.TogglePc();
        }
    }
}
