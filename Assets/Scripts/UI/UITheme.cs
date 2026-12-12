using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StockHouse
{
    /// <summary>픽셀 UI 킷 리소스와 공용 위젯 생성 헬퍼.</summary>
    public static class UITheme
    {
        public static readonly Color Ink = Hex("#EDF3FA");
        public static readonly Color Dim = Hex("#8896A8");
        public static readonly Color Up = Hex("#43DC8B");
        public static readonly Color Down = Hex("#FF5A64");
        public static readonly Color Gold = Hex("#FFD66B");
        public static readonly Color Blue = Hex("#5CB8FF");

        static Font _font;

        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                string[] wanted = { "Malgun Gothic", "맑은 고딕", "Segoe UI", "Arial" };
                string[] installed = UnityEngine.Font.GetOSInstalledFontNames();
                for (int i = 0; i < wanted.Length && _font == null; i++)
                {
                    for (int j = 0; j < installed.Length; j++)
                    {
                        if (installed[j] == wanted[i])
                        {
                            _font = UnityEngine.Font.CreateDynamicFontFromOSFont(wanted[i], 32);
                            break;
                        }
                    }
                }
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

        public static Sprite Pic(string relativePath, float border = 0f)
        {
            string key = relativePath + "|" + border;
            if (_cache.TryGetValue(key, out var cached)) return cached;

            Sprite sp = null;
            var tex = Resources.Load<Texture2D>("StockPixelUI/" + relativePath);
            if (tex != null)
            {
                sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f),
                    100f, 0, SpriteMeshType.FullRect,
                    new Vector4(border, border, border, border));
                sp.name = relativePath;
            }
            _cache[key] = sp;
            return sp;
        }

        public static Color Hex(string hex)
        {
            if (hex.StartsWith("#")) hex = hex.Substring(1);
            if (hex.Length == 6) hex += "FF";
            uint v = System.Convert.ToUInt32(hex, 16);
            // "#RRGGBBAA" 순서. (6자리면 알파 FF 를 붙여 8자리로 만든 뒤 파싱)
            return new Color(((v >> 24) & 0xFF) / 255f, ((v >> 16) & 0xFF) / 255f,
                ((v >> 8) & 0xFF) / 255f, (v & 0xFF) / 255f);
        }

        /// <summary>좌상단 기준(x,y)으로 RectTransform 생성.</summary>
        public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>부모를 가득 채우는 RectTransform.</summary>
        public static RectTransform Fill(Transform parent, string name, float inset = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Image Panel(Transform parent, string name, string spritePath, Color tint, float border = 6f)
        {
            var rt = Fill(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            var sp = Pic(spritePath, border);
            if (sp != null)
            {
                img.sprite = sp;
                img.type = border > 0f ? Image.Type.Sliced : Image.Type.Simple;
            }
            img.color = tint;
            img.raycastTarget = false;
            return img;
        }

        public static Image Solid(Transform parent, string name, Color color)
        {
            var rt = Fill(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Image Icon(Transform parent, string name, string spritePath, float x, float y, float size, Color tint)
        {
            var rt = Rect(parent, name, x, y, size, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Pic(spritePath, 0f);
            img.preserveAspect = true;
            img.color = tint;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string name, string text, int size, Color color,
            TextAnchor anchor = TextAnchor.UpperLeft, FontStyle style = FontStyle.Normal)
        {
            var rt = Fill(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.fontSize = size;
            t.fontStyle = style;
            t.text = text;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Text Label(RectTransform rt, string text, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.fontSize = size;
            t.fontStyle = style;
            t.text = text;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>줄바꿈되는 라벨(기사 본문/제목용).</summary>
        public static Text LabelWrap(RectTransform rt, string text, int size, Color color,
            TextAnchor anchor = TextAnchor.UpperLeft, FontStyle style = FontStyle.Normal, float lineSpacing = 1.15f)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.fontSize = size;
            t.fontStyle = style;
            t.text = text;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.lineSpacing = lineSpacing;
            t.raycastTarget = false;
            return t;
        }

        public static Button PixelButton(Transform parent, string name, string caption, string baseSprite,
            float x, float y, float w, float h, int fontSize = 18, System.Action onClick = null,
            string hoverSprite = null, string pressedSprite = null)
        {
            var rt = Rect(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            var sp = Pic(baseSprite, 4f);
            if (sp != null) { img.sprite = sp; img.type = Image.Type.Sliced; }

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.fadeDuration = 0.06f;
            btn.colors = colors;

            if (!string.IsNullOrEmpty(hoverSprite) || !string.IsNullOrEmpty(pressedSprite))
            {
                var st = new SpriteState();
                if (!string.IsNullOrEmpty(hoverSprite)) st.highlightedSprite = Pic(hoverSprite, 4f);
                if (!string.IsNullOrEmpty(pressedSprite)) st.pressedSprite = Pic(pressedSprite, 4f);
                btn.spriteState = st;
            }

            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var labelRt = Fill(rt, name + "_label", 6f);
            var t = Label(labelRt, caption, fontSize, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            return btn;
        }

        public static void AddCanvas(GameObject go, int sortingOrder)
        {
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
        }

        public static Texture2D MakeTex(int w, int h, Color32 color)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = color;
            tex.SetPixels32(px);
            tex.Apply(false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }
    }
}
