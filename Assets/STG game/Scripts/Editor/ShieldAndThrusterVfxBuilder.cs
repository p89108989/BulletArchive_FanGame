#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// 護盾全面升級 + Arisu 機甲背包推進器噴射火焰建置器 (Tools/STG/Upgrade Shields And Arisu Thrusters)：
// 1. 角色貼身護盾 (STG/ShieldRim)：補齊 Arisu 上半身 (CH0334_Head_Body / CH0334_Arms_Body) 全身包覆、同步 PlayerLoadout extraObjects，
//    並強化藍／黃／綠 (Binah 尾巴) 的 HDR 雙層光框與能量掃描紋。
// 2. 四色球型護盾 (藍/黃/綠/紅)：以高質感測地線多面能量球 + 科幻赤道光環網格 (AnimeShieldSphereMesh) 取代 Unity 預設球，
//    全面換上高對比 STG/AnimeShieldSphere 材質，確保在亮地板／落日沙漠／黑夜皆 0.05 秒清楚辨識四色。
// 3. Arisu 機甲噴射火焰 (Arisu_ThrusterFlame.prefab)：參考蔚藍檔案臨戰愛麗絲實機動畫，重製為流線型白青高熱電漿噴尾 + 馬赫激波核心 + 噴口火光 + 冰青火星。
public static class ShieldAndThrusterVfxBuilder
{
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";
    private const string ShieldFolder = "Assets/STG game/resources/prefab/Shield";
    private const string PeroroFolder = "Assets/STG game/resources/prefab/Perorozilla";
    private const string CharFolder = "Assets/STG game/resources/prefab/Characters";
    private const string BinahFxFolder = "Assets/STG game/resources/prefab/BinahFX";

    private const string ShieldSphereMeshPath = ShieldFolder + "/AnimeShieldSphereMesh.asset";
    private const string ShieldSphereShaderName = "STG/AnimeShieldSphere";
    private const string ThrusterPlumeMeshPath = CharFolder + "/Arisu_ThrusterPlumeMesh.asset";
    private const string ThrusterFlamePrefabPath = CharFolder + "/Arisu_ThrusterFlame.prefab";
    private const string ThrusterOuterMatPath = CharFolder + "/Arisu_ThrusterOuter.mat";
    private const string ThrusterCoreMatPath = CharFolder + "/Arisu_ThrusterCore.mat";
    private const string ThrusterNozzleMatPath = CharFolder + "/Arisu_ThrusterNozzle.mat";
    private const string ThrusterSparkMatPath = CharFolder + "/Arisu_ThrusterSparks.mat";
    private const string SparkNeedleTexPath = BinahFxFolder + "/Anime_SparkNeedle_Tex.asset";
    private const string TailGreenRimMatPath = BinahFxFolder + "/Binah_TailShieldRim_Green.mat";

    private static readonly string[] SphericalShieldPrefabs =
    {
        "Assets/STG game/resources/prefab/Peroro_Minion.prefab",
        "Assets/STG game/resources/prefab/EnemyTurret.prefab",
        "Assets/STG game/resources/prefab/HoverCraft/HoverShip_GuidedDevice.prefab",
    };

