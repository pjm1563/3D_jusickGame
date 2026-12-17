using System;
using System.Collections.Generic;
using UnityEngine;

namespace StockHouse
{
    /// <summary>
    /// 날씨 · 운세 · 정전 시스템.
    /// · 날씨는 8종(맑음/흐림/비/뇌우/안개/폭설/폭염/황사)이며 날씨마다 운세(luck)가 다르다.
    /// · 운세가 좋은 날은 하루에 한 번 횡재가, 나쁜 날은 불운(지출)이 발생할 수 있다.
    /// · 정전은 뇌우/폭염 같은 위험한 날에만, 하루 최대 1회로 제한한다.
    /// </summary>
    public class WeatherSystem : MonoBehaviour
    {
        public DayWeather today;
        public readonly List<BlackoutEvent> blackouts = new List<BlackoutEvent>();
        public readonly List<LuckEvent> luckEvents = new List<LuckEvent>();

        public event Action<DayWeather> OnWeatherChanged;
        public event Action<BlackoutEvent> OnBlackout;
        public event Action OnBlackoutEnd;
        public event Action<LuckEvent> OnLuck;

        public bool IsBlackout => _blackoutTicks > 0;
        public int BlackoutTicksLeft => _blackoutTicks;
        public float BlackoutChance => today != null ? today.blackoutPct : 0f;
        public float NextRollMinutes => _market == null ? 0f : Mathf.Max(0f, 10f - _market.MinutesIntoBucket);
        public int Luck => today != null ? today.luck : 0;
        public string LuckText => today != null ? today.luckText : "-";
        public bool BlackedOutToday => _blackoutsToday > 0;
        public bool suppressed;      // 수면 연출 중에는 정전/운세 판정을 멈춘다

        MarketSimulator _market;
        NewsFeed _feed;
        Portfolio _portfolio;
        readonly System.Random _rng = new System.Random(4242);

        int _lastBucket = -1;
        int _blackoutTicks;
        int _cooldownBuckets;
        int _blackoutsToday;
        int _luckBucket = -1;
        LuckEvent _pendingLuck;
        bool _ready;

        public void Init(MarketSimulator market, NewsFeed feed, Portfolio portfolio)
        {
            _market = market;
            _feed = feed;
            _portfolio = portfolio;
            if (_market == null) return;

            _market.OnTick += Tick;
            _market.OnDayStart += OnDayStart;
            _ready = true;

            today = RollWeather(_market.day);
            _lastBucket = _market.MinuteBucket;
            PlanLuck();
            OnWeatherChanged?.Invoke(today);
            if (_feed != null) _feed.PushWeather(today);
        }

        void OnDestroy()
        {
            if (_market == null) return;
            _market.OnTick -= Tick;
            _market.OnDayStart -= OnDayStart;
        }

        // ------------------------------------------------------------------ day

        void OnDayStart(int day)
        {
            _blackoutTicks = 0;
            _cooldownBuckets = 0;
            _blackoutsToday = 0;
            today = RollWeather(day);
            _lastBucket = _market.MinuteBucket;
            PlanLuck();
            OnWeatherChanged?.Invoke(today);
            if (_feed != null)
            {
                _feed.PushWeather(today);
                if (today.lightning >= 2)
                {
                    _feed.Push(new NewsPost
                    {
                        cat = NewsCat.Weather,
                        title = "기상 특보 — 정전 대비",
                        body = "오늘은 번개 지수 " + today.LightningStars + ". 정전은 하루 최대 1회, " +
                            today.DailyBlackoutPct.ToString("0") + "% 확률로만 발생합니다.\n\n" +
                            "정전이 나면 거래 단말기가 꺼지고 보유 종목 손익이 즉시 흔들립니다. 현금 비중을 점검하세요.",
                        flash = true,
                        tags = { "속보", today.shortName, "정전" }
                    });
                }
            }
        }

        // ------------------------------------------------------------------ weather roll

        static readonly Sky[] Pool =
        {
            Sky.Clear, Sky.Clear, Sky.Clear, Sky.Clear, Sky.Clear,
            Sky.Cloudy, Sky.Cloudy, Sky.Cloudy,
            Sky.Rain, Sky.Rain,
            Sky.Fog, Sky.Fog,
            Sky.Snow, Sky.Heat, Sky.Dust, Sky.Storm
        };

        DayWeather RollWeather(int day)
        {
            var w = new DayWeather { day = day };
            ApplyWeather(w, Pool[_rng.Next(Pool.Length)]);
            return w;
        }

