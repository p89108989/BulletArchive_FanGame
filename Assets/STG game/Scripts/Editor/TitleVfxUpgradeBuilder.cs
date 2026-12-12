using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 全面升級 Title.unity 開場主視覺特效（不更動 TitleWakamo_ClickHex 六角粒子特效）：
/// 1. Perorozilla 雙眼雷射（Laser_FX_Eye_L_DM / R_DM）：升級為新版賽璐珞波狀光束（STG/AnimeBeamCore 雙層 + AnimeOrbFlare 亮眼與落點核心）
/// 2. Binah 蓄力光炮（Cannon）：升級為集中金橙光柱（STG/AnimeBeamCore 雙層）+ 俐落克制的黑紅雷電（STG/BeamDarkLightning）+ 炮口黑弧與核心
/// 3. 落點爆炸（CannonExplosion / LaserExplosion）：移除舊平塗橙色同心圓球，改建多層次蔚藍檔案定格動畫爆炸
///    （賽璐珞沙塵雲團 ToonDust + 漫畫尖刺爆炎皇冠 + 雙重衝擊波環 + 放射能量碎芒）
/// 4. 氣墊船導彈尾焰（Missile_0 / Missile_1）：升級為 STG/AnimeThrusterFlame 錐形電漿噴焰 + 動漫推進尾煙
/// 5. Rio 滑步沙塵（Rio/SlideDust）：升級為 STG/ToonDust 暖沙賽璐珞塵雲
/// </summary>
public static class TitleVfxUpgradeBuilder
{
    private const string TitleScenePath = "Assets/STG game/Scenes/Title.unity";
    private const string OutDir = "Assets/STG game/resources/prefab/TitleVFX";
    private const string AnimeBeamDir = "Assets/STG game/resources/prefab/AnimeBeam";

