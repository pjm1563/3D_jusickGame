using UnityEngine;

namespace StockHouse
{
    /// <summary>침대 → 하루 넘기기.</summary>
    public class Bed : Interactable
    {
        public override void Interact()
        {
            if (GameManager.I != null) GameManager.I.Sleep();
        }
    }
}
