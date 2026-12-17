using UnityEngine;

namespace StockHouse
{
    /// <summary>
    /// 씬을 재생성하지 않고(사용자가 수정한 오브젝트 형태 보존) 런타임에만 추가하는 소품들.
    /// · 기존 PCTower 에 PCPower 상호작용 부착
    /// · 창가 왼쪽 벽의 "보조 모니터"(청구서 표시)
    /// · 책상 위 스마트폰 소품
    /// </summary>
    public static class RuntimeProps
    {
        static Material _bezel, _screen, _phoneBody, _phoneScreen;
        static GameObject _collector;
        static Material _suit, _skin, _tie, _cap, _case, _gold, _shirt;

        public static void EnsureAll()
        {
            try
            {
                EnsurePcTower();
                EnsureSpareMonitor();
                EnsurePhoneProp();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[RuntimeProps] " + e.Message);
            }
        }

        // ================================================================ 세금 징수원 (연체 방문객)

        /// <summary>세금 징수원을 현관 앞에 세우거나 치운다.</summary>
        public static void SetCollectorVisible(bool visible)
        {
            if (visible)
            {
                EnsureCollector();
                if (_collector != null && !_collector.activeSelf) _collector.SetActive(true);
            }
            else if (_collector != null && _collector.activeSelf)
            {
                _collector.SetActive(false);
            }
        }

        static GameObject Prim(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (euler.HasValue)
            {
                if (type == PrimitiveType.Cube) go.transform.localScale = scale;
                go.transform.localRotation = Quaternion.Euler(euler.Value);
            }
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            var r = go.GetComponent<MeshRenderer>();
            if (r != null) r.sharedMaterial = mat;
            return go;
        }

        static void EnsureCollector()
        {
            if (_collector != null) return;

            if (_suit == null) _suit = Mat("Collector_Suit", new Color(0.07f, 0.09f, 0.15f), 0.05f);
            if (_shirt == null) _shirt = Mat("Collector_Shirt", new Color(0.90f, 0.92f, 0.96f), 0.05f);
            if (_tie == null) _tie = Mat("Collector_Tie", new Color(0.72f, 0.10f, 0.12f), 0.05f);
            if (_skin == null) _skin = Mat("Collector_Skin", new Color(0.84f, 0.66f, 0.52f), 0.02f);
            if (_cap == null) _cap = Mat("Collector_Cap", new Color(0.03f, 0.04f, 0.08f), 0.05f);
            if (_case == null) _case = Mat("Collector_Case", new Color(0.20f, 0.12f, 0.06f), 0.05f);
            if (_gold == null) _gold = Mat("Collector_Gold", new Color(0.95f, 0.74f, 0.25f), 0.25f);

            // 현관문(남쪽 벽, x=2.5 / z=-3) 안쪽에 서서 방 안을 바라본다.
            _collector = new GameObject("TaxCollector");
            _collector.transform.position = new Vector3(2.58f, 0f, -2.02f);
            _collector.transform.rotation = Quaternion.Euler(0f, -16f, 0f);
            var t = _collector.transform;

            // 신발·다리
            Prim(t, "ShoeL", PrimitiveType.Cube, new Vector3(-0.11f, 0.045f, 0.04f), new Vector3(0.17f, 0.09f, 0.28f), _cap);
            Prim(t, "ShoeR", PrimitiveType.Cube, new Vector3(0.11f, 0.045f, 0.04f), new Vector3(0.17f, 0.09f, 0.28f), _cap);
            Prim(t, "LegL", PrimitiveType.Cube, new Vector3(-0.11f, 0.47f, 0f), new Vector3(0.16f, 0.80f, 0.18f), _suit);
            Prim(t, "LegR", PrimitiveType.Cube, new Vector3(0.11f, 0.47f, 0f), new Vector3(0.16f, 0.80f, 0.18f), _suit);

            // 몸통(정장)·셔츠·넥타이·배지
            Prim(t, "Torso", PrimitiveType.Cube, new Vector3(0f, 1.12f, 0f), new Vector3(0.50f, 0.62f, 0.27f), _suit);
            Prim(t, "Shirt", PrimitiveType.Cube, new Vector3(0f, 1.20f, 0.137f), new Vector3(0.15f, 0.42f, 0.02f), _shirt);
            Prim(t, "Tie", PrimitiveType.Cube, new Vector3(0f, 1.17f, 0.15f), new Vector3(0.055f, 0.30f, 0.02f), _tie);
            Prim(t, "Badge", PrimitiveType.Cube, new Vector3(-0.15f, 1.30f, 0.14f), new Vector3(0.085f, 0.055f, 0.02f), _gold);

            // 팔
            Prim(t, "ArmL", PrimitiveType.Cube, new Vector3(-0.32f, 1.10f, 0.01f), new Vector3(0.14f, 0.58f, 0.17f), _suit);
            Prim(t, "ArmR", PrimitiveType.Cube, new Vector3(0.32f, 1.10f, 0.01f), new Vector3(0.14f, 0.58f, 0.17f), _suit);
            Prim(t, "HandL", PrimitiveType.Cube, new Vector3(-0.32f, 0.79f, 0.02f), new Vector3(0.11f, 0.11f, 0.12f), _skin);
            Prim(t, "HandR", PrimitiveType.Cube, new Vector3(0.32f, 0.79f, 0.02f), new Vector3(0.11f, 0.11f, 0.12f), _skin);

            // 머리·모자
            Prim(t, "Neck", PrimitiveType.Cube, new Vector3(0f, 1.45f, 0f), new Vector3(0.12f, 0.08f, 0.12f), _skin);
            Prim(t, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.62f, 0f), new Vector3(0.25f, 0.27f, 0.25f), _skin);
            Prim(t, "CapTop", PrimitiveType.Cube, new Vector3(0f, 1.755f, 0f), new Vector3(0.29f, 0.09f, 0.29f), _cap);
            Prim(t, "CapVisor", PrimitiveType.Cube, new Vector3(0f, 1.715f, 0.15f), new Vector3(0.26f, 0.03f, 0.12f), _cap);
            Prim(t, "CapBand", PrimitiveType.Cube, new Vector3(0f, 1.705f, 0.125f), new Vector3(0.27f, 0.025f, 0.025f), _gold);