    [MenuItem("Tools/STG/Upgrade Title Scene VFX")]
    public static void UpgradeTitleScene()
    {
        EnsureFolder(OutDir);

        // 1. 建立共用錐形噴焰網格與所有 Title 專用升級材質（開啟 _UseCustomTime 配合慢動作定格）
        Mesh coneMesh = CreateOrUpdateFlameConeMesh(OutDir + "/Title_FlameCone_Mesh.asset");
        Mesh quadMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        Mesh sphereMesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");

        // Perorozilla 雷射材質（壓實白核並強化鮮明鈷青色階，確保在晴朗藍天與白身上依然俐落顯色）
        Material peroroCoreMat = CloneOrCreate(AnimeBeamDir + "/Peroro_BeamCore.mat", OutDir + "/Title_PeroroCore.mat", "STG/AnimeBeamCore");
        ConfigureTitleBeamMat(peroroCoreMat, axisY: true, startFade: 0.02f, endFade: 0.03f);
        peroroCoreMat.SetFloat("_CoreSize", 0.34f);
        peroroCoreMat.SetColor("_MidColor", new Color(0.08f, 1.10f, 2.30f, 1f));
        peroroCoreMat.SetColor("_OuterColor", new Color(0.03f, 0.38f, 1.65f, 1f));
        EditorUtility.SetDirty(peroroCoreMat);

        Material peroroJacketMat = CloneOrCreate(AnimeBeamDir + "/Peroro_BeamWaveJacket.mat", OutDir + "/Title_PeroroWaveJacket.mat", "STG/AnimeBeamCore");
        ConfigureTitleBeamMat(peroroJacketMat, axisY: true, startFade: 0.03f, endFade: 0.04f);
        peroroJacketMat.SetColor("_MidColor", new Color(0.10f, 1.25f, 2.40f, 1f));
        peroroJacketMat.SetColor("_OuterColor", new Color(0.04f, 0.45f, 1.80f, 1f));
        EditorUtility.SetDirty(peroroJacketMat);

        Material peroroEyeMat = CloneOrCreate(AnimeBeamDir + "/Peroro_EyeBallHDR.mat", OutDir + "/Title_PeroroEyeOrb.mat", "STG/AnimeOrbFlare");
        EnableCustomTime(peroroEyeMat);

        // Binah 光炮材質
        Material binahCoreMat = CloneOrCreate(AnimeBeamDir + "/Binah_BeamCore.mat", OutDir + "/Title_BinahCore.mat", "STG/AnimeBeamCore");
        ConfigureTitleBeamMat(binahCoreMat, axisY: true, startFade: 0.02f, endFade: 0.03f);

        Material binahJacketMat = CloneOrCreate(AnimeBeamDir + "/Binah_BeamFireJacket.mat", OutDir + "/Title_BinahFireJacket.mat", "STG/AnimeBeamCore");
        ConfigureTitleBeamMat(binahJacketMat, axisY: true, startFade: 0.03f, endFade: 0.04f);

        Material binahLightningMat = CloneOrCreate(AnimeBeamDir + "/Binah_DarkLightning_Inner.mat", OutDir + "/Title_BinahDarkLightning.mat", "STG/BeamDarkLightning");
        EnableCustomTime(binahLightningMat);

        Material binahOrbMat = CloneOrCreate(AnimeBeamDir + "/Binah_ChargeOrbHDR.mat", OutDir + "/Title_BinahOrb.mat", "STG/AnimeOrbFlare");
        EnableCustomTime(binahOrbMat);

        Material binahCrescentMat = CloneOrCreate(AnimeBeamDir + "/Binah_MuzzleDarkCrescent.mat", OutDir + "/Title_BinahDarkCrescent.mat", "STG/AnimeOrbFlare");
        EnableCustomTime(binahCrescentMat);

        // 爆炸材質（三階賽璐珞沙塵雲團 STG/ToonDust：Binah 暖金沙爆 / Perorozilla 青白沙爆）
        Material dustWarmMat = CreateOrUpdateToonDustMat(
            OutDir + "/Title_ExplosionDust_Warm.mat",
            lightCol: new Color(1.00f, 0.90f, 0.72f, 1f),
            midCol:   new Color(0.86f, 0.67f, 0.46f, 1f),
            shadeCol: new Color(0.52f, 0.35f, 0.22f, 1f),
            rimCol:   new Color(1.00f, 0.86f, 0.52f, 1f),
            alpha: 0.94f, seed: 1.7f);

        Material dustCoolMat = CreateOrUpdateToonDustMat(
            OutDir + "/Title_ExplosionDust_Cool.mat",
            lightCol: new Color(0.95f, 0.94f, 0.88f, 1f),
            midCol:   new Color(0.76f, 0.74f, 0.66f, 1f),
            shadeCol: new Color(0.46f, 0.48f, 0.50f, 1f),
            rimCol:   new Color(0.42f, 0.92f, 1.00f, 1f),
            alpha: 0.92f, seed: 4.3f);

        Material cannonCrownMat = CreateOrUpdateSpikyCrownMat(
            OutDir + "/Title_CannonCrown.mat",
            core: new Color(1.60f, 1.55f, 1.30f, 1f),
            rim: new Color(1.45f, 0.95f, 0.18f, 1f),
            accent: new Color(1.15f, 0.34f, 0.06f, 1f),
            rayCount: 10f);

        Material laserCrownMat = CreateOrUpdateSpikyCrownMat(
            OutDir + "/Title_LaserCrown.mat",
            core: new Color(1.65f, 1.75f, 1.85f, 1f),
            rim: new Color(0.28f, 1.15f, 1.65f, 1f),
            accent: new Color(0.08f, 0.56f, 1.35f, 1f),
            rayCount: 10f);

        Material cannonRingMat = CreateOrUpdateShockRingMat(
            OutDir + "/Title_CannonRing.mat",
            core: new Color(1.6f, 1.45f, 1.0f, 1f),
            rim: new Color(1.3f, 0.72f, 0.14f, 1f),
            accent: new Color(0.95f, 0.28f, 0.08f, 1f));

        Material laserRingMat = CreateOrUpdateShockRingMat(
            OutDir + "/Title_LaserRing.mat",
            core: new Color(1.6f, 1.7f, 1.8f, 1f),
            rim: new Color(0.22f, 1.15f, 1.65f, 1f),
            accent: new Color(0.08f, 0.58f, 1.35f, 1f));

        Material goldShardMat = CreateOrUpdateFlameMat(
            OutDir + "/Title_BlastShard_Gold.mat",
            core: new Color(1.7f, 1.6f, 1.3f, 1f),
            mid: new Color(1.35f, 0.85f, 0.18f, 1f),
            edge: new Color(0.95f, 0.28f, 0.05f, 1f),
            alphaBlend: true);

        Material cyanShardMat = CreateOrUpdateFlameMat(
            OutDir + "/Title_BlastShard_Cyan.mat",
            core: new Color(1.7f, 1.8f, 1.9f, 1f),
            mid: new Color(0.25f, 1.15f, 1.65f, 1f),
            edge: new Color(0.06f, 0.50f, 1.25f, 1f),
            alphaBlend: true);

        // 導彈噴焰與尾煙材質（俐落炙橘紅噴焰＋柔和暖灰尾煙，不喧賓奪主）
        Material missileFlameMat = CreateOrUpdateFlameMat(
            OutDir + "/Title_MissileFlame.mat",
            core: new Color(1.65f, 1.55f, 1.15f, 1f),
            mid: new Color(1.40f, 0.62f, 0.08f, 1f),
            edge: new Color(0.98f, 0.16f, 0.02f, 1f),
            alphaBlend: true);
        missileFlameMat.SetFloat("_CoreLength", 0.42f);
        EditorUtility.SetDirty(missileFlameMat);

        Material missileSmokeMat = CreateOrUpdateToonDustMat(
            OutDir + "/Title_MissileSmoke.mat",
            lightCol: new Color(0.98f, 0.97f, 0.95f, 1f),
            midCol:   new Color(0.84f, 0.85f, 0.88f, 1f),
            shadeCol: new Color(0.58f, 0.62f, 0.68f, 1f),
            rimCol:   new Color(1.00f, 0.98f, 0.94f, 1f),
            alpha: 0.86f, seed: 2.9f);

        // Rio 滑步沙塵材質
        Material rioDustMat = CreateOrUpdateToonDustMat(
            OutDir + "/Title_RioSlideDust.mat",
            lightCol: new Color(0.98f, 0.90f, 0.74f, 1f),
            midCol:   new Color(0.86f, 0.72f, 0.54f, 1f),
            shadeCol: new Color(0.62f, 0.48f, 0.34f, 1f),
            rimCol:   new Color(1.00f, 0.94f, 0.80f, 1f),
            alpha: 0.85f, seed: 6.1f);

        AssetDatabase.SaveAssets();

        // 2. 開啟 Title.unity 並就地升級所有特效（不動 TitleWakamo_ClickHex！）
        string prevScene = EditorSceneManager.GetActiveScene().path;
        Scene scene = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);
        try
        {
            // A. Perorozilla 雙眼雷射
            UpgradePeroroLaser(GameObject.Find("Laser_FX_Eye_L_DM"), peroroCoreMat, peroroJacketMat, peroroEyeMat);
            UpgradePeroroLaser(GameObject.Find("Laser_FX_Eye_R_DM"), peroroCoreMat, peroroJacketMat, peroroEyeMat);

            // B. Binah 金黑光炮
            UpgradeBinahCannon(GameObject.Find("Cannon"), binahCoreMat, binahJacketMat, binahLightningMat, binahOrbMat, binahCrescentMat, quadMesh);

            // C. 兩處落點爆炸（移除舊平塗橙球，改建多層次動畫定格爆炸）
            RebuildAnimeExplosion(
                GameObject.Find("CannonExplosion"),
                isBinah: true,
                sphereMesh, quadMesh, coneMesh,
                dustWarmMat, binahOrbMat, cannonCrownMat, cannonRingMat, binahCrescentMat, goldShardMat);

            RebuildAnimeExplosion(
                GameObject.Find("LaserExplosion"),
                isBinah: false,
                sphereMesh, quadMesh, coneMesh,
                dustCoolMat, peroroEyeMat, laserCrownMat, laserRingMat, null, cyanShardMat);

            // D. 導彈尾焰（Missile_0 / Missile_1）
            UpgradeMissileExhaust(GameObject.Find("Missile_0"), coneMesh, quadMesh, missileFlameMat, missileSmokeMat);
            UpgradeMissileExhaust(GameObject.Find("Missile_1"), coneMesh, quadMesh, missileFlameMat, missileSmokeMat);

            // E. Rio 滑步沙塵
            UpgradeRioSlideDust(GameObject.Find("Rio"), rioDustMat);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (!string.IsNullOrEmpty(prevScene) && prevScene != TitleScenePath)
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[TitleVfxUpgradeBuilder] Upgraded all Title.unity VFX (Perorozilla lasers, Binah cannon, anime explosions, missile exhausts, Rio slide dust). TitleWakamo_ClickHex untouched.");
    }

