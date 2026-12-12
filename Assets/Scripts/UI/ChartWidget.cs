using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StockHouse
{
    /// <summary>가격 히스토리를 텍스처에 직접 그리는 라인 차트.</summary>
    public class ChartWidget : MonoBehaviour
    {
        public RawImage target;
        public int width = 512;
        public int height = 220;

        Texture2D _tex;
        Color32[] _buf;
        Color32 _bg = new Color32(11, 17, 24, 255);
        Color32 _grid = new Color32(26, 37, 48, 255);
        Color32 _axis = new Color32(40, 55, 70, 255);

        void Ensure()
        {
            if (_tex != null) return;
            _tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            _tex.filterMode = FilterMode.Bilinear;
            _tex.wrapMode = TextureWrapMode.Clamp;
            _buf = new Color32[width * height];
            if (target != null) target.texture = _tex;
        }

        public void Draw(List<float> data, float reference)
        {
            Ensure();
            for (int i = 0; i < _buf.Length; i++) _buf[i] = _bg;

            // 그리드
            for (int x = 0; x < width; x += 64) VLine(x, _grid);
            for (int y = 0; y < height; y += 44) HLine(y, _grid);

            if (data == null || data.Count < 2)
            {
                _tex.SetPixels32(_buf);
                _tex.Apply(false);
                return;
            }

            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < data.Count; i++)
            {
                if (data[i] < min) min = data[i];
                if (data[i] > max) max = data[i];
            }
            if (reference > 0f) { min = Mathf.Min(min, reference); max = Mathf.Max(max, reference); }
            if (Mathf.Approximately(min, max)) { min -= 1f; max += 1f; }
            float pad = (max - min) * 0.12f;
            min -= pad; max += pad;

            // 기준선(전일 종가)
            if (reference > 0f && reference > min && reference < max)
            {
                int ry = Mathf.RoundToInt((reference - min) / (max - min) * (height - 1));
                for (int x = 0; x < width; x += 6) { Dot(x, ry, _axis); Dot(x + 1, ry, _axis); }
            }

            bool up = data[data.Count - 1] >= data[0];
            Color32 line = up ? new Color32(67, 220, 139, 255) : new Color32(255, 90, 100, 255);
            Color32 fill = up ? new Color32(30, 90, 62, 90) : new Color32(105, 38, 44, 90);

            int count = data.Count;
            int prevX = 0, prevY = 0;
            for (int i = 0; i < count; i++)
            {
                int x = Mathf.RoundToInt(i / (float)(count - 1) * (width - 1));
                int y = Mathf.RoundToInt((data[i] - min) / (max - min) * (height - 12)) + 6;
                y = Mathf.Clamp(y, 0, height - 1);

                if (i > 0)
                {
                    Line(prevX, prevY, x, y, line);
                    FillColumn(x, y, fill);
                }
                prevX = x; prevY = y;
            }

            // 마지막 점 강조
            for (int dx = -2; dx <= 2; dx++)
                for (int dy = -2; dy <= 2; dy++)
                    Dot(prevX + dx, prevY + dy, line);

            _tex.SetPixels32(_buf);
            _tex.Apply(false);
        }

        void FillColumn(int x, int top, Color32 c)
        {
            for (int y = 0; y < top - 1; y++)
            {
                int i = y * width + x;
                if (i >= 0 && i < _buf.Length) _buf[i] = Blend(_buf[i], c);
            }
        }

        static Color32 Blend(Color32 a, Color32 b)
        {
            float t = b.a / 255f;
            return new Color32(
                (byte)Mathf.Lerp(a.r, b.r, t),
                (byte)Mathf.Lerp(a.g, b.g, t),
                (byte)Mathf.Lerp(a.b, b.b, t), 255);
        }

        void HLine(int y, Color32 c)
        {
            if (y < 0 || y >= height) return;
            for (int x = 0; x < width; x++) _buf[y * width + x] = c;
        }

        void VLine(int x, Color32 c)
        {
            if (x < 0 || x >= width) return;
            for (int y = 0; y < height; y++) _buf[y * width + x] = c;
        }

        void Dot(int x, int y, Color32 c)
        {
            if (x < 0 || x >= width || y < 0 || y >= height) return;
            _buf[y * width + x] = c;
        }

        void Line(int x0, int y0, int x1, int y1, Color32 c)
        {
            int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            int guard = 0;
            while (guard++ < 4000)
            {
                Dot(x0, y0, c);
                Dot(x0, y0 + 1, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }
    }
}
