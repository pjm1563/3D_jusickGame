using System.Collections.Generic;
using UnityEngine;

namespace StockHouse
{
    /// <summary>개별 종목 데이터. 가격은 1주당 원(KRW).</summary>
    [System.Serializable]
    public class Stock
    {
        public string code;
        public string name;
        public string sector;
        public string logo;          // Resources/StockPixelUI/logos/... 의 파일명(확장자 제외)

        public float price;
        public float prevClose;
        public float open;
        public float high;
        public float low;

        public float volatility;     // 하루 변동성(표준편차 비율)
        public float drift;          // 하루 추세

        public float fair;           // 공정가치(평균회귀 기준)
        public float trend;          // 종목별 일간 추세(-1.2% ~ +1.6%)

        public float eventDrift;     // 뉴스로 인한 추가 추세
        public int eventTicks;

        public readonly List<float> history = new List<float>(256);

        public float ChangePct => prevClose <= 0.001f ? 0f : (price / prevClose - 1f) * 100f;
        public float DayChangePct => open <= 0.001f ? 0f : (price / open - 1f) * 100f;

        public void RecordHistory()
        {
            history.Add(price);
            if (history.Count > 240) history.RemoveAt(0);
        }
    }

    public class NewsItem
    {
        public string headline;
        public string code;      // null 이면 시장 전체 뉴스
        public Color tone;       // 초록(호재) / 빨강(악재) / 회색(중립)
        public float stamp;      // 게임 내 경과 틱
    }
}
