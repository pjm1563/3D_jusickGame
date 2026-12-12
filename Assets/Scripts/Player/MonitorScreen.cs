using UnityEngine;

namespace StockHouse
{
    public enum MonitorKind { Market, News, Terminal }

    /// <summary>책상 위 모니터 한 대. 바라보고 E를 누르면 그 화면이 눈앞으로 확대된다.</summary>
    public class MonitorScreen : Interactable
    {
        public MonitorKind kind = MonitorKind.News;
        public Transform screen;

        public override void Interact()
        {
            if (GameManager.I == null) return;
            GameManager.I.OpenMonitor(kind, screen != null ? screen : transform);
        }
    }
}
