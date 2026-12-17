using System;
using System.Collections.Generic;
using UnityEngine;

namespace StockHouse
{
    /// <summary>
    /// 집에서 돌아가는 모의 주가 시뮬레이터.
    /// 하루 = ticksPerDay 틱, 1틱 = tickInterval 초(배속 반영).
    /// </summary>
    public class MarketSimulator : MonoBehaviour
    {
        [Header("시간")]
        public float tickInterval = 0.5f;
        public int ticksPerDay = 120;
        public int startDay = 1;

        [Header("상태")]
        public int day = 1;
        public int tickInDay;
        public float speed = 1f;
        public bool paused;

        public readonly List<Stock> stocks = new List<Stock>();
        public readonly List<NewsItem> news = new List<NewsItem>();

        public event Action OnTick;
        public event Action<int> OnDayStart;
        public event Action<NewsItem> OnNews;

        float _accum;
        int _totalTicks;
        System.Random _rng;
        float _regime;          // 시장 전체 분위기(하루 기준 드리프트)
        float _regimeTarget;

        public float DayProgress => ticksPerDay <= 0 ? 0f : Mathf.Clamp01(tickInDay / (float)ticksPerDay);

        /// <summary>게임 시계: 06:00 ~ 22:00 (960분)을 하루 틱 수로 나눈다.</summary>
        public float MinutesOfDay => 6f * 60f + DayProgress * 960f;
        public int MinuteBucket => Mathf.FloorToInt(MinutesOfDay / 10f);
        public float MinutesIntoBucket => MinutesOfDay - MinuteBucket * 10f;

        /// <summary>시간대: 아침 → 낮 → 저녁 → 밤. 창밖 밝기 연출에 쓰인다.</summary>
        public DayPhase Phase
        {
            get
            {
                float p = DayProgress;
                if (p < 0.20f) return DayPhase.Morning;
                if (p < 0.58f) return DayPhase.Day;
                if (p < 0.80f) return DayPhase.Evening;
                return DayPhase.Night;
            }
        }

        public string PhaseName
        {
            get
            {
                switch (Phase)
                {
                    case DayPhase.Morning: return "아침";
                    case DayPhase.Day: return "낮";
                    case DayPhase.Evening: return "저녁";
                    default: return "밤";
                }
            }
        }

        public string PhaseIcon
        {
            get
            {
                switch (Phase)
                {
                    case DayPhase.Morning: return "🌅";
                    case DayPhase.Day: return "☀";
                    case DayPhase.Evening: return "🌇";
                    default: return "🌙";
                }
            }
        }

        public string DayText => day + "일차";

        void Awake()
        {
            EnsureRng();
            BuildMarket();
            day = startDay;
            tickInDay = 0;
            _regime = 0.001f;
            foreach (var s in stocks) s.RecordHistory();
        }

        void EnsureRng()
        {
            if (_rng == null) _rng = new System.Random(20261209);
        }

        void Update()
        {
            if (paused || speed <= 0.001f) return;
            // 일시정지 메뉴/수면/게임오버/강화 전화 모달 중에는 시장을 멈춘다.
            if (PauseManager.IsPaused) return;
            var gm = GameManager.I;
            if (gm != null && (gm.IsSleeping || gm.IsGameOver || gm.IsModalOpen)) return;
            _accum += Time.unscaledDeltaTime * speed;
            int guard = 0;
            while (_accum >= tickInterval && guard++ < 64)
            {
                _accum -= tickInterval;
                DoTick();
            }
        }

        // ---------------------------------------------------------------- 시장 구성

