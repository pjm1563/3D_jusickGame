using UnityEngine;

namespace StockHouse
{
    /// <summary>
    /// 하루 시간대(아침/낮/저녁/밤)에 맞춰 창밖 밝기와 실내 환경광을 바꾼다.
    /// · CityBackdrop 앞에 반투명 색 판을 두어 아침에는 밝고 밤에는 어둡게 보이게 한다.
    /// · 달빛( directional light )의 색/세기와 RenderSettings.ambientLight 도 함께 보정한다.
    /// </summary>
    public class DayNightController : MonoBehaviour
    {
        MarketSimulator _market;
        Light _sun;
        Renderer _tint;
        Material _tintMat;
        bool _built;
        bool _init;

        Color _amb, _sunC, _tintC;
        float _sunI, _tintA;

        void LateUpdate()
        {
            if (_market == null)
            {
                _market = GameManager.I != null ? GameManager.I.market : FindObjectOfType<MarketSimulator>();
            }
            if (_market == null) return;

            if (!_built) Build();
            if (!_built) return;

            Color amb, sunC, tintC;
            float sunI, tintA;

            switch (_market.Phase)
            {
                case DayPhase.Morning:
                    amb = new Color(0.46f, 0.44f, 0.42f);
                    sunC = new Color(1f, 0.86f, 0.66f); sunI = 1.05f;
                    tintC = new Color(1f, 0.93f, 0.80f); tintA = 0.16f;
                    break;
                case DayPhase.Day:
                    amb = new Color(0.55f, 0.57f, 0.61f);
                    sunC = new Color(1f, 0.97f, 0.90f); sunI = 1.30f;
                    tintC = new Color(0.92f, 0.97f, 1f); tintA = 0.02f;
                    break;
                case DayPhase.Evening:
                    amb = new Color(0.30f, 0.24f, 0.26f);
                    sunC = new Color(1f, 0.55f, 0.30f); sunI = 0.72f;
                    tintC = new Color(1f, 0.54f, 0.30f); tintA = 0.14f;
                    break;
                default:
                    amb = new Color(0.085f, 0.10f, 0.155f);
                    sunC = new Color(0.58f, 0.68f, 1f); sunI = 0.22f;
                    tintC = new Color(0.02f, 0.04f, 0.10f); tintA = 0.03f;
                    break;
            }

            if (!_init)
            {
                _init = true;
                _amb = amb; _sunC = sunC; _sunI = sunI; _tintC = tintC; _tintA = tintA;
            }

            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 1.8f);
            _amb = Color.Lerp(_amb, amb, k);
            _sunC = Color.Lerp(_sunC, sunC, k);
            _tintC = Color.Lerp(_tintC, tintC, k);
            _sunI = Mathf.Lerp(_sunI, sunI, k);
            _tintA = Mathf.Lerp(_tintA, tintA, k);

            RenderSettings.ambientLight = _amb;
            if (_sun != null)
            {
                _sun.color = _sunC;
                _sun.intensity = _sunI;
            }
            if (_tintMat != null)
            {
                _tintMat.color = new Color(_tintC.r, _tintC.g, _tintC.b, _tintA);
                if (_tint != null) _tint.enabled = _tintA > 0.005f;
            }
        }

        void Build()
        {
            // 창밖 배경은 SceneryBackground 가 날씨+시간대 텍스처로 직접 교체하므로
            // 색판(WindowTint)은 만들지 않는다. (겹치면 배경이 흐려진다)
            var sunGo = GameObject.Find("MoonLight");
            if (sunGo != null) _sun = sunGo.GetComponent<Light>();

            _built = _sun != null;
            if (_built) Debug.Log("[DayNight] built sun=" + (_sun != null));
        }
    }
}
