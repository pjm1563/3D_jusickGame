using System;
using System.Collections;
using UnityEngine;

namespace StockHouse
{
    /// <summary>
    /// UI 패널을 "모니터 화면 위치"에서 시작해 눈앞으로 확대시키는 연출.
    /// 3D 모니터의 네 모서리를 화면 좌표로 투영해 시작 위치/크기를 계산한다.
    /// </summary>
    public class MonitorZoom : MonoBehaviour
    {
        static MonitorZoom _inst;

        public static MonitorZoom I
        {
            get
            {
                if (_inst != null) return _inst;
                var go = new GameObject("~MonitorZoom");
                DontDestroyOnLoad(go);
                _inst = go.AddComponent<MonitorZoom>();
                return _inst;
            }
        }

        public void Play(RectTransform panel, Transform source, Canvas canvas, float duration, Action done)
        {
            if (panel == null) { if (done != null) done(); return; }
            StopAllCoroutines();

            Vector2 fromPos;
            float fromScale;
            if (!TryMeasure(panel, source, canvas, out fromPos, out fromScale))
            {
                Pop(panel, 0.18f, done);
                return;
            }
            StartCoroutine(Animate(panel, fromPos, fromScale, Vector2.zero, 1f, Mathf.Max(0.05f, duration), done));
        }

        public void Pop(RectTransform panel, float duration, Action done = null)
        {
            if (panel == null) { if (done != null) done(); return; }
            StopAllCoroutines();
            StartCoroutine(Animate(panel, Vector2.zero, 0.9f, Vector2.zero, 1f, Mathf.Max(0.05f, duration), done));
        }

        IEnumerator Animate(RectTransform panel, Vector2 p0, float s0, Vector2 p1, float s1, float dur, Action done)
        {
            panel.anchoredPosition = p0;
            panel.localScale = Vector3.one * s0;

            float t = 0f;
            while (t < dur)
            {
                if (panel == null || !panel.gameObject.activeInHierarchy) yield break;
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                float e = 1f - Mathf.Pow(1f - k, 3f);
                panel.anchoredPosition = Vector2.LerpUnclamped(p0, p1, e);
                float s = Mathf.LerpUnclamped(s0, s1, e);
                panel.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            if (panel != null)
            {
                panel.anchoredPosition = p1;
                panel.localScale = new Vector3(s1, s1, 1f);
            }
            if (done != null) done();
        }

        static bool TryMeasure(RectTransform panel, Transform source, Canvas canvas, out Vector2 pos, out float scale)
        {
            pos = Vector2.zero;
            scale = 1f;

            var cam = Camera.main;
            if (cam == null || source == null || canvas == null || panel == null) return false;
            var canvasRect = canvas.transform as RectTransform;
            if (canvasRect == null) return false;

            float w = source.lossyScale.x;
            float h = source.lossyScale.y;
            if (w < 0.001f || h < 0.001f) return false;

            Vector3 c = source.position;
            Vector3 r = source.right * (w * 0.5f);
            Vector3 u = source.up * (h * 0.5f);
            Vector3[] pts =
            {
                c - r + u, c + r + u, c + r - u, c - r - u
            };

            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < pts.Length; i++)
            {
                Vector3 sp = cam.WorldToScreenPoint(pts[i]);
                if (sp.z <= 0.02f) return false;
                min = Vector2.Min(min, sp);
                max = Vector2.Max(max, sp);
            }

            Vector2 centerScreen = (min + max) * 0.5f;
            Vector2 localCenter, localEdge;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, centerScreen, null, out localCenter)) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, max, null, out localEdge)) return false;

            float srcWidth = Mathf.Abs(localEdge.x - localCenter.x) * 2f;
            float panelWidth = panel.rect.width;
            if (panelWidth < 1f) return false;

            pos = localCenter;
            scale = Mathf.Clamp(srcWidth / panelWidth, 0.03f, 1f);
            return true;
        }
    }
}
