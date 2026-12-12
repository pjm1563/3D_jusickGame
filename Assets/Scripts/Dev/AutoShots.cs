using System.Collections;
using System.IO;
using UnityEngine;

namespace StockHouse
{
    /// <summary>
    /// 검증용: PlayerPrefs 의 "autoshot" 플래그가 켜져 있으면 플레이 모드에서
    /// 실제 플레이어 동작(조준 → E 상호작용)으로 모니터를 열고 스크린샷을 남긴다.
    /// </summary>
    public static class AutoShots
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (PlayerPrefs.GetInt("autoshot", 0) != 1) return;
            PlayerPrefs.SetInt("autoshot", 0);
            PlayerPrefs.Save();
            var go = new GameObject("~AutoShots");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Runner>();
        }

        class Runner : MonoBehaviour
        {
            IEnumerator Start()
            {
                yield return new WaitForSeconds(1.0f);
                Shot("play_01_입구");

                var gm = GameManager.I;
                if (gm == null) { Debug.Log("[AutoShots] GameManager NULL"); yield break; }

                var player = gm.player != null ? gm.player : FindObjectOfType<FirstPersonController>();
                var cam = Camera.main;
                if (player == null || cam == null) { Debug.Log("[AutoShots] player/cam NULL"); yield break; }

                // 책상 앞 시점으로 순간이동
                player.transform.position = new Vector3(1.10f, 0.06f, 1.55f);
                player.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                Physics.SyncTransforms();
                yield return new WaitForSeconds(0.4f);

                var desk = GameObject.Find("집/Furniture/Desk");
                var left = FindHit(desk, "MonitorLeft_Hit");
                var main = FindHit(desk, "MonitorMain_Hit");
                var right = FindHit(desk, "MonitorRight_Hit");

                Debug.Log("[AutoShots] player=" + player.transform.position.ToString("F2") +
                    " cam=" + cam.transform.position.ToString("F2"));

                var w = gm.weather != null ? gm.weather.today : null;
                Debug.Log("[AutoShots] monitors left=" + Kind(left) + " main=" + Kind(main) + " right=" + Kind(right) +
                    " | stocks=" + (gm.market != null ? gm.market.stocks.Count : -1) +
                    " day=" + (gm.market != null ? gm.market.day + "/" + gm.market.PhaseName : "-") +
                    " | weather=" + (w != null ? w.title + " luck=" + w.luck + "(" + w.luckText + ") chance=" + w.blackoutPct + "%" : "NULL") +
                    " | posts=" + (gm.feed != null ? gm.feed.posts.Count : -1));

                // 1) 오른쪽 모니터 = 뉴스/기사 (조준 → 실제 상호작용)
                if (gm.feed != null) { gm.feed.MakeArticleForTest(); gm.feed.MakeArticleForTest(); }

                bool ok = Interact(player, cam, right);
                yield return new WaitForSeconds(0.9f);
                Debug.Log("[AutoShots] right open=" + (gm.monitorUI != null && gm.monitorUI.IsOpen) +
                    " blackout=" + gm.IsBlackout);
                Shot("play_05_뉴스");

                // 2) 왼쪽 모니터 = 시세 보드
                gm.CloseAll();
                yield return new WaitForSeconds(0.25f);
                ok = Interact(player, cam, left);
                yield return new WaitForSeconds(0.85f);
                Debug.Log("[AutoShots] left open=" + (gm.monitorUI != null && gm.monitorUI.IsOpen));
                Shot("play_06_시세");

                // 3) 가운데 모니터 = 거래 단말기(확대 연출)
                gm.CloseAll();
                yield return new WaitForSeconds(0.25f);
                ok = Interact(player, cam, main);
                yield return new WaitForSeconds(0.85f);
                Debug.Log("[AutoShots] center trading=" + (gm.trading != null && gm.trading.IsOpen));
                Shot("play_07_거래확대");

                if (gm.trading != null && gm.trading.IsOpen)
                {
                    gm.trading.SelectForTest(2);
                    yield return new WaitForSeconds(0.3f);
                    gm.trading.BuyForTest(3);
                    yield return new WaitForSeconds(0.35f);
                    Shot("play_08_주문");

                    gm.trading.SelectForTest(15);   // 2페이지 종목 선택
                    yield return new WaitForSeconds(0.35f);
                    gm.trading.BuyForTest(1);
                    yield return new WaitForSeconds(0.3f);
                    Shot("play_08b_2페이지");
                }

                gm.CloseAll();
                yield return new WaitForSeconds(0.35f);

                // CloseAll 이 canMove 를 되돌리므로, 연출용 시점은 그 뒤에 잠근다.
                player.canMove = false;

                // 3-b) 실제 모니터 유리에 흐르는 화면(월드 스페이스 UI)
                Pose(player, new Vector3(1.10f, 0.06f, 1.60f), 0f, 14f);
                yield return new WaitForSeconds(1.2f);
                Shot("play_16_모니터_화면");
                LogScreenView(cam, "desk");

                // 3-b-2) 가운데 모니터 접사 (글자/차트가 실제로 보이는지)
                Pose(player, new Vector3(1.10f, 0.06f, 1.92f), 0f, 31f);
                yield return new WaitForSeconds(1.0f);
                Shot("play_16b_모니터_확대");

                var scenery = FindObjectOfType<SceneryBackground>();
                Debug.Log("[AutoShots] monitors screen shot | scenery=" +
                    (scenery != null ? scenery.CurrentKey : "NULL") +
                    " | posts=" + (gm.feed != null ? gm.feed.posts.Count : -1));

                // 3-c) 거실 TV 광고
                Pose(player, new Vector3(-1.05f, 0.06f, -0.95f), -142f, 0f);
                yield return new WaitForSeconds(1.2f);
                Shot("play_17_TV광고");
                LogScreenView(cam, "tv");

                Pose(player, new Vector3(-2.60f, 0.06f, -1.35f), 180f, 0f);
                yield return new WaitForSeconds(1.0f);
                Shot("play_17b_TV확대");
                Debug.Log("[AutoShots] tv ad shot");

                // 4) 정전 연출
                if (gm.weather != null)
                {
                    gm.weather.ForceBlackoutForTest();
                    yield return new WaitForSeconds(0.35f);
                    Shot("play_09_정전");
                    Debug.Log("[AutoShots] blackout=" + gm.IsBlackout + " overlay=" + (gm.hud != null));
                    yield return new WaitForSeconds(0.6f);
                }

                // 5) 운세 이벤트
                if (gm.weather != null)
                {
                    gm.weather.ForceLuckForTest(true);
                    yield return new WaitForSeconds(0.4f);
                    Debug.Log("[AutoShots] luck cash=" + Mathf.RoundToInt(gm.portfolio.cash));
                    gm.weather.ForceLuckForTest(false);
                    yield return new WaitForSeconds(0.3f);
                }

                // 6) 침대 수면 연출 (검은 화면 → 다음 날)
                if (gm.market != null)
                {
                    if (gm.weather != null) gm.weather.ForceEndBlackoutForTest();
                    int beforeDay = gm.market.day;
                    gm.Sleep();
                    yield return new WaitForSeconds(1.1f);
                    Shot("play_10_수면");
                    Debug.Log("[AutoShots] sleeping=" + gm.IsSleeping + " day=" + gm.market.day);
                    yield return new WaitForSeconds(2.4f);
                    Shot("play_11_기상");
                    Debug.Log("[AutoShots] woke day=" + gm.market.day + " (before=" + beforeDay + ") sleeping=" + gm.IsSleeping);
                }

                // 7) 창밖 시간대 연출 (아침 → 낮 → 저녁 → 밤)
                if (gm.market != null && gm.dayNight != null)
                {
                    player.transform.position = new Vector3(0.80f, 0.06f, 1.70f);
                    player.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                    if (player.cam != null) player.cam.localRotation = Quaternion.Euler(2f, 0f, 0f);
                    Physics.SyncTransforms();

                    float[] prog = { 0.02f, 0.40f, 0.74f, 0.96f };
                    string[] names = { "play_12_창밖_아침", "play_13_창밖_낮", "play_14_창밖_저녁", "play_15_창밖_밤" };
                    for (int i = 0; i < prog.Length; i++)
                    {
                        gm.market.SetDayProgressForTest(prog[i]);
                        yield return new WaitForSeconds(1.7f);
                        Shot(names[i]);
                        Debug.Log("[AutoShots] phase=" + gm.market.PhaseName + " " + gm.market.ClockText());
                    }
                }

                Debug.Log("[AutoShots] done");
            }

            /// <summary>플레이어를 대상 쪽으로 조준하고 E 상호작용을 실제 경로로 실행한다.</summary>
            static bool Interact(FirstPersonController p, Camera cam, MonitorScreen target)
            {
                if (target == null) { Debug.Log("[AutoShots] target MISSING"); return false; }

                Vector3 eye = cam.transform.position;
                Vector3 dir = target.transform.position - eye;
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                float pitch = -Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;

                p.canMove = false;
                p.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (p.cam != null) p.cam.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                Physics.SyncTransforms();

                var it = p.GetComponent<PlayerInteractor>();
                if (it == null) it = p.GetComponentInChildren<PlayerInteractor>();
                if (it == null) { Debug.Log("[AutoShots] interactor MISSING"); return false; }
                it.cam = cam.transform;

                var found = it.Probe();
                Debug.Log("[AutoShots] probe " + target.kind + " -> " + (found != null ? found.label : "NONE") +
                    " (expected " + target.label + ")");
                if (found == null) return false;

                found.Interact();
                return true;
            }

            static MonitorScreen FindHit(GameObject desk, string name)
            {
                if (desk == null) return null;
                var t = desk.transform.Find(name);
                return t != null ? t.GetComponent<MonitorScreen>() : null;
            }

            static string Kind(MonitorScreen m) => m == null ? "NULL" : m.kind.ToString();

            /// <summary>연출용 카메라 고정. (canMove=false 이므로 Update 가 시점을 덮어쓰지 않는다)</summary>
            static void Pose(FirstPersonController p, Vector3 pos, float yaw, float pitch)
            {
                p.canMove = false;
                p.transform.position = pos;
                p.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (p.cam != null) p.cam.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                Physics.SyncTransforms();
            }

            static void LogScreenView(Camera cam, string tag)
            {
                var paths = new[]
                {
                    "집/Furniture/Desk/MonitorLeft/Screen",
                    "집/Furniture/Desk/MonitorMain/Screen",
                    "집/Furniture/Desk/MonitorRight/Screen",
                    "집/Furniture/Living/TVScreen"
                };

                foreach (var path in paths)
                {
                    var go = GameObject.Find(path);
                    if (go == null) { Debug.Log("[AutoShots] view " + tag + " " + path + " MISSING"); continue; }
                    var vp = cam.WorldToViewportPoint(go.transform.position);
                    var canvas = go.GetComponentInChildren<Canvas>();
                    Debug.Log("[AutoShots] view " + tag + " " + go.name +
                        " at=" + go.transform.position.ToString("F2") +
                        " vp=" + vp.ToString("F2") +
                        " onScreen=" + (vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f) +
                        " canvas=" + (canvas != null ? (canvas.enabled + "/" + canvas.isActiveAndEnabled) : "NULL"));
                }
            }

            static void Shot(string name)
            {
                string dir = Path.Combine(Application.dataPath, "../_preview");
                Directory.CreateDirectory(dir);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            }
        }
    }
}
