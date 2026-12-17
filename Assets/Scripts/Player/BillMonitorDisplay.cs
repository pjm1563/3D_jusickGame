using UnityEngine;
using UnityEngine.UI;

namespace StockHouse
{
    /// <summary>
    /// 거실 서쪽 벽(소파 위)에 걸린 "보조 모니터" 화면. 청구서(월세·전기세·식비·카드값·보험료)와
    /// 납부 기한/연체 상태를 항상 보여준다. PC 전원이 꺼지거나 정전이면 함께 꺼진다.
    /// </summary>
    public class BillMonitorDisplay : MonoBehaviour
    {
        public Transform glass;

        const float W = 300f;
        const float H = 180f;

        static readonly Color Bg = UITheme.Hex("#05090F");
        static readonly Color Panel = UITheme.Hex("#0C1A28");
        static readonly Color Line = UITheme.Hex("#173049");
        static readonly Color Amber = UITheme.Hex("#FFC24D");

        static readonly string[] ItemNames = { "월세", "전기세", "식비", "카드값", "보험료" };

        Canvas _canvas;
        Text _clock, _status, _due, _total, _foot, _sig;
        readonly Text[] _val = new Text[5];
        readonly Image[] _rowBg = new Image[5];
        float _refresh;

        void Start()
        {
            Build();
            Refresh();
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null) return;
            if (_canvas != null)
            {
                bool power = gm.Powered;
                if (_canvas.enabled != power) _canvas.enabled = power;
                if (!power) return;
            }

