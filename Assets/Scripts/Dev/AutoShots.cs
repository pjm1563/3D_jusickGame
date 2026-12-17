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
                yield return Shot("play_01_입구");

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
                yield return Shot("play_05_뉴스");

                // 2) 왼쪽 모니터 = 시세 보드
                gm.CloseAll();
                yield return new WaitForSeconds(0.25f);
                ok = Interact(player, cam, left);
                yield return new WaitForSeconds(0.85f);
                Debug.Log("[AutoShots] left open=" + (gm.monitorUI != null && gm.monitorUI.IsOpen));
                yield return Shot("play_06_시세");

                // 3) 가운데 모니터 = 거래 단말기(확대 연출)
                gm.CloseAll();
                yield return new WaitForSeconds(0.25f);
                ok = Interact(player, cam, main);
                yield return new WaitForSeconds(0.85f);
                Debug.Log("[AutoShots] center trading=" + (gm.trading != null && gm.trading.IsOpen));
                yield return Shot("play_07_거래확대");

                if (gm.trading != null && gm.trading.IsOpen)
                {
                    gm.trading.SelectForTest(2);
                    yield return new WaitForSeconds(0.3f);
                    gm.trading.BuyForTest(3);
                    yield return new WaitForSeconds(0.35f);
                    yield return Shot("play_08_주문");

                    gm.trading.SelectForTest(15);   // 2페이지 종목 선택
                    yield return new WaitForSeconds(0.35f);
                    gm.trading.BuyForTest(1);
                    yield return new WaitForSeconds(0.3f);
                    yield return Shot("play_08b_2페이지");
                }

                gm.CloseAll();
                yield return new WaitForSeconds(0.35f);

                // CloseAll 이 canMove 를 되돌리므로, 연출용 시점은 그 뒤에 잠근다.
                player.canMove = false;

                // 3-b) 실제 모니터 유리에 흐르는 화면(월드 스페이스 UI)
                Pose(player, new Vector3(1.10f, 0.06f, 1.60f), 0f, 14f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot("play_16_모니터_화면");
                LogScreenView(cam, "desk");

                // 3-b-2) 가운데 모니터 접사 (글자/차트가 실제로 보이는지)
                Pose(player, new Vector3(1.10f, 0.06f, 1.92f), 0f, 31f);
                yield return new WaitForSeconds(1.0f);
                yield return Shot("play_16b_모니터_확대");

                var scenery = FindObjectOfType<SceneryBackground>();
                Debug.Log("[AutoShots] monitors screen shot | scenery=" +
                    (scenery != null ? scenery.CurrentKey : "NULL") +
                    " | posts=" + (gm.feed != null ? gm.feed.posts.Count : -1));

                // 3-c) 거실 TV 광고
                Pose(player, new Vector3(-1.05f, 0.06f, -0.95f), -142f, 0f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot("play_17_TV광고");
                LogScreenView(cam, "tv");

                Pose(player, new Vector3(-2.60f, 0.06f, -1.35f), 180f, 0f);
                yield return new WaitForSeconds(1.0f);
                yield return Shot("play_17b_TV확대");
                Debug.Log("[AutoShots] tv ad shot");

                // 4) 정전 연출
                if (gm.weather != null)
                {
                    gm.weather.ForceBlackoutForTest();
                    yield return new WaitForSeconds(0.35f);
                    yield return Shot("play_09_정전");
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
                    if (gm.life != null) gm.life.SetHungerForTest(100f);
                    int beforeDay = gm.market.day;
                    gm.Sleep();
                    yield return new WaitForSeconds(1.1f);
                    yield return Shot("play_10_수면");
                    Debug.Log("[AutoShots] sleeping=" + gm.IsSleeping + " day=" + gm.market.day);
                    yield return new WaitForSeconds(2.4f);
                    yield return Shot("play_11_기상");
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
                        yield return Shot(names[i]);
                        Debug.Log("[AutoShots] phase=" + gm.market.PhaseName + " " + gm.market.ClockText());
                    }
                }

                // 8) 생활/메타 시스템 검증 (PC 전원 · 스마트폰 · 청구서 · 도박 · 강화 전화 · 게임오버)
                yield return VerifyLifeSystems(gm, player);

                Debug.Log("[AutoShots] done");
            }

            IEnumerator VerifyLifeSystems(GameManager gm, FirstPersonController player)
            {
                if (gm.life == null || gm.phoneUI == null || gm.augmentCallUI == null || gm.gambling == null)
                {
                    Debug.Log("[Verify] systems MISSING");
                    yield break;
                }
                if (gm.weather != null) gm.weather.suppressed = true;   // 테스트 중 자연 정전/운세 정지
                // 날짜가 넘어가면 식사 여부/청구서가 초기화되므로 시계를 오전으로 되돌려 둔다
                if (gm.market != null) gm.market.SetDayProgressForTest(0.22f);
                yield return new WaitForSeconds(0.15f);
                gm.life.SetHungerForTest(100f);

                var cam = Camera.main;
                var spare = GameObject.Find("SpareBillMonitor");
                var phone = GameObject.Find("PhoneProp");
                var tower = GameObject.Find("PCTower");
                Debug.Log("[Verify] props spare=" + (spare != null) + " phone=" + (phone != null) +
                    " tower=" + (tower != null) + " pcPower=" + (tower != null && tower.GetComponent<PCPower>() != null) +
                    " spareInteractable=" + (spare != null && spare.GetComponentInChildren<BillMonitorHit>() != null) +
                    " phoneInteractable=" + (phone != null && phone.GetComponent<PhoneProp>() != null) +
                    " spareCanvas=" + (spare != null && spare.GetComponentInChildren<Canvas>() != null));

                // 8-0) 보조 모니터(거실 서쪽 벽 · 소파 위 청구서 화면) 시점 · 상호작용 확인
                //     (커피 테이블을 밟지 않도록 테이블 남쪽 바닥에서 대각선으로 바라본다)
                Pose(player, new Vector3(-1.75f, 0.06f, -1.30f), -65f, -1.2f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot("play_19_보조모니터");
                var spareHit = Probe(player, cam);
                Debug.Log("[Verify] spare probe=" + (spareHit != null ? spareHit.label : "NONE"));
                if (spareHit != null)
                {
                    spareHit.Interact();
                    yield return new WaitForSeconds(0.15f);
                    Debug.Log("[Verify] spare interact phoneOpen=" + gm.phoneUI.IsOpen + " app=" + gm.phoneUI.CurrentApp);
                    gm.CloseAll();
                    yield return new WaitForSeconds(0.1f);
                }

                // 8-0b) PC 본체 · 스마트폰 소품 상호작용 프롬프트(시점 확인)
                var towerHit = AimProbe(player, cam, new Vector3(2.30f, 0.06f, 1.50f), new Vector3(2.32f, 0.32f, 2.72f));
                yield return new WaitForSeconds(0.2f);
                yield return Shot("play_19b_PC본체");
                var phoneHit = AimProbe(player, cam, new Vector3(1.86f, 0.06f, 1.82f), new Vector3(1.86f, 0.782f, 2.28f));
                Debug.Log("[Verify] prompts tower=" + (towerHit != null ? towerHit.label : "NONE") +
                    " phone=" + (phoneHit != null ? phoneHit.label : "NONE"));

                // 8-1) 스마트폰 홈 + 배달 주문 (하루 1회 제한 확인)
                gm.OpenPhone(0);
                yield return new WaitForSeconds(0.55f);
                float cash0 = gm.portfolio.cash;
                bool ate = gm.life.OrderDelivery();
                bool ateAgain = gm.life.OrderDelivery();
                yield return new WaitForSeconds(0.35f);
                yield return Shot("play_20_폰홈_배달");
                Debug.Log("[Verify] phone home open=" + gm.phoneUI.IsOpen + " order=" + ate + " secondOrder=" + ateAgain +
                    " ateToday=" + gm.life.ateToday + " hunger=" + Mathf.RoundToInt(gm.life.hunger) +
                    " cost=" + Mathf.RoundToInt(cash0 - gm.portfolio.cash) +
                    " canMove=" + player.canMove);

                // 8-2) 청구서: 발행 → 상세 → 납부
                gm.OpenPhone(1);
                yield return new WaitForSeconds(0.5f);
                gm.life.IssueBillForTest();
                yield return new WaitForSeconds(0.45f);
                yield return Shot("play_21_청구서_발행");
                var bill = gm.life.currentBill;
                float billTotal = bill != null ? bill.Total : 0f;
                Debug.Log("[Verify] bill issued=" + (bill != null) + " total=" + Mathf.RoundToInt(billTotal) +
                    " due=" + (bill != null ? bill.dueDay : -1) + " rent=" + (bill != null ? Mathf.RoundToInt(bill.rent) : 0) +
                    " elec=" + (bill != null ? Mathf.RoundToInt(bill.electricity) : 0) +
                    " pcHours=" + gm.life.PcHoursThisPeriod.ToString("0.0"));
                float cash1 = gm.portfolio.cash;
                bool paid = gm.life.PayCurrentBill();
                yield return new WaitForSeconds(0.45f);
                yield return Shot("play_22_청구서_납부");
                Debug.Log("[Verify] bill paid=" + paid + " delta=" + Mathf.RoundToInt(cash1 - gm.portfolio.cash) +
                    " unpaid=" + (gm.life.UnpaidBill != null));

                // 8-3) 도박: 운명의 동전
                gm.OpenPhone(2);
                gm.phoneUI.BetForTest = 100_000f;
                yield return new WaitForSeconds(0.5f);
                float cashG = gm.portfolio.cash;
                gm.phoneUI.FlipForTest(0);
                yield return new WaitForSeconds(0.5f);
                yield return Shot("play_23_도박_동전");
                yield return new WaitForSeconds(1.3f);
                yield return Shot("play_24_도박_결과");
                Debug.Log("[Verify] gamble plays=" + gm.gambling.TotalPlays + " wins=" + gm.gambling.wins +
                    " losses=" + gm.gambling.losses + " net=" + Mathf.RoundToInt(gm.gambling.net) +
                    " cashDelta=" + Mathf.RoundToInt(gm.portfolio.cash - cashG) +
                    " payout=" + gm.gambling.Payout.ToString("0.00"));

                // 8-4) 강화 탭
                gm.OpenPhone(3);
                yield return new WaitForSeconds(0.5f);
                yield return Shot("play_25_강화_탭");

                // 8-4b) GTA식 전화 앱: 연락처 목록 → 국세청 상담 연결 → 통화 → 문자함
                gm.OpenPhone(4);
                yield return new WaitForSeconds(0.5f);
                yield return Shot("play_25b_전화목록");
                gm.phoneUI.CallContactForTest(PhoneService.C_Tax);
                yield return new WaitForSeconds(0.55f);
                Debug.Log("[Verify] call connecting connected=" + gm.phoneUI.CallConnectedForTest);
                yield return new WaitForSeconds(1.0f);
                yield return Shot("play_25c_전화통화");
                Debug.Log("[Verify] call app connected=" + gm.phoneUI.CallConnectedForTest +
                    " hasAction=" + gm.phoneUI.CallHasActionForTest +
                    " text=" + (gm.phoneUI.CallTextForTest ?? "").Replace("\n", " / "));
                gm.phoneUI.EndCallForTest();
                yield return new WaitForSeconds(0.2f);
                gm.phoneUI.OpenAppForTest(4);          // 문자함
                yield return new WaitForSeconds(0.45f);
                yield return Shot("play_25d_문자함");
                Debug.Log("[Verify] messages unread=" + gm.phone.UnreadCount + " total=" + gm.phone.messages.Count +
                    " latest=" + (gm.phone.messages.Count > 0 ? gm.phone.messages[0].sender + ": " + gm.phone.messages[0].body.Replace("\n", " / ") : "NONE"));

                gm.CloseAll();
                yield return new WaitForSeconds(0.35f);
                Debug.Log("[Verify] closeAll -> isUIOpen=" + gm.IsUIOpen + " canMove=" + player.canMove +
                    " cursorLock=" + Cursor.lockState);

                // 8-5) PC 전원 끄기 → 모니터/거래 차단
                gm.life.TogglePc();
                yield return new WaitForSeconds(0.6f);
                var mainScreen = GameObject.Find("집/Furniture/Desk/MonitorMain/Screen");
                var monCanvas = mainScreen != null ? mainScreen.GetComponentInChildren<Canvas>() : null;
                var spareCanvas = spare != null ? spare.GetComponentInChildren<Canvas>() : null;
                bool tradeBlocked = false;
                gm.OpenTrading();
                tradeBlocked = !gm.trading.IsOpen;
                Debug.Log("[Verify] pcOff pcOn=" + gm.life.PcOn + " powered=" + gm.Powered +
                    " monitorCanvas=" + (monCanvas != null ? monCanvas.enabled.ToString() : "NULL") +
                    " spareCanvas=" + (spareCanvas != null ? spareCanvas.enabled.ToString() : "NULL") +
                    " tradingBlocked=" + tradeBlocked);
                yield return Shot("play_26_PC꺼짐");
                gm.life.TogglePc();
                yield return new WaitForSeconds(0.5f);
                Debug.Log("[Verify] pcOn pcOn=" + gm.life.PcOn + " powered=" + gm.Powered +
                    " monitorCanvas=" + (monCanvas != null ? monCanvas.enabled.ToString() : "NULL"));

                // 8-6) 강화 전화(특이한 연출): 수신 → 슬롯 스캔 → 선택 → 장착
                gm.augments.ForceCallForTest(10);
                yield return new WaitForSeconds(0.8f);
                yield return Shot("play_27_전화수신");
                Debug.Log("[Verify] call ringing open=" + gm.augmentCallUI.IsOpen + " phase=" + gm.augmentCallUI.PhaseName +
                    " modal=" + gm.IsModalOpen + " canMove=" + player.canMove);
                gm.augmentCallUI.AnswerForTest();
                yield return new WaitForSeconds(0.7f);
                yield return Shot("play_28_강화_스캔중");
                yield return new WaitForSeconds(2.2f);
                yield return Shot("play_29_강화_선택");
                Debug.Log("[Verify] call ready phase=" + gm.augmentCallUI.PhaseName);
                gm.augmentCallUI.PickForTest(0);
                yield return new WaitForSeconds(0.95f);
                yield return Shot("play_30_강화_장착");
                Debug.Log("[Verify] call picked phase=" + gm.augmentCallUI.PhaseName + " equipped=" + gm.augments.equipped.Count +
                    " maxSlots=" + gm.augments.MaxSlots + " feeMult=" + gm.portfolio.feeMult.ToString("0.00"));
                yield return new WaitForSeconds(1.9f);
                Debug.Log("[Verify] call closed open=" + gm.augmentCallUI.IsOpen + " modal=" + gm.IsModalOpen +
                    " canMove=" + player.canMove + " cursorLock=" + Cursor.lockState);

                // 8-7) 강화 슬롯 가득 찬 상태에서 교체 흐름
                int guardFill = 0;
                while (gm.augments.equipped.Count < gm.augments.MaxSlots && guardFill++ < 8)
                    gm.augments.GrantForTest("luck");
                gm.augmentCallUI.BeginCall(20, gm.augments);
                gm.augmentCallUI.AnswerForTest();
                yield return new WaitForSeconds(2.9f);
                gm.augmentCallUI.PickForTest(0);
                yield return new WaitForSeconds(0.85f);
                yield return Shot("play_31_강화_교체");
                Debug.Log("[Verify] call replace phase=" + gm.augmentCallUI.PhaseName + " replacing=" + gm.augmentCallUI.IsReplacing +
                    " equipped=" + gm.augments.equipped.Count);
                if (gm.augmentCallUI.IsReplacing) gm.augmentCallUI.ReplaceForTest(0);
                yield return new WaitForSeconds(0.5f);
                Debug.Log("[Verify] call replaced phase=" + gm.augmentCallUI.PhaseName + " equipped=" + gm.augments.equipped.Count);
                yield return new WaitForSeconds(1.6f);
                Debug.Log("[Verify] call done open=" + gm.augmentCallUI.IsOpen + " canMove=" + player.canMove);

                // 8-7b) 거주지 단계 상승 (자산 6,000,000 돌파 → Lv.2 신축 투룸)
                gm.portfolio.AddCash(2_500_000f);
                Pose(player, new Vector3(1.10f, 0.06f, 1.60f), 0f, 14f);
                yield return new WaitForSeconds(0.75f);
                yield return Shot("play_33_이사");
                Debug.Log("[Verify] stage=" + gm.life.StageIndex + " name=" + gm.life.StageName +
                    " divRate=" + gm.life.DividendRate.ToString("0.0000") + " billMult=" + gm.life.BillMult.ToString("0.00") +
                    " delivery=" + Mathf.RoundToInt(gm.life.DeliveryCost) + " hospital=" + Mathf.RoundToInt(gm.life.HospitalCost));

                // 8-7c) 배고픔 0 → 기절 + 병원비 (페이드 연출)
                float cashF = gm.portfolio.cash;
                gm.life.SetHungerForTest(0f);
                yield return new WaitForSeconds(1.1f);
                yield return Shot("play_34_기절병원");
                Debug.Log("[Verify] faint fainting=" + gm.life.IsFainting + " hunger=" + Mathf.RoundToInt(gm.life.hunger) +
                    " cashDelta=" + Mathf.RoundToInt(gm.portfolio.cash - cashF) + " canMove=" + player.canMove +
                    " hospital=" + Mathf.RoundToInt(gm.life.HospitalCost));
                yield return new WaitForSeconds(2.9f);
                Debug.Log("[Verify] faintDone fainting=" + gm.life.IsFainting + " hunger=" + Mathf.RoundToInt(gm.life.hunger) +
                    " canMove=" + player.canMove + " ateToday=" + gm.life.ateToday);

                // 8-8) 실제 20일 주기 청구서 → 기한 초과 시 세금 징수원 방문(5% → 8% 가산) → 미납 시 압류(게임 오버)
                if (gm.weather != null) gm.weather.suppressed = false;
                gm.market.day = 40;
                gm.life.TriggerDayStartForTest();
                var b40 = gm.life.currentBill;
                Debug.Log("[Verify] tax d40 issue=" + (b40 != null && !b40.paid ? (b40.issueDay + "->" + b40.dueDay) : "NULL") +
                    " total=" + (b40 != null ? Mathf.RoundToInt(b40.Total) : 0) + " nextBillDay=" + gm.life.NextBillDay);
                float cash40 = gm.portfolio.cash;
                gm.market.day = 46;
                gm.life.TriggerDayStartForTest();
                yield return new WaitForSeconds(0.2f);
                yield return Shot("play_35_징수원_강제징수");
                Debug.Log("[Verify] tax d46 paid=" + (b40 != null && b40.paid) + " paidLate=" + (b40 != null && b40.paidLate) +
                    " rate=" + (b40 != null ? b40.penaltyRate.ToString("0.00") : "-") +
                    " penalty=" + (b40 != null ? Mathf.RoundToInt(b40.penalty) : 0) +
                    " cashDelta=" + Mathf.RoundToInt(gm.portfolio.cash - cash40) +
                    " lateCount=" + gm.life.lateCount + " nextRate=" + gm.life.LateRate.ToString("0.00") +
                    " outside=" + gm.life.CollectorOutside);

                gm.market.day = 60;
                gm.life.TriggerDayStartForTest();
                var b60 = gm.life.currentBill;
                Debug.Log("[Verify] tax d60 issue=" + (b60 != null && !b60.paid ? (b60.issueDay + "->" + b60.dueDay) : "NULL") +
                    " total=" + (b60 != null ? Mathf.RoundToInt(b60.Total) : 0) + " nextBillDay=" + gm.life.NextBillDay);

                // 현금을 10만원만 남겨 징수원이 가산금까지 징수하지 못하는 체납 상태를 만든다
                gm.portfolio.AddCash(-(gm.portfolio.cash - 100_000f));
                gm.market.day = 66;
                gm.life.TriggerDayStartForTest();
                yield return new WaitForSeconds(0.35f);
                Pose(player, new Vector3(1.15f, 0.06f, -0.45f), 138f, 2f);
                yield return new WaitForSeconds(0.2f);
                yield return Shot("play_36_세금징수원");
                Debug.Log("[Verify] tax d66 visit collectorVisited=" + (b60 != null && b60.collectorVisited) +
                    " rate=" + (b60 != null ? b60.penaltyRate.ToString("0.00") : "-") +
                    " penalty=" + (b60 != null ? Mathf.RoundToInt(b60.penalty) : 0) +
                    " amountDue=" + (b60 != null ? Mathf.RoundToInt(b60.AmountDue) : 0) +
                    " lateCount=" + gm.life.lateCount + " outside=" + gm.life.CollectorOutside +
                    " cash=" + Mathf.RoundToInt(gm.portfolio.cash) +
                    " collectorObj=" + (GameObject.Find("TaxCollector") != null && GameObject.Find("TaxCollector").activeSelf));

                // 마지막 기한(67일차)에도 미납 → 압류 = 게임 오버
                gm.market.day = 67;
                gm.life.TriggerDayStartForTest();
                yield return new WaitForSeconds(0.5f);
                yield return Shot("play_37_게임오버");
                Debug.Log("[Verify] gameOver=" + gm.IsGameOver + " reason=" + (gm.GameOverReason ?? "").Replace("\n", " ") +
                    " canMove=" + player.canMove + " marketPaused=" + gm.market.paused + " day=" + gm.market.day);
            }

            /// <summary>현재 시점/카메라에서 상호작용 대상을 레이캐스트로 찾는다.</summary>
            static Interactable Probe(FirstPersonController p, Camera cam)
            {
                var it = p.GetComponent<PlayerInteractor>();
                if (it == null) it = p.GetComponentInChildren<PlayerInteractor>();
                if (it == null) return null;
                if (cam != null) it.cam = cam.transform;
                return it.Probe();
            }

            /// <summary>지정 위치에 서서 대상을 바라보게 자세를 잡고 상호작용 대상을 찾는다.</summary>
            static Interactable AimProbe(FirstPersonController p, Camera cam, Vector3 standPos, Vector3 target)
            {
                p.canMove = false;
                p.transform.position = standPos;
                Vector3 eye = standPos + new Vector3(0f, 1.68f, 0f);
                Vector3 dir = target - eye;
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                float pitch = -Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;
                p.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (p.cam != null) p.cam.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                Physics.SyncTransforms();
                return Probe(p, cam);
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

            /// <summary>
            /// 현재 프레임의 화면을 즉시 캡처해 저장한다. (CaptureScreenshot 은 프레임 끝에 저장되어
            /// 다음 상태가 찍히는 문제가 있어 CaptureScreenshotAsTexture 로 동기 캡처한다.)
            /// </summary>
            static IEnumerator Shot(string name)
            {
                yield return new WaitForEndOfFrame();
                string dir = Path.Combine(Application.dataPath, "../_preview");
                Directory.CreateDirectory(dir);
                Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
                if (tex == null) { Debug.LogWarning("[AutoShots] shot failed " + name); yield break; }
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
                Object.Destroy(tex);
            }
        }
    }
}