    // ==================== 各區塊升級邏輯 ====================

    private static void UpgradePeroroLaser(GameObject root, Material coreMat, Material jacketMat, Material orbMat)
    {
        if (root == null) return;
        List<Renderer> timed = new List<Renderer>();

        Transform beam = root.transform.Find("Beam");
        if (beam != null)
        {
            MeshRenderer mr = beam.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = coreMat;
                timed.Add(mr);
            }

            // 外層波狀賽璐珞光膜（跟著 Beam 一起被 IntroBeam 縮放旋轉！）
            Mesh beamMesh = beam.GetComponent<MeshFilter>()?.sharedMesh;
            Transform jacket = beam.Find("WaveJacket");
            if (jacket == null)
            {
                GameObject jGo = new GameObject("WaveJacket");
                jGo.transform.SetParent(beam, false);
                jacket = jGo.transform;
            }
            jacket.localPosition = Vector3.zero;
            jacket.localRotation = Quaternion.identity;
            jacket.localScale = new Vector3(1.42f, 1.0f, 1.42f);
            MeshFilter jmf = GetOrAdd<MeshFilter>(jacket.gameObject);
            if (beamMesh != null) jmf.sharedMesh = beamMesh;
            MeshRenderer jmr = GetOrAdd<MeshRenderer>(jacket.gameObject);
            jmr.sharedMaterial = jacketMat;
            jmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            jmr.receiveShadows = false;
            timed.Add(jmr);
        }