        void ApplyWeather(DayWeather w, Sky sky)
        {
            w.sky = sky;
            switch (sky)
            {
                case Sky.Clear:
                    w.lightning = 0; w.blackoutPct = 0f; w.luck = 2; w.luckText = "행운";
                    w.shortName = "맑음"; w.title = "맑음 · 정전 위험 없음";
                    w.detail = "구름이 적고 바람도 약합니다. 기분 좋은 하루, 예상치 못한 횡재가 있을지도 모릅니다.";
                    break;
                case Sky.Cloudy:
                    w.lightning = 0; w.blackoutPct = 0f; w.luck = 0; w.luckText = "평범";
                    w.shortName = "흐림"; w.title = "흐림 · 무난한 하루";
                    w.detail = "구름이 많지만 비는 없겠습니다. 특별한 변수 없는 하루가 될 전망입니다.";
                    break;
                case Sky.Rain:
                    w.lightning = 1; w.blackoutPct = 0.20f; w.luck = -1; w.luckText = "주의";
                    w.shortName = "비"; w.title = "비 · 우울한 수급(하락 주의)";
                    w.detail = "종일 비가 내리겠습니다. 투자 심리가 위축되어 시장이 하락세를 보이기 쉽고, 낙뢰로 정전이 생길 수 있습니다.";
                    break;
                case Sky.Storm:
                    w.lightning = 3; w.blackoutPct = 0.50f; w.luck = -2; w.luckText = "불운";
                    w.shortName = "뇌우"; w.title = "뇌우 · 번개 다수(급락 경보)";
                    w.detail = "강한 뇌우가 예보됐습니다. 정전 위험이 가장 높고 시장도 기본의 2배 하락 압력을 받습니다. 현금을 확보하세요.";
                    break;
                case Sky.Fog:
                    w.lightning = 0; w.blackoutPct = 0f; w.luck = -1; w.luckText = "혼탁";
                    w.shortName = "안개"; w.title = "안개 · 시야 불량";
                    w.detail = "짙은 안개로 가시거리가 짧습니다. 교통사고·지각 같은 잔손실이 생기기 쉽습니다.";
                    break;
                case Sky.Snow:
                    w.lightning = 0; w.blackoutPct = 0.015f; w.luck = -1; w.luckText = "한파";
                    w.shortName = "폭설"; w.title = "폭설 · 빙판 주의";
                    w.detail = "많은 눈이 예상됩니다. 빙판길 부상과 난방비 지출에 주의하세요.";
                    break;
                case Sky.Heat:
                    w.lightning = 1; w.blackoutPct = 0.03f; w.luck = -1; w.luckText = "폭염";
                    w.shortName = "폭염"; w.title = "폭염 · 전력 부하";
                    w.detail = "폭염으로 전력 사용이 급증합니다. 냉방비와 설비 고장이 겹칠 수 있습니다.";
                    break;
                default: // Dust
                    w.lightning = 0; w.blackoutPct = 0f; w.luck = -2; w.luckText = "황사";
                    w.shortName = "황사"; w.title = "황사 · 건강 주의";
                    w.detail = "황사 농도가 매우 높습니다. 외출을 줄이고 건강 지출에 대비하세요.";
                    break;
            }
        }

        // ------------------------------------------------------------------ tick

        void Tick()
        {
            if (!_ready || _market == null || today == null) return;
            if (suppressed)
            {
                _lastBucket = _market.MinuteBucket;
                return;
            }

            if (_blackoutTicks > 0)
            {
                _blackoutTicks--;
                if (_blackoutTicks <= 0) EndBlackout();
                return;
            }

            int bucket = _market.MinuteBucket;
            if (bucket == _lastBucket) return;
            _lastBucket = bucket;

            if (_luckBucket >= 0 && bucket >= _luckBucket) FireLuck();

            if (_cooldownBuckets > 0) { _cooldownBuckets--; return; }
            if (today.blackoutPct <= 0f) return;
            if (_blackoutsToday >= 1) return;          // 하루 최대 1회
            if (_rng.NextDouble() * 100.0 < today.blackoutPct) StartBlackout();
        }

        // ------------------------------------------------------------------ luck

        void PlanLuck()
        {
            _luckBucket = -1;
            _pendingLuck = null;
            if (today == null || _market == null) return;

            bool good;
            var gm = GameManager.I;
            float luckBonus = gm != null && gm.life != null ? gm.life.LuckBonus : 0f;
            if (today.luck > 0)
            {
                if (_rng.NextDouble() > 0.45 + today.luck * 0.14 + luckBonus) return;
                good = true;
            }
            else if (today.luck < 0)
            {
                if (_rng.NextDouble() > 0.38 + (-today.luck) * 0.12 - luckBonus * 0.5f) return;
                good = false;
            }
            else return;

            _pendingLuck = BuildLuck(good);
            _luckBucket = _market.MinuteBucket + 3 + _rng.Next(80);
        }