        void BuildMarket()
        {
            stocks.Clear();
            AddStock("HBT", "한빛전자", "전자", "logo_hanbit_electronics", 68400f, 0.028f);
            AddStock("EHS", "은하반도체", "반도체", "logo_eunha_semicon", 142000f, 0.042f);
            AddStock("HNM", "하늘모빌리티", "자동차", "logo_haneul_mobility", 24500f, 0.030f);
            AddStock("CSE", "청솔에너지", "에너지", "logo_cheongsol_energy", 41300f, 0.024f);
            AddStock("DYS", "대양조선", "조선", "logo_daeyang_shipyard", 18700f, 0.038f);
            AddStock("MRB", "미래바이오", "바이오", "logo_mirae_bio", 9800f, 0.070f);
            AddStock("SBF", "새벽식품", "식품", "logo_saebyeok_food", 33200f, 0.016f);
            AddStock("BBE", "별빛엔터", "엔터", "logo_byeolbit_ent", 12400f, 0.060f);

            // 2차 상장 종목 (새 로고 팩)
            AddStock("ARA", "ARA통신", "통신", "logo_ara_telecom", 45600f, 0.022f);
            AddStock("BDL", "바다물류", "물류", "logo_bada_logistics", 21800f, 0.031f);
            AddStock("BDS", "백두제철", "철강", "logo_baekdu_steel", 78300f, 0.034f);
            AddStock("BNB", "봄날뷰티", "화장품", "logo_bomnal_beauty", 39400f, 0.047f);
            AddStock("DSA", "다산AI", "AI", "logo_dasan_ai", 156000f, 0.058f);
            AddStock("GGB", "금강은행", "금융", "logo_geumgang_bank", 12800f, 0.019f);
            AddStock("GRC", "그린케미칼", "화학", "logo_green_chem", 52700f, 0.036f);
            AddStock("HGM", "한강미디어", "미디어", "logo_hangang_media", 16400f, 0.052f);
            AddStock("NRG", "누리게임즈", "게임", "logo_nuri_games", 61200f, 0.055f);
            AddStock("SRT", "서울리테일", "유통", "logo_seoul_retail", 28700f, 0.027f);
            AddStock("TSC", "태산건설", "건설", "logo_taesan_const", 34100f, 0.033f);
            AddStock("WJA", "우주항공", "항공우주", "logo_woojoo_aero", 98700f, 0.064f);
        }

        void AddStock(string code, string name, string sector, string logo, float price, float vol)
        {
            var s = new Stock
            {
                code = code,
                name = name,
                sector = sector,
                logo = logo,
                price = price,
                prevClose = price,
                open = price,
                high = price,
                low = price,
                volatility = vol,
                drift = RandomDrift(),
                fair = price,
                trend = RandomTrend()
            };
            stocks.Add(s);
        }

        Stock Find(string code) => stocks.Find(s => s.code == code);

        // ---------------------------------------------------------------- 틱

        void DoTick()
        {
            tickInDay++;
            _totalTicks++;

            // 날씨/밸런스: 비는 하루 -0.8% 하락 압력, 뇌우는 그 2배(-1.6%) 하락 압력.
            // (하루치 드리프트를 틱 수로 나눠 적용한다)
            float weatherDrift = 0f;
            var gm = GameManager.I;
            if (gm != null && gm.weather != null && gm.weather.today != null)
            {
                switch (gm.weather.today.sky)
                {
                    case Sky.Rain: weatherDrift = -0.008f; break;    // 비: 원래 하락세 (-0.8%/일)
                    case Sky.Storm: weatherDrift = -0.016f; break;   // 뇌우: 기본의 2배 하락 (-1.6%/일)
                    case Sky.Clear: weatherDrift = 0.0012f; break;
                    case Sky.Cloudy: weatherDrift = -0.0005f; break;
                }
            }

            float N = Mathf.Max(1, ticksPerDay);
            float sigma = 1f / Mathf.Sqrt(N);
            float regimeStep = _regime / N;
            float weatherStep = weatherDrift / N;

            for (int i = 0; i < stocks.Count; i++)
            {
                var s = stocks[i];
                if (s.eventTicks > 0) s.eventTicks--;

                // 공정가치(fair)는 종목 추세 + 시장 분위기 + 날씨에 따라 천천히 움직인다.
                float fairStep = (s.trend + weatherDrift) / N + regimeStep
                    + ((float)_rng.NextDouble() - 0.5f) * 0.0022f / N;
                s.fair = Mathf.Max(100f, s.fair * (1f + fairStep));

                // 가격은 공정가치 쪽으로 평균회귀 + 노이즈 + 뉴스 이벤트.
                float gap = (s.fair - s.price) / Mathf.Max(1f, s.fair);
                float reversion = Mathf.Clamp(gap, -0.25f, 0.25f) * 0.012f;

                float eventPart = s.eventTicks > 0 ? s.eventDrift / N : 0f;
                float step = reversion + eventPart + weatherStep * 0.35f
                    + s.volatility * sigma * Gaussian();

                step = Mathf.Clamp(step, -0.035f, 0.035f); // 한 틱 급등락 제한
                s.price = Mathf.Max(100f, s.price * (1f + step));
                if (s.price > s.high) s.high = s.price;
                if (s.price < s.low) s.low = s.price;
                s.RecordHistory();
            }

            MaybeNews();
            OnTick?.Invoke();

            if (tickInDay >= ticksPerDay) RollDay();
        }

