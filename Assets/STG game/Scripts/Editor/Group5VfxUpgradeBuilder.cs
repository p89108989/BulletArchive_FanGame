using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Group 5 道具類特效升級：
/// 1. 道具箱場上地板光圈（淡淡綠光）：使用 STG/ItemGroundHalo 套用至 HealPack、EnergyBox、BuffBox、DroneChargePickup。
/// 2. 道具撿取特效（HealPack_Pickup.prefab）：多層次蔚藍檔案動漫風格撿取爆發（擴散清透綠環 + 中心星芒閃光 + 上升翡翠光絲 + 飄升菱形星點），
///    並補齊 EnergyBox.prefab 原本遺漏的 pickupEffect 參照。
/// 3. 同步微調三色掉落光柱材質（Fx_Beam / Fx_Beam_Green / Fx_Beam_Blue）以配合升級版 STG/FxSprite Beam 著色器。
/// </summary>
public static class Group5VfxUpgradeBuilder
{
    private const string HealPackDir = "Assets/STG game/resources/prefab/HealPack";
    private const string VfxDir = HealPackDir + "/Vfx";

    private const string HealPackPrefabPath = HealPackDir + "/HealPack.prefab";
    private const string BuffBoxPrefabPath = HealPackDir + "/BuffBox.prefab";
    private const string EnergyBoxPrefabPath = "Assets/STG game/resources/prefab/Perorozilla/EnergyBox.prefab";
    private const string DroneChargePrefabPath = "Assets/STG game/resources/prefab/DroneStrike/DroneChargePickup.prefab";
    private const string PickupPrefabPath = HealPackDir + "/HealPack_Pickup.prefab";

    private const string GroundHaloMatPath = HealPackDir + "/ItemBox_GroundHalo.mat";

