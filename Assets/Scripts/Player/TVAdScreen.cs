using UnityEngine;
using UnityEngine.UI;

namespace StockHouse
{
    /// <summary>
    /// 거실 TV 에 흐르는 광고 화면. 게임 속 기업들의 가상 광고를 일정 시간마다 바꾼다.
    /// TV.screen 오브젝트에 붙여서 TV 를 끄면 함께 사라지게 한다.
    /// </summary>
    public class TVAdScreen : MonoBehaviour
    {
        const float W = 340f;
        const float H = 185f;
        const float AdSeconds = 7.5f;

        struct Ad
        {
            public string brand, headline, sub, cta, badge;
            public Color bg, accent;
            public Ad(string brand, string headline, string sub, string cta, string badge, string bg, string accent)
            {
                this.brand = brand; this.headline = headline; this.sub = sub; this.cta = cta;
                this.badge = badge;
                this.bg = UITheme.Hex(bg); this.accent = UITheme.Hex(accent);
            }
        }

        static readonly Ad[] Ads =
        {
            new Ad("한빛전자", "한빛 노트북 X1", "오늘만 15% 할인 · 무이자 12개월", "지금 구매", "오늘만 -15%", "#0B1B33", "#5CB8FF"),
            new Ad("봄날뷰티", "봄날 세럼 1+1", "건조한 계절, 수분 충전 프로젝트", "쿠폰 받기", "1+1 증정", "#331026", "#FF7AC6"),
            new Ad("바다물류", "내일 도착 보장", "전국 당일 집하 · 새벽 배송", "배송 조회", "새벽배송", "#062A28", "#47E0C0"),
            new Ad("누리게임즈", "신작 RPG 사전예약", "지금 예약하면 한정 스킨 증정", "사전예약", "한정 스킨", "#1E1140", "#B07CFF"),
            new Ad("금강은행", "청년 주택 대출 3.1%", "최대 3억 · 모바일로 5분 만에", "한도 조회", "연 3.1%", "#2A2408", "#FFD66B"),
            new Ad("우주항공", "달 궤도 관광 예약", "2027년 첫 출발 · 탑승권 한정", "예약하기", "탑승권 한정", "#061426", "#7FD4FF"),
            new Ad("ARA통신", "5G 무제한 요금제", "데이터 걱정 없는 하루", "요금 보기", "데이터 무제한", "#25090F", "#FF5A64"),
            new Ad("서울리테일", "새벽 신선식품", "오늘 밤 주문, 내일 아침 도착", "장보기", "오늘 밤 주문", "#0C2214", "#43DC8B")
        };

        Canvas _canvas;
        Image _bg;
        Image _accentBar;
        Image _dot;
        Image _progress;
        Image _cta;
        Image _heroBlock, _heroInner;
        Image _chip;
        Text _brand, _headline, _sub, _ctaText, _badge, _tag, _heroInitial, _heroFoot;
        int _index = -1;
        float _start;

        static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        void Start()
        {
            Build();
            Next();
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm != null && _canvas != null)
            {
                bool power = !gm.IsBlackout;
                if (_canvas.enabled != power) _canvas.enabled = power;
                if (!power) return;
            }

            if (Time.unscaledTime - _start >= AdSeconds) Next();