        LuckEvent BuildLuck(bool good)
        {
            string title, body, tag;
            float amount;

            if (good)
            {
                switch (today.sky)
                {
                    case Sky.Clear:
                        title = "길에서 지갑을 주웠다"; tag = "횡재";
                        body = "산책 중 주운 지갑을 주인에게 돌려주고 사례금을 받았습니다."; amount = 30000f + _rng.Next(120000); break;
                    case Sky.Cloudy:
                        title = "중고 거래가 성사됐다"; tag = "횡재";
                        body = "안 쓰던 물건이 생각보다 비싸게 팔렸습니다."; amount = 20000f + _rng.Next(80000); break;
                    case Sky.Rain:
                        title = "우산 장사 대박"; tag = "횡재";
                        body = "갑작스러운 소나기 덕에 편의점 우산이 불티나게 팔렸습니다."; amount = 18000f + _rng.Next(70000); break;
                    case Sky.Storm:
                        title = "정전 보상금 지급"; tag = "횡재";
                        body = "전력 회사에서 지난 정전에 대한 보상금을 지급했습니다."; amount = 30000f + _rng.Next(90000); break;
                    case Sky.Fog:
                        title = "카풀비를 받았다"; tag = "횡재";
                        body = "안개 때문에 대중교통이 지연돼 동료와 카풀을 했고, 비용을 나눠 받았습니다."; amount = 15000f + _rng.Next(50000); break;
                    case Sky.Snow:
                        title = "제설 아르바이트비"; tag = "횡재";
                        body = "폭설 제설 작업을 도와주고 수당을 받았습니다."; amount = 25000f + _rng.Next(80000); break;
                    case Sky.Heat:
                        title = "폭염 수당 지급"; tag = "횡재";
                        body = "폭염 대응 지원금이 예상보다 넉넉하게 들어왔습니다."; amount = 25000f + _rng.Next(90000); break;
                    default:
                        title = "공기청정기 필터 교환권"; tag = "횡재";
                        body = "황사 이벤트에 응모했던 공기청정기 필터 교환권에 당첨됐습니다."; amount = 20000f + _rng.Next(50000); break;
                }
            }
            else
            {
                switch (today.sky)
                {
                    case Sky.Clear:
                        title = "주차 위반 딱지"; tag = "지출";
                        body = "잠깐 세워둔 차에 주차 위반 고지서가 붙었습니다."; amount = -(30000f + _rng.Next(60000)); break;
                    case Sky.Cloudy:
                        title = "택배 분실"; tag = "지출";
                        body = "주문한 물건이 분실돼 보상 한도까지만 돌려받았습니다."; amount = -(20000f + _rng.Next(60000)); break;
                    case Sky.Rain:
                        title = "누수 수리비"; tag = "지출";
                        body = "장마철 누수로 천장을 뜯고 방수 공사를 했습니다."; amount = -(50000f + _rng.Next(130000)); break;
                    case Sky.Storm:
                        title = "태풍에 창문 파손"; tag = "지출";
                        body = "강한 바람에 창문이 깨져 유리 교체와 방수 처리를 했습니다."; amount = -(80000f + _rng.Next(170000)); break;
                    case Sky.Fog:
                        title = "안개 속 접촉사고"; tag = "지출";
                        body = "시야가 나빠 접촉사고가 났고 합의금을 지불했습니다."; amount = -(60000f + _rng.Next(140000)); break;
                    case Sky.Snow:
                        title = "빙판길 부상"; tag = "지출";
                        body = "빙판길에 넘어져 병원비와 약값이 나갔습니다."; amount = -(40000f + _rng.Next(120000)); break;
                    case Sky.Heat:
                        title = "에어컨 고장"; tag = "지출";
                        body = "폭염에 에어컨이 고장 나 수리기사 출장비와 부품비를 냈습니다."; amount = -(60000f + _rng.Next(160000)); break;
                    default:
                        title = "황사로 병원비"; tag = "지출";
                        body = "황사로 기침이 심해져 병원에 다녀왔고 마스크도 샀습니다."; amount = -(30000f + _rng.Next(90000)); break;
                }
            }

            return new LuckEvent
            {
                good = good,
                amount = amount,
                title = title,
                body = body,
                tag = tag,
                day = _market != null ? _market.day : 0,
                time = _market != null ? _market.ClockText() : ""
            };
        }

