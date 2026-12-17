using System;
using System.Collections.Generic;
using UnityEngine;

namespace StockHouse
{
    /// <summary>
    /// 오른쪽 모니터에 흐르는 뉴스/기사 피드.
    /// · 주식 기사: 종목별 키워드 2개를 조합해 제목을 만들고, 그만큼 실제 주가를 흔든다.
    /// · 생활/사건/날씨: 재미 요소. 일부는 특정 종목에 소폭 영향을 준다.
    /// </summary>
    public class NewsFeed : MonoBehaviour
    {
        public readonly List<NewsPost> posts = new List<NewsPost>(96);

        public event Action<NewsPost> OnPost;
        public event Action OnChanged;

        MarketSimulator _market;
        readonly System.Random _rng = new System.Random(9091);
        int _nextArticleTick = 6;

        public int UnreadCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < posts.Count; i++) if (!posts[i].read) n++;
                return n;
            }
        }

        public void Init(MarketSimulator market)
        {
            _market = market;
            if (_market == null) return;
            _market.OnTick += Tick;
            _market.OnDayStart += OnDayStart;
            _market.OnNews += OnLegacyNews;
        }

        void OnDestroy()
        {
            if (_market == null) return;
            _market.OnTick -= Tick;
            _market.OnDayStart -= OnDayStart;
            _market.OnNews -= OnLegacyNews;
        }

        void OnDayStart(int day)
        {
            _nextArticleTick = 4 + _rng.Next(4);
        }

        void Tick()
        {
            if (_market == null) return;
            if (_market.tickInDay >= _nextArticleTick)
            {
                var aug = GameManager.I != null ? GameManager.I.augments : null;
                float freq = aug != null ? Mathf.Max(0.5f, aug.NewsFreqMult) : 1f;
                _nextArticleTick = _market.tickInDay + Mathf.Max(3, Mathf.RoundToInt((7 + _rng.Next(9)) / freq));
                MakeStockArticle();
            }
            if (_rng.NextDouble() < 0.010) MakeFlavor();
        }

        // ------------------------------------------------------------------ push

        public NewsPost Push(NewsPost p)
        {
            if (p == null) return null;
            if (string.IsNullOrEmpty(p.time) && _market != null) p.time = _market.ClockText();
            if (p.day <= 0 && _market != null) p.day = _market.day;
            posts.Insert(0, p);
            while (posts.Count > 80) posts.RemoveAt(posts.Count - 1);
            OnPost?.Invoke(p);
            OnChanged?.Invoke();
            return p;
        }

        public void MarkRead(NewsPost p) { if (p != null) p.read = true; }

        public void PushWeather(DayWeather w)
        {
            if (w == null) return;
            string body = w.detail + "\n\n" +
                "오늘의 운세: " + w.luckText + " (" + (w.luck > 0 ? "+" : "") + w.luck + ")\n" +
                "번개 지수 " + w.LightningStars + " · 오늘 정전 확률 " +
                w.DailyBlackoutPct.ToString("0.#") + "% (10분마다 " + w.blackoutPct.ToString("0.##") + "%) · 하루 최대 1회\n" +
                "정전이 나면 거래 단말기가 꺼지고, 그 순간 보유 종목 손익이 흔들립니다.";
            Push(new NewsPost
            {
                cat = NewsCat.Weather,
                title = w.title + " · 오늘의 날씨",
                body = body,
                flash = w.lightning >= 2,
                tags = { "날씨", w.shortName, "운세 " + w.luckText }
            });
        }

        public void PushBlackout(BlackoutEvent ev, int lightning, float chance)
        {
            if (ev == null) return;
            string body = ev.day + "일차 " + ev.time + ", 번개로 인한 정전이 발생했습니다.\n\n" +
                ev.summary + "\n\n" +
                "번개 지수 " + (lightning <= 1 ? "★" : lightning == 2 ? "★★" : "★★★") +
                " · 오늘 정전 확률 " + chance.ToString("0.#") + "% · 오늘은 더 이상 발생하지 않습니다";
            Push(new NewsPost
            {
                cat = NewsCat.Alert,
                title = "정전 발생 — 거래 단절",
                body = body,
                flash = true,
                tags = { "속보", "정전", "번개" }
            });
        }

        void OnLegacyNews(NewsItem n)
        {
            if (n == null) return;
            var s = string.IsNullOrEmpty(n.code) ? null : _market.Get(n.code);
            Push(new NewsPost
            {
                cat = NewsCat.Stock,
                title = n.headline,
                body = "시장에서 " + n.headline + " 소식이 전해졌습니다.\n\n" +
                    (s != null
                        ? s.name + "(" + s.code + ") · " + s.sector + " 업종. 단기 수급이 몰릴 수 있습니다."
                        : "시장 전반에 영향을 줄 수 있는 소식입니다."),
                code = n.code,
                stockName = s != null ? s.name : null,
                impact = 0f,
                tags = { "시장", s != null ? s.sector : "전체" }
            });
        }

        // ------------------------------------------------------------------ stock article

        static readonly string[] GoodTemplates =
        {
            "{0}, {1}에 {2} 기대",
            "[단독] {0} {1} 추진… {2} 주목",
            "{0} {1} 확대… {2} 전망",
            "증권가 \"{0} {1} 모멘텀\"… {2} 부각"
        };

        static readonly string[] BadTemplates =
        {
            "{0}, {1} 여파로 {2} 우려",
            "[속보] {0} {1} 발생… {2} 비상",
            "{0} {1} 리스크… {2} 압박",
            "증권가 \"{0} {1} 부담\"… {2} 경고"
        };

        static readonly Dictionary<string, string[]> GoodKeywords = new Dictionary<string, string[]>
        {
            { "HBT", new[] { "반도체 수출 호조", "신형 부품 수주", "공장 증설", "외국인 순매수", "폴더블 부품 공급", "AI 가전 출시", "배당 확대", "목표가 상향" } },
            { "EHS", new[] { "3나노 수율 개선", "HBM 공급 계약", "AI칩 수요 폭증", "설비 투자 확대", "파운드리 가동률 상승", "첨단 패키징 수주", "기술 수출", "어닝 서프라이즈" } },
            { "HNM", new[] { "전기차 신모델", "북미 수주", "자율주행 협력", "판매 호조", "수소차 플랫폼 공개", "로봇 공장 가동", "친환경차 보조금 확대", "유럽 판매 급증" } },
            { "CSE", new[] { "유가 급등", "발전 단가 인상", "태양광 확장", "전력 수요 증가", "원전 정비 완료", "해상풍력 수주", "ESS 프로젝트 수주", "전기요금 인상" } },
            { "DYS", new[] { "대형 선박 수주", "운임 지수 상승", "선박 교체 수요", "수주 잔고 증가", "LNG선 계약", "친환경 선박 기술", "방산함 수주", "실적 전망 상향" } },
            { "MRB", new[] { "임상 3상 성공", "신약 허가", "기술 수출", "글로벌 제약 계약", "항체 신약 발표", "FDA 패스트트랙", "바이오시밀러 승인", "특허 등록" } },
            { "SBF", new[] { "신제품 출시", "급식 계약", "매출 신장", "수출 확대", "간편식 인기", "건강식품 라인업", "유통 계약 체결", "프리미엄 브랜드 론칭" } },
            { "BBE", new[] { "신인 데뷔", "콘서트 매진", "드라마 흥행", "글로벌 투어", "음원 차트 올킬", "팬미팅 성황", "광고 모델 발탁", "해외 진출" } },
            { "ARA", new[] { "5G 가입자 증가", "데이터센터 수주", "통신 요금 인상", "자사주 매입", "AI 통신망 투자", "클라우드 계약", "로밍 매출 증가", "배당 확대" } },
            { "BDL", new[] { "물동량 급증", "자동화 설비 도입", "글로벌 운송 계약", "허브 터미널 확장", "항공 화물 호조", "콜드체인 수주", "전자상거래 물량 증가", "운임 인상" } },
            { "BDS", new[] { "철강 가격 상승", "자동차강판 수주", "감산 효과", "인프라 투자 확대", "친환경 전기로 전환", "특수강 수주", "실적 개선", "중국 감산 수혜" } },
            { "BNB", new[] { "K뷰티 수출 호조", "신제품 대박", "면세점 매출 급증", "중국 리오프닝", "북미 진출 성공", "온라인 매출 폭증", "뷰티 디바이스 출시", "브랜드 인수" } },
            { "DSA", new[] { "AI 반도체 수주", "생성형 AI 계약", "데이터센터 확장", "빅테크 협력", "AI 서비스 상용화", "클라우드 매출 급증", "로보틱스 진출", "기술 특허 확보" } },
            { "GGB", new[] { "금리 인상 수혜", "순이익 증가", "배당 확대", "디지털 전환", "자사주 소각", "대출 성장", "해외 지점 확장", "신용등급 상향" } },
            { "GRC", new[] { "배터리 소재 수주", "원료 가격 안정", "친환경 특수화학", "공장 증설", "전고체 소재 개발", "반도체 소재 공급", "수출 계약", "탄소중립 수혜" } },
            { "HGM", new[] { "드라마 흥행", "광고 매출 증가", "OTT 계약", "콘텐츠 수출", "예능 시청률 상승", "자체 플랫폼 성장", "스포츠 중계권 확보", "지식재산권 수익" } },
            { "NRG", new[] { "신작 흥행", "글로벌 퍼블리싱", "e스포츠 확대", "이용자 급증", "콘솔 게임 출시", "IP 영화화 계약", "스트리밍 서비스", "동접자 최고치" } },
            { "SRT", new[] { "매출 신장", "온라인 확장", "소비 회복", "PB 상품 인기", "점포 효율화", "멤버십 성장", "해외 소싱 확대", "영업이익 개선" } },
            { "TSC", new[] { "대규모 수주", "재건축 호황", "해외 플랜트", "원가 안정", "스마트시티 사업", "신재생 발전소 수주", "주택 분양 호조", "부채비율 개선" } },
            { "WJA", new[] { "위성 발사 계약", "방산 수주", "우주 관광", "엔진 부품 공급", "발사체 재사용 성공", "달 탐사 참여", "항공기 부품 수주", "수출 확대" } }
        };

        static readonly Dictionary<string, string[]> BadKeywords = new Dictionary<string, string[]>
        {
            { "HBT", new[] { "공장 화재", "부품 단가 인하", "노조 파업", "재고 증가", "실적 부진", "경쟁사에 밀려", "품질 불량", "목표가 하향" } },
            { "EHS", new[] { "수율 악화", "품질 불량", "설비 투자 지연", "고객사 이탈", "HBM 공급 차질", "단가 인하 압박", "특허 분쟁", "가동률 하락" } },
            { "HNM", new[] { "대규모 리콜", "부품 수급 차질", "판매 부진", "신차 출시 지연", "배터리 결함", "파업 장기화", "보조금 축소", "리콜 비용 증가" } },
            { "CSE", new[] { "발전소 정지", "환경 규제", "연료비 부담", "요금 인상 차질", "정전 사고", "원자재 급등", "설비 노후", "발전량 감소" } },
            { "DYS", new[] { "수주 취소", "인도 지연", "철강 가격 급등", "안전 사고", "선가 하락", "용접 결함", "파업", "환율 급등" } },
            { "MRB", new[] { "임상 실패", "허가 보류", "특허 분쟁", "부작용 보고", "임상 중단", "경쟁 신약 등장", "자금 조달 차질", "실적 악화" } },
            { "SBF", new[] { "식중독 신고", "원재료 급등", "위생 적발", "물류 차질", "제품 회수", "유통기한 논란", "소비 부진", "가격 인상 여파" } },
            { "BBE", new[] { "소속사 분쟁", "콘서트 취소", "멤버 논란", "광고 계약 해지", "음원 성적 부진", "해외 투어 차질", "컴백 연기", "팬덤 이탈" } },
            { "ARA", new[] { "통신 장애", "요금 인하 압박", "해킹 사고", "가입자 이탈", "설비 투자 부담", "5G 수익성 악화", "규제 강화", "로밍 매출 감소" } },
            { "BDL", new[] { "파업 장기화", "배송 지연", "창고 화재", "유가 급등", "물동량 감소", "항만 적체", "운임 하락", "계약 해지" } },
            { "BDS", new[] { "철광석 가격 급등", "중국 공급 과잉", "노조 파업", "수출 규제", "수요 둔화", "전기로 전환 비용", "설비 고장", "가격 하락" } },
            { "BNB", new[] { "품질 논란", "전 제품 리콜", "가품 유통", "원료 가격 급등", "중국 판매 부진", "광고 모델 논란", "재고 적체", "가격 인하 경쟁" } },
            { "DSA", new[] { "AI 규제 강화", "핵심 인력 이탈", "보안 사고", "GPU 공급 부족", "대형 계약 취소", "서비스 장애", "경쟁 심화", "개발 지연" } },
            { "GGB", new[] { "연체율 상승", "횡령 사고", "대출 규제", "신용등급 하향", "부실 채권 증가", "금리 하락 압박", "평가손실", "소송" } },
            { "GRC", new[] { "환경 사고", "원료 급등", "설비 고장", "수출 규제", "품질 불량", "공장 가동 중단", "계약 지연", "수요 둔화" } },
            { "HGM", new[] { "광고 시장 침체", "제작비 급증", "인기 프로그램 종영", "구독자 이탈", "시청률 하락", "출연진 논란", "중계권료 상승", "적자 확대" } },
            { "NRG", new[] { "확률형 아이템 규제", "서버 장애", "신작 지연", "환불 소송", "이용자 감소", "경쟁작 흥행", "개발 인력 이탈", "매출 부진" } },
            { "SRT", new[] { "소비 침체", "재고 증가", "인건비 상승", "유통 마진 압박", "점포 축소", "온라인 경쟁 심화", "매출 감소", "임대료 상승" } },
            { "TSC", new[] { "안전 사고", "공사 지연", "미분양 증가", "자재비 급등", "수주 취소", "부채 증가", "현장 중단", "분양 부진" } },
            { "WJA", new[] { "발사 실패", "감항 인증 지연", "부품 결함", "예산 삭감", "계약 지연", "기술 결함", "경쟁사 선점", "투자 축소" } }
        };

        void MakeStockArticle()
        {
            if (_market == null || _market.stocks.Count == 0) return;
            var s = _market.stocks[_rng.Next(_market.stocks.Count)];
            var aug = GameManager.I != null ? GameManager.I.augments : null;
            float goodChance = 0.54f + (aug != null ? aug.NewsGoodBonus : 0f);
            float impactMult = aug != null ? aug.NewsImpactMult : 1f;
            bool good = _rng.NextDouble() < goodChance;

            string[] goodPool, badPool;
            GoodKeywords.TryGetValue(s.code, out goodPool);
            BadKeywords.TryGetValue(s.code, out badPool);
            if (goodPool == null || goodPool.Length < 2) return;
            if (badPool == null || badPool.Length < 2) return;

            string k1 = Pick(good ? goodPool : badPool);
            string k2 = Pick(good ? goodPool : badPool);
            int guard = 0;
            while (k2 == k1 && guard++ < 8) k2 = Pick(good ? goodPool : badPool);

            float mag = 1.2f + (float)_rng.NextDouble() * 3.8f;
            if (_rng.NextDouble() < 0.14) mag += 1.5f + (float)_rng.NextDouble() * 2.5f; // 급변동
            mag *= impactMult; // '내부자 단서' 강화: 뉴스 충격 증폭
            if (!good) mag = -mag;

            string[] tmpl = good ? GoodTemplates : BadTemplates;
            string title = string.Format(tmpl[_rng.Next(tmpl.Length)], s.name, k1, k2);

            string body = s.name + "(" + s.code + ") 관련해 '" + k1 + "', '" + k2 + "' 키워드가 겹쳤습니다.\n\n" +
                "이 조합은 " + s.sector + " 업종에서 단기 수급을 크게 흔드는 유형입니다. " +
                "시장 관계자는 \"키워드가 겹치는 날은 호재·악재가 한쪽으로 쏠리기 쉽다\"며 " +
                (good ? "매수 대응" : "리스크 관리") + "를 권했습니다.";

            var p = Push(new NewsPost
            {
                cat = NewsCat.Stock,
                title = title,
                body = body,
                code = s.code,
                stockName = s.name,
                impact = mag,
                flash = Mathf.Abs(mag) >= 6f,
                tags = { k1, k2, s.sector }
            });

            // 실제 주가에 반영 (예상 등락률만큼 30틱에 걸쳐)
            _market.ApplyEvent(s.code, mag, 30);
            p.impact = mag;
        }

        string Pick(string[] arr) => arr[_rng.Next(arr.Length)];

        /// <summary>검증용: 키워드 기사를 즉시 하나 발행한다.</summary>
        public void MakeArticleForTest() { MakeStockArticle(); }

        // ------------------------------------------------------------------ flavor

        class Flavor
        {
            public NewsCat cat;
            public string title;
            public string body;
            public string code;
            public float impact;
            public string tag;
        }

        static readonly Flavor[] Flavors =
        {
            new Flavor { cat = NewsCat.Life, tag = "생활",
                title = "동네 편의점 야간 매출 급증… '집콕 소비' 확산",
                body = "야간 시간대 편의점 매출이 지난달 대비 18% 늘었습니다. 유통업계는 간편식과 음료 수요가 늘어난 것으로 보고 있습니다." },
            new Flavor { cat = NewsCat.Life, tag = "생활",
                title = "배달앱 수수료 인상 논란… 자영업자 반발",
                body = "주요 배달 플랫폼이 수수료를 올리면서 소상공인 단체가 반발하고 있습니다. 당분간 협의가 이어질 전망입니다." },
            new Flavor { cat = NewsCat.Crime, tag = "사건",
                title = "물류창고 야간 침입… 냉동식품 수백 상자 도난",
                body = "경찰이 물류창고 침입 사건을 수사 중입니다. 피해 업체는 복구 비용과 배송 차질을 우려하고 있습니다.",
                code = "SBF", impact = -1.3f },
            new Flavor { cat = NewsCat.Crime, tag = "사건",
                title = "주식 리딩방 사기 일당 검거… 피해 40억",
                body = "허위 종목 정보로 투자금을 가로챈 일당이 검거됐습니다. 금융당국은 '확인되지 않은 정보'에 주의하라고 당부했습니다." },
            new Flavor { cat = NewsCat.Life, tag = "생활",
                title = "전국 미세먼지 '나쁨'… 외출 자제 권고",
                body = "수도권 미세먼지 농도가 나쁨 수준을 보이고 있습니다. 호흡기 질환자는 외출을 줄이도록 권고됐습니다." },
            new Flavor { cat = NewsCat.Crime, tag = "사건",
                title = "공장 야적장 화재… 재산 피해 3억 추정",
                body = "야적장에서 시작된 불이 2시간 만에 진화됐습니다. 인명 피해는 없었지만 일부 라인이 가동을 멈췄습니다.",
                code = "HBT", impact = -1.8f },
            new Flavor { cat = NewsCat.Life, tag = "생활",
                title = "신인 아이돌 데뷔곡, 음원 차트 1위",
                body = "데뷔와 동시에 차트 정상을 차지했습니다. 관련 업계는 하반기 공연 수요까지 늘어날 것으로 내다봤습니다.",
                code = "BBE", impact = 1.5f },
            new Flavor { cat = NewsCat.Crime, tag = "사건",
                title = "물류 허브에서 대형 화물 절도… 피해 수억",
                body = "야간에 컨테이너가 통째로 사라졌습니다. 경찰은 내부 소행 가능성도 열어두고 수사 중입니다.",
                code = "BDL", impact = -1.6f },
            new Flavor { cat = NewsCat.Life, tag = "생활",
                title = "신작 게임 동시접속자 신기록",
                body = "출시 하루 만에 서버가 증설될 정도로 이용자가 몰렸습니다. 게임주 전반에 훈풍이 불고 있습니다.",
                code = "NRG", impact = 2.1f },
            new Flavor { cat = NewsCat.Life, tag = "생활",
                title = "K뷰티, 동남아 면세 매출 두 배",
                body = "여행객이 늘며 색조 화장품 매출이 급증했습니다. 화장품 업종 지수가 동반 상승했습니다.",
                code = "BNB", impact = 1.4f },
            new Flavor { cat = NewsCat.Crime, tag = "사건",
                title = "건설 현장 안전 점검 위반 적발",
                body = "안전 장비 미착용과 무허가 작업이 적발돼 과징금이 부과됐습니다. 일부 현장은 공사가 중단됐습니다.",
                code = "TSC", impact = -1.2f },
            new Flavor { cat = NewsCat.Weather, tag = "날씨",
                title = "이상 기후로 전력 사용량 역대 최대",
                body = "폭염과 한파가 반복되며 전력 수요가 사상 최대치를 기록했습니다. 발전·전력 설비주에 관심이 쏠립니다." }
        };

        void MakeFlavor()
        {
            if (_market == null) return;
            var f = Flavors[_rng.Next(Flavors.Length)];
            var stock = string.IsNullOrEmpty(f.code) ? null : _market.Get(f.code);
            Push(new NewsPost
            {
                cat = f.cat,
                title = f.title,
                body = f.body + (stock != null ? "\n\n관련 종목: " + stock.name + "(" + stock.code + ")" : ""),
                code = f.code,
                stockName = stock != null ? stock.name : null,
                impact = f.impact,
                tags = { f.tag, stock != null ? stock.sector : "사회" }
            });
            if (stock != null && Mathf.Abs(f.impact) > 0.05f) _market.ApplyEvent(stock.code, f.impact, 18);
        }
    }
}
