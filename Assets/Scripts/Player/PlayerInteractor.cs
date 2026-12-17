using UnityEngine;

namespace StockHouse
{
    /// <summary>카메라 정면 레이캐스트로 상호작용 대상을 찾아 안내 문구를 띄운다.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public Transform cam;
        public float range = 2.8f;

        public Interactable Current { get { return _current; } }

        Interactable _current;

        void Awake()
        {
            if (cam == null)
            {
                var c = GetComponentInChildren<Camera>();
                if (c != null) cam = c.transform;
            }
        }

        void Update()
        {
            var gm = GameManager.I;

            if (gm != null && (gm.IsUIOpen || gm.IsSleeping || gm.IsModalOpen || gm.IsGameOver ||
                PauseManager.IsPaused || (gm.life != null && gm.life.IsFainting)))
            {
                SetCurrent(null);
                return;
            }

            if (cam == null) return;

            SetCurrent(Probe());

            if (_current != null && Input.GetKeyDown(KeyCode.E)) _current.Interact();
        }

        /// <summary>자기 몸통 콜라이더는 건너뛰고 가장 가까운 상호작용 대상을 찾는다.</summary>
        public Interactable Probe()
        {
            if (cam == null) return null;
            Ray ray = new Ray(cam.position, cam.forward);
            var hits = Physics.RaycastAll(ray, range, ~0, QueryTriggerInteraction.Collide);
            if (hits == null || hits.Length == 0) return null;

            float best = float.MaxValue;
            Interactable found = null;
            for (int i = 0; i < hits.Length; i++)
            {
                var c = hits[i].collider;
                if (c == null) continue;
                if (c.transform.root == transform.root) continue;   // 플레이어 자신
                if (hits[i].distance >= best) continue;
                var it = c.GetComponentInParent<Interactable>();
                if (it == null) continue;
                best = hits[i].distance;
                found = it;
            }
            return found;
        }

        void SetCurrent(Interactable it)
        {
            if (_current == it) return;
            _current = it;
            var gm = GameManager.I;
            if (gm != null && gm.hud != null) gm.hud.SetPrompt(it != null ? it.label : null);
        }
    }
}