            // 서류가방(오른손)
            Prim(t, "Case", PrimitiveType.Cube, new Vector3(0.36f, 0.60f, 0.05f), new Vector3(0.36f, 0.26f, 0.10f), _case);
            Prim(t, "CaseLatch", PrimitiveType.Cube, new Vector3(0.36f, 0.635f, 0.105f), new Vector3(0.07f, 0.035f, 0.015f), _gold);
            Prim(t, "CaseHandle", PrimitiveType.Cube, new Vector3(0.36f, 0.745f, 0.05f), new Vector3(0.14f, 0.035f, 0.03f), _case);

            _collector.SetActive(false);
        }

        static Material Mat(string name, Color color, float emission = 0f)
        {
            var sh = Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Legacy Shaders/Diffuse");
            var m = new Material(sh);
            m.name = name;
            m.color = color;
            if (emission > 0f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(color.r * emission, color.g * emission, color.b * emission, 1f));
            }
            return m;
        }

        static void EnsurePcTower()
        {
            var tower = GameObject.Find("PCTower");
            if (tower == null) return;
            if (tower.GetComponent<PCPower>() == null)
            {
                var pc = tower.AddComponent<PCPower>();
                pc.label = "PC 본체 · 전원 켜기/끄기";
            }
        }

        static void EnsureSpareMonitor()
        {
            if (GameObject.Find("SpareBillMonitor") != null) return;

            if (_bezel == null) _bezel = Mat("SpareMonitor_Bezel", new Color(0.045f, 0.05f, 0.06f), 0f);
            if (_screen == null) _screen = Mat("SpareMonitor_Screen", new Color(0.03f, 0.07f, 0.12f), 0f);

            // 서쪽 벽(소파 위)에 벽걸이로 부착 — 책장/창문과 겹치지 않고 소파에 앉아도 잘 보인다.
            var root = new GameObject("SpareBillMonitor");
            root.transform.position = new Vector3(-3.925f, 1.68f, -0.30f);
            root.transform.rotation = Quaternion.Euler(0f, -90f, 0f);

            // 베젤(충돌체 포함)
            var bezel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bezel.name = "Bezel";
            bezel.transform.SetParent(root.transform, false);
            bezel.transform.localPosition = Vector3.zero;
            bezel.transform.localScale = new Vector3(0.90f, 0.58f, 0.03f);   // 벽걸이형 청구서 디스플레이 (화면 비율 300:180)
            var br = bezel.GetComponent<MeshRenderer>();
            if (br != null) br.sharedMaterial = _bezel;

            var hit = bezel.AddComponent<BillMonitorHit>();
            hit.label = "보조 모니터 · 청구서 확인/납부";

            // 화면 유리(충돌체 제거) — HouseBuilder.Monitor 와 동일한 비율/위치
            var screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
            screen.name = "Screen";
            screen.transform.SetParent(bezel.transform, false);
            screen.transform.localPosition = new Vector3(0f, 0f, -0.55f);
            screen.transform.localScale = new Vector3(0.92f, 0.86f, 0.4f);
            var sc = screen.GetComponent<Collider>();
            if (sc != null) Object.Destroy(sc);
            var sr = screen.GetComponent<MeshRenderer>();
            if (sr != null) sr.sharedMaterial = _screen;

            var disp = root.AddComponent<BillMonitorDisplay>();
            disp.glass = screen.transform;

            // 벽면 받침(작은 브래킷)
            var mount = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mount.name = "Mount";
            mount.transform.SetParent(root.transform, false);
            mount.transform.localPosition = new Vector3(0f, 0f, 0.12f);
            mount.transform.localScale = new Vector3(0.16f, 0.16f, 0.20f);
            var mc = mount.GetComponent<Collider>();
            if (mc != null) Object.Destroy(mc);
            var mr = mount.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = _bezel;
        }

        static void EnsurePhoneProp()
        {
            if (GameObject.Find("PhoneProp") != null) return;

            if (_phoneBody == null) _phoneBody = Mat("Phone_Body", new Color(0.035f, 0.038f, 0.05f), 0f);
            if (_phoneScreen == null) _phoneScreen = Mat("Phone_Screen", new Color(0.16f, 0.58f, 0.90f), 1.5f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "PhoneProp";
            body.transform.position = new Vector3(1.86f, 0.776f, 2.28f);
            body.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
            body.transform.localScale = new Vector3(0.085f, 0.012f, 0.17f);
            var br = body.GetComponent<MeshRenderer>();
            if (br != null) br.sharedMaterial = _phoneBody;

            var pp = body.AddComponent<PhoneProp>();
            pp.label = "스마트폰 · 배달 / 청구서 / 도박 / 강화";

            var screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
            screen.name = "PhoneScreen";
            screen.transform.SetParent(body.transform, false);
            screen.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            screen.transform.localScale = new Vector3(0.86f, 0.35f, 0.84f);
            var sc = screen.GetComponent<Collider>();
            if (sc != null) Object.Destroy(sc);
            var sr = screen.GetComponent<MeshRenderer>();
            if (sr != null)
            {
                sr.sharedMaterial = _phoneScreen;
                sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}
