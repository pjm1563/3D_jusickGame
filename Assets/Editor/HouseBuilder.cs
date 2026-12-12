using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using StockHouse;

/// <summary>
/// 집 안(원룸) 맵 + 플레이어 + 게임 오브젝트를 코드로 생성해 씬으로 저장한다.
/// 메뉴: Tools/주식게임/씬 다시 생성
/// </summary>
public static class HouseBuilder
{
    const float W = 8.0f;     // 방 폭 (x)
    const float D = 6.0f;     // 방 깊이 (z)
    const float H = 2.80f;    // 천장 높이

    static Transform _structure, _furniture, _props, _lights, _outside;

    [MenuItem("Tools/주식게임/씬 다시 생성", false, 0)]
    public static void BuildFromMenu()
    {
        Build();
    }

    public static void Build()
    {
        var log = new System.Text.StringBuilder();
        try
        {
            log.AppendLine("== HouseBuilder " + System.DateTime.Now + " ==");
            ConfigureAssets();
            BuildScene(log);
            log.AppendLine("OK");
        }
        catch (System.Exception e)
        {
            log.AppendLine("FAILED: " + e);
            Debug.LogException(e);
        }
        File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), "BUILD_LOG.txt"), log.ToString());
        Debug.Log("[HouseBuilder] 완료\n" + log);
    }

    // ==================================================================== assets

    static void ConfigureAssets()
    {
        EnsureFolder("Assets/Materials");
        EnsureFolder("Assets/Scenes");

        string[] ui = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/StockPixelUI" });
        foreach (var guid in ui)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 2048;
            imp.isReadable = true;
            string n = Path.GetFileNameWithoutExtension(path);
            if (n.StartsWith("panel")) imp.spriteBorder = new Vector4(6, 6, 6, 6);
            else if (n.StartsWith("btn")) imp.spriteBorder = new Vector4(4, 4, 4, 4);
            else imp.spriteBorder = Vector4.zero;
            imp.SaveAndReimport();
        }

        // 야경 배경은 UI가 아니라 3D 평면에 쓰이므로 Default로 되돌린다.
        var bgPath = "Assets/Resources/StockPixelUI/bg/bg_night_city_480x270.png";
        var bgImp = AssetImporter.GetAtPath(bgPath) as TextureImporter;
        if (bgImp != null)
        {
            bgImp.textureType = TextureImporterType.Default;
            bgImp.filterMode = FilterMode.Point;
            bgImp.mipmapEnabled = false;
            bgImp.textureCompression = TextureImporterCompression.Uncompressed;
            bgImp.isReadable = true;
            bgImp.SaveAndReimport();
        }
    }

    static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }

    static Material Mat(string name, Color color, float smooth = 0.2f, float metallic = 0f, Color? emissive = null)
    {
        string path = "Assets/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = color;
        m.SetFloat("_Glossiness", smooth);
        m.SetFloat("_Metallic", metallic);
        if (emissive.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emissive.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material BackdropMat()
    {
        string path = "Assets/Materials/CityBackdrop.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Unlit/Texture"));
            AssetDatabase.CreateAsset(m, path);
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/StockPixelUI/bg/bg_night_city_480x270.png");
        if (tex != null) m.mainTexture = tex;
        m.mainTextureScale = new Vector2(2f, 2f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ==================================================================== scene

    static void BuildScene(System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var root = new GameObject("집");
        _structure = Child(root, "Structure");
        _furniture = Child(root, "Furniture");
        _props = Child(root, "Props");
        _lights = Child(root, "Lights");
        _outside = Child(root, "Outside");

        // ---------------- 머티리얼
        var mFloor = Mat("Floor_Wood", new Color(0.34f, 0.22f, 0.13f), 0.32f);
        var mWall = Mat("Wall_Paint", new Color(0.80f, 0.78f, 0.73f), 0.06f);
        var mCeil = Mat("Ceiling", new Color(0.86f, 0.86f, 0.85f), 0.02f);
        var mDesk = Mat("Desk_Wood", new Color(0.25f, 0.17f, 0.11f), 0.34f);
        var mWoodLight = Mat("Wood_Light", new Color(0.46f, 0.34f, 0.22f), 0.28f);
        var mBlack = Mat("Black_Plastic", new Color(0.055f, 0.06f, 0.07f), 0.55f);
        var mMetal = Mat("Metal", new Color(0.52f, 0.54f, 0.58f), 0.62f, 0.8f);
        var mScreenBlue = Mat("Screen_Blue", new Color(0.02f, 0.05f, 0.08f), 0.9f, 0f,
            new Color(0.18f, 0.55f, 0.95f) * 1.35f);
        var mScreenWarm = Mat("Screen_Warm", new Color(0.05f, 0.05f, 0.06f), 0.9f, 0f,
            new Color(0.95f, 0.62f, 0.30f) * 1.1f);
        var mScreenOff = Mat("Screen_Off", new Color(0.02f, 0.03f, 0.04f), 0.85f, 0.1f);
        var mSofa = Mat("Fabric_Sofa", new Color(0.17f, 0.19f, 0.23f), 0.04f);
        var mCushion = Mat("Fabric_Cushion", new Color(0.24f, 0.27f, 0.32f), 0.04f);
        var mSheet = Mat("Bed_Sheet", new Color(0.84f, 0.85f, 0.87f), 0.05f);
        var mDuvet = Mat("Bed_Duvet", new Color(0.28f, 0.34f, 0.44f), 0.04f);
        var mRug = Mat("Rug", new Color(0.33f, 0.13f, 0.13f), 0.03f);
        var mPlant = Mat("Plant_Green", new Color(0.14f, 0.33f, 0.16f), 0.12f);
        var mPot = Mat("Pot_Terracotta", new Color(0.46f, 0.25f, 0.17f), 0.1f);
        var mFridge = Mat("Fridge_White", new Color(0.78f, 0.80f, 0.82f), 0.55f, 0.2f);
        var mCounter = Mat("Counter_Stone", new Color(0.20f, 0.21f, 0.23f), 0.7f);
        var mLampWarm = Mat("Lamp_Warm", new Color(1f, 0.9f, 0.75f), 0.3f, 0f, new Color(1f, 0.78f, 0.48f) * 1.4f);
        var mDoor = Mat("Door_Wood", new Color(0.30f, 0.21f, 0.15f), 0.3f);
        var mTrim = Mat("Trim_White", new Color(0.88f, 0.88f, 0.86f), 0.25f);
        var mPaper = Mat("Paper", new Color(0.88f, 0.86f, 0.80f), 0.05f);
        var mAccent = Mat("Accent_Orange", new Color(0.85f, 0.42f, 0.16f), 0.3f);

        // ---------------- 구조
        Box(_structure, "Floor", new Vector3(0, -0.05f, 0), new Vector3(W + 0.4f, 0.1f, D + 0.4f), mFloor);
        Box(_structure, "Ceiling", new Vector3(0, H + 0.05f, 0), new Vector3(W + 0.4f, 0.1f, D + 0.4f), mCeil);

        float hw = W / 2f, hd = D / 2f, t = 0.12f;
        Box(_structure, "Wall_South", new Vector3(0, H / 2f, -hd - t / 2f), new Vector3(W + 0.4f, H, t), mWall);
        Box(_structure, "Wall_East", new Vector3(hw + t / 2f, H / 2f, 0), new Vector3(t, H, D), mWall);
        Box(_structure, "Wall_West", new Vector3(-hw - t / 2f, H / 2f, 0), new Vector3(t, H, D), mWall);

        // 창문이 있는 북쪽 벽 (창: x -1.0 ~ 2.6, y 0.95 ~ 2.15)
        float winL = -1.0f, winR = 2.6f, sill = 0.95f, head = 2.15f;
        float zN = hd + t / 2f;
        Box(_structure, "Wall_N_Left", new Vector3((-hw + winL) / 2f, H / 2f, zN),
            new Vector3(winL + hw, H, t), mWall);
        Box(_structure, "Wall_N_Right", new Vector3((winR + hw) / 2f, H / 2f, zN),
            new Vector3(hw - winR, H, t), mWall);
        Box(_structure, "Wall_N_Sill", new Vector3((winL + winR) / 2f, sill / 2f, zN),
            new Vector3(winR - winL, sill, t), mWall);
        Box(_structure, "Wall_N_Header", new Vector3((winL + winR) / 2f, (head + H) / 2f, zN),
            new Vector3(winR - winL, H - head, t), mWall);

        // 창틀
        float zf = hd - 0.02f;
        Box(_structure, "WinFrame_L", new Vector3(winL, (sill + head) / 2f, zf), new Vector3(0.07f, head - sill, 0.10f), mTrim);
        Box(_structure, "WinFrame_R", new Vector3(winR, (sill + head) / 2f, zf), new Vector3(0.07f, head - sill, 0.10f), mTrim);
        Box(_structure, "WinFrame_T", new Vector3((winL + winR) / 2f, head, zf), new Vector3(winR - winL, 0.07f, 0.10f), mTrim);
        Box(_structure, "WinFrame_B", new Vector3((winL + winR) / 2f, sill, zf), new Vector3(winR - winL, 0.07f, 0.10f), mTrim);
        Box(_structure, "WinMullion", new Vector3((winL + winR) / 2f, (sill + head) / 2f, zf), new Vector3(0.05f, head - sill, 0.07f), mTrim);
        Box(_structure, "WinSill", new Vector3((winL + winR) / 2f, sill, hd - 0.12f), new Vector3(winR - winL + 0.2f, 0.05f, 0.28f), mTrim);

        // 걸레받이
        float bbY = 0.045f;
        Box(_structure, "Base_S", new Vector3(0, bbY, -hd + 0.02f), new Vector3(W, 0.09f, 0.02f), mTrim);
        Box(_structure, "Base_E", new Vector3(hw - 0.02f, bbY, 0), new Vector3(0.02f, 0.09f, D), mTrim);
        Box(_structure, "Base_W", new Vector3(-hw + 0.02f, bbY, 0), new Vector3(0.02f, 0.09f, D), mTrim);
        Box(_structure, "Base_N", new Vector3(-2.55f, bbY, hd - 0.02f), new Vector3(2.9f, 0.09f, 0.02f), mTrim);

        // 현관문 (남쪽 벽)
        var door = Box(_structure, "FrontDoor", new Vector3(2.5f, 1.02f, -hd + 0.03f), new Vector3(0.9f, 2.04f, 0.07f), mDoor);
        Box(_structure, "DoorFrame_L", new Vector3(2.05f, 1.03f, -hd + 0.04f), new Vector3(0.06f, 2.1f, 0.06f), mTrim);
        Box(_structure, "DoorFrame_R", new Vector3(2.95f, 1.03f, -hd + 0.04f), new Vector3(0.06f, 2.1f, 0.06f), mTrim);
        Box(_structure, "DoorFrame_T", new Vector3(2.5f, 2.06f, -hd + 0.04f), new Vector3(1.0f, 0.06f, 0.06f), mTrim);
        Cyl(_props, "DoorKnob", new Vector3(2.82f, 1.0f, -hd + 0.08f), 0.03f, 0.06f, mMetal, new Vector3(90, 0, 0));

        // ---------------- 야경
        var backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
        backdrop.name = "CityBackdrop";
        backdrop.transform.SetParent(_outside, false);
        backdrop.transform.localPosition = new Vector3(0.8f, 2.40f, hd + 3.2f);
        backdrop.transform.localEulerAngles = new Vector3(0, 180, 0);
        backdrop.transform.localScale = new Vector3(16f, 7f, 1f);
        backdrop.GetComponent<Renderer>().sharedMaterial = BackdropMat();
        Object.DestroyImmediate(backdrop.GetComponent<Collider>());

        // ---------------- 책상 + 거래 단말기
        BuildDesk(mDesk, mBlack, mMetal, mScreenBlue, mScreenWarm, mScreenOff, mPaper, mAccent, mLampWarm);

        // ---------------- 침대
        BuildBed(mDesk, mSheet, mDuvet, mWoodLight, mLampWarm);

        // ---------------- 소파 / 거실
        BuildLiving(mSofa, mCushion, mWoodLight, mRug, mScreenBlue, mScreenOff, mBlack, mSheet, mLampWarm, mPlant);

        // ---------------- 주방
        BuildKitchen(mWoodLight, mCounter, mFridge, mBlack, mMetal);

        // ---------------- 소품
        BuildProps(mWoodLight, mPlant, mPot, mPaper, mMetal, mDoor);

        // ---------------- 조명
        BuildLights(mLampWarm, mTrim);

        // ---------------- 플레이어 + 게임오브젝트
        BuildPlayer();
        BuildGame();

        // ---------------- 렌더 설정
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.10f, 0.12f, 0.17f);
        RenderSettings.skybox = null;
        RenderSettings.fog = false;
        RenderSettings.reflectionIntensity = 0.65f;

        QualitySettings.shadowDistance = 30f;
        QualitySettings.shadowCascades = 2;

        // ---------------- 저장
        EnsureFolder("Assets/Scenes");
        string scenePath = "Assets/Scenes/HouseScene.unity";
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        Selection.activeGameObject = root;

        log.AppendLine("scene saved: " + saved + " -> " + scenePath);
        log.AppendLine("objects: " + Object.FindObjectsOfType<Transform>().Length);

        AuditGeometry(log);
        AuditMonitors(log);
        CapturePreviews();
        log.AppendLine("previews written to _preview/");
    }

    // ==================================================================== audit

    static string PathOf(Transform t)
    {
        string s = t.name;
        var p = t.parent;
        while (p != null && p.parent != null) { s = p.name + "/" + s; p = p.parent; }
        return s;
    }

    static void AuditGeometry(System.Text.StringBuilder log)
    {
        var root = GameObject.Find("집");
        if (root == null) { log.AppendLine("audit: root not found"); return; }

        var skipFloat = new[]
        {
            "Wall", "Ceil", "Floor", "Frame", "Clock", "TV", "Win", "Window", "Upper",
            "Poster", "Lamp", "Light", "Backdrop", "Base_"
        };

        int outside = 0, floating = 0, checkedCount = 0;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r.transform.root.name == "Outside") continue;
            var b = r.bounds;
            checkedCount++;

            if (b.min.x < -4.40f || b.max.x > 4.40f || b.min.z < -3.40f || b.max.z > 3.40f ||
                b.min.y < -0.20f || b.max.y > H + 0.20f)
            {
                outside++;
                log.AppendLine("  OUT   " + PathOf(r.transform) + "  x[" + b.min.x.ToString("F2") + "," +
                    b.max.x.ToString("F2") + "] z[" + b.min.z.ToString("F2") + "," + b.max.z.ToString("F2") +
                    "] y[" + b.min.y.ToString("F2") + "," + b.max.y.ToString("F2") + "]");
            }

            string n = r.gameObject.name;
            bool skip = false;
            foreach (var s in skipFloat) if (n.StartsWith(s)) { skip = true; break; }
            if (skip || b.min.y < 0.03f) continue;

            Vector3 origin = new Vector3(b.center.x, b.min.y - 0.012f, b.center.z);
            RaycastHit hit;
            if (Physics.Raycast(origin, Vector3.down, out hit, 0.9f, ~0, QueryTriggerInteraction.Ignore))
            {
                float gap = origin.y - hit.point.y;
                if (gap > 0.12f)
                {
                    floating++;
                    log.AppendLine("  FLOAT " + PathOf(r.transform) + "  gap=" + gap.ToString("F2") +
                        " (on " + hit.collider.name + ")");
                }
            }
        }

        // 플레이어 스폰이 오브젝트에 끼이지 않는지
        Vector3 spawn = new Vector3(2.40f, 0.06f, -2.35f);
        int blocked = 0;
        foreach (var c in Physics.OverlapCapsule(spawn + Vector3.up * 0.35f, spawn + Vector3.up * 1.55f, 0.30f))
        {
            if (c.name == "Player") continue;
            if (c.transform.root.name == "Outside") continue;
            blocked++;
            log.AppendLine("  SPAWN-BLOCK " + PathOf(c.transform));
        }

        log.AppendLine("audit: renderers=" + checkedCount + " outside=" + outside +
            " floating=" + floating + " spawnBlocked=" + blocked);
    }

    // ==================================================================== monitor audit

    static void AuditMonitors(System.Text.StringBuilder log)
    {
        var desk = GameObject.Find("집/Furniture/Desk");
        if (desk == null) { log.AppendLine("monitor audit: desk not found"); return; }

        Vector3 seat = new Vector3(1.10f, 1.25f, 1.50f);
        foreach (var name in new[] { "MonitorMain", "MonitorLeft", "MonitorRight" })
        {
            var t = desk.transform.Find(name);
            if (t == null) { log.AppendLine("  MON " + name + " MISSING"); continue; }

            float hw = t.localScale.x * 0.5f;
            Vector3 a = t.position + t.right * hw;
            Vector3 b = t.position - t.right * hw;
            bool aIsInner = Mathf.Abs(a.x - seat.x) <= Mathf.Abs(b.x - seat.x);
            Vector3 inner = aIsInner ? a : b;
            Vector3 outer = aIsInner ? b : a;

            // 화면은 로컬 -z 를 바라본다.
            float faceDot = Vector3.Dot((-t.forward).normalized, (seat - t.position).normalized);

            log.AppendLine(string.Format(
                "  MON {0,-13} yaw={1,6:F1}  innerZ={2,6:F3}  outerZ={3,6:F3}  shape={4}  faceDot={5:F2}",
                name, Mathf.DeltaAngle(0f, t.eulerAngles.y), inner.z, outer.z,
                inner.z > outer.z ? "U" : "V", faceDot));
        }

        foreach (var n in new[] { "MonitorLeft_Hit", "MonitorMain_Hit", "MonitorRight_Hit" })
        {
            var hit = desk.transform.Find(n);
            var ms = hit != null ? hit.GetComponent<MonitorScreen>() : null;
            log.AppendLine("  HIT " + n + " -> " + (ms != null ? ms.kind + " / " + ms.label : "MISSING"));
        }
    }

    // ==================================================================== desk
    static void BuildDesk(Material mDesk, Material mBlack, Material mMetal, Material mScreen,
        Material mScreenWarm, Material mOff, Material mPaper, Material mAccent, Material mLamp)
    {
        var g = Child(_furniture, "Desk");

        // 상판 + 다리
        Box(g, "Top", new Vector3(1.1f, 0.74f, 2.55f), new Vector3(2.2f, 0.06f, 0.75f), mDesk);
        for (int i = 0; i < 4; i++)
        {
            float x = i % 2 == 0 ? 0.12f : 2.08f;
            float z = i < 2 ? 2.23f : 2.87f;
            Box(g, "Leg" + i, new Vector3(x, 0.36f, z), new Vector3(0.07f, 0.72f, 0.07f), mBlack);
        }
        // 서랍장
        Box(g, "Drawer", new Vector3(1.95f, 0.36f, 2.62f), new Vector3(0.42f, 0.66f, 0.62f), mDesk);
        Box(g, "DrawerLine1", new Vector3(1.74f, 0.48f, 2.62f), new Vector3(0.01f, 0.02f, 0.5f), mBlack);
        Box(g, "DrawerLine2", new Vector3(1.74f, 0.30f, 2.62f), new Vector3(0.01f, 0.02f, 0.5f), mBlack);
        Box(g, "Handle1", new Vector3(1.73f, 0.56f, 2.62f), new Vector3(0.02f, 0.02f, 0.16f), mMetal);
        Box(g, "Handle2", new Vector3(1.73f, 0.38f, 2.62f), new Vector3(0.02f, 0.02f, 0.16f), mMetal);

        // 모니터 3대: 가운데는 벽 쪽, 양옆은 앞으로 감싸는 U자(곡면) 배치.
        //   · 양옆 모니터의 '안쪽' 모서리가 가운데 화면과 만나고, '바깥쪽' 모서리가 앞으로 나온다.
        //   · 화면(로컬 -z)이 플레이어 좌석을 바라본다.
        const float sideYaw = 20f;
        const float mainX = 1.10f, mainY = 1.14f, mainZ = 2.71f, mainW = 0.74f, mainH = 0.44f;
        const float sideW = 0.56f, sideH = 0.34f, sideY = 1.12f;
        float rad = sideYaw * Mathf.Deg2Rad;
        float halfSide = sideW * 0.5f;
        // 안쪽 모서리 = 가운데 모니터 좌측 모서리에 정확히 접하도록 중심 계산
        float sideX = (mainX - mainW * 0.5f) - halfSide * Mathf.Cos(rad);
        float sideZ = mainZ - halfSide * Mathf.Sin(rad);

        var monMain = Monitor(g, "MonitorMain", new Vector3(mainX, mainY, mainZ), new Vector3(mainW, mainH, 0.035f), 0f, mBlack, mOff);
        var monLeft = Monitor(g, "MonitorLeft", new Vector3(sideX, sideY, sideZ), new Vector3(sideW, sideH, 0.03f), -sideYaw, mBlack, mOff);
        var monRight = Monitor(g, "MonitorRight", new Vector3(mainX * 2f - sideX, sideY, sideZ), new Vector3(sideW, sideH, 0.03f), sideYaw, mBlack, mOff);

        AddMonitorHit(monLeft, MonitorKind.Market, "왼쪽 모니터 · 시세 보드", mOff);
        AddMonitorHit(monMain, MonitorKind.Terminal, "가운데 모니터 · 거래 단말기", mOff);
        AddMonitorHit(monRight, MonitorKind.News, "오른쪽 모니터 · 뉴스/기사", mOff);
        AttachDisplay(monLeft, MonitorKind.Market);
        AttachDisplay(monMain, MonitorKind.Terminal);
        AttachDisplay(monRight, MonitorKind.News);

        // 키보드 / 마우스 / 머그 / 서류
        Box(g, "Keyboard", new Vector3(1.02f, 0.79f, 2.40f), new Vector3(0.42f, 0.02f, 0.15f), mBlack);
        Box(g, "KeyRow", new Vector3(1.02f, 0.803f, 2.40f), new Vector3(0.36f, 0.006f, 0.10f), mOff);
        Box(g, "Mouse", new Vector3(1.28f, 0.795f, 2.42f), new Vector3(0.06f, 0.025f, 0.10f), mBlack);
        Cyl(g, "Mug", new Vector3(0.66f, 0.82f, 2.36f), 0.042f, 0.10f, mPaper, Vector3.zero);
        Box(g, "Paper", new Vector3(1.55f, 0.775f, 2.36f), new Vector3(0.21f, 0.006f, 0.29f), mPaper);
        Box(g, "Pen", new Vector3(1.60f, 0.782f, 2.42f), new Vector3(0.14f, 0.008f, 0.012f), mAccent);
        Box(g, "Notebook", new Vector3(0.45f, 0.776f, 2.55f), new Vector3(0.18f, 0.012f, 0.24f), mAccent);

        // PC 본체
        Box(g, "PCTower", new Vector3(2.32f, 0.26f, 2.72f), new Vector3(0.22f, 0.52f, 0.46f), mBlack);
        Box(g, "PCRGB", new Vector3(2.32f, 0.26f, 2.48f), new Vector3(0.15f, 0.34f, 0.01f), mScreen);
        Box(g, "PCFoot", new Vector3(2.32f, 0.01f, 2.72f), new Vector3(0.18f, 0.02f, 0.42f), mBlack);

        // 스피커
        Box(g, "SpkL", new Vector3(0.30f, 0.82f, 2.66f), new Vector3(0.10f, 0.18f, 0.10f), mBlack);
        Box(g, "SpkR", new Vector3(1.86f, 0.82f, 2.66f), new Vector3(0.10f, 0.18f, 0.10f), mBlack);

        // 스탠드 조명
        Cyl(g, "LampBase", new Vector3(2.02f, 0.76f, 2.88f), 0.08f, 0.02f, mBlack, Vector3.zero);
        Cyl(g, "LampArm", new Vector3(2.02f, 0.98f, 2.88f), 0.014f, 0.44f, mBlack, new Vector3(0, 0, 24));
        Cyl(g, "LampShade", new Vector3(1.84f, 1.16f, 2.88f), 0.07f, 0.10f, mLamp, new Vector3(0, 0, 24));
        var l = LightAt(g, "DeskLampLight", new Vector3(1.82f, 1.10f, 2.84f), new Color(1f, 0.80f, 0.55f), 0.9f, 2.6f);
        l.shadows = LightShadows.None;
    }

    /// <summary>모니터 화면 바로 앞에 상호작용 트리거를 붙인다(모니터별로 따로).</summary>
    static void AddMonitorHit(GameObject monitor, MonitorKind kind, string label, Material mat)
    {
        var t = monitor.transform;
        Vector3 size = t.localScale;
        Vector3 center = t.position - t.forward * (size.z * 0.5f + 0.058f);

        var hit = Box(t.parent, monitor.name + "_Hit", center,
            new Vector3(size.x * 0.90f, size.y * 0.84f, 0.10f), mat, t.eulerAngles.y);
        Object.DestroyImmediate(hit.GetComponent<Renderer>());
        hit.GetComponent<Collider>().isTrigger = true;

        var ms = hit.AddComponent<MonitorScreen>();
        ms.kind = kind;
        ms.label = label;
        var screen = t.Find("Screen");
        ms.screen = screen != null ? screen : t;
    }

    /// <summary>모니터 유리에 실제 화면(시세/거래/뉴스)을 흐르게 하는 컴포넌트를 붙인다.</summary>
    static void AttachDisplay(GameObject monitor, MonitorKind kind)
    {
        var screen = monitor.transform.Find("Screen");
        var d = monitor.AddComponent<MonitorDisplay>();
        d.kind = kind;
        d.glass = screen != null ? screen : monitor.transform;
    }

    static GameObject Monitor(Transform parent, string name, Vector3 pos, Vector3 size, float yaw, Material bezel, Material screen)
    {
        var m = Box(parent, name, pos, size, bezel, yaw);
        var glass = Box(m.transform, "Screen", new Vector3(0, 0, -0.55f), new Vector3(0.92f, 0.86f, 1.4f), screen);
        glass.transform.localScale = new Vector3(0.92f, 0.86f, 0.4f);

        var stand = Box(parent, name + "_Stand", new Vector3(pos.x, pos.y - size.y * 0.5f - 0.09f, pos.z + 0.04f),
            new Vector3(0.05f, 0.18f, 0.05f), bezel);
        Box(stand.transform, "Base", new Vector3(0, -0.31f, 0.004f), new Vector3(4.4f, 0.12f, 3.2f), bezel);
        return m;
    }

    // ==================================================================== bed

    static void BuildBed(Material mWood, Material mSheet, Material mDuvet, Material mWoodLight, Material mLamp)
    {
        var g = Child(_furniture, "Bed");
        Box(g, "Frame", new Vector3(-3.20f, 0.19f, 1.95f), new Vector3(1.5f, 0.30f, 1.90f), mWood);
        Box(g, "Mattress", new Vector3(-3.20f, 0.42f, 1.95f), new Vector3(1.42f, 0.20f, 1.82f), mSheet);
        Box(g, "Duvet", new Vector3(-3.20f, 0.55f, 1.83f), new Vector3(1.46f, 0.10f, 1.34f), mDuvet);
        Box(g, "DuvetFold", new Vector3(-3.20f, 0.60f, 2.34f), new Vector3(1.46f, 0.06f, 0.16f), mSheet);
        Box(g, "Pillow1", new Vector3(-3.48f, 0.56f, 2.66f), new Vector3(0.60f, 0.14f, 0.34f), mSheet);
        Box(g, "Pillow2", new Vector3(-2.94f, 0.56f, 2.66f), new Vector3(0.60f, 0.14f, 0.34f), mSheet);
        Box(g, "Headboard", new Vector3(-3.20f, 0.72f, 2.88f), new Vector3(1.52f, 0.92f, 0.06f), mWoodLight);

        // 협탁 + 스탠드
        Box(g, "Nightstand", new Vector3(-2.28f, 0.22f, 2.72f), new Vector3(0.42f, 0.44f, 0.38f), mWoodLight);
        Cyl(g, "NTLampBase", new Vector3(-2.28f, 0.47f, 2.72f), 0.05f, 0.06f, mWood, Vector3.zero);
        Cyl(g, "NTLampShade", new Vector3(-2.28f, 0.63f, 2.72f), 0.09f, 0.16f, mLamp, Vector3.zero);
        var l = LightAt(g, "NightLight", new Vector3(-2.28f, 0.72f, 2.50f), new Color(1f, 0.78f, 0.52f), 0.75f, 2.6f);
        l.shadows = LightShadows.None;

        var bedHit = Box(g, "BedVolume", new Vector3(-3.20f, 0.45f, 1.95f), new Vector3(1.4f, 0.9f, 1.8f), mSheet);
        Object.DestroyImmediate(bedHit.GetComponent<Renderer>());
                bedHit.GetComponent<Collider>().isTrigger = true;
        var bed = bedHit.AddComponent<Bed>();
        bed.label = "침대 (하루 넘기기)";
    }

    // ==================================================================== living

    static void BuildLiving(Material mSofa, Material mCushion, Material mWood, Material mRug,
        Material mScreen, Material mOff, Material mBlack, Material mSheet, Material mLampWarm, Material mPlant)
    {
        var g = Child(_furniture, "Living");

        // 러그
        Box(g, "Rug", new Vector3(-2.15f, 0.011f, -0.30f), new Vector3(2.6f, 0.02f, 3.2f), mRug);

        // 소파 (서쪽 벽, 동쪽 바라봄)
        Box(g, "SofaBase", new Vector3(-3.42f, 0.26f, -0.30f), new Vector3(0.92f, 0.36f, 1.92f), mSofa);
        Box(g, "SofaBack", new Vector3(-3.80f, 0.66f, -0.30f), new Vector3(0.20f, 0.70f, 1.92f), mSofa);
        Box(g, "SofaArmA", new Vector3(-3.42f, 0.52f, 0.70f), new Vector3(0.92f, 0.24f, 0.14f), mSofa);
        Box(g, "SofaArmB", new Vector3(-3.42f, 0.52f, -1.30f), new Vector3(0.92f, 0.24f, 0.14f), mSofa);
        Box(g, "CushionA", new Vector3(-3.36f, 0.46f, -0.72f), new Vector3(0.80f, 0.12f, 0.86f), mCushion);
        Box(g, "CushionB", new Vector3(-3.36f, 0.46f, 0.14f), new Vector3(0.80f, 0.12f, 0.86f), mCushion);
        Box(g, "CushionC", new Vector3(-3.66f, 0.62f, -0.30f), new Vector3(0.10f, 0.30f, 0.34f), mCushion);
        for (int i = 0; i < 4; i++)
        {
            float x = i % 2 == 0 ? -3.70f : -3.14f;
            float z = i < 2 ? 0.52f : -1.12f;
            Cyl(g, "SofaLeg" + i, new Vector3(x, 0.05f, z), 0.03f, 0.10f, mBlack, Vector3.zero);
        }

        // 커피 테이블
        Box(g, "TableTop", new Vector3(-2.30f, 0.38f, -0.30f), new Vector3(0.66f, 0.05f, 1.10f), mWood);
        Box(g, "TableShelf", new Vector3(-2.30f, 0.14f, -0.30f), new Vector3(0.56f, 0.03f, 0.98f), mWood);
        for (int i = 0; i < 4; i++)
        {
            float x = i % 2 == 0 ? -2.58f : -2.02f;
            float z = i < 2 ? 0.18f : -0.78f;
            Box(g, "TTableLeg" + i, new Vector3(x, 0.19f, z), new Vector3(0.04f, 0.38f, 0.04f), mBlack);
        }
        Box(g, "Remote", new Vector3(-2.22f, 0.42f, -0.30f), new Vector3(0.05f, 0.02f, 0.17f), mBlack);
        Cyl(g, "Coaster", new Vector3(-2.42f, 0.42f, -0.66f), 0.045f, 0.015f, mOff, Vector3.zero);
        // 테이블 위 잡지 / 과일 그릇 / 캔들
        Box(g, "Magazine", new Vector3(-2.18f, 0.415f, -0.02f), new Vector3(0.22f, 0.012f, 0.30f), mOff);
        Box(g, "MagazineTop", new Vector3(-2.17f, 0.423f, -0.01f), new Vector3(0.20f, 0.004f, 0.27f), mRug);
        Cyl(g, "Bowl", new Vector3(-2.42f, 0.44f, -0.92f), 0.11f, 0.05f, mWood, Vector3.zero);
        Sphere(g, "FruitA", new Vector3(-2.45f, 0.465f, -0.94f), 0.045f, mPlant);
        Sphere(g, "FruitB", new Vector3(-2.38f, 0.465f, -0.89f), 0.040f, mRug);
        Cyl(g, "Candle", new Vector3(-2.20f, 0.44f, -0.78f), 0.035f, 0.10f, mSheet, Vector3.zero);
        Sphere(g, "CandleFlame", new Vector3(-2.20f, 0.505f, -0.78f), 0.014f, mLampWarm);
        var candleLight = LightAt(g, "CandleLight", new Vector3(-2.20f, 0.55f, -0.78f), new Color(1f, 0.72f, 0.42f), 0.30f, 0.9f);
        candleLight.shadows = LightShadows.None;

        // 소파 위 담요
        Box(g, "Throw", new Vector3(-3.52f, 0.60f, 0.28f), new Vector3(0.70f, 0.035f, 0.52f), mRug);
        Box(g, "ThrowFold", new Vector3(-3.52f, 0.64f, 0.53f), new Vector3(0.70f, 0.06f, 0.10f), mRug);

        // TV (남쪽 벽) + 거치대
        Box(g, "TVFrame", new Vector3(-2.60f, 1.58f, -2.93f), new Vector3(1.74f, 0.99f, 0.06f), mBlack);
        var screen = Box(g, "TVScreen", new Vector3(-2.60f, 1.58f, -2.88f), new Vector3(1.62f, 0.88f, 0.012f), mOff);
        screen.AddComponent<TVAdScreen>();
        var tvLight = LightAt(g, "TVGlow", new Vector3(-2.60f, 1.45f, -2.35f), new Color(0.4f, 0.62f, 1f), 0.75f, 3.4f);
        tvLight.shadows = LightShadows.None;

        var tvTrigger = Box(g, "TVVolume", new Vector3(-2.60f, 1.58f, -2.88f), new Vector3(1.7f, 1.0f, 0.2f), mBlack);
        Object.DestroyImmediate(tvTrigger.GetComponent<Renderer>());
                tvTrigger.GetComponent<Collider>().isTrigger = true;
        var tv = tvTrigger.AddComponent<TV>();
        tv.label = "TV";
        tv.screen = screen;
        tv.glow = tvLight;

        Box(g, "Console", new Vector3(-2.60f, 0.24f, -2.66f), new Vector3(2.1f, 0.44f, 0.38f), mWood);
        Box(g, "ConsoleDoorA", new Vector3(-3.10f, 0.24f, -2.46f), new Vector3(0.92f, 0.34f, 0.02f), mBlack);
        Box(g, "ConsoleDoorB", new Vector3(-2.10f, 0.24f, -2.46f), new Vector3(0.92f, 0.34f, 0.02f), mBlack);
        Box(g, "ConsoleTop", new Vector3(-2.60f, 0.47f, -2.68f), new Vector3(1.9f, 0.02f, 0.30f), mWood);
        Box(g, "Soundbar", new Vector3(-2.60f, 0.51f, -2.60f), new Vector3(1.10f, 0.06f, 0.10f), mBlack);
        Box(g, "ConsoleFrame", new Vector3(-1.92f, 0.60f, -2.72f), new Vector3(0.22f, 0.26f, 0.02f), mBlack);
        Box(g, "ConsoleFrameImg", new Vector3(-1.92f, 0.60f, -2.70f), new Vector3(0.17f, 0.21f, 0.006f), mRug);
        Cyl(g, "ConsolePlant", new Vector3(-3.24f, 0.56f, -2.70f), 0.055f, 0.10f, mWood, Vector3.zero);
        Sphere(g, "ConsoleLeaf", new Vector3(-3.24f, 0.66f, -2.70f), 0.10f, mCushion);
    }

    // ==================================================================== kitchen

    static void BuildKitchen(Material mWood, Material mCounter, Material mFridge, Material mBlack, Material mMetal)
    {
        var g = Child(_furniture, "Kitchen");

        Box(g, "CounterBody", new Vector3(3.60f, 0.44f, 0.10f), new Vector3(0.66f, 0.88f, 2.60f), mWood);
        Box(g, "CounterTop", new Vector3(3.58f, 0.90f, 0.10f), new Vector3(0.72f, 0.05f, 2.64f), mCounter);
        Box(g, "SinkHole", new Vector3(3.52f, 0.905f, -0.40f), new Vector3(0.42f, 0.02f, 0.52f), mBlack);
        Cyl(g, "Faucet", new Vector3(3.78f, 1.02f, -0.40f), 0.014f, 0.22f, mMetal, Vector3.zero);
        Cyl(g, "FaucetArm", new Vector3(3.70f, 1.12f, -0.40f), 0.010f, 0.16f, mMetal, new Vector3(0, 0, 90));

        Box(g, "UpperCab", new Vector3(3.84f, 1.86f, 0.10f), new Vector3(0.32f, 0.72f, 2.60f), mWood);
        Box(g, "UpperDoorA", new Vector3(3.68f, 1.86f, -0.55f), new Vector3(0.02f, 0.62f, 1.20f), mCounter);
        Box(g, "UpperDoorB", new Vector3(3.68f, 1.86f, 0.75f), new Vector3(0.02f, 0.62f, 1.20f), mCounter);

        Box(g, "Fridge", new Vector3(3.58f, 0.92f, 2.44f), new Vector3(0.72f, 1.84f, 0.74f), mFridge);
        Box(g, "FridgeSplit", new Vector3(3.21f, 1.18f, 2.44f), new Vector3(0.02f, 0.02f, 0.70f), mBlack);
        Box(g, "FridgeHandle", new Vector3(3.20f, 1.52f, 2.20f), new Vector3(0.03f, 0.42f, 0.05f), mMetal);

        // 전자레인지 + 커피포트
        Box(g, "Microwave", new Vector3(3.66f, 1.06f, 1.05f), new Vector3(0.44f, 0.28f, 0.52f), mBlack);
        Box(g, "MicroDoor", new Vector3(3.43f, 1.06f, 1.05f), new Vector3(0.01f, 0.22f, 0.40f), mCounter);
        Cyl(g, "Kettle", new Vector3(3.66f, 1.00f, -0.98f), 0.07f, 0.16f, mMetal, Vector3.zero);
        Box(g, "KettleHandle", new Vector3(3.75f, 1.04f, -0.98f), new Vector3(0.04f, 0.12f, 0.02f), mBlack);
    }

    // ==================================================================== props

    static void BuildProps(Material mWood, Material mPlant, Material mPot, Material mPaper, Material mMetal, Material mDoor)
    {
        // 책장 (북쪽 벽, 창문 왼쪽) — 선반/책/장식/조명을 갖춘 디테일 버전
        var shelf = Child(_props, "Bookshelf");
        float sx = -1.54f, sz = 2.88f, sw = 0.86f, sd = 0.30f, sh = 2.04f;
        Box(shelf, "Base", new Vector3(sx, 0.05f, sz), new Vector3(sw + 0.02f, 0.10f, sd + 0.04f), mWood);
        Box(shelf, "SideL", new Vector3(sx - sw / 2f + 0.025f, sh / 2f, sz), new Vector3(0.05f, sh, sd), mWood);
        Box(shelf, "SideR", new Vector3(sx + sw / 2f - 0.025f, sh / 2f, sz), new Vector3(0.05f, sh, sd), mWood);
        Box(shelf, "Back", new Vector3(sx, sh / 2f, sz + sd / 2f - 0.012f), new Vector3(sw - 0.06f, sh - 0.06f, 0.02f), mWood);
        Box(shelf, "Crown", new Vector3(sx, sh - 0.03f, sz), new Vector3(sw + 0.06f, 0.06f, sd + 0.04f), mWood);
        Box(shelf, "BaseTrim", new Vector3(sx, 0.13f, sz + sd / 2f + 0.005f), new Vector3(sw - 0.04f, 0.05f, 0.02f), mWood);
        Box(shelf, "Kick", new Vector3(sx, 0.06f, sz - sd / 2f - 0.005f), new Vector3(sw - 0.12f, 0.08f, 0.02f), mWood);

        float[] shelfY = { 0.14f, 0.60f, 1.06f, 1.52f, 1.96f };
        for (int i = 0; i < shelfY.Length; i++)
            Box(shelf, "Shelf" + i, new Vector3(sx, shelfY[i], sz), new Vector3(sw - 0.09f, 0.028f, sd - 0.02f), mWood);

        var bookCols = new[]
        {
            new Color(0.62f, 0.26f, 0.24f), new Color(0.24f, 0.36f, 0.58f), new Color(0.72f, 0.62f, 0.30f),
            new Color(0.30f, 0.50f, 0.36f), new Color(0.50f, 0.36f, 0.52f), new Color(0.78f, 0.72f, 0.62f),
            new Color(0.22f, 0.28f, 0.40f)
        };

        for (int s = 0; s < 4; s++)
        {
            float baseY = shelfY[s] + 0.016f;
            float x = -1.90f;
            int count = 8 + (s % 2);
            for (int b = 0; b < count; b++)
            {
                float w = 0.043f + ((b * 3 + s) % 4) * 0.006f;
                float h = 0.20f + ((b * 5 + s * 2) % 6) * 0.022f;
                float d = 0.16f + (b % 2) * 0.025f;
                var m = Mat("Book_" + s + "_" + b, bookCols[(s * 3 + b) % bookCols.Length], 0.1f);
                var bg = Box(shelf, "Book" + s + "_" + b,
                    new Vector3(x + w / 2f, baseY + h / 2f, sz - 0.015f), new Vector3(w, h, d), m);
                if ((b + s) % 5 == 3) bg.transform.localEulerAngles = new Vector3(0f, 0f, 9f);
                x += w + 0.007f;
            }

            // 눕혀 놓은 책 더미
            if (s % 2 == 0)
            {
                for (int k = 0; k < 3; k++)
                {
                    var m = Mat("BookFlat_" + s + "_" + k, bookCols[(s + k + 2) % bookCols.Length], 0.1f);
                    Box(shelf, "BookFlat" + s + "_" + k,
                        new Vector3(-1.31f, baseY + 0.018f + k * 0.033f, sz - 0.02f),
                        new Vector3(0.17f, 0.030f, 0.21f - k * 0.012f), m);
                }
            }

            // 북엔드 + 작은 오브제
            Box(shelf, "Bookend" + s, new Vector3(-1.205f, baseY + 0.13f, sz - 0.02f),
                new Vector3(0.014f, 0.26f, 0.19f), mMetal);
            if (s == 2)
            {
                Cyl(shelf, "MiniVase", new Vector3(-1.20f, baseY + 0.10f, sz - 0.01f), 0.035f, 0.13f, mPot, Vector3.zero);
            }
        }

        // 책장 상단 장식
        Cyl(shelf, "TopVase", new Vector3(-1.82f, 2.055f, sz - 0.01f), 0.055f, 0.17f, mPot, Vector3.zero);
        Box(shelf, "TopFrame", new Vector3(-1.63f, 2.06f, sz + 0.02f), new Vector3(0.13f, 0.17f, 0.015f), mDoor);
        Box(shelf, "TopFrameImg", new Vector3(-1.63f, 2.06f, sz + 0.01f), new Vector3(0.10f, 0.13f, 0.006f), mPaper);
        Cyl(shelf, "TopPot", new Vector3(-1.30f, 2.02f, sz - 0.01f), 0.05f, 0.09f, mPot, Vector3.zero);
        Sphere(shelf, "TopLeaf", new Vector3(-1.30f, 2.11f, sz - 0.01f), 0.10f, mPlant);
        Box(shelf, "TopBooks", new Vector3(-1.46f, 2.00f, sz - 0.02f), new Vector3(0.12f, 0.06f, 0.20f), mDoor);

        var shelfLight = LightAt(shelf, "ShelfLight", new Vector3(sx, 1.72f, sz - 0.22f),
            new Color(1f, 0.80f, 0.56f), 0.35f, 1.15f);
        shelfLight.shadows = LightShadows.None;

        // 화분
        var plant = Child(_props, "Plant");
        Cyl(plant, "Pot", new Vector3(3.20f, 0.19f, -2.45f), 0.20f, 0.38f, mPot, Vector3.zero);
        Cyl(plant, "Trunk", new Vector3(3.20f, 0.60f, -2.45f), 0.035f, 0.52f, mWood, Vector3.zero);
        Sphere(plant, "LeafA", new Vector3(3.20f, 0.98f, -2.45f), 0.42f, mPlant);
        Sphere(plant, "LeafB", new Vector3(3.08f, 1.16f, -2.38f), 0.30f, mPlant);
        Sphere(plant, "LeafC", new Vector3(3.34f, 1.10f, -2.52f), 0.27f, mPlant);

        // 플로어 램프
        var lamp = Child(_props, "FloorLamp");
        Cyl(lamp, "Base", new Vector3(-3.86f, 0.02f, 1.55f), 0.16f, 0.04f, mMetal, Vector3.zero);
        Cyl(lamp, "Pole", new Vector3(-3.86f, 0.80f, 1.55f), 0.02f, 1.55f, mMetal, Vector3.zero);
        Cyl(lamp, "Shade", new Vector3(-3.86f, 1.63f, 1.55f), 0.17f, 0.26f, mPaper, Vector3.zero);
        var fl = LightAt(lamp, "FloorLampLight", new Vector3(-3.80f, 1.52f, 1.55f), new Color(1f, 0.84f, 0.62f), 1.05f, 4.2f);

        // 벽시계
        Cyl(_props, "WallClock", new Vector3(-0.20f, 2.10f, -2.97f), 0.18f, 0.03f, mPaper, new Vector3(90, 0, 0));
        Box(_props, "ClockHandH", new Vector3(-0.20f, 2.10f, -2.94f), new Vector3(0.012f, 0.09f, 0.004f), mMetal);
        Box(_props, "ClockHandM", new Vector3(-0.17f, 2.13f, -2.94f), new Vector3(0.06f, 0.012f, 0.004f), mMetal);

        // 벽 액자 (동쪽 벽)
        Box(_props, "FrameA", new Vector3(3.96f, 1.72f, -1.35f), new Vector3(0.04f, 0.62f, 0.86f), mDoor);
        Box(_props, "FrameAImg", new Vector3(3.93f, 1.72f, -1.35f), new Vector3(0.01f, 0.50f, 0.74f), mPaper);
        Box(_props, "FrameB", new Vector3(3.96f, 1.60f, 0.15f), new Vector3(0.04f, 0.50f, 0.40f), mDoor);
        Box(_props, "FrameBImg", new Vector3(3.93f, 1.60f, 0.15f), new Vector3(0.01f, 0.40f, 0.30f), mPaper);

        // 신발장 (현관 옆)
        Box(_props, "ShoeCabinet", new Vector3(3.35f, 0.30f, -2.72f), new Vector3(0.90f, 0.60f, 0.34f), mWood);
        Box(_props, "ShoeCabTop", new Vector3(3.35f, 0.61f, -2.72f), new Vector3(0.92f, 0.02f, 0.36f), mPaper);
        Box(_props, "Shoe1", new Vector3(3.15f, 0.05f, -2.55f), new Vector3(0.11f, 0.10f, 0.26f), mDoor);
        Box(_props, "Shoe2", new Vector3(3.34f, 0.05f, -2.55f), new Vector3(0.11f, 0.10f, 0.26f), mDoor);

        // 러닝머신 대신: 창가 의자 + 담요 (분위기)
        Box(_props, "StoolTop", new Vector3(-2.60f, 0.46f, 1.35f), new Vector3(0.42f, 0.06f, 0.42f), mWood);
        for (int i = 0; i < 4; i++)
        {
            float x = i % 2 == 0 ? -2.77f : -2.43f;
            float z = i < 2 ? 1.18f : 1.52f;
            Cyl(_props, "StoolLeg" + i, new Vector3(x, 0.22f, z), 0.02f, 0.44f, mDoor, Vector3.zero);
        }

        // 창문 상호작용
        var winTrigger = Box(_props, "WindowVolume", new Vector3(0.8f, 1.55f, 2.98f), new Vector3(3.4f, 1.2f, 0.2f), mPaper);
        Object.DestroyImmediate(winTrigger.GetComponent<Renderer>());
                winTrigger.GetComponent<Collider>().isTrigger = true;
        var win = winTrigger.AddComponent<WindowView>();
        win.label = "창밖 야경";
    }

    // ==================================================================== lights

    static void BuildLights(Material mLamp, Material mTrim)
    {
        // 창밖 달빛
        var moonGo = new GameObject("MoonLight");
        moonGo.transform.SetParent(_lights, false);
        moonGo.transform.localPosition = new Vector3(3f, 6f, 8f);
        moonGo.transform.localEulerAngles = new Vector3(38f, -160f, 0f);
        var moon = moonGo.AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.58f, 0.68f, 1f);
        moon.intensity = 0.22f;
        moon.shadows = LightShadows.Soft;
        moon.shadowStrength = 0.7f;

        // 천장 조명 2개
        CeilingPanel("Ceil1", new Vector3(-1.60f, 2.66f, 0.40f), mLamp, mTrim);
        CeilingPanel("Ceil2", new Vector3(2.00f, 2.66f, 1.60f), mLamp, mTrim);

        var warm1 = LightAt(_lights, "CeilLight1", new Vector3(-1.60f, 2.50f, 0.40f), new Color(1f, 0.86f, 0.68f), 1.9f, 8.5f);
        warm1.shadows = LightShadows.Soft;
        warm1.shadowStrength = 0.8f;

        var warm2 = LightAt(_lights, "CeilLight2", new Vector3(2.00f, 2.50f, 1.60f), new Color(1f, 0.86f, 0.68f), 1.6f, 8f);
        warm2.shadows = LightShadows.Soft;
        warm2.shadowStrength = 0.8f;

        // 모니터 빛
        var glow = LightAt(_lights, "MonitorGlow", new Vector3(1.10f, 1.35f, 2.10f), new Color(0.35f, 0.6f, 1f), 1.0f, 3.6f);
        glow.shadows = LightShadows.None;
    }

    static void CeilingPanel(string name, Vector3 pos, Material mLamp, Material mTrim)
    {
        Box(_lights, name, pos, new Vector3(0.52f, 0.03f, 0.52f), mTrim);
        Box(_lights, name + "_Glow", new Vector3(pos.x, pos.y - 0.02f, pos.z), new Vector3(0.44f, 0.01f, 0.44f), mLamp);
    }

    static Light LightAt(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        l.renderMode = LightRenderMode.Auto;
        return l;
    }

    // ==================================================================== player / game

    static void BuildPlayer()
    {
        var player = new GameObject("Player");
        player.layer = 2; // Ignore Raycast
        player.transform.position = new Vector3(2.40f, 0.06f, -2.35f);
        player.transform.rotation = Quaternion.Euler(0, 0, 0);

        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.75f;
        cc.radius = 0.30f;
        cc.center = new Vector3(0f, 0.90f, 0f);
        cc.slopeLimit = 46f;
        cc.stepOffset = 0.30f;
        cc.skinWidth = 0.02f;

        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        camGo.layer = 2;
        camGo.transform.SetParent(player.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 68f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 120f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.015f, 0.02f, 0.035f);
        camGo.AddComponent<AudioListener>();

        var fps = player.AddComponent<FirstPersonController>();
        fps.cam = camGo.transform;
        fps.walkSpeed = 3.1f;
        fps.sprintSpeed = 4.9f;

        var interactor = player.AddComponent<PlayerInteractor>();
        interactor.cam = camGo.transform;

        // 화면 비율 대응: 세로 FOV 고정
        if (cam != null) cam.ResetProjectionMatrix();
    }

    static void BuildGame()
    {
        var game = new GameObject("Game");
        var market = game.AddComponent<MarketSimulator>();
        var gm = game.AddComponent<GameManager>();
        var hud = game.AddComponent<HUDController>();
        var trading = game.AddComponent<TradingUI>();

        gm.market = market;
        gm.hud = hud;
        gm.trading = trading;

        game.AddComponent<SceneryBackground>();

        if (Object.FindObjectOfType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
    }

    // ==================================================================== primitives

    static Transform Child(GameObject parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        return go.transform;
    }

    static Transform Child(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, float yaw = 0f)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        go.transform.localScale = size;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.On;
        return go;
    }

    static GameObject Cyl(Transform parent, string name, Vector3 pos, float radius, float height,
        Material mat, Vector3 euler)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Sphere(Transform parent, string name, Vector3 pos, float radius, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = Vector3.one * (radius * 2f);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    // ==================================================================== preview

    static void CapturePreviews()
    {
        string dir = Path.Combine(Directory.GetCurrentDirectory(), "_preview");
        Directory.CreateDirectory(dir);

        var camGo = new GameObject("PreviewCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.015f, 0.02f, 0.035f);
        cam.fieldOfView = 68f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 120f;

        const int w = 960, h = 540;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);

        var shots = new (string name, Vector3 pos, Vector3 euler)[]
        {
            ("01_입구", new Vector3(2.40f, 1.62f, -2.40f), new Vector3(4f, 0f, 0f)),
            ("02_책상", new Vector3(1.10f, 1.62f, 1.55f), new Vector3(2f, 0f, 0f)),
            ("03_거실", new Vector3(-0.90f, 1.62f, -1.60f), new Vector3(4f, 145f, 0f)),
            ("04_주방", new Vector3(1.40f, 1.62f, 1.10f), new Vector3(2f, 95f, 0f)),
            ("05_침대", new Vector3(-1.40f, 1.62f, 0.10f), new Vector3(-2f, 20f, 0f)),
            ("06_전체", new Vector3(0.0f, 2.60f, -2.85f), new Vector3(22f, 0f, 0f)),
            ("07_모니터U", new Vector3(1.10f, 2.10f, 1.05f), new Vector3(38f, 0f, 0f))
        };

        foreach (var s in shots)
        {
            camGo.transform.position = s.pos;
            camGo.transform.rotation = Quaternion.Euler(s.euler);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, s.name + ".png"), tex.EncodeToPNG());
        }

        cam.targetTexture = null;
        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }
}