            float t = Mathf.Clamp01((Time.unscaledTime - _start) / AdSeconds);
            if (_progress != null)
            {
                var rt = _progress.rectTransform;
                rt.sizeDelta = new Vector2(W * t, 4f);
            }
            if (_dot != null)
                _dot.color = new Color(1f, 0.32f, 0.36f, 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)));
        }

        void Build()
        {
            _canvas = ScreenKit.WorldCanvas(
            transform,
            new Vector3(0f, 0f, 0.64f),
            Quaternion.identity,
            W,
            H,
            out var root
            );

            // TV 광고 화면 좌우 반전 수정
            _canvas.transform.localRotation *= Quaternion.Euler(0f, 180f, 0f);

            _bg = ScreenKit.Bar(root, 0f, 0f, W, H, UITheme.Hex("#0B1B33"));
            _accentBar = ScreenKit.Bar(root, 0f, 0f, W, 4f, UITheme.Hex("#5CB8FF"));

            // 상단 채널 표시줄
            ScreenKit.Bar(root, 0f, 4f, W, 19f, new Color(0f, 0f, 0f, 0.25f));
            ScreenKit.Txt(root, 10f, 5f, 120f, 17f, "STOCK  TV", 11, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _dot = ScreenKit.Bar(root, 116f, 10f, 5f, 5f, UITheme.Down);
            ScreenKit.Txt(root, 124f, 5f, 60f, 17f, "LIVE", 8, UITheme.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            _badge = ScreenKit.Txt(root, 282f, 5f, 50f, 17f, "AD", 9, UITheme.Ink, TextAnchor.MiddleRight, FontStyle.Bold);

            // 왼쪽: 광고 카피
            _brand = ScreenKit.Txt(root, 14f, 30f, 192f, 28f, "", 22, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _headline = ScreenKit.Txt(root, 14f, 60f, 196f, 22f, "", 14, UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            _sub = ScreenKit.Txt(root, 14f, 84f, 196f, 14f, "", 9, UITheme.Hex("#D6E4F2"), TextAnchor.MiddleLeft);

            _cta = ScreenKit.Bar(root, 14f, 106f, 88f, 22f, UITheme.Hex("#5CB8FF"));
            _ctaText = ScreenKit.Txt(root, 14f, 107f, 88f, 20f, "", 9, UITheme.Hex("#06121E"), TextAnchor.MiddleCenter, FontStyle.Bold);
            _chip = ScreenKit.Bar(root, 110f, 106f, 100f, 22f, new Color(1f, 1f, 1f, 0.10f));
            _tag = ScreenKit.Txt(root, 110f, 107f, 100f, 20f, "", 9, UITheme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);

            ScreenKit.Txt(root, 14f, 134f, 196f, 12f, "본 광고는 게임 속 가상 기업의 모의 광고입니다", 7,
                new Color(1f, 1f, 1f, 0.42f));
            ScreenKit.Bar(root, 14f, 148f, 196f, 1f, new Color(1f, 1f, 1f, 0.14f));
            ScreenKit.Txt(root, 14f, 152f, 196f, 12f, "STOCK HOUSE  ·  CH 07", 7,
                new Color(1f, 1f, 1f, 0.30f));

            // 오른쪽: 제품 배지(브랜드 첫 글자를 크게)
            _heroBlock = ScreenKit.Bar(root, 216f, 24f, 112f, 136f, new Color(1f, 1f, 1f, 0.05f));
            _heroInner = ScreenKit.Bar(root, 224f, 32f, 96f, 98f, new Color(1f, 1f, 1f, 0.10f));
            _heroInitial = ScreenKit.Txt(root, 224f, 40f, 96f, 74f, "", 54, UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _heroFoot = ScreenKit.Txt(root, 224f, 116f, 96f, 14f, "", 9, UITheme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);

            _progress = ScreenKit.Bar(root, 0f, H - 4f, 0f, 4f, UITheme.Hex("#5CB8FF"));
        }

        void Next()
        {
            _index = (_index + 1) % Ads.Length;
            var ad = Ads[_index];
            _start = Time.unscaledTime;

            if (_bg != null) _bg.color = ad.bg;
            if (_accentBar != null) _accentBar.color = ad.accent;
            if (_dot != null) _dot.color = UITheme.Down;

            if (_cta != null) _cta.color = ad.accent;
            if (_ctaText != null) _ctaText.text = ad.cta;
            if (_chip != null) _chip.color = Alpha(ad.accent, 0.18f);
            if (_tag != null) { _tag.text = ad.badge; _tag.color = ad.accent; }

            if (_brand != null) _brand.text = ad.brand;
            if (_headline != null) { _headline.text = ad.headline; _headline.color = ad.accent; }
            if (_sub != null) _sub.text = ad.sub;

            if (_heroBlock != null) _heroBlock.color = Alpha(ad.accent, 0.10f);
            if (_heroInner != null) _heroInner.color = Alpha(ad.accent, 0.18f);
            if (_heroInitial != null)
            {
                _heroInitial.text = string.IsNullOrEmpty(ad.brand) ? "A" : ad.brand.Substring(0, 1);
                _heroInitial.color = ad.accent;
            }
            if (_heroFoot != null) _heroFoot.text = ad.badge;

            if (_progress != null) _progress.color = ad.accent;
            if (_badge != null) _badge.color = new Color(1f, 1f, 1f, 0.75f);
        }
    }
}
