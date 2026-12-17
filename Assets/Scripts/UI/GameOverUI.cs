using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StockHouse
{
    /// <summary>게임 오버(밀린 청구서 유예기간 초과) 화면. 다시 시작 / 게임 종료.</summary>
    public class GameOverUI : MonoBehaviour
    {
        GameObject _root;
        Text _reason, _stats;

        void Build()
        {
            if (_root != null) return;
            var canvasGo = new GameObject("GameOverCanvas");
            canvasGo.transform.SetParent(transform, false);
            UITheme.AddCanvas(canvasGo, 150);
            var canvas = canvasGo.GetComponent<Canvas>();
            if (canvas != null) { canvas.overrideSorting = true; canvas.sortingOrder = 150; }

            var full = UITheme.Fill(canvasGo.transform, "GameOverRoot");
            var dim = UITheme.Solid(full, "Dim", new Color(0.06f, 0.01f, 0.02f, 0.92f));
            dim.raycastTarget = true;
            _root = full.gameObject;

            var panel = UITheme.Rect(full, "Panel", 0f, 0f, 760f, 520f);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            var bg = panel.gameObject.AddComponent<Image>();
            var sp = UITheme.Pic("panels/panel_dark", 6f);
            if (sp != null) { bg.sprite = sp; bg.type = Image.Type.Sliced; }
            bg.color = new Color(0.75f, 0.80f, 0.92f, 0.99f);

            UITheme.Label(UITheme.Rect(panel, "tag", 0f, 26f, 760f, 24f), "◈  GAME  OVER  ◈", 16, UITheme.Down, TextAnchor.MiddleCenter, FontStyle.Bold);
            UITheme.Label(UITheme.Rect(panel, "title", 0f, 58f, 760f, 70f), "쫓겨났다…", 52, UITheme.Down, TextAnchor.MiddleCenter, FontStyle.Bold);

            _reason = UITheme.LabelWrap(UITheme.Rect(panel, "reason", 60f, 148f, 640f, 90f), "", 19, UITheme.Ink, TextAnchor.MiddleCenter, FontStyle.Normal, 1.3f);
            _stats = UITheme.Label(UITheme.Rect(panel, "stats", 60f, 250f, 640f, 30f), "", 16, UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UITheme.LabelWrap(UITheme.Rect(panel, "tip", 60f, 292f, 640f, 44f),
                "청구서는 20일마다 발행되고 기한은 5일입니다. 기한을 넘기면 다음 날 세금 징수원이 방문해 연체료(5%→8%→10%→15%)를 붙여 징수합니다.",
                12, UITheme.Dim, TextAnchor.MiddleCenter, FontStyle.Normal, 1.2f);

            UITheme.PixelButton(panel, "restart", "다시 시작", "buttons/btn_buy_normal", 110f, 380f, 260f, 62f, 24, Restart,
                "buttons/btn_buy_hover", "buttons/btn_buy_pressed");
            UITheme.PixelButton(panel, "quit", "게임 종료", "buttons/btn_sell_normal", 390f, 380f, 260f, 62f, 24, Quit,
                "buttons/btn_sell_hover", "buttons/btn_sell_pressed");

            _root.SetActive(false);
        }

        public void Show(string reason, int day, float assets)
        {
            Build();
            if (_root == null) return;
            _reason.text = string.IsNullOrEmpty(reason) ? "밀린 청구서를 내지 못했다." : reason;
            _stats.text = "생존 " + day + "일차  ·  최종 자산 " + HUDController.Money(assets);
            _root.SetActive(true);
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        void Restart()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            PauseManager.ResetPaused();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void Quit()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            PauseManager.ResetPaused();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