    [MenuItem("Tools/STG/Upgrade Shields And Arisu Thrusters")]
    public static void UpgradeAll()
    {
        EnsureFolders();
        Mesh shieldMesh = GetOrCreateGeodesicShieldMesh();
        UpgradeSphericalShieldMaterials();
        UpgradeSphericalShieldPrefabs(shieldMesh);
        UpgradeTailGreenRimMaterial();
        BuildArisuThrusterFlame();
        UpgradeMainSceneShieldsAndLoadout(shieldMesh);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ShieldAndThrusterVfxBuilder] 已完成角色護盾(含 Arisu 全身修復)、四色球型護盾(網格+材質)與 Arisu 機甲噴射火焰升級！");
    }

    // -------------------------------------------------------------------------
    // 1. 升級四色球型護盾材質 (輕透水晶能量罩：清晰分辨藍/黃/綠/紅，同時完整露出內部敵人原材質！)
    // -------------------------------------------------------------------------
    private static void UpgradeSphericalShieldMaterials()
    {
        // Blue：輕透天藍水晶罩
        ConfigureShieldMat(PeroroFolder + "/ChickenShield_Blue.mat",
            baseCol: new Color(0.18f, 0.48f, 0.88f, 1f),
            rimHdr: new Color(0.42f, 0.88f, 1.55f, 1f),
            gridHdr: new Color(0.32f, 0.72f, 1.30f, 1f));

        // Yellow：輕透暖金琥珀罩
        ConfigureShieldMat(PeroroFolder + "/ChickenShield_Yellow.mat",
            baseCol: new Color(0.88f, 0.68f, 0.18f, 1f),
            rimHdr: new Color(1.50f, 1.18f, 0.36f, 1f),
            gridHdr: new Color(1.28f, 0.96f, 0.28f, 1f));

        // Green：輕透薄荷翠綠罩
        ConfigureShieldMat(PeroroFolder + "/ChickenShield_Green.mat",
            baseCol: new Color(0.18f, 0.76f, 0.40f, 1f),
            rimHdr: new Color(0.42f, 1.42f, 0.72f, 1f),
            gridHdr: new Color(0.32f, 1.18f, 0.58f, 1f));

        // Red：輕透珊瑚緋紅罩
        ConfigureShieldMat(PeroroFolder + "/ChickenShield_Red.mat",
            baseCol: new Color(0.86f, 0.22f, 0.22f, 1f),
            rimHdr: new Color(1.52f, 0.46f, 0.40f, 1f),
            gridHdr: new Color(1.26f, 0.36f, 0.32f, 1f));
    }

    private static void ConfigureShieldMat(string path, Color baseCol, Color rimHdr, Color gridHdr)
    {
        Material mat = GetOrCreateMaterial(path, ShieldSphereShaderName);
        mat.SetColor("_BaseColor", baseCol);
        mat.SetColor("_RimColor", rimHdr);
        mat.SetColor("_GridColor", gridHdr);
        mat.SetFloat("_FillAlpha", 0.035f);
        mat.SetFloat("_RimPower", 2.85f);
        mat.SetFloat("_RimAlpha", 0.64f);
        mat.SetFloat("_GridWidth", 0.028f);
        mat.SetFloat("_GridStrength", 0.54f);
        mat.SetFloat("_ScanSpeed", 1.6f);
        mat.SetFloat("_PulseSpeed", 2.8f);
        EditorUtility.SetDirty(mat);
    }

    private static void UpgradeSphericalShieldPrefabs(Mesh shieldMesh)
    {
        foreach (string path in SphericalShieldPrefabs)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool changed = false;
                foreach (ColorShield cs in root.GetComponentsInChildren<ColorShield>(true))
                {
                    SerializedObject so = new SerializedObject(cs);
                    Renderer r = so.FindProperty("sphere").objectReferenceValue as Renderer;
                    if (r is MeshRenderer)
                    {
                        MeshFilter mf = r.GetComponent<MeshFilter>();
                        if (mf != null)
                        {
                            mf.sharedMesh = shieldMesh;
                            changed = true;
                        }
                    }
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }

    // 同步調整 Binah 尾巴綠色貼身護盾為輕透外框 (保持 color.g > r && color.g > b 通過 BinahRedesignBuildTests)
    private static void UpgradeTailGreenRimMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(TailGreenRimMatPath);
        if (mat == null) return;
        Shader shader = Shader.Find("STG/ShieldRim");
        if (mat.shader != shader) mat.shader = shader;
        mat.SetColor("_Color", new Color(0.22f, 1.18f, 0.44f, 1f));
        mat.SetColor("_CoreColor", new Color(0.68f, 1.50f, 0.85f, 1f));
        mat.SetFloat("_RimPower", 2.75f);
        mat.SetFloat("_Intensity", 0.95f);
        mat.SetFloat("_BaseAlpha", 0.0f);
        mat.SetFloat("_Inflate", 0.15f);
        mat.SetFloat("_ScanStrength", 0.14f);
        EditorUtility.SetDirty(mat);
    }

    // -------------------------------------------------------------------------
    // 2. 高質感測地線多面能量球 + 科幻赤道光環網格 (直徑 = 1.0，完全相容原本所有 scale！)
    // -------------------------------------------------------------------------
    private static Mesh GetOrCreateGeodesicShieldMesh()
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ShieldSphereMeshPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh { name = "AnimeShieldSphereMesh" };
        mesh.Clear();

        // Step A: 生成 2 階細分正二十面體 (320 個等邊測地線三角形，零極點擠壓！)
        float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
        List<Vector3> baseVerts = new List<Vector3>
        {
            new Vector3(-1,  t,  0).normalized, new Vector3( 1,  t,  0).normalized,
            new Vector3(-1, -t,  0).normalized, new Vector3( 1, -t,  0).normalized,
            new Vector3( 0, -1,  t).normalized, new Vector3( 0,  1,  t).normalized,
            new Vector3( 0, -1, -t).normalized, new Vector3( 0,  1, -t).normalized,
            new Vector3( t,  0, -1).normalized, new Vector3( t,  0,  1).normalized,
            new Vector3(-t,  0, -1).normalized, new Vector3(-t,  0,  1).normalized,
        };

        List<Vector3[]> faces = new List<Vector3[]>();
        int[,] icoIdx =
        {
            {0,11,5},{0,5,1},{0,1,7},{0,7,10},{0,10,11},
            {1,5,9},{5,11,4},{11,10,2},{10,7,6},{7,1,8},
            {3,9,4},{3,4,2},{3,2,6},{3,6,8},{3,8,9},
            {4,9,5},{2,4,11},{6,2,10},{8,6,7},{9,8,1},
        };
        for (int i = 0; i < 20; i++)
            faces.Add(new[] { baseVerts[icoIdx[i, 0]], baseVerts[icoIdx[i, 1]], baseVerts[icoIdx[i, 2]] });

        // 細分兩次：20 → 80 → 320 面 (晶格大小在實戰俯視鏡頭下最俐落清楚！)
        for (int sub = 0; sub < 2; sub++)
        {
            List<Vector3[]> next = new List<Vector3[]>(faces.Count * 4);
            foreach (Vector3[] f in faces)
            {
                Vector3 a = f[0], b = f[1], c = f[2];
                Vector3 ab = ((a + b) * 0.5f).normalized;
                Vector3 bc = ((b + c) * 0.5f).normalized;
                Vector3 ca = ((c + a) * 0.5f).normalized;
                next.Add(new[] { a, ab, ca });
                next.Add(new[] { b, bc, ab });
                next.Add(new[] { c, ca, bc });
                next.Add(new[] { ab, bc, ca });
            }
            faces = next;
        }

        List<Vector3> verts = new List<Vector3>(faces.Count * 3 + 200);
        List<Vector3> norms = new List<Vector3>(faces.Count * 3 + 200);
        List<Vector2> uv0 = new List<Vector2>(faces.Count * 3 + 200);
        List<Vector2> uv1 = new List<Vector2>(faces.Count * 3 + 200);
        List<int> tris = new List<int>(faces.Count * 3 + 300);

        const float radius = 0.5f;
        foreach (Vector3[] f in faces)
        {
            // 確保順時針朝外 (Unity 左手系)
            Vector3 p0 = f[0], p1 = f[1], p2 = f[2];
            if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), (p0 + p1 + p2)) < 0f)
            {
                Vector3 tmp = p1; p1 = p2; p2 = tmp;
            }
            int idx = verts.Count;
            verts.Add(p0 * radius); verts.Add(p1 * radius); verts.Add(p2 * radius);
            norms.Add(p0); norms.Add(p1); norms.Add(p2);
            // 重心座標寫入 UV0，Shader 可繪製零變形銳利測地線能量晶格！
            uv0.Add(new Vector2(1f, 0f)); uv0.Add(new Vector2(0f, 1f)); uv0.Add(new Vector2(0f, 0f));
            uv1.Add(Vector2.zero); uv1.Add(Vector2.zero); uv1.Add(Vector2.zero);
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
        }

        // Step B: 加上兩道纖細優雅的傾斜科幻赤道光環帶 (uv1.y = 1，勾勒科技感但不遮擋內部敵人！)
        AddTechHaloBand(verts, norms, uv0, uv1, tris, 0.522f, 0.022f, Quaternion.Euler(14f, 0f, 10f), 48);
        AddTechHaloBand(verts, norms, uv0, uv1, tris, 0.520f, 0.015f, Quaternion.Euler(-16f, 0f, -12f), 48);

        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uv0);
        mesh.SetUVs(1, uv1);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        if (isNew) AssetDatabase.CreateAsset(mesh, ShieldSphereMeshPath);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static void AddTechHaloBand(
        List<Vector3> verts, List<Vector3> norms, List<Vector2> uv0, List<Vector2> uv1, List<int> tris,
        float radius, float halfHeight, Quaternion tilt, int segs)
    {
        int baseIdx = verts.Count;
        for (int i = 0; i <= segs; i++)
        {
            float u = (float)i / segs;
            float ang = u * Mathf.PI * 2f;
            Vector3 radial = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            Vector3 pBot = tilt * (radial * radius + Vector3.down * halfHeight);
            Vector3 pTop = tilt * (radial * radius + Vector3.up * halfHeight);
            Vector3 n = (tilt * radial).normalized;

            verts.Add(pBot); verts.Add(pTop);
            norms.Add(n); norms.Add(n);
            uv0.Add(new Vector2(0.5f, 0.5f)); uv0.Add(new Vector2(0.5f, 0.5f));
            uv1.Add(new Vector2(u, 1f)); uv1.Add(new Vector2(u, 1f));
        }

        for (int i = 0; i < segs; i++)
        {
            int a = baseIdx + i * 2;
            tris.Add(a); tris.Add(a + 1); tris.Add(a + 2);
            tris.Add(a + 2); tris.Add(a + 1); tris.Add(a + 3);
        }
    }

    // -------------------------------------------------------------------------
    // 3. Arisu 機甲推進器噴射火焰 (Arisu_ThrusterFlame.prefab)：
    //    對齊 BA 臨戰愛麗絲實機動畫：外層冰青電漿尾焰 + 內部純白馬赫激波芯 + 噴口亮光 + 飛散青光火星
    // -------------------------------------------------------------------------
    public static GameObject BuildArisuThrusterFlame()
    {
        EnsureFolders();
        Mesh plumeMesh = GetOrCreateThrusterPlumeMesh();

        Material outerMat = GetOrCreateMaterial(ThrusterOuterMatPath, "STG/AnimeThrusterFlame");
        outerMat.SetColor("_CoreColor", new Color(2.4f, 3.3f, 4.0f, 1f));
        outerMat.SetColor("_MidColor", new Color(0.24f, 1.75f, 3.60f, 1f));
        outerMat.SetColor("_EdgeColor", new Color(0.05f, 0.58f, 2.75f, 1f));
        outerMat.SetFloat("_ScrollSpeed", 14.5f);
        outerMat.SetFloat("_AnimFps", 18f);
        outerMat.SetFloat("_CoreLength", 0.56f);
        outerMat.SetFloat("_Alpha", 0.95f);
        EditorUtility.SetDirty(outerMat);

        Material coreMat = GetOrCreateMaterial(ThrusterCoreMatPath, "STG/AnimeThrusterFlame");
        coreMat.SetColor("_CoreColor", new Color(4.0f, 4.2f, 4.5f, 1f));
        coreMat.SetColor("_MidColor", new Color(1.6f, 3.2f, 4.2f, 1f));
        coreMat.SetColor("_EdgeColor", new Color(0.35f, 1.9f, 3.8f, 1f));
        coreMat.SetFloat("_ScrollSpeed", 19.0f);
        coreMat.SetFloat("_AnimFps", 18f);
        coreMat.SetFloat("_CoreLength", 0.85f);
        coreMat.SetFloat("_Alpha", 0.98f);
        EditorUtility.SetDirty(coreMat);

        Material nozzleMat = GetOrCreateMaterial(ThrusterNozzleMatPath, "STG/AnimeOrbFlare");
        nozzleMat.SetFloat("_ShapeMode", 0f);
        nozzleMat.SetColor("_CoreColor", new Color(3.6f, 4.0f, 4.4f, 1f));
        nozzleMat.SetColor("_RimColor", new Color(0.32f, 1.85f, 3.6f, 1f));
        nozzleMat.SetColor("_AccentColor", new Color(0.08f, 0.72f, 2.8f, 1f));
        nozzleMat.SetFloat("_CoreRadius", 0.45f);
        nozzleMat.SetFloat("_EdgeFade", 0.14f);
        nozzleMat.SetFloat("_NoiseScale", 4f);
        nozzleMat.SetFloat("_NoiseSpeed", 8f);
        nozzleMat.SetFloat("_NoiseStrength", 0.25f);
        nozzleMat.SetFloat("_AnimFps", 18f);
        nozzleMat.SetFloat("_Alpha", 0.92f);
        nozzleMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        nozzleMat.SetFloat("_DstBlend", (float)BlendMode.One);
        nozzleMat.SetFloat("_Cull", (float)CullMode.Off);
        nozzleMat.SetFloat("_ZWrite", 0f);
        nozzleMat.renderQueue = (int)RenderQueue.Transparent + 26;
        EditorUtility.SetDirty(nozzleMat);

        Texture2D sparkTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SparkNeedleTexPath);
        Material sparkMat = GetOrCreateMaterial(ThrusterSparkMatPath, "Universal Render Pipeline/Particles/Unlit");
        sparkMat.SetTexture("_BaseMap", sparkTex);
        sparkMat.SetColor("_BaseColor", new Color(0.85f, 2.4f, 3.8f, 1f));
        sparkMat.SetFloat("_Surface", 1f);
        sparkMat.SetFloat("_Blend", 2f);
        sparkMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        sparkMat.SetFloat("_DstBlend", (float)BlendMode.One);
        sparkMat.SetFloat("_ZWrite", 0f);
        sparkMat.SetFloat("_Cull", (float)CullMode.Off);
        sparkMat.SetOverrideTag("RenderType", "Transparent");
        sparkMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        sparkMat.renderQueue = (int)RenderQueue.Transparent + 27;
        EditorUtility.SetDirty(sparkMat);

        GameObject root = new GameObject("Arisu_ThrusterFlame");
        try
        {
            // 1. 外層冰青鋼彈電漿主尾焰 (沿 +Z，長 1.25、飽滿膨脹再拉尖)
            AddPlumeChild(root.transform, "OuterPlume", plumeMesh, outerMat, new Vector3(1.18f, 1.18f, 1.28f));
            // 2. 內部白熾馬赫激波高熱核心
            AddPlumeChild(root.transform, "InnerCore", plumeMesh, coreMat, new Vector3(0.56f, 0.56f, 0.72f));
            // 3. 噴嘴口高熱亮核光球 (緊貼噴嘴 z = 0.04)
            GameObject nozzle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            nozzle.name = "NozzleGlow";
            Object.DestroyImmediate(nozzle.GetComponent<Collider>());
            nozzle.transform.SetParent(root.transform, false);
            nozzle.transform.localPosition = new Vector3(0f, 0f, 0.06f);
            nozzle.transform.localScale = new Vector3(0.82f, 0.82f, 0.55f);
            MeshRenderer nr = nozzle.GetComponent<MeshRenderer>();
            nr.sharedMaterial = nozzleMat;
            nr.shadowCastingMode = ShadowCastingMode.Off;
            nr.receiveShadows = false;

            // 4. 高速向後噴射的細碎青白電漿光點 (移動與懸浮時留下鋼彈 GN 粒子尾流！)
            GameObject spGo = new GameObject("JetSparks");
            spGo.transform.SetParent(root.transform, false);
            spGo.transform.localPosition = new Vector3(0f, 0f, 0.15f);
            ParticleSystem ps = spGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule pm = ps.main;
            pm.loop = true;
            pm.playOnAwake = true;
            pm.simulationSpace = ParticleSystemSimulationSpace.World;
            pm.scalingMode = ParticleSystemScalingMode.Hierarchy;
            pm.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            pm.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.8f);
            pm.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.36f);
            pm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.98f, 1f, 1f), new Color(0.20f, 0.78f, 1f, 0.9f));
            pm.maxParticles = 32;
            ParticleSystem.EmissionModule pe = ps.emission;
            pe.rateOverTime = 24f;
            ParticleSystem.ShapeModule psh = ps.shape;
            psh.enabled = true;
            psh.shapeType = ParticleSystemShapeType.Cone;
            psh.angle = 9f;
            psh.radius = 0.18f;
            ParticleSystem.SizeOverLifetimeModule psz = ps.sizeOverLifetime;
            psz.enabled = true;
            psz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            ParticleSystemRenderer psr = spGo.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = sparkMat;
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.velocityScale = 0.08f;
            psr.lengthScale = 2.6f;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;

            return PrefabUtility.SaveAsPrefabAsset(root, ThrusterFlamePrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void AddPlumeChild(Transform parent, string name, Mesh mesh, Material mat, Vector3 scale)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    // 流線型鋼彈推進器電漿噴尾網格 (z = 0 貼合噴嘴、z = 0.18 處飽滿膨脹半徑 0.54、z = 1.0 銳利收尖成 0)
    private static Mesh GetOrCreateThrusterPlumeMesh()
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ThrusterPlumeMeshPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh { name = "Arisu_ThrusterPlumeMesh" };
        mesh.Clear();

        const int segRad = 24;
        const int segLen = 14;
        int cols = segRad + 1;
        int rows = segLen + 1;

        Vector3[] verts = new Vector3[cols * rows];
        Vector3[] norms = new Vector3[verts.Length];
        Vector2[] uvs = new Vector2[verts.Length];

        for (int r = 0; r < rows; r++)
        {
            float v = (float)r / segLen; // 0 = 噴嘴口, 1 = 焰尖
            // 淚滴膨脹再流暢收尖的火箭噴尾包絡線
            float radius = 0.56f * Mathf.Pow(1f - v, 0.85f) * (0.58f + 0.55f * Mathf.Sin(Mathf.Min(v * 3.8f, 1f) * Mathf.PI * 0.5f));
            if (r == rows - 1) radius = 0.002f;

            for (int c = 0; c < cols; c++)
            {
                float u = (float)c / segRad;
                float ang = u * Mathf.PI * 2f;
                Vector3 radial = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                int idx = r * cols + c;
                verts[idx] = new Vector3(radial.x * radius, radial.y * radius, v);
                norms[idx] = (radial + new Vector3(0f, 0f, 0.35f)).normalized;
                uvs[idx] = new Vector2(u, v);
            }
        }

        int[] tris = new int[segRad * segLen * 6];
        int t = 0;
        for (int r = 0; r < segLen; r++)
        {
            for (int c = 0; c < segRad; c++)
            {
                int a = r * cols + c;
                int b = a + cols;
                tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
            }
        }

        mesh.vertices = verts;
        mesh.normals = norms;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateBounds();

        if (isNew) AssetDatabase.CreateAsset(mesh, ThrusterPlumeMeshPath);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // -------------------------------------------------------------------------
    // 4. 更新主場景 (mian game.unity)：
    //    - 重建角色護盾 (含 Arisu 全身 CH0334_Head_Body + CH0334_Arms_Body) 並同步 PlayerLoadout extraObjects
    //    - 把場景上所有 Turret 的球型護盾網格換成 AnimeShieldSphereMesh
    // -------------------------------------------------------------------------
    private static void UpgradeMainSceneShieldsAndLoadout(Mesh shieldMesh)
    {
        Scene activeBefore = EditorSceneManager.GetActiveScene();
        bool alreadyOpen = false;
        Scene mainScene = default;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene sc = SceneManager.GetSceneAt(i);
            if (sc.path == ScenePath) { alreadyOpen = true; mainScene = sc; break; }
        }
        if (!alreadyOpen) mainScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        try
        {
            // (A) 重建玩家藍黃貼身護盾 (含 Arisu 全身 4 個網格)
            ShieldRimBuilder.Build(mainScene);

            // (B) 同步 PlayerLoadout.characters[i].extraObjects，確保切換到 Arisu 時開啟全部 8 個 Rim_CH0334_*！
            foreach (GameObject rootGo in mainScene.GetRootGameObjects())
            {
                PlayerLoadout loadout = rootGo.GetComponentInChildren<PlayerLoadout>(true);
                if (loadout != null)
                {
                    SerializedObject so = new SerializedObject(loadout);
                    SerializedProperty chars = so.FindProperty("characters");
                    for (int i = 0; i < chars.arraySize; i++)
                    {
                        SerializedProperty rig = chars.GetArrayElementAtIndex(i);
                        GameObject model = rig.FindPropertyRelative("model").objectReferenceValue as GameObject;
                        if (model == null) continue;
                        string prefix = "Rim_" + model.name;
                        List<Object> rims = new List<Object>();
                        foreach (SkinnedMeshRenderer smr in loadout.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        {
                            // 只收錄直接掛在藍／黃護盾底下的頂層 Rim_ 物件 (動態型態子部件如 Toki 的 A_Body/B_Body/Machine 已掛在主 Rim 底下連動)
                            if (smr.name.StartsWith(prefix) && (smr.transform.parent == null || !smr.transform.parent.name.StartsWith("Rim_")))
                            {
                                rims.Add(smr.gameObject);
                                smr.gameObject.SetActive(i == 0);
                            }
                        }
                        SerializedProperty extras = rig.FindPropertyRelative("extraObjects");
                        extras.arraySize = rims.Count;
                        for (int r = 0; r < rims.Count; r++)
                            extras.GetArrayElementAtIndex(r).objectReferenceValue = rims[r];
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                // (C) 更新場景上所有砲台／敵人的球型護盾網格
                foreach (ColorShield cs in rootGo.GetComponentsInChildren<ColorShield>(true))
                {
                    SerializedObject cso = new SerializedObject(cs);
                    Renderer r = cso.FindProperty("sphere").objectReferenceValue as Renderer;
                    if (r is MeshRenderer)
                    {
                        MeshFilter mf = r.GetComponent<MeshFilter>();
                        if (mf != null) mf.sharedMesh = shieldMesh;
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(mainScene);
            EditorSceneManager.SaveScene(mainScene);
        }
        finally
        {
            if (!alreadyOpen) EditorSceneManager.CloseScene(mainScene, true);
            if (activeBefore.IsValid()) EditorSceneManager.SetActiveScene(activeBefore);
        }
    }

    private static Material GetOrCreateMaterial(string path, string shaderName)
    {
        Shader shader = Shader.Find(shaderName);
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }
        return mat;
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(ShieldFolder)) AssetDatabase.CreateFolder("Assets/STG game/resources/prefab", "Shield");
        if (!AssetDatabase.IsValidFolder(CharFolder)) AssetDatabase.CreateFolder("Assets/STG game/resources/prefab", "Characters");
    }
}
#endif
