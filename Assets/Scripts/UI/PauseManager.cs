using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using StockHouse;

namespace StockHouse
{
    /// <summary>ESC 메뉴: 주식창이 열려있지 않을 때 계속하기/재시작/게임종료를 보여준다.</summary>
    public class PauseManager : MonoBehaviour
    {
        public static bool IsPaused { get; private set; }

        GameObject _root;
        CanvasGroup _cg;

        void Start()
        {
            Build();
            ResumeState();
        }

        void Build()
        {
            if (_root != null) return;
            var canvasGo = new GameObject("PauseCanvas");
            UITheme.AddCanvas(canvasGo, 200);
            var canvas = canvasGo.GetComponent<Canvas>();
            if (canvas != null) { canvas.overrideSorting = true; canvas.sortingOrder = 200; }

            var full = UITheme.Fill(canvasGo.transform, "PauseRoot");
            var dim = UITheme.Solid(full, "Dim", new Color(0f, 0f, 0f, 0.62f));
            dim.raycastTarget = true;
            _cg = full.gameObject.AddComponent<CanvasGroup>();
            _root = full.gameObject;

            var panel = UITheme.Rect(full, "Panel", 0f, 0f, 520f, 360f);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            var bg = panel.gameObject.AddComponent<Image>();
            var sp = UITheme.Pic("panels/panel_dark", 6f);
            if (sp != null) { bg.sprite = sp; bg.type = Image.Type.Sliced; }
            bg.color = new Color(0.92f, 0.94f, 0.98f, 0.98f);

            UITheme.Label(UITheme.Rect(panel, "title", 0f, 22f, 520f, 40f), "일시정지", 30, UITheme.Hex("#1A2230"), TextAnchor.MiddleCenter, FontStyle.Bold);
            UITheme.Label(UITheme.Rect(panel, "sub", 0f, 64f, 520f, 24f), "ESC 로 닫기 · 주식창이 열려 있으면 ESC 가 창을 닫습니다", 12, UITheme.Dim, TextAnchor.MiddleCenter);

            MakeBtn(panel, "계속하기", 118f, () => ContinueGame(), "buttons/btn_buy_normal");
            MakeBtn(panel, "재시작", 184f, () => RestartGame(), "buttons/btn_neutral_normal");
            MakeBtn(panel, "게임 종료", 250f, () => QuitGame(), "buttons/btn_sell_normal");

            _root.SetActive(false);
        }

        void MakeBtn(RectTransform panel, string label, float y, System.Action onClick, string sprite)
        {
            var btn = UITheme.PixelButton(panel, "btn_" + label, label, sprite, 110f, y, 300f, 52f, 20, onClick);
        }

        public static void ResetPaused()
        {
            IsPaused = false;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                var gm = GameManager.I;
                // 강화 전화(모달)는 ESC로 닫히지 않는다.
                if (gm != null && gm.IsModalOpen) return;
                if (IsPaused) { ContinueGame(); return; }
                if (gm != null && gm.IsGameOver) return;
                if (gm != null && gm.IsUIOpen)
                {
                    gm.CloseAll(); // 거래창/모니터/스마트폰이 열려 있으면 창만 닫기
                    return;
                }
                PauseGame();
            }
        }

        public void PauseGame()
        {
            Build();
            IsPaused = true;
            if (_root != null) _root.SetActive(true);
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            var gm = GameManager.I;
            if (gm != null && gm.player != null) gm.player.canMove = false;
        }

        public void ContinueGame() { ResumeState(); }

        void ResumeState()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (_root != null) _root.SetActive(false);

            var gm = GameManager.I;
            // 주식창이 열려있지 않을 때만 조작/커서 복구
            if (gm != null && !gm.IsUIOpen && !gm.IsSleeping && !gm.IsModalOpen && !gm.IsGameOver &&
                (gm.life == null || !gm.life.IsFainting))
            {
                if (gm.player != null) { gm.player.canMove = true; gm.player.SetCursor(true); }
                else { Cursor.visible = false; Cursor.lockState = CursorLockMode.Locked; }
            }
            else if (gm == null)
            {
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.Locked;
            }
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            IsPaused = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            IsPaused = false;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
