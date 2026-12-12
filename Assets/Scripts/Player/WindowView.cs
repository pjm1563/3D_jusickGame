using UnityEngine;

namespace StockHouse
{
    /// <summary>창밖 풍경 감상 (분위기용). 시간대에 따라 대사와 안내 문구가 바뀐다.</summary>
    public class WindowView : Interactable
    {
        static readonly string[] Morning =
        {
            "아침 햇살이 좋다. 오늘은 기분 좋은 하루가 될 것 같다.",
            "창밖이 환하다. 장이 열리기 전에 커피 한 잔.",
            "아침 공기가 차갑고 맑다. 오늘의 운세는 어떨까."
        };

        static readonly string[] Day =
        {
            "햇빛이 창가까지 들어온다. 시장도 뜨겁다.",
            "낮의 도시는 늘 바쁘다. 저 빌딩들에서도 차트를 보고 있겠지.",
            "창밖은 맑다. 수익률은 내 손에 달렸다."
        };

        static readonly string[] Evening =
        {
            "해가 진다. 오늘의 손익을 정리할 시간.",
            "노을이 예쁘다. 물려 있는 종목이 있어도 하늘은 무료다.",
            "저녁 바람이 분다. 내일을 위한 준비를 하자."
        };

        static readonly string[] Night =
        {
            "도시의 불빛. 오늘도 누군가는 벌고 누군가는 잃는다.",
            "밤이 깊다. 차트를 닫고 푹 자자.",
            "야경은 공짜. 수익률은 유료다."
        };

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.market == null) return;
            switch (gm.market.Phase)
            {
                case DayPhase.Morning: label = "창밖 · 아침 풍경"; break;
                case DayPhase.Day: label = "창밖 · 한낮 풍경"; break;
                case DayPhase.Evening: label = "창밖 · 노을"; break;
                default: label = "창밖 · 야경"; break;
            }
        }

        public override void Interact()
        {
            if (GameManager.I == null || GameManager.I.market == null) return;
            string[] lines;
            switch (GameManager.I.market.Phase)
            {
                case DayPhase.Morning: lines = Morning; break;
                case DayPhase.Day: lines = Day; break;
                case DayPhase.Evening: lines = Evening; break;
                default: lines = Night; break;
            }
            GameManager.I.Toast(lines[Random.Range(0, lines.Length)]);
        }
    }
}