    [MenuItem("Tools/STG/Upgrade Group 5 Item VFX")]
    public static void BuildAll()
    {
        EnsureFolder(VfxDir);

        // 1. 生成撿取特效用的高解析度程式紋理
        Texture2D ringTex = CreateOrUpdatePng(VfxDir + "/ItemPickup_Ring.png", 256, BuildRingPixels);
        Texture2D starTex = CreateOrUpdatePng(VfxDir + "/ItemPickup_StarFlash.png", 256, BuildStarPixels);
        Texture2D streakTex = CreateOrUpdatePng(VfxDir + "/ItemPickup_Streak.png", 128, BuildStreakPixels);

        // 2. 建立粒子材質（BaseColor 保持純白，由粒子漸層精準控制白核→清透薄荷翡翠綠，避免重複相乘變濁）
        Material ringMat = CreateOrUpdateParticleMat(VfxDir + "/ItemPickup_Ring.mat", ringTex, Color.white);
        Material starMat = CreateOrUpdateParticleMat(VfxDir + "/ItemPickup_StarFlash.mat", starTex, Color.white);
        Material streakMat = CreateOrUpdateParticleMat(VfxDir + "/ItemPickup_Streak.mat", streakTex, Color.white);
        Material glintMat = CreateOrUpdateParticleMat(VfxDir + "/ItemPickup_Glint.mat", starTex, Color.white);

        // 3. 建立淡淡綠光地板光圈材質（STG/ItemGroundHalo）
        Material groundHaloMat = CreateOrUpdateGroundHaloMat();

        // 4. 微調光柱材質（保留原色特徵，強化白核與清透光澤）
        TuneBeamMaterial(HealPackDir + "/Fx_Beam_Green.mat", new Color(0.20f, 0.96f, 0.42f, 1f), 0.76f);
        TuneBeamMaterial(HealPackDir + "/Fx_Beam.mat", new Color(1.00f, 0.24f, 0.64f, 1f), 0.76f);
        TuneBeamMaterial(HealPackDir + "/Fx_Beam_Blue.mat", new Color(0.26f, 0.72f, 1.00f, 1f), 0.76f);

        // 5. 升級撿取特效 Prefab（HealPack_Pickup.prefab）
        GameObject pickupPrefab = UpgradePickupPrefab(ringMat, starMat, streakMat, glintMat);

        // 6. 為四個場上道具箱套用淡淡綠光地板光圈 + 確認 pickupEffect 接線
        UpdateItemBoxPrefab(HealPackPrefabPath, groundHaloMat, pickupPrefab, 7.0f, "HealPack");
        UpdateItemBoxPrefab(BuffBoxPrefabPath, groundHaloMat, pickupPrefab, 7.0f, "BuffBox");
        UpdateItemBoxPrefab(EnergyBoxPrefabPath, groundHaloMat, pickupPrefab, 7.0f, "EnergyBox");
        UpdateItemBoxPrefab(DroneChargePrefabPath, groundHaloMat, pickupPrefab, 6.2f, "DroneChargePickup");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Group5VfxUpgradeBuilder] Upgraded drop beams, item box soft-green ground halos, and HealPack_Pickup burst.");
    }

    private static Material CreateOrUpdateGroundHaloMat()
    {
        Shader shader = Shader.Find("STG/ItemGroundHalo");
        if (shader == null)
            throw new System.InvalidOperationException("Shader 'STG/ItemGroundHalo' not found!");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(GroundHaloMatPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, GroundHaloMatPath);
        }
        else
        {
            mat.shader = shader;
        }

        // 淡淡的清新翠綠光圈（刻意壓低藍通道避免融入亮青色甲板，內暈保持柔淡、外圈細緻清晰）
        mat.SetColor("_Color", new Color(0.05f, 0.80f, 0.28f, 1.0f));
        mat.SetColor("_CoreColor", new Color(0.68f, 1.0f, 0.74f, 1.0f));
        mat.SetFloat("_Alpha", 0.74f);
        mat.SetFloat("_RingRadius", 0.76f);
        mat.SetFloat("_RingWidth", 0.055f);
        mat.SetFloat("_OuterArcRadius", 0.89f);
        mat.SetFloat("_SpinSpeed", 0.55f);
        mat.SetFloat("_PulseSpeed", 2.4f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void TuneBeamMaterial(string path, Color color, float whiteCore)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) return;
        mat.SetColor("_Color", color);
        mat.SetFloat("_Alpha", 1.0f);
        mat.SetFloat("_Shape", 5.0f);
        mat.SetFloat("_Billboard", 2.0f);
        mat.SetFloat("_WhiteCore", whiteCore);
        EditorUtility.SetDirty(mat);
    }

    private static GameObject UpgradePickupPrefab(Material ringMat, Material starMat, Material streakMat, Material glintMat)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PickupPrefabPath);
        try
        {
            root.SetActive(true);

            // 移除舊的 FxSpriteBurst 與舊子物件
            FxSpriteBurst oldBurst = root.GetComponent<FxSpriteBurst>();
            if (oldBurst != null) Object.DestroyImmediate(oldBurst);

            for (int i = root.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

            // Layer 1 (Root): 地面擴散清透翡翠光環
            ParticleSystem rootPs = GetOrAdd<ParticleSystem>(root);
            ConfigureShockwaveRing(rootPs, ringMat, isRoot: true);

            // Layer 2: 中心清爽星芒閃光
            GameObject flashGo = new GameObject("PickupCoreFlash");
            flashGo.transform.SetParent(root.transform, false);
            flashGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            ParticleSystem flashPs = flashGo.AddComponent<ParticleSystem>();
            ConfigureCoreFlash(flashPs, starMat);

            // Layer 3: 上升清透翡翠光絲（從地面光環往上升起的舒爽獲得感，不往下穿透地面）
            GameObject ribbonGo = new GameObject("PickupLightRibbons");
            ribbonGo.transform.SetParent(root.transform, false);
            ribbonGo.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            ParticleSystem ribbonPs = ribbonGo.AddComponent<ParticleSystem>();
            ConfigureRisingRibbons(ribbonPs, streakMat);

            // Layer 4: 飄升菱形星點閃爍
            GameObject glintGo = new GameObject("PickupGlints");
            glintGo.transform.SetParent(root.transform, false);
            glintGo.transform.localPosition = new Vector3(0f, 0.90f, 0f);
            ParticleSystem glintPs = glintGo.AddComponent<ParticleSystem>();
            ConfigureRisingGlints(glintPs, glintMat);

            PrefabUtility.SaveAsPrefabAsset(root, PickupPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return AssetDatabase.LoadAssetAtPath<GameObject>(PickupPrefabPath);
    }

    private static void ConfigureShockwaveRing(ParticleSystem ps, Material mat, bool isRoot)
    {
        var main = ps.main;
        main.duration = 0.68f;
        main.loop = false;
        main.playOnAwake = true;
        main.startDelay = 0f;
        main.startLifetime = 0.42f;
        main.startSpeed = 0f;
        main.startSize = 2.4f;
        main.startColor = Color.white;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 4;
        main.stopAction = isRoot ? ParticleSystemStopAction.Destroy : ParticleSystemStopAction.None;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0.0f, 1),
            new ParticleSystem.Burst(0.06f, 1)
        });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.01f;
        shape.position = new Vector3(0f, 0.22f, 0f);

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.50f, 4.5f, 4.5f),
            new Keyframe(0.45f, 2.05f, 1.8f, 1.8f),
            new Keyframe(1f, 2.75f, 0.4f, 0.4f));
        sol.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.76f, 1.0f, 0.78f), 0.0f),
                new GradientColorKey(new Color(0.08f, 0.86f, 0.32f), 0.35f),
                new GradientColorKey(new Color(0.04f, 0.70f, 0.24f), 1.0f)
            },
            new[]
            {
                new GradientAlphaKey(0.96f, 0.0f),
                new GradientAlphaKey(0.80f, 0.42f),
                new GradientAlphaKey(0.0f, 1.0f)
            });
        col.color = g;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sortingFudge = 0f;
    }

    private static void ConfigureCoreFlash(ParticleSystem ps, Material mat)
    {
        var main = ps.main;
        main.duration = 0.35f;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = 0.26f;
        main.startSpeed = 0f;
        main.startSize = 3.8f;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 0.25f);
        main.startColor = Color.white;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 4;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

        var shape = ps.shape;
        shape.enabled = false;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 0.35f, 5.0f, 5.0f),
            new Keyframe(0.28f, 1.15f, 0.2f, -1.2f),
            new Keyframe(1f, 0.20f, -1.0f, -1.0f));
        sol.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.95f, 1.0f, 0.92f), 0.0f),
                new GradientColorKey(new Color(0.12f, 0.88f, 0.36f), 0.45f),
                new GradientColorKey(new Color(0.06f, 0.72f, 0.26f), 1.0f)
            },
            new[]
            {
                new GradientAlphaKey(0.98f, 0.0f),
                new GradientAlphaKey(0.82f, 0.42f),
                new GradientAlphaKey(0.0f, 1.0f)
            });
        col.color = g;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sortingFudge = -1f;
    }

    private static void ConfigureRisingRibbons(ParticleSystem ps, Material mat)
    {
        var main = ps.main;
        main.duration = 0.55f;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.48f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(9.0f, 14.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.44f);
        main.startColor = Color.white;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 16;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0.0f, 7),
            new ParticleSystem.Burst(0.05f, 4)
        });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 7f;
        shape.radius = 1.45f;
        shape.radiusThickness = 0.45f;
        shape.rotation = new Vector3(-90f, 0f, 0f); // 朝 +Y 往上噴出

        var vel = ps.limitVelocityOverLifetime;
        vel.enabled = true;
        vel.limit = 4.5f;
        vel.dampen = 0.25f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.84f, 1.0f, 0.82f), 0.0f),
                new GradientColorKey(new Color(0.10f, 0.88f, 0.34f), 0.40f),
                new GradientColorKey(new Color(0.05f, 0.72f, 0.24f), 1.0f)
            },
            new[]
            {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(0.96f, 0.14f),
                new GradientAlphaKey(0.80f, 0.58f),
                new GradientAlphaKey(0.0f, 1.0f)
            });
        col.color = g;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.cameraVelocityScale = 0f;
        renderer.velocityScale = 0.12f;
        renderer.lengthScale = 2.4f;
        renderer.pivot = new Vector3(0.45f, 0f, 0f); // 讓光絲尾端接在發射點上方，不往下穿透地板
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static void ConfigureRisingGlints(ParticleSystem ps, Material mat)
    {
        var main = ps.main;
        main.duration = 0.65f;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.64f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(4.2f, 8.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
        main.startColor = Color.white;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 18;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0.0f, 9),
            new ParticleSystem.Burst(0.08f, 5)
        });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 26f;
        shape.radius = 1.65f;
        shape.radiusThickness = 0.75f;
        shape.rotation = new Vector3(-90f, 0f, 0f); // 朝 +Y 往上飄升

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 0.45f),
            new Keyframe(0.28f, 1.08f),
            new Keyframe(0.72f, 0.85f),
            new Keyframe(1f, 0.0f));
        sol.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.95f, 1.0f, 0.88f), 0.0f),
                new GradientColorKey(new Color(0.14f, 0.88f, 0.36f), 0.45f),
                new GradientColorKey(new Color(0.06f, 0.74f, 0.26f), 1.0f)
            },
            new[]
            {
                new GradientAlphaKey(0.98f, 0.0f),
                new GradientAlphaKey(0.92f, 0.58f),
                new GradientAlphaKey(0.0f, 1.0f)
            });
        col.color = g;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sortingFudge = -0.5f;
    }

    private static void UpdateItemBoxPrefab(string prefabPath, Material groundHaloMat, GameObject pickupPrefab, float haloSize, string componentTypeName)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            Transform glowTr = root.transform.Find("GroundGlow");
            if (glowTr == null)
            {
                GameObject glowGo = new GameObject("GroundGlow");
                glowGo.transform.SetParent(root.transform, false);
                glowTr = glowGo.transform;
            }

            glowTr.localPosition = new Vector3(0f, 0.15f, 0f);
            glowTr.localRotation = Quaternion.Euler(90f, 0f, 0f);
            glowTr.localScale = new Vector3(haloSize, haloSize, 1f);

            MeshFilter mf = GetOrAdd<MeshFilter>(glowTr.gameObject);
            mf.sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");

            MeshRenderer mr = GetOrAdd<MeshRenderer>(glowTr.gameObject);
            mr.sharedMaterial = groundHaloMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            // 確保道具元件有接上 pickupEffect
            Component comp = root.GetComponent(componentTypeName);
            if (comp != null && pickupPrefab != null)
            {
                SerializedObject so = new SerializedObject(comp);
                SerializedProperty prop = so.FindProperty("pickupEffect");
                if (prop != null)
                {
                    prop.objectReferenceValue = pickupPrefab;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    private static Material CreateOrUpdateParticleMat(string path, Texture2D tex, Color baseColor)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Surface", 1f); // Transparent
        mat.SetFloat("_Blend", 0f);   // Alpha (SrcAlpha OneMinusSrcAlpha)
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", 0f);
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Texture2D CreateOrUpdatePng(string assetPath, int size, System.Func<int, Color32[]> pixelBuilder)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixelBuilder(size));
        tex.Apply();

        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
        File.WriteAllBytes(fullPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }

    // 清爽戰術擴散圓環：外緣銳利發光細環 + 柔和內側漸層尾韻
    private static Color32[] BuildRingPixels(int size)
    {
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                if (r >= 1f)
                {
                    pixels[y * size + x] = new Color32(255, 255, 255, 0);
                    continue;
                }

                float outerEdge = SmoothStep(0.98f, 0.90f, r);
                float crispRim = Mathf.Exp(-Mathf.Pow((r - 0.87f) / 0.055f, 2f));
                float innerTrail = SmoothStep(0.45f, 0.86f, r) * SmoothStep(0.95f, 0.85f, r) * 0.55f;
                float secondaryRing = Mathf.Exp(-Mathf.Pow((r - 0.68f) / 0.025f, 2f)) * 0.35f;

                float alpha = Mathf.Clamp01((crispRim + innerTrail + secondaryRing) * outerEdge);
                float whiteMix = Mathf.Clamp01(crispRim * 0.85f);
                byte rCh = (byte)Mathf.RoundToInt(Mathf.Lerp(175f, 255f, whiteMix));
                byte gCh = 255;
                byte bCh = (byte)Mathf.RoundToInt(Mathf.Lerp(205f, 255f, whiteMix));
                byte aCh = (byte)Mathf.RoundToInt(alpha * 255f);
                pixels[y * size + x] = new Color32(rCh, gCh, bCh, aCh);
            }
        }
        return pixels;
    }

    // 動漫風格銳利四角星芒 + 緊實白核（清透不糊成一片）
    private static Color32[] BuildStarPixels(int size)
    {
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float ax = Mathf.Abs(u);
                float ay = Mathf.Abs(v);

                // 銳利四角星芒（細長、乾淨）
                float rayH = Mathf.Exp(-ay * 20f) * Mathf.Clamp01(1f - ax * 1.04f);
                float rayV = Mathf.Exp(-ax * 20f) * Mathf.Clamp01(1f - ay * 1.04f);
                // 細緻 45 度短芒
                float d1 = Mathf.Abs(u + v) * 0.7071f;
                float d2 = Mathf.Abs(u - v) * 0.7071f;
                float diag = (Mathf.Exp(-d1 * 26f) * Mathf.Clamp01(1f - d2 * 2.4f) +
                              Mathf.Exp(-d2 * 26f) * Mathf.Clamp01(1f - d1 * 2.4f)) * 0.42f;
                float core = Mathf.Exp(-r * r * 28f);
                float halo = Mathf.Exp(-r * r * 9.5f) * 0.24f;
                float edgeFade = SmoothStep(1.0f, 0.86f, r);

                float alpha = Mathf.Clamp01((rayH + rayV + diag + core + halo) * edgeFade);
                float whiteMix = Mathf.Clamp01(core * 1.2f + (rayH + rayV) * 0.78f);
                byte rCh = (byte)Mathf.RoundToInt(Mathf.Lerp(110f, 255f, whiteMix));
                byte gCh = 255;
                byte bCh = (byte)Mathf.RoundToInt(Mathf.Lerp(175f, 255f, whiteMix));
                byte aCh = (byte)Mathf.RoundToInt(alpha * 255f);
                pixels[y * size + x] = new Color32(rCh, gCh, bCh, aCh);
            }
        }
        return pixels;
    }

    // 俐落上升光絲（Unity Stretch 粒子沿 U 軸延伸：u=0 為前端亮白尖頭、u=1 為修長尾端）
    private static Color32[] BuildStreakPixels(int size)
    {
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float headToTail = (x + 0.5f) / size; // 0 = 前端(上方), 1 = 尾端(下方)
                float t = 1f - headToTail;            // 1 = 前端, 0 = 尾端
                float width = Mathf.Lerp(0.10f, 0.30f, Mathf.Pow(t, 0.55f)) * SmoothStep(1.0f, 0.86f, t);
                float cross = Mathf.Exp(-Mathf.Pow(v / Mathf.Max(0.03f, width), 2f));
                float along = SmoothStep(0.0f, 0.58f, t) * SmoothStep(1.0f, 0.90f, t);

                float alpha = Mathf.Clamp01(cross * along * 1.15f);
                float whiteMix = Mathf.Clamp01(cross * SmoothStep(0.42f, 0.94f, t));
                byte rCh = (byte)Mathf.RoundToInt(Mathf.Lerp(120f, 255f, whiteMix));
                byte gCh = 255;
                byte bCh = (byte)Mathf.RoundToInt(Mathf.Lerp(180f, 255f, whiteMix));
                byte aCh = (byte)Mathf.RoundToInt(alpha * 255f);
                pixels[y * size + x] = new Color32(rCh, gCh, bCh, aCh);
            }
        }
        return pixels;
    }

    private static float SmoothStep(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    private static void EnsureFolder(string assetPath)
    {
        string[] parts = assetPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
