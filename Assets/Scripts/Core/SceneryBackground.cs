using System.Collections.Generic;
using UnityEngine;

namespace StockHouse
{
    /// <summary>
    /// 창밖 배경(40종 풍경 팩)을 날씨 + 시간대에 맞춰 교체한다.
    /// · Resources/Scenery/{날씨}_{시간대}.png 를 읽어 CityBackdrop 에 입힌다.
    /// · 배경이 바뀔 때는 두 장을 겹쳐 부드럽게 크로스페이드한다.
    /// </summary>
    public class SceneryBackground : MonoBehaviour
    {
        static readonly string[] TimeKeys = { "dawn", "morning", "sunset", "night", "late_night" };

        Renderer _base;
        Renderer _fade;
        Material _baseMat;
        Material _fadeMat;
        Transform _backdrop;
        bool _built;
        bool _warned;

        string _curKey;
        string _nextKey;
        float _fadeT;
        bool _fading;

        readonly Dictionary<string, Texture2D> _cache = new Dictionary<string, Texture2D>();

        public string CurrentKey => _curKey;

        void Start()
        {
            Build();
            if (_built) ApplyImmediate(KeyFor());
        }

        void Build()
        {
            var go = GameObject.Find("CityBackdrop");
            if (go == null) return;

            _backdrop = go.transform;
            _base = go.GetComponent<Renderer>();
            if (_base == null) return;

            // CityBackdrop 쿼드는 방 안쪽을 향하도록 180° 돌려져 있어서
            // Unlit/Texture(앞면만 그림) 로는 창문에서 뒷면이 컬링되어 새까맣게 보였다.
            // Sprites/Default 는 양면(Cull Off) + 무광이라 어느 쪽에서 봐도 배경이 보인다.
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Texture");
            if (shader == null) return;

            _baseMat = new Material(shader);
            _baseMat.name = "SceneryBase";
            _baseMat.color = Color.white;
            _base.sharedMaterial = _baseMat;
            _base.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _base.receiveShadows = false;

            // 크로스페이드용 쿼드(집 쪽으로 2cm 앞)
            var fadeGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fadeGo.name = "CityBackdrop_Fade";
            var col = fadeGo.GetComponent<Collider>();
            if (col != null) Destroy(col);
            fadeGo.transform.SetParent(_backdrop.parent, false);
            fadeGo.transform.position = _backdrop.position + _backdrop.forward * 0.02f;
            fadeGo.transform.rotation = _backdrop.rotation;
            fadeGo.transform.localScale = _backdrop.localScale;

            var fadeShader = Shader.Find("Sprites/Default");
            if (fadeShader != null)
            {
                _fadeMat = new Material(fadeShader);
                _fadeMat.name = "SceneryFade";
                _fade = fadeGo.GetComponent<Renderer>();
                _fade.sharedMaterial = _fadeMat;
                _fade.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _fade.receiveShadows = false;
                SetAlpha(0f);
            }
            else
            {
                Destroy(fadeGo);
            }

            _built = true;
            Debug.Log("[Scenery] built base=True fade=" + (_fade != null));
        }

        void Update()
        {
            if (!_built)
            {
                Build();
                if (!_built) return;
                ApplyImmediate(KeyFor());
                return;
            }

            var gm = GameManager.I;
            if (gm == null || gm.market == null) return;

            string key = KeyFor();
            if (!_fading && key != _curKey && key != _nextKey)
            {
                BeginFade(key);
            }

            if (_fading)
            {
                _fadeT += Time.unscaledDeltaTime / 0.85f;
                SetAlpha(Mathf.Clamp01(_fadeT));
                if (_fadeT >= 1f) EndFade();
            }
        }

        // ------------------------------------------------------------------ keys

        string KeyFor()
        {
            var gm = GameManager.I;
            if (gm == null || gm.market == null) return "03_clear_morning";

            string weather = WeatherPrefix(gm.weather != null ? gm.weather.today : null);
            string time = TimeKey(gm.market.MinutesOfDay);
            return weather + "_" + time;
        }