        Transform muzzle = root.transform.Find("Muzzle");
        if (muzzle != null)
        {
            MeshRenderer mr = muzzle.GetComponent<MeshRenderer>();
            if (mr != null) { mr.sharedMaterial = orbMat; timed.Add(mr); }
            muzzle.localScale = Vector3.one * 2.85f;
        }

        Transform impact = root.transform.Find("Impact");
        if (impact != null)
        {
            MeshRenderer mr = impact.GetComponent<MeshRenderer>();
            if (mr != null) { mr.sharedMaterial = orbMat; timed.Add(mr); }
            impact.localScale = new Vector3(4.2f, 2.2f, 4.2f);
        }

        // 收細一點點讓雙眼波光束更俐落有能量集中感
        IntroBeam ib = root.GetComponent<IntroBeam>();
        if (ib != null)
        {
            SerializedObject so = new SerializedObject(ib);
            so.FindProperty("width").floatValue = 1.45f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        RegisterShaderTime(root, timed);
    }

    private static void UpgradeBinahCannon(GameObject root, Material coreMat, Material jacketMat, Material lightningMat, Material orbMat, Material crescentMat, Mesh quadMesh)
    {
        if (root == null) return;
        List<Renderer> timed = new List<Renderer>();

        Transform beam = root.transform.Find("Beam");
        if (beam != null)
        {
            MeshRenderer mr = beam.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = coreMat;
                timed.Add(mr);
            }

            Mesh beamMesh = beam.GetComponent<MeshFilter>()?.sharedMesh;

            // 外層炙金焰膜
            Transform jacket = beam.Find("FireJacket");
            if (jacket == null)
            {
                GameObject jGo = new GameObject("FireJacket");
                jGo.transform.SetParent(beam, false);
                jacket = jGo.transform;
            }
            jacket.localPosition = Vector3.zero;
            jacket.localRotation = Quaternion.identity;
            jacket.localScale = new Vector3(1.30f, 1.0f, 1.30f);
            MeshFilter jmf = GetOrAdd<MeshFilter>(jacket.gameObject);
            if (beamMesh != null) jmf.sharedMesh = beamMesh;
            MeshRenderer jmr = GetOrAdd<MeshRenderer>(jacket.gameObject);
            jmr.sharedMaterial = jacketMat;
            jmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            jmr.receiveShadows = false;
            timed.Add(jmr);

            // 原本的 DarkLightning 換成新版精瘦銳利黑紅雷電（略微外擴到 1.72 讓纏繞黑電清晰立體！）
            Transform dl = beam.Find("DarkLightning");
            if (dl != null)
            {
                dl.localScale = new Vector3(1.72f, 1.0f, 1.72f);
                MeshRenderer dmr = dl.GetComponent<MeshRenderer>();
                if (dmr != null)
                {
                    dmr.sharedMaterial = lightningMat;
                    timed.Add(dmr);
                }
            }
        }

        // 收細光炮本體寬度（3.0 → 2.15），符合之前調整的「集束光炮」風格！
        IntroBeam ib = root.GetComponent<IntroBeam>();
        if (ib != null)
        {
            SerializedObject so = new SerializedObject(ib);
            so.FindProperty("width").floatValue = 2.15f;
            so.ApplyModifiedPropertiesWithoutUndo();
            // 同步更新場景裡預覽狀態的 Beam 粗細
            if (beam != null)
            {
                Vector3 s = beam.localScale;
                beam.localScale = new Vector3(2.15f, s.y, 2.15f);
            }
        }

