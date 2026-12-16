using UnityEngine;
using UnityEngine.UI;

namespace StockHouse
{
    /// <summary>
    /// 책상 모니터 / TV 처럼 3D 공간 안에 붙는 "월드 스페이스 UI 화면"을 만드는 헬퍼.
    /// · 화면 메시(host)의 크기에 맞춰 캔버스를 정확히 덮도록 스케일을 계산한다.
    /// · 문서 좌표계는 좌상단(0,0) 기준 픽셀.
    /// </summary>
    public static class ScreenKit
    {
        public const int SORT_ORDER = 5;

        /// <summary>host 메시의 XY 영역을 가득 덮는 월드 스페이스 캔버스를 만든다.</summary>
        public static Canvas WorldCanvas(Transform host, Vector3 localPos, Quaternion localRot,
            float refW, float refH, out RectTransform root)
        {
            var go = new GameObject("ScreenCanvas", typeof(RectTransform));
            go.layer = 5; // UI
            go.transform.SetParent(host, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = SORT_ORDER;
            canvas.pixelPerfect = false;

            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(refW, refH);
            // host 의 로컬 크기(1 유닛)를 refW x refH 로 나눠 정확히 덮는다.
            rt.localScale = new Vector3(1f / refW, 1f / refH, 1f);

            root = rt;
            return canvas;
        }

        public static RectTransform Group(RectTransform parent, string name, float x, float y, float w, float h)
        {
            return UITheme.Rect(parent, name, x, y, w, h);
        }

        public static Image Bar(RectTransform parent, float x, float y, float w, float h, Color color)
        {
            var rt = UITheme.Rect(parent, "bar", x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Image Bar(RectTransform parent, string name, float x, float y, float w, float h, Color color)
        {
            var rt = UITheme.Rect(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text Txt(RectTransform parent, float x, float y, float w, float h, string text,
            int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var rt = UITheme.Rect(parent, "txt", x, y, w, h);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = UITheme.Font;
            t.fontSize = size;
            t.fontStyle = style;
            t.text = text;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            return t;
        }

        public static Text Txt(RectTransform parent, string name, float x, float y, float w, float h, string text,
            int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var rt = UITheme.Rect(parent, name, x, y, w, h);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = UITheme.Font;
            t.fontSize = size;
            t.fontStyle = style;
            t.text = text;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            return t;
        }

        // ------------------------------------------------------------------ format

        public static string Won(float v)
        {
            float a = Mathf.Abs(v);
            string s = a >= 100000000f ? (a / 100000000f).ToString("0.##") + "억"
                : a >= 10000f ? Mathf.RoundToInt(a).ToString("N0")
                : Mathf.RoundToInt(a).ToString("N0");
            return (v < 0 ? "-₩" : "₩") + s;
        }

        public static string Price(float v)
        {
            float a = Mathf.Abs(v);
            if (a >= 100000000f) return (v < 0 ? "-" : "") + (a / 100000000f).ToString("0.##") + "억";
            if (a >= 1000000f) return (v < 0 ? "-" : "") + (a / 10000f).ToString("0.#") + "만";
            return Mathf.RoundToInt(v).ToString("N0");
        }

        public static string SignedPct(float pct)
        {
            return (pct >= 0f ? "▲ " : "▼ ") + Mathf.Abs(pct).ToString("0.00") + "%";
        }

        public static string SignedWon(float v)
        {
            return (v >= 0f ? "+" : "-") + "₩" + Mathf.RoundToInt(Mathf.Abs(v)).ToString("N0");
        }

        /// <summary>한글/영문 혼용 문자열을 화면 폭에 맞게 대략 잘라낸다.</summary>
        public static string Fit(string s, int maxChars)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\n", " ").Replace("\r", " ");
            return s.Length <= maxChars ? s : s.Substring(0, Mathf.Max(1, maxChars - 1)) + "…";
        }

        public static Color Hex(string hex) => UITheme.Hex(hex);
    }
}
