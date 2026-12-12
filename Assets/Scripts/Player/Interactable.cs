using UnityEngine;

namespace StockHouse
{
    /// <summary>바라보고 E로 상호작용하는 오브젝트의 베이스.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public string label = "오브젝트";
        public abstract void Interact();
    }
}