        void RollDay()
        {
            day++;
            tickInDay = 0;

            // 시장 분위기: 약세장(-0.5%) ~ 강세장(+0.9%), 날이 갈수록 완만히 성장.
            float growthBias = Mathf.Min(0.0035f, day * 0.00004f);
            _regime = (float)(_rng.NextDouble() * 0.014 - 0.005) + growthBias;

            foreach (var s in stocks)
            {
                s.prevClose = s.price;
                s.open = s.price;
                s.high = s.price;
                s.low = s.price;
                s.drift = RandomDrift();
                s.trend = RandomTrend();
                s.eventTicks = 0;
            }
            // 종목 하나씩 이벤트성 뉴스 확률
            OnDayStart?.Invoke(day);
        }

        /// <summary>침대에서 자기 → 남은 하루를 즉시 소화하고 다음 날로.</summary>
        public void SkipToNextDay()
        {
            int startDay = day;
            int guard = 0;
            while (day == startDay && guard++ < ticksPerDay + 5) DoTick();
        }

        /// <summary>검증용: 하루 진행도를 강제로 옮긴다. (0=06:00 아침, 1=22:00 밤)</summary>
        public void SetDayProgressForTest(float p)
        {
            tickInDay = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(p) * ticksPerDay), 0, ticksPerDay - 1);
        }

        // 기존 호환용(약한 음의 편향). 실제 가격은 fair/trend 기반으로 움직인다.
        float RandomDrift() => (float)(_rng.NextDouble() * 0.20 - 0.10);

        // 종목별 하루 추세: -1.2% ~ +1.6% (평균 +0.2% 정도의 완만한 성장)
        float RandomTrend() => (float)(_rng.NextDouble() * 0.028 - 0.012);

        float Gaussian()
        {
            double u1 = 1.0 - _rng.NextDouble();
            double u2 = _rng.NextDouble();
            return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2));
        }

        // ---------------------------------------------------------------- 뉴스

        static readonly string[] GoodNews =
        {
            "{0}, 신제품 공개… 기대감 확대",
            "{0} 분기 실적 시장 예상치 상회",
            "{0}, 대규모 수주 계약 체결",
            "{0} 외국인 순매수 3일째",
            "{0} 자사주 매입 발표"
        };

        static readonly string[] BadNews =
        {
            "{0}, 공장 가동 중단… 생산 차질",
            "{0} 소송 리스크 부각",
            "{0}, 실적 부진에 목표가 하향",
            "{0} 대주주 지분 매각 소식",
            "{0} 원자재 가격 급등에 수익성 우려"
        };

        static readonly string[] MarketNews =
        {
            "금리 동결 발표… 시장 안도",
            "환율 급등… 수출주 희비 엇갈려",
            "외국인 자금 유입… 지수 강세",
            "국제 유가 하락… 운송주 강세"
        };

        void MaybeNews()
        {
            EnsureRng();
            if (stocks.Count == 0) BuildMarket();
            if (news.Count > 40) news.RemoveRange(0, news.Count - 40);
            double r = _rng.NextDouble();

            if (r < 0.010)
            {
                PushNews(string.Format(MarketNews[_rng.Next(MarketNews.Length)]), null, 0.5f, 0.012f);
            }
            else if (r < 0.032)
            {
                var s = stocks[_rng.Next(stocks.Count)];
                bool good = _rng.NextDouble() < 0.52;
                float mag = 0.015f + (float)_rng.NextDouble() * 0.038f;
                if (!good) mag = -mag;
                string tmpl = good ? GoodNews[_rng.Next(GoodNews.Length)] : BadNews[_rng.Next(BadNews.Length)];
                PushNews(string.Format(tmpl, s.name), s.code, mag / 3f, mag);

                s.eventDrift = mag * 3.2f;
                s.eventTicks = 40;
            }
        }

        void PushNews(string headline, string code, float allImpact, float stockImpact)
        {
            var n = new NewsItem
            {
                headline = headline,
                code = code,
                tone = allImpact > 0.001f ? new Color(0.45f, 0.9f, 0.6f) : new Color(0.95f, 0.45f, 0.45f),
                stamp = _totalTicks
            };
            news.Add(n);
            OnNews?.Invoke(n);
        }

        // ---------------------------------------------------------------- 조회

        public Stock Get(string code) => Find(code);

        /// <summary>기사/이벤트로 특정 종목에 방향성 충격을 준다. impactPct = 최종 누적 등락률(%).</summary>
        public void ApplyEvent(string code, float impactPct, int ticks)
        {
            var s = Find(code);
            if (s == null || ticks <= 0) return;
            s.eventDrift = impactPct * ticksPerDay / ticks;
            s.eventTicks = Mathf.Max(s.eventTicks, ticks);
            // 이벤트가 끝난 뒤에도 일부는 공정가치에 반영되어 추세가 이어지게 한다.
            s.fair = Mathf.Max(100f, s.fair * (1f + impactPct * 0.0035f));
        }

        /// <summary>정전 등 돌발 상황: 모든 종목에 즉시 무작위 충격을 준다.</summary>
        public void Shock(float minAbsPct, float maxAbsPct)
        {
            EnsureRng();
            float lo = Mathf.Abs(minAbsPct) / 100f;
            float hi = Mathf.Abs(maxAbsPct) / 100f;
            if (hi < lo) { float t2 = lo; lo = hi; hi = t2; }
            foreach (var s in stocks)
            {
                float mag = lo + (float)_rng.NextDouble() * (hi - lo);
                if (_rng.NextDouble() < 0.5) mag = -mag;
                s.price = Mathf.Max(100f, s.price * (1f + mag));
                if (s.price > s.high) s.high = s.price;
                if (s.price < s.low) s.low = s.price;
                s.RecordHistory();
            }
        }

        /// <summary>지수 등락률(종목 평균).</summary>
        public float IndexChangePct
        {
            get
            {
                if (stocks.Count == 0) return 0f;
                float sum = 0f;
                foreach (var s in stocks) sum += s.ChangePct;
                return sum / stocks.Count;
            }
        }

        public float IndexValue()
        {
            float v = 0f;
            foreach (var s in stocks) v += s.price / Mathf.Max(1f, s.prevClose);
            return v / Mathf.Max(1, stocks.Count) * 1000f;
        }

        public string ClockText()
        {
            float t = DayProgress;
            int minutes = Mathf.RoundToInt(6f * 60f + t * 960f); // 06:00 ~ 22:00
            int h = minutes / 60, m = minutes % 60;
            return string.Format("{0:00}:{1:00}", h, m);
        }
    }
}
