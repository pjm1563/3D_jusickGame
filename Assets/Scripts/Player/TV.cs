using UnityEngine;

namespace StockHouse
{
    /// <summary>TV 켜고 끄기(화면 + 조명).</summary>
    public class TV : Interactable
    {
        public GameObject screen;
        public Light glow;
        bool _on = true;

        public override void Interact()
        {
            _on = !_on;
            if (screen != null) screen.SetActive(_on);
            if (glow != null) glow.enabled = _on;
            if (GameManager.I != null) GameManager.I.Toast(_on ? "TV를 켰다." : "TV를 껐다.");
        }
    }
}