        Transform muzzle = root.transform.Find("Muzzle");
        if (muzzle != null)
        {
            MeshRenderer mr = muzzle.GetComponent<MeshRenderer>();
            if (mr != null) { mr.sharedMaterial = orbMat; timed.Add(mr); }
            muzzle.localScale = Vector3.one * 4.4f;

            // 炮口加一圈 Binah 招牌漆黑彎月弧
            Transform arc = muzzle.Find("MuzzleDarkCrescent");
            if (arc == null)
            {
                GameObject aGo = new GameObject("MuzzleDarkCrescent");
                aGo.transform.SetParent(muzzle, false);
                arc = aGo.transform;
            }
            arc.localPosition = Vector3.zero;
            arc.localRotation = Quaternion.Euler(14f, -22f, 18f);
            arc.localScale = Vector3.one * 2.1f;
            GetOrAdd<MeshFilter>(arc.gameObject).sharedMesh = quadMesh;
            MeshRenderer amr = GetOrAdd<MeshRenderer>(arc.gameObject);
            amr.sharedMaterial = crescentMat;
            amr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            amr.receiveShadows = false;
            timed.Add(amr);
        }

        Transform impact = root.transform.Find("Impact");
        if (impact != null)
        {
            MeshRenderer mr = impact.GetComponent<MeshRenderer>();
            if (mr != null) { mr.sharedMaterial = orbMat; timed.Add(mr); }
            impact.localScale = new Vector3(6.2f, 3.0f, 6.2f);
        }