        static string WeatherPrefix(DayWeather w)
        {
            if (w == null) return "03_clear";
            switch (w.sky)
            {
                case Sky.Storm: return "01_thunderstorm";
                case Sky.Rain: return "02_rain";
                case Sky.Cloudy: return "04_cloudy";
                case Sky.Fog: return "05_fog";
                case Sky.Snow: return "06_heavy_snow";
                case Sky.Heat: return "07_heatwave";
                case Sky.Dust: return "08_yellow_dust";
                default: return "03_clear";
            }
        }

        static string TimeKey(float minutes)
        {
            if (minutes < 7.5f * 60f) return TimeKeys[0];       // 06:00 ~ 07:30 새벽
            if (minutes < 16f * 60f) return TimeKeys[1];        // 07:30 ~ 16:00 아침/낮
            if (minutes < 18.25f * 60f) return TimeKeys[2];     // 16:00 ~ 18:15 노을
            if (minutes < 20.5f * 60f) return TimeKeys[3];      // 18:15 ~ 20:30 밤
            return TimeKeys[4];                                 // 20:30 ~ 22:00 늦은 밤
        }

        // ------------------------------------------------------------------ apply

        Texture2D Load(string key)
        {
            if (_cache.TryGetValue(key, out var tex)) return tex;
            tex = Resources.Load<Texture2D>("Scenery/" + key);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
            }
            _cache[key] = tex;
            return tex;
        }

        void ApplyImmediate(string key)
        {
            var tex = Load(key);
            if (tex == null)
            {
                if (!_warned)
                {
                    _warned = true;
                    Debug.LogWarning("[Scenery] texture not found for " + key + " (Resources/Scenery)");
                }
                return;
            }
            _curKey = key;
            _nextKey = null;
            _fading = false;
            _baseMat.mainTexture = tex;
            _baseMat.mainTextureScale = Vector2.one;
            FitQuad(tex);
            SetAlpha(0f);
        }

        void BeginFade(string key)
        {
            var tex = Load(key);
            if (tex == null) return;
            if (_fadeMat == null) { ApplyImmediate(key); return; }

            _nextKey = key;
            _fadeT = 0f;
            _fading = true;
            _fadeMat.mainTexture = tex;
            _fadeMat.mainTextureScale = Vector2.one;
            SetAlpha(0f);
            FitQuad(tex);
        }

        void EndFade()
        {
            var tex = _fadeMat != null ? _fadeMat.mainTexture as Texture2D : null;
            if (tex != null)
            {
                _baseMat.mainTexture = tex;
                _curKey = _nextKey;
            }
            _fading = false;
            _nextKey = null;
            _fadeT = 0f;
            SetAlpha(0f);
        }

        void FitQuad(Texture2D tex)
        {
            if (_backdrop == null || tex == null) return;

            // 창문 너머로 도시/지평선이 보이도록 배경 평면을 창 크기에 맞춰 잡는다.
            // (예전 24x12 크기는 창으로는 하늘만 보여서 건물이 화면 밖으로 밀려났다)
            const float Width = 16f;
            const float Bottom = -0.8f;

            float h = Width * tex.height / Mathf.Max(1, tex.width);
            var s = new Vector3(Width, h, 1f);
            var p = new Vector3(0.8f, Bottom + h * 0.5f, 6.2f);

            // 카메라는 방 안(z<3)에서 +Z 방향(창문)을 본다.
            // 쿼드의 앞면(+Z normal)이 카메라를 향하려면 Y축 180도 회전이 필요.
            var faceRoom = Quaternion.Euler(0f, 180f, 0f);
            _backdrop.localRotation = faceRoom;
            _backdrop.localScale = s;
            _backdrop.localPosition = p;

            if (_fade != null)
            {
                _fade.transform.localScale = s;
                _fade.transform.localPosition = new Vector3(p.x, p.y, p.z - 0.03f);
                _fade.transform.localRotation = faceRoom;
            }
        }

        void SetAlpha(float a)
        {
            if (_fadeMat == null) return;
            _fadeMat.color = new Color(1f, 1f, 1f, a);
            if (_fade != null) _fade.enabled = a > 0.002f;
        }
    }
}
