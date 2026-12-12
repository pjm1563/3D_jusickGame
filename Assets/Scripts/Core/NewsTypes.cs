using System.Collections.Generic;
using UnityEngine;

namespace StockHouse
{
    public enum NewsCat { Stock, Life, Crime, Weather, Alert }

    public enum Sky { Clear, Cloudy, Rain, Storm, Fog, Snow, Heat, Dust }

    /// <summary>하루 안에서의 시간대. 창밖 밝기/조명이 여기에 맞춰 바뀐다.</summary>
    public enum DayPhase { Morning, Day, Evening, Night }

    /// <summary>뉴스/기사 한 건.</summary>
    public class NewsPost
    {
        public int day;
        public string time;          // 게임 시계 "10:24"
        public NewsCat cat;
        public string title;
        public string body;
        public string code;          // 영향 종목 (없으면 null)
        public string stockName;     // 영향 종목 이름
        public float impact;         // 예상 등락률(%)
        public bool flash;           // 속보 여부
        public bool read;

        public readonly List<string> tags = new List<string>();

        public float AbsImpact => Mathf.Abs(impact);

        public string ImpactText
        {
            get
            {
                if (string.IsNullOrEmpty(code) || Mathf.Abs(impact) < 0.05f) return "시장 전반";
                return (impact >= 0f ? "+" : "") + impact.ToString("0.0") + "%";
            }
        }

        public string CatName
        {
            get
            {
                if (cat == NewsCat.Stock) return "주식";
                if (cat == NewsCat.Life) return "생활";
                if (cat == NewsCat.Crime) return "사건";
                if (cat == NewsCat.Weather) return "날씨";
                return "속보";
            }
        }

        public Color CatColor
        {
            get
            {
                if (cat == NewsCat.Stock) return UITheme.Blue;
                if (cat == NewsCat.Life) return UITheme.Gold;
                if (cat == NewsCat.Crime) return UITheme.Down;
                if (cat == NewsCat.Weather) return UITheme.Hex("#8FD3FF");
                return UITheme.Up;
            }
        }
    }

    /// <summary>그날의 날씨. 번개 지수가 높으면 정전 위험이 커진다.</summary>
    public class DayWeather
    {
        public int day;
        public Sky sky;
        public int lightning;        // 0 ~ 3
        public float blackoutPct;    // 게임 시간 10분당 정전 확률(%)
        public string title;         // "뇌우 · 번개 다수"
        public string detail;        // 상세 예보 문장
        public string shortName;     // "뇌우"
        public int luck;             // -2 ~ +2 : 그날의 운세
        public string luckText;      // "행운", "평범", "불운" ...

        public string LightningStars
        {
            get
            {
                if (lightning <= 0) return "-";
                if (lightning == 1) return "★";
                if (lightning == 2) return "★★";
                return "★★★";
            }
        }

        /// <summary>하루(10분 단위 96회 판정) 기준 실제 정전 확률(%).</summary>
        public float DailyBlackoutPct
        {
            get
            {
                if (blackoutPct <= 0f) return 0f;
                return (1f - Mathf.Pow(1f - blackoutPct / 100f, 96f)) * 100f;
            }
        }
    }

    /// <summary>날씨 운세로 발생하는 횡재/불운 이벤트 1회.</summary>
    public class LuckEvent
    {
        public int day;
        public string time;
        public bool good;
        public float amount;         // + 횡재, - 지출
        public string title;
        public string body;
        public string tag;

        public string AmountText
        {
            get { return (amount >= 0f ? "+" : "-") + "₩" + Mathf.RoundToInt(Mathf.Abs(amount)).ToString("N0"); }
        }
    }

    /// <summary>정전 1회 기록.</summary>
    public class BlackoutEvent
    {
        public int day;
        public string time;
        public float damage;         // 보유 종목 손익 변화(원)
        public string summary;
    }
}