        RegisterShaderTime(root, timed);
    }

    private static void RebuildAnimeExplosion(
        GameObject root, bool isBinah,
        Mesh sphereMesh, Mesh quadMesh, Mesh coneMesh,
        Material dustMat, Material coreOrbMat, Material crownMat, Material ringMat, Material darkCrescentMat, Material shardMat)
    {
        if (root == null) return;

        // 清空舊的 9 顆平塗橙色 Puff 球
        for (int i = root.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

        List<Renderer> timed = new List<Renderer>();

        // 1. 中心高熱發光核心球（AnimeOrbFlare Mode 0）
        GameObject core = CreateMeshChild(root.transform, "BlastCore", sphereMesh, coreOrbMat,
            new Vector3(0f, 0.24f, 0f), Quaternion.identity, new Vector3(0.74f, 0.62f, 0.74f));
        timed.Add(core.GetComponent<Renderer>());

        // 2. 兩片交錯漫畫尖刺爆炎皇冠（朝向主鏡頭角度立體盛開，定格畫面張力爆棚！）
        GameObject crownA = CreateMeshChild(root.transform, "SpikyCrown_A", quadMesh, crownMat,
            new Vector3(0f, 0.34f, -0.08f), Quaternion.Euler(6f, 12f, 8f), Vector3.one * 1.65f);
        GameObject crownB = CreateMeshChild(root.transform, "SpikyCrown_B", quadMesh, crownMat,
            new Vector3(0f, 0.32f, 0.04f), Quaternion.Euler(14f, -34f, 38f), Vector3.one * 1.48f);
        timed.Add(crownA.GetComponent<Renderer>());
        timed.Add(crownB.GetComponent<Renderer>());

        // 3. 貼地衝擊波環 + 斜切衝擊波環（Binah 額外附帶招牌漆黑彎月弧）
        GameObject ringGround = CreateMeshChild(root.transform, "ShockRing_Ground", quadMesh, ringMat,
            new Vector3(0f, 0.06f, 0f), Quaternion.Euler(90f, 0f, 15f), Vector3.one * 1.95f);
        GameObject ringTilt = CreateMeshChild(root.transform, "ShockRing_Tilt", quadMesh, ringMat,
            new Vector3(0f, 0.26f, 0f), Quaternion.Euler(68f, -18f, 14f), Vector3.one * 1.55f);
        timed.Add(ringGround.GetComponent<Renderer>());
        timed.Add(ringTilt.GetComponent<Renderer>());

        if (isBinah && darkCrescentMat != null)
        {
            GameObject darkArc = CreateMeshChild(root.transform, "BinahDarkArc", quadMesh, darkCrescentMat,
                new Vector3(0f, 0.36f, -0.10f), Quaternion.Euler(10f, 18f, -24f), Vector3.one * 1.72f);
            timed.Add(darkArc.GetComponent<Renderer>());
        }

        // 4. 多尺度賽璐珞沙塵爆煙雲團（STG/ToonDust 使用 Billboard Quad，繪製 6 團蓬鬆手繪動漫雲朵！）
        Vector4[] dustLayout =
        {
            new Vector4(-0.56f, 0.16f,  0.08f, 0.68f),
            new Vector4( 0.58f, 0.18f,  0.10f, 0.64f),
            new Vector4(-0.30f, 0.24f,  0.34f, 0.58f),
            new Vector4( 0.34f, 0.22f,  0.34f, 0.54f),
            new Vector4(-0.78f, 0.10f,  0.22f, 0.48f),
            new Vector4( 0.80f, 0.10f,  0.20f, 0.46f),
            new Vector4(-0.14f, 0.58f,  0.22f, 0.52f),
            new Vector4( 0.24f, 0.54f,  0.24f, 0.48f),
        };
        for (int i = 0; i < dustLayout.Length; i++)
        {
            Vector4 d = dustLayout[i];
            CreateMeshChild(root.transform, "SandCloud_" + i, quadMesh, dustMat,
                new Vector3(d.x, d.y, d.z), Quaternion.identity, new Vector3(d.w, d.w * 0.88f, 1f));
        }

        // 5. 放射狀動漫能量光刃碎芒（6 根斜向上方飛射的銳利光錐）
        Vector3[] shardDirs =
        {
            new Vector3(-0.78f, 0.62f, -0.15f),
            new Vector3( 0.80f, 0.58f, -0.10f),
            new Vector3(-0.42f, 0.90f,  0.12f),
            new Vector3( 0.38f, 0.92f, -0.14f),
            new Vector3(-0.92f, 0.30f,  0.22f),
            new Vector3( 0.90f, 0.34f,  0.20f),
        };
        for (int i = 0; i < shardDirs.Length; i++)
        {
            Vector3 dir = shardDirs[i].normalized;
            GameObject shard = CreateMeshChild(root.transform, "EnergyShard_" + i, coneMesh, shardMat,
                dir * 0.24f + Vector3.up * 0.12f,
                Quaternion.LookRotation(dir, Vector3.up),
                new Vector3(0.095f, 0.095f, 0.72f + (i % 2) * 0.22f));
            timed.Add(shard.GetComponent<Renderer>());
        }

        // 加上 IntroShaderTime 並掛進 TitleIntroSequence.parts，確保爆炸光效也跟著慢動作停格！
        IntroShaderTime ist = GetOrAdd<IntroShaderTime>(root);
        RegisterShaderTime(root, timed);
        EnsurePartInTitleSequence(ist);
    }

    private static void UpgradeMissileExhaust(GameObject missile, Mesh coneMesh, Mesh quadMesh, Material flameMat, Material smokeMat)
    {
        if (missile == null) return;
        Transform exhaust = missile.transform.Find("Exhaust");
        if (exhaust == null) return;

        // 清除舊子物件，保留 Exhaust 名稱與位置（-Z 朝後方）
        for (int i = exhaust.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(exhaust.GetChild(i).gameObject);

        // 俐落修長的導彈噴焰錐（不遮擋 Rio 臉部與 Perorozilla）
        exhaust.localPosition = new Vector3(0f, 0f, -0.46f);
        exhaust.localRotation = Quaternion.Euler(0f, 180f, 0f); // +Z 指向導彈正後方
        exhaust.localScale = new Vector3(0.13f, 0.13f, 0.68f);

        MeshFilter mf = GetOrAdd<MeshFilter>(exhaust.gameObject);
        mf.sharedMesh = coneMesh;
        MeshRenderer mr = GetOrAdd<MeshRenderer>(exhaust.gameObject);
        mr.sharedMaterial = flameMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        // 尾焰後方接 4 團輕盈俐落的賽璐珞尾煙雲朵（ToonDust Billboard Quad）
        Vector4[] smokePuffs =
        {
            new Vector4( 0.00f,  0.00f, 0.95f, 1.35f),
            new Vector4( 0.18f, -0.06f, 1.38f, 1.75f),
            new Vector4(-0.14f,  0.10f, 1.85f, 2.05f),
            new Vector4( 0.10f, -0.05f, 2.38f, 1.70f),
        };
        for (int i = 0; i < smokePuffs.Length; i++)
        {
            Vector4 p = smokePuffs[i];
            // 注意父物件 exhaust 的 localScale.x/y = 0.13，故 1.35 * 0.13 * 8.5 ≈ 1.5m 清爽小煙團
            CreateMeshChild(exhaust, "WakeSmoke_" + i, quadMesh, smokeMat,
                new Vector3(p.x, p.y, p.z),
                Quaternion.identity,
                new Vector3(p.w, p.w, 1f));
        }

        IntroShaderTime ist = GetOrAdd<IntroShaderTime>(missile);
        RegisterShaderTime(missile, new List<Renderer> { mr });
        EnsurePartInTitleSequence(ist);
    }

    private static void UpgradeRioSlideDust(GameObject rio, Material dustMat)
    {
        if (rio == null) return;
        Transform dust = rio.transform.Find("SlideDust");
        if (dust == null) return;

        ParticleSystem ps = dust.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            var main = ps.main;
            main.startSize = new ParticleSystem.MinMaxCurve(0.75f, 1.65f);
            main.startColor = Color.white;
        }
        ParticleSystemRenderer psr = dust.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.sharedMaterial = dustMat;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psr.receiveShadows = false;
        }
    }

    // ==================== 材質與網格工具 ====================

    private static void RegisterShaderTime(GameObject host, List<Renderer> renderers)
    {
        IntroShaderTime ist = host.GetComponent<IntroShaderTime>();
        if (ist == null) return;
        SerializedObject so = new SerializedObject(ist);
        SerializedProperty arr = so.FindProperty("renderers");
        arr.arraySize = renderers.Count;
        for (int i = 0; i < renderers.Count; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsurePartInTitleSequence(MonoBehaviour part)
    {
        if (part == null) return;
        TitleIntroSequence seq = Object.FindFirstObjectByType<TitleIntroSequence>();
        if (seq == null) return;
        SerializedObject so = new SerializedObject(seq);
        SerializedProperty parts = so.FindProperty("parts");
        for (int i = 0; i < parts.arraySize; i++)
        {
            if (parts.GetArrayElementAtIndex(i).objectReferenceValue == part) return;
        }
        int idx = parts.arraySize;
        parts.arraySize = idx + 1;
        parts.GetArrayElementAtIndex(idx).objectReferenceValue = part;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CreateMeshChild(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Quaternion localRot, Vector3 localScale)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = localScale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go;
    }

    private static Material CloneOrCreate(string srcPath, string dstPath, string fallbackShader)
    {
        Material src = AssetDatabase.LoadAssetAtPath<Material>(srcPath);
        Material dst = AssetDatabase.LoadAssetAtPath<Material>(dstPath);
        if (src != null)
        {
            if (dst == null)
            {
                dst = new Material(src);
                AssetDatabase.CreateAsset(dst, dstPath);
            }
            else
            {
                dst.shader = src.shader;
                dst.CopyPropertiesFromMaterial(src);
            }
        }
        else
        {
            Shader sh = Shader.Find(fallbackShader);
            if (dst == null)
            {
                dst = new Material(sh);
                AssetDatabase.CreateAsset(dst, dstPath);
            }
            else
            {
                dst.shader = sh;
            }
        }
        EditorUtility.SetDirty(dst);
        return dst;
    }

    private static void ConfigureTitleBeamMat(Material mat, bool axisY, float startFade, float endFade)
    {
        if (mat == null) return;
        if (mat.HasProperty("_AxisMode")) mat.SetFloat("_AxisMode", axisY ? 1f : 0f);
        if (mat.HasProperty("_StartFade")) mat.SetFloat("_StartFade", startFade);
        if (mat.HasProperty("_EndFade")) mat.SetFloat("_EndFade", endFade);
        if (mat.HasProperty("_Intensity")) mat.SetFloat("_Intensity", 1f);
        EnableCustomTime(mat);
    }

    private static void EnableCustomTime(Material mat)
    {
        if (mat == null) return;
        if (mat.HasProperty("_UseCustomTime")) mat.SetFloat("_UseCustomTime", 1f);
        if (mat.HasProperty("_CustomTime")) mat.SetFloat("_CustomTime", 1.25f); // 編輯器靜態預覽也有漂亮動感瞬間
        EditorUtility.SetDirty(mat);
    }

    private static Material CreateOrUpdateToonDustMat(string path, Color lightCol, Color midCol, Color shadeCol, Color rimCol, float alpha, float seed)
    {
        Shader sh = Shader.Find("STG/ToonDust");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
        else mat.shader = sh;

        mat.SetColor("_LightColor", lightCol);
        mat.SetColor("_MidColor", midCol);
        mat.SetColor("_ShadeColor", shadeCol);
        mat.SetColor("_RimColor", rimCol);
        mat.SetColor("_Color", Color.white);
        mat.SetFloat("_Alpha", alpha);
        mat.SetFloat("_Erode", 0f);
        mat.SetFloat("_Seed", seed);
        mat.SetFloat("_Lumps", 0.20f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateSpikyCrownMat(string path, Color core, Color rim, Color accent, float rayCount)
    {
        Shader sh = Shader.Find("STG/AnimeOrbFlare");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
        else mat.shader = sh;

        mat.SetFloat("_ShapeMode", 1f);
        mat.SetFloat("_SpikyCrown", 1f);
        mat.SetColor("_CoreColor", core);
        mat.SetColor("_RimColor", rim);
        mat.SetColor("_AccentColor", accent);
        mat.SetFloat("_CoreRadius", 0.44f);
        mat.SetFloat("_RayCount", rayCount);
        mat.SetFloat("_RayStrength", 1.15f);
        mat.SetFloat("_Alpha", 0.96f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_Cull", 0f);
        EnableCustomTime(mat);
        return mat;
    }

    private static Material CreateOrUpdateShockRingMat(string path, Color core, Color rim, Color accent)
    {
        Shader sh = Shader.Find("STG/AnimeOrbFlare");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
        else mat.shader = sh;

        mat.SetFloat("_ShapeMode", 1f);
        mat.SetFloat("_SpikyCrown", 0f);
        mat.SetColor("_CoreColor", core);
        mat.SetColor("_RimColor", rim);
        mat.SetColor("_AccentColor", accent);
        mat.SetFloat("_CoreRadius", 0.78f);
        mat.SetFloat("_RingWidth", 0.065f);
        mat.SetFloat("_RayCount", 0f);
        mat.SetFloat("_RayStrength", 0f);
        mat.SetFloat("_Alpha", 0.92f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_Cull", 0f);
        EnableCustomTime(mat);
        return mat;
    }

    private static Material CreateOrUpdateFlameMat(string path, Color core, Color mid, Color edge, bool alphaBlend)
    {
        Shader sh = Shader.Find("STG/AnimeThrusterFlame");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
        else mat.shader = sh;

        mat.SetColor("_CoreColor", core);
        mat.SetColor("_MidColor", mid);
        mat.SetColor("_EdgeColor", edge);
        mat.SetFloat("_ScrollSpeed", 14f);
        mat.SetFloat("_AnimFps", 18f);
        mat.SetFloat("_CoreLength", 0.60f);
        mat.SetFloat("_Alpha", 0.98f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", alphaBlend
            ? (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha
            : (float)UnityEngine.Rendering.BlendMode.One);
        EnableCustomTime(mat);
        return mat;
    }

    // 沿 +Z 軸的流線噴焰錐形（z=0 噴口飽滿、z=1 焰尖銳利收束，uv.x 圓周無縫、uv.y = z）
    private static Mesh CreateOrUpdateFlameConeMesh(string assetPath)
    {
        const int radialSegs = 20;
        const int lengthSegs = 8;
        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        for (int iz = 0; iz <= lengthSegs; iz++)
        {
            float v = iz / (float)lengthSegs;
            // 流線火焰包絡：起點 0.65 → 中段 0.25 處鼓起至 1.0 → 尾端優雅收尖至 0.02
            float radius = Mathf.Sin(Mathf.Pow(1f - v, 0.72f) * Mathf.PI * 0.78f);
            radius = Mathf.Max(0.015f, radius);
            for (int ir = 0; ir <= radialSegs; ir++)
            {
                float u = ir / (float)radialSegs;
                float a = u * Mathf.PI * 2f;
                float cx = Mathf.Cos(a), sy = Mathf.Sin(a);
                verts.Add(new Vector3(cx * radius, sy * radius, v));
                normals.Add(new Vector3(cx, sy, 0.22f).normalized);
                uvs.Add(new Vector2(u, v));
            }
        }

        int ringStride = radialSegs + 1;
        for (int iz = 0; iz < lengthSegs; iz++)
        {
            for (int ir = 0; ir < radialSegs; ir++)
            {
                int a = iz * ringStride + ir;
                int b = a + 1;
                int c = a + ringStride;
                int d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
        }

        Mesh mesh = new Mesh { name = "Title_FlameCone_Mesh" };
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }
        else
        {
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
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