        void FireLuck()
        {
            _luckBucket = -1;
            var ev = _pendingLuck;
            _pendingLuck = null;
            if (ev == null || _market == null) return;

            ev.day = _market.day;
            ev.time = _market.ClockText();
            if (_portfolio != null) _portfolio.AddCash(ev.amount);

            if (_feed != null)
            {
                _feed.Push(new NewsPost
                {
                    cat = ev.good ? NewsCat.Life : NewsCat.Alert,
                    title = (ev.good ? "횡재 · " : "불운 · ") + ev.title,
                    body = ev.body + "\n\n현금 " + ev.AmountText + " 반영.\n" +
                        "오늘의 날씨 운세: " + today.shortName + " · " + today.luckText,
                    flash = !ev.good,
                    tags = { "운세", today.shortName, ev.tag }
                });
            }

            luckEvents.Add(ev);
            Debug.Log("[Weather] 운세 이벤트 " + ev.title + " " + ev.amount);
            OnLuck?.Invoke(ev);
        }

        // ------------------------------------------------------------------ blackout

        void StartBlackout()
        {
            if (_market == null) return;

            _blackoutTicks = 4;
            _cooldownBuckets = 6;
            _blackoutsToday++;

            float before = _portfolio != null ? _portfolio.TotalAssets(_market) : 0f;
            var aug = GameManager.I != null ? GameManager.I.augments : null;
            float shockScale = aug != null ? aug.BlackoutShockScale : 1f; // '서지 보호기' 강화: 충격 절반
            _market.Shock(1.2f * shockScale, 4.5f * shockScale);
            float rawDamage = _portfolio != null ? _portfolio.TotalAssets(_market) - before : 0f;
            if (shockScale < 0.999f && rawDamage < 0f && _portfolio != null)
            {
                // 서지 보호기: 평가손실의 일부를 보험으로 정산해 준다.
                _portfolio.AddCash(rawDamage * (1f - shockScale) * 0.5f);
            }
            float after = _portfolio != null ? _portfolio.TotalAssets(_market) : 0f;
            float damage = after - before;

            string summary;
            if (_portfolio == null || _portfolio.qty.Count == 0)
                summary = "보유 종목이 없어 직접적인 손익 영향은 없었습니다.";
            else if (Mathf.Abs(damage) < 1f)
                summary = "보유 종목의 평가손익 변동이 거의 없었습니다.";
            else
                summary = "보유 종목 평가손익이 " + (damage >= 0 ? "+" : "-") + HUDController.Money(Mathf.Abs(damage)) +
                    " 변동했습니다." + (shockScale < 0.999f ? " (서지 보호기 작동)" : "");

            var ev = new BlackoutEvent
            {
                day = _market.day,
                time = _market.ClockText(),
                damage = damage,
                summary = summary
            };
            blackouts.Add(ev);
            Debug.Log("[Weather] 정전 발생 day=" + ev.day + " " + ev.time + " damage=" + Mathf.RoundToInt(damage));

            if (_feed != null) _feed.PushBlackout(ev, today != null ? today.lightning : 0, today != null ? today.DailyBlackoutPct : 0f);
            OnBlackout?.Invoke(ev);
        }

        void EndBlackout()
        {
            _blackoutTicks = 0;
            if (_feed != null)
            {
                _feed.Push(new NewsPost
                {
                    cat = NewsCat.Weather,
                    title = "전력 복구 완료",
                    body = "정전이 복구되어 거래 단말기와 모니터가 다시 켜졌습니다.\n\n" +
                        "정전 중 발생한 손익은 되돌아가지 않습니다. 다음 특보에 대비하세요.",
                    tags = { "날씨", "복구" }
                });
            }
            OnBlackoutEnd?.Invoke();
        }

        // ------------------------------------------------------------------ test

        public void ForceBlackoutForTest() { StartBlackout(); }
        public void ForceEndBlackoutForTest() { if (_blackoutTicks > 0) EndBlackout(); }
        public void ForceLuckForTest(bool good)
        {
            _pendingLuck = BuildLuck(good);
            FireLuck();
        }

        public void SetWeatherForTest(int lightning)
        {
            if (today == null) return;
            today.lightning = Mathf.Clamp(lightning, 0, 3);
            today.blackoutPct = lightning <= 0 ? 0f : lightning == 1 ? 0.20f : lightning == 2 ? 0.30f : 0.50f;
            today.title = lightning >= 3 ? "뇌우 · 번개 다수" : lightning == 2 ? "비 · 번개" : "흐림 · 약한 소나기";
            today.shortName = lightning >= 3 ? "뇌우" : lightning == 2 ? "비" : "흐림";
            OnWeatherChanged?.Invoke(today);
        }
    }
}