            _refresh -= Time.unscaledDeltaTime;
            if (_refresh <= 0f)
            {
                _refresh = 0.4f;
                Refresh();
            }
            if (_sig != null)
            {
                float a = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.2f));
                _sig.color = new Color(Amber.r, Amber.g, Amber.b, a);
            }
        }

        void Build()
        {
            if (glass == null) glass = transform;
            // 화면은 로컬 -z(방 안쪽)를 향하므로 캔버스도 회전 없이 부착한다(글자 반전 방지).
            _canvas = ScreenKit.WorldCanvas(glass,
                new Vector3(0f, 0f, -0.78f),
                Quaternion.identity, W, H, out var root);

            ScreenKit.Bar(root, 0f, 0f, W, H, Bg);
            ScreenKit.Bar(root, 0f, 0f, W, 22f, Panel);
            ScreenKit.Bar(root, 0f, 22f, W, 1f, Line);
            ScreenKit.Bar(root, 0f, 140f, W, 1f, Line);
            ScreenKit.Bar(root, 0f, 164f, W, 16f, Panel);

            ScreenKit.Txt(root, 8f, 2f, 150f, 18f, "BILLS  &  RENT", 11, Amber, TextAnchor.MiddleLeft, FontStyle.Bold);
            _sig = ScreenKit.Txt(root, 100f, 2f, 70f, 18f, "● LIVE", 8, Amber, TextAnchor.MiddleLeft, FontStyle.Bold);
            _clock = ScreenKit.Txt(root, 176f, 2f, 118f, 18f, "", 8, UITheme.Dim, TextAnchor.MiddleRight);

            _status = ScreenKit.Txt(root, 10f, 26f, 280f, 18f, "", 12, UITheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _due = ScreenKit.Txt(root, 10f, 43f, 280f, 13f, "", 8, UITheme.Dim, TextAnchor.MiddleLeft);

            for (int i = 0; i < 5; i++)
            {
                float y = 58f + i * 16f;
                _rowBg[i] = ScreenKit.Bar(root, "rb" + i, 4f, y - 1f, W - 8f, 15f,
                    i % 2 == 0 ? new Color(1f, 1f, 1f, 0.035f) : new Color(0f, 0f, 0f, 0f));
                ScreenKit.Txt(root, 10f, y, 90f, 14f, ItemNames[i], 9, UITheme.Dim);
                _val[i] = ScreenKit.Txt(root, 130f, y, 160f, 14f, "-", 9, UITheme.Ink, TextAnchor.MiddleRight);
            }

            ScreenKit.Txt(root, 10f, 143f, 80f, 18f, "합계", 10, UITheme.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            _total = ScreenKit.Txt(root, 100f, 141f, 190f, 20f, "-", 14, Amber, TextAnchor.MiddleRight, FontStyle.Bold);
            _foot = ScreenKit.Txt(root, 8f, 165f, 284f, 15f, "", 8, UITheme.Dim);
        }

        void Refresh()
        {
            var gm = GameManager.I;
            if (gm == null || gm.life == null || gm.market == null) return;
            var life = gm.life;
            var m = gm.market;

            _clock.text = m.day + "일차 · " + m.ClockText();
            var b = life.currentBill;

            if (b == null)
            {
                _status.text = "발행된 청구서 없음";
                _status.color = UITheme.Ink;
                _due.text = "다음 청구일: " + life.NextBillDay + "일차 (D-" + Mathf.Max(0, life.NextBillDay - m.day) + ") · 20일마다 청구 · 기한 5일";
                float[] preview =
                {
                    380_000f * life.BillMult, life.CurrentElectricity,
                    190_000f * life.BillMult, 130_000f * life.BillMult, 90_000f * life.BillMult
                };
                float sum = 0f;
                for (int i = 0; i < 5; i++)
                {
                    sum += preview[i];
                    _val[i].text = HUDController.Money(preview[i]);
                    _val[i].color = UITheme.Dim;
                }
                _total.text = "예상 " + HUDController.Money(sum);
                _total.color = UITheme.Dim;
            }
            else
            {
                _val[0].text = HUDController.Money(b.rent);
                _val[1].text = HUDController.Money(b.electricity);
                _val[2].text = HUDController.Money(b.food);
                _val[3].text = HUDController.Money(b.card);
                _val[4].text = HUDController.Money(b.insurance);
                for (int i = 0; i < 5; i++) _val[i].color = UITheme.Ink;

                _total.text = HUDController.Money(b.AmountDue);
                _total.color = b.paid ? UITheme.Up : (b.collectorVisited ? UITheme.Down : Amber);
                int ratePct = Mathf.RoundToInt((b.penaltyRate > 0f ? b.penaltyRate : life.LateRate) * 100f);

                if (b.paid)
                {
                    _status.text = (b.paidLate ? "연체 납부 완료 · " : "납부 완료 · ") + (b.paidDay > 0 ? b.paidDay + "일차" : "");
                    _status.color = b.paidLate ? UITheme.Gold : UITheme.Up;
                    _due.text = "청구일 " + b.issueDay + "일차 · 기한 " + b.dueDay + "일차" +
                        (b.penalty > 0f ? " · 연체료 " + Mathf.RoundToInt(b.penaltyRate * 100f) + "%(" + HUDController.Money(b.penalty) + ")" : "") +
                        " · PC " + b.pcHours.ToString("0.0") + "h";
                }
                else if (b.collectorVisited)
                {
                    _status.text = "체납! 세금 징수원 방문 · 오늘 마감";
                    _status.color = UITheme.Down;
                    _due.text = "연체료 " + ratePct + "%(" + HUDController.Money(b.penalty) + ") 가산 · 오늘 안에 납부하지 않으면 압류(게임 오버)";
                }
                else if (m.day > b.dueDay)
                {
                    _status.text = "연체! 세금 징수원 방문 예정";
                    _status.color = UITheme.Down;
                    _due.text = "청구일 " + b.issueDay + "일차 · 기한 " + b.dueDay + "일차 · 연체료 " + ratePct + "% 가산 예정";
                }
                else
                {
                    int left = b.dueDay - m.day + 1;
                    _status.text = (m.day == b.dueDay ? "납부 기한일! · D-1" : "납부 대기 · D-" + Mathf.Max(0, left));
                    _status.color = m.day == b.dueDay ? UITheme.Down : Amber;
                    _due.text = "청구일 " + b.issueDay + "일차 · 기한 " + b.dueDay +
                        "일차 · 미납 시 다음 날 세금 징수원 방문(연체료 " + ratePct + "%)";
                }
            }

            _foot.text = "PC 사용 " + life.PcHoursThisPeriod.ToString("0.0") + "h · 전기 " +
                HUDController.Money(life.CurrentElectricity) + "  |  E: 스마트폰 청구서";
        }
    }
}
