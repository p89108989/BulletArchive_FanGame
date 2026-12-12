using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 統一場上所有道具尺寸（以醫療包 HealPack 3.60m 為基準），並為移速道具（HoverBuff_MoveSpeed）
/// 建立全新高辨識度動漫風 3D 軍靴模型（取代原本不明顯的平面青色腳印），
/// 同時幫 HoverBuff 三件道具補上「淡淡綠光」地板光圈與撿取爆發特效。
/// </summary>
public static class ItemSizeAndBootBuilder
{
    private const string HealPackPrefabPath = "Assets/STG game/resources/prefab/HealPack/HealPack.prefab";
    private const string EnergyBoxPrefabPath = "Assets/STG game/resources/prefab/Perorozilla/EnergyBox.prefab";
    private const string BuffBoxPrefabPath = "Assets/STG game/resources/prefab/HealPack/BuffBox.prefab";
    private const string DroneChargePrefabPath = "Assets/STG game/resources/prefab/DroneStrike/DroneChargePickup.prefab";

    private const string HoverDamagePrefabPath = "Assets/STG game/resources/prefab/HoverCraft/HoverBuff_Damage.prefab";
    private const string HoverFireRatePrefabPath = "Assets/STG game/resources/prefab/HoverCraft/HoverBuff_FireRate.prefab";
    private const string HoverMoveSpeedPrefabPath = "Assets/STG game/resources/prefab/HoverCraft/HoverBuff_MoveSpeed.prefab";

    private const string PickupEffectPath = "Assets/STG game/resources/prefab/HealPack/HealPack_Pickup.prefab";
    private const string GroundHaloMatPath = "Assets/STG game/resources/prefab/HealPack/ItemBox_GroundHalo.mat";

    private const string BootAssetDir = "Assets/STG game/resources/prefab/HoverCraft/CombatBoot";
    private const string BootMeshPath = BootAssetDir + "/CombatBoot_Mesh.asset";
    private const string BootTexPath = BootAssetDir + "/CombatBoot_Tex.png";
    private const string BootMatPath = BootAssetDir + "/CombatBoot_Mat.mat";

    // 以醫療包最大邊長（3.60 m）為全場道具統一基準
    private const float BaselineSize = 3.60f;
    private const float UnifiedHaloSize = 7.0f;

    [MenuItem("Tools/STG/Unify Item Sizes And Build Combat Boot")]
    public static void BuildAll()
    {
        EnsureFolder(BootAssetDir);

        Material groundHaloMat = AssetDatabase.LoadAssetAtPath<Material>(GroundHaloMatPath);
        GameObject pickupEffect = AssetDatabase.LoadAssetAtPath<GameObject>(PickupEffectPath);

        // 1. 生成 3D 軍靴網格 + 彩繪貼圖 + 材質
        Mesh bootMesh = BuildOrUpdateCombatBootMesh();
        Texture2D bootTex = BuildOrUpdateCombatBootTexture();
        Material bootMat = BuildOrUpdateCombatBootMaterial(bootTex);

        // 2. DroneChargePickup（藍醫療箱）：從 3.00m 統一放大到 3.60m（與紅醫療包 1:1 等大）
        UnifyDroneChargePickup(groundHaloMat, pickupEffect);

        // 3. BuffBox（砲台掉落增益道具）：依 Buff 種類內建三款模型（攻擊＝手槍 / 射速＝拉麵 / 移速＝3D軍靴），生成時自動切換
        BuildMultiModelBuffBox(bootMesh, bootMat, groundHaloMat, pickupEffect);

        // 4. HoverBuff_Damage（攻擊力手槍）：從 6.00m 統一縮放到 3.60m + 落地高度對齊 + 淡綠光圈 + 撿取特效
        UnifyPistolPickup(HoverDamagePrefabPath, "BuffPickup", groundHaloMat, pickupEffect, isHoverBuff: true);

        // 5. HoverBuff_FireRate（拉麵碗）：從 6.00m 統一縮放到 3.60m（維持 -90° 直立朝向以通過測試）+ 落地高度對齊 + 淡綠光圈 + 撿取特效
        UnifyRamenPickup(groundHaloMat, pickupEffect);

        // 6. HoverBuff_MoveSpeed（移速軍靴）：以全新 3.60m 高辨識度 3D 軍靴取代平面青色腳印 + 淡綠光圈 + 撿取特效
        UpgradeMoveSpeedToCombatBoot(bootMesh, bootMat, groundHaloMat, pickupEffect);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ItemSizeAndBootBuilder] Unified all item pickup sizes to 3.60m (HealPack baseline) and built 3D Tactical Combat Boot for MoveSpeed.");
    }

    // ==================== 1. 道具尺寸與光圈統一 ====================

    private static void UnifyDroneChargePickup(Material groundHaloMat, GameObject pickupEffect)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(DroneChargePrefabPath);
        try
        {
            Transform model = root.transform.Find("Model");
            if (model != null)
            {
                model.localPosition = new Vector3(0f, 2.00f, 0f);
                model.localRotation = Quaternion.identity;
                model.localScale = Vector3.one;

                // 內部 HealPack 原本 scale=6.43 (3.00m)，改為與 HealPack.prefab 相同的 7.72 (3.60m)
                if (model.childCount > 0)
                {
                    Transform inner = model.GetChild(0);
                    inner.localPosition = new Vector3(0f, 0.04f, -1.37f);
                    inner.localRotation = Quaternion.identity;
                    inner.localScale = Vector3.one * 7.72f;
                }
            }

            SphereCollider col = root.GetComponent<SphereCollider>();
            if (col != null)
            {
                col.radius = 3.0f;
                col.center = new Vector3(0f, 1.80f, 0f);
            }

            EnsureGroundHalo(root, groundHaloMat, UnifiedHaloSize);
            WirePickupEffect(root, "DroneChargePickup", pickupEffect);
            PrefabUtility.SaveAsPrefabAsset(root, DroneChargePrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // 砲台掉落的 BuffBox：在 Model 下同時配置三種尺寸統一的造型（手槍＝攻擊、拉麵＝射速、軍靴＝移速），
    // 生成時依抽中的 Buff 種類只顯示對應模型，讓玩家還沒撿就一眼知道會拿到哪種增益
    private static void BuildMultiModelBuffBox(Mesh bootMesh, Material bootMat, Material groundHaloMat, GameObject pickupEffect)
    {
        GameObject pistolSrc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/STG game/resources/model/Items/BuffAttackObject/BuffAttackObject_01_Outline.glb");
        GameObject ramenSrc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/STG game/resources/model/Items/HealObject/HealObject_01_Outline.glb");
        Material pistolMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/STG game/resources/prefab/HealPack/BuffBox_Body.mat")
                             ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/STG game/resources/prefab/HoverCraft/HoverBuff_Damage.mat");
        Material ramenMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/STG game/resources/prefab/HoverCraft/HoverBuff_FireRate.mat");

        GameObject root = PrefabUtility.LoadPrefabContents(BuffBoxPrefabPath);
        try
        {
            Transform model = root.transform.Find("Model");
            if (model == null)
            {
                GameObject mGo = new GameObject("Model");
                mGo.transform.SetParent(root.transform, false);
                model = mGo.transform;
            }

            for (int i = model.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(model.GetChild(i).gameObject);

            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one;

            // 1) 攻擊力：直立手槍
            GameObject pistolWrap = new GameObject("Damage_Pistol");
            pistolWrap.transform.SetParent(model, false);
            if (pistolSrc != null)
            {
                GameObject pInst = (GameObject)PrefabUtility.InstantiatePrefab(pistolSrc, pistolWrap.transform);
                pInst.transform.localPosition = Vector3.zero;
                pInst.transform.localRotation = Quaternion.Euler(-62f, 0f, 0f);
                pInst.transform.localScale = Vector3.one;
                if (pistolMat != null)
                {
                    foreach (Renderer r in pInst.GetComponentsInChildren<Renderer>(true))
                        r.sharedMaterial = pistolMat;
                }
                FitChildToHeight(pInst.transform, pistolWrap.transform, targetMaxDim: 3.95f, minY: 0.45f);
            }

            // 2) 射速：直立拉麵碗
            GameObject ramenWrap = new GameObject("FireRate_Ramen");
            ramenWrap.transform.SetParent(model, false);
            if (ramenSrc != null)
            {
                GameObject rInst = (GameObject)PrefabUtility.InstantiatePrefab(ramenSrc, ramenWrap.transform);
                rInst.transform.localPosition = Vector3.zero;
                rInst.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                rInst.transform.localScale = Vector3.one;
                if (ramenMat != null)
                {
                    foreach (Renderer r in rInst.GetComponentsInChildren<Renderer>(true))
                        r.sharedMaterial = ramenMat;
                }
                FitChildToHeight(rInst.transform, ramenWrap.transform, targetMaxDim: 3.85f, minY: 0.55f);
            }

            // 3) 移動速度：全新 3D 軍靴
            GameObject bootWrap = new GameObject("MoveSpeed_Boot");
            bootWrap.transform.SetParent(model, false);
            GameObject bootGo = new GameObject("CombatBoot");
            bootGo.transform.SetParent(bootWrap.transform, false);
            bootGo.transform.localPosition = Vector3.zero;
            bootGo.transform.localRotation = Quaternion.Euler(0f, -128f, 0f);
            bootGo.transform.localScale = Vector3.one;
            bootGo.AddComponent<MeshFilter>().sharedMesh = bootMesh;
            MeshRenderer bootMr = bootGo.AddComponent<MeshRenderer>();
            bootMr.sharedMaterial = bootMat;
            bootMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            bootMr.receiveShadows = true;
            FitChildToHeight(bootGo.transform, bootWrap.transform, targetMaxDim: 3.95f, minY: 0.25f);

            // 預設顯示手槍（執行期 Awake 會依隨機抽到的種類只開對應那一款）
            pistolWrap.SetActive(true);
            ramenWrap.SetActive(false);
            bootWrap.SetActive(false);

            // 綁定 BuffBox.kindModels
            BuffBox buff = root.GetComponent<BuffBox>();
            if (buff != null)
            {
                SerializedObject so = new SerializedObject(buff);
                SerializedProperty modelProp = so.FindProperty("model");
                if (modelProp != null) modelProp.objectReferenceValue = model;

                SerializedProperty km = so.FindProperty("kindModels");
                if (km != null)
                {
                    km.arraySize = 3;
                    SetKindModelEntry(km.GetArrayElementAtIndex(0), PlayerStatKind.Damage, pistolWrap);
                    SetKindModelEntry(km.GetArrayElementAtIndex(1), PlayerStatKind.FireRate, ramenWrap);
                    SetKindModelEntry(km.GetArrayElementAtIndex(2), PlayerStatKind.MoveSpeed, bootWrap);
                }

                SerializedProperty pe = so.FindProperty("pickupEffect");
                if (pe != null && pickupEffect != null) pe.objectReferenceValue = pickupEffect;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            SphereCollider col = root.GetComponent<SphereCollider>();
            if (col != null)
            {
                col.radius = 3.0f;
                col.center = new Vector3(0f, 1.80f, 0f);
            }

            EnsureGroundHalo(root, groundHaloMat, UnifiedHaloSize);
            PrefabUtility.SaveAsPrefabAsset(root, BuffBoxPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void SetKindModelEntry(SerializedProperty elem, PlayerStatKind kind, GameObject visual)
    {
        elem.FindPropertyRelative("kind").enumValueIndex = (int)kind;
        elem.FindPropertyRelative("visual").objectReferenceValue = visual;
    }

    private static void FitChildToHeight(Transform child, Transform parentSpace, float targetMaxDim, float minY)
    {
        Bounds raw = ComputeMeshBounds(parentSpace);
        float maxDim = Mathf.Max(raw.size.x, Mathf.Max(raw.size.y, raw.size.z));
        float scale = maxDim > 1e-4f ? targetMaxDim / maxDim : 1f;
        child.localScale = Vector3.one * scale;
        Bounds scaled = ComputeMeshBounds(parentSpace);
        child.localPosition += new Vector3(-scaled.center.x, minY - scaled.min.y, -scaled.center.z);
    }

    private static void UnifyPistolPickup(string prefabPath, string compName, Material groundHaloMat, GameObject pickupEffect, bool isHoverBuff)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            Transform model = root.transform.Find("Model");
            if (model != null && model.childCount > 0)
            {
                Transform inner = model.GetChild(0);
                // 歸零再量原始網格局部包圍盒
                model.localPosition = Vector3.zero;
                model.localRotation = Quaternion.identity;
                model.localScale = Vector3.one;

                // 手槍原始是平躺著的（XZ 長、Y 扁），繞 X 軸立起 62° 讓側影與俯視都立體好認
                inner.localPosition = Vector3.zero;
                inner.localRotation = Quaternion.Euler(-62f, 0f, 0f);
                inner.localScale = Vector3.one;

                Bounds raw = ComputeMeshBounds(model);
                float maxDim = Mathf.Max(raw.size.x, Mathf.Max(raw.size.y, raw.size.z));
                // 手槍輪廓較纖細，最大邊微調至 3.95m 讓視覺份量與 3.60m 立方體醫療包完全一致
                float targetSize = 3.95f;
                float scale = maxDim > 1e-4f ? targetSize / maxDim : 1f;
                inner.localScale = Vector3.one * scale;

                // 重新量測並將底部置於 minY = 0.45m、XZ 居中於自轉軸心
                Bounds scaled = ComputeMeshBounds(model);
                Vector3 offset = new Vector3(-scaled.center.x, 0.45f - scaled.min.y, -scaled.center.z);
                inner.localPosition += offset;

                if (isHoverBuff)
                {
                    // BuffPickup 會在 Update 裡移動 model.localPosition，保持 model 在底部基準點即可
                    model.localPosition = Vector3.zero;
                }
            }

            SphereCollider col = root.GetComponent<SphereCollider>();
            if (col != null)
            {
                col.radius = 3.0f;
                col.center = new Vector3(0f, 1.80f, 0f);
            }

            EnsureGroundHalo(root, groundHaloMat, UnifiedHaloSize);
            WirePickupEffect(root, compName, pickupEffect);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UnifyRamenPickup(Material groundHaloMat, GameObject pickupEffect)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(HoverFireRatePrefabPath);
        try
        {
            Transform model = root.transform.Find("Model");
            if (model != null && model.childCount > 0)
            {
                Transform glb = model.GetChild(0);
                model.localPosition = Vector3.zero;
                model.localRotation = Quaternion.identity;
                model.localScale = Vector3.one;

                // 嚴格保持 glb.localRotation = Euler(-90, 0, 0) 以符合 HoverWakamoBuildTests.FireRatePickup_RamenBowl_StandsUpright
                glb.localPosition = Vector3.zero;
                glb.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                glb.localScale = Vector3.one;

                Bounds raw = ComputeMeshBounds(model);
                float maxDim = Mathf.Max(raw.size.x, Mathf.Max(raw.size.y, raw.size.z));
                // 碗形高度較矮，寬度稍微放大至 3.85m（視覺體積與 3.60m 立方體醫療包一致）
                float targetWidth = 3.85f;
                float scale = maxDim > 1e-4f ? targetWidth / maxDim : 1f;
                glb.localScale = Vector3.one * scale;

                Bounds scaled = ComputeMeshBounds(model);
                glb.localPosition = new Vector3(-scaled.center.x, 0.55f - scaled.min.y, -scaled.center.z);
            }

            SphereCollider col = root.GetComponent<SphereCollider>();
            if (col != null)
            {
                col.radius = 3.0f;
                col.center = new Vector3(0f, 1.80f, 0f);
            }

            EnsureGroundHalo(root, groundHaloMat, UnifiedHaloSize);
            WirePickupEffect(root, "BuffPickup", pickupEffect);
            PrefabUtility.SaveAsPrefabAsset(root, HoverFireRatePrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpgradeMoveSpeedToCombatBoot(Mesh bootMesh, Material bootMat, Material groundHaloMat, GameObject pickupEffect)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(HoverMoveSpeedPrefabPath);
        try
        {
            Transform model = root.transform.Find("Model");
            if (model == null)
            {
                GameObject mGo = new GameObject("Model");
                mGo.transform.SetParent(root.transform, false);
                model = mGo.transform;
            }

            // 清掉原本平面青色腳印子物件
            for (int i = model.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(model.GetChild(i).gameObject);

            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one;

            GameObject bootGo = new GameObject("CombatBoot");
            bootGo.transform.SetParent(model, false);
            // 端正直立並朝 3/4 側面（讓鞋頭、鞋帶與小飛翼從第一幀就一眼可辨）
            bootGo.transform.localPosition = Vector3.zero;
            bootGo.transform.localRotation = Quaternion.Euler(0f, -128f, 0f);
            bootGo.transform.localScale = Vector3.one;

            MeshFilter mf = bootGo.AddComponent<MeshFilter>();
            mf.sharedMesh = bootMesh;
            MeshRenderer mr = bootGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = bootMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;

            // 軍靴為 L 形細長輪廓，總高度微調至 3.95m 讓俯視視覺份量與 3.60m 立方體醫療包一致
            Bounds raw = ComputeMeshBounds(model);
            float maxDim = Mathf.Max(raw.size.x, Mathf.Max(raw.size.y, raw.size.z));
            float bootTargetSize = 3.95f;
            float scale = maxDim > 1e-4f ? bootTargetSize / maxDim : 1f;
            bootGo.transform.localScale = Vector3.one * scale;

            Bounds scaled = ComputeMeshBounds(model);
            bootGo.transform.localPosition = new Vector3(-scaled.center.x, 0.25f - scaled.min.y, -scaled.center.z);

            SphereCollider col = root.GetComponent<SphereCollider>();
            if (col != null)
            {
                col.radius = 3.0f;
                col.center = new Vector3(0f, 1.80f, 0f);
            }

            EnsureGroundHalo(root, groundHaloMat, UnifiedHaloSize);
            WirePickupEffect(root, "BuffPickup", pickupEffect);
            PrefabUtility.SaveAsPrefabAsset(root, HoverMoveSpeedPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void EnsureGroundHalo(GameObject root, Material groundHaloMat, float haloSize)
    {
        if (groundHaloMat == null) return;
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

        MeshFilter mf = glowTr.GetComponent<MeshFilter>();
        if (mf == null) mf = glowTr.gameObject.AddComponent<MeshFilter>();
        mf.sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        MeshRenderer mr = glowTr.GetComponent<MeshRenderer>();
        if (mr == null) mr = glowTr.gameObject.AddComponent<MeshRenderer>();
        mr.sharedMaterial = groundHaloMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    private static void WirePickupEffect(GameObject root, string compName, GameObject pickupEffect)
    {
        Component comp = root.GetComponent(compName);
        if (comp == null || pickupEffect == null) return;
        SerializedObject so = new SerializedObject(comp);
        SerializedProperty prop = so.FindProperty("pickupEffect");
        if (prop != null)
        {
            prop.objectReferenceValue = pickupEffect;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static Bounds ComputeMeshBounds(Transform root)
    {
        Vector3 min = Vector3.one * float.MaxValue;
        Vector3 max = Vector3.one * float.MinValue;
        bool any = false;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            Mesh m = null;
            bool temp = false;
            if (r is SkinnedMeshRenderer sk)
            {
                m = new Mesh();
                sk.BakeMesh(m, true);
                temp = true;
            }
            else
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null) m = mf.sharedMesh;
            }
            if (m == null) continue;
            foreach (Vector3 v in m.vertices)
            {
                Vector3 w = r.transform.TransformPoint(v);
                min = Vector3.Min(min, w);
                max = Vector3.Max(max, w);
                any = true;
            }
            if (temp) Object.DestroyImmediate(m);
        }
        if (!any) return new Bounds(Vector3.zero, Vector3.one);
        Bounds b = new Bounds();
        b.SetMinMax(min, max);
        return b;
    }

    // ==================== 2. 程式化 sculpted 動漫軍靴 3D 網格 ====================
    // 材質色彩圖集分區（4x2 區域 UV，避免混色，每一部件皆有清晰動漫塗裝與金屬扣細節）：
    // Row 0 (v = 0.00..0.50): [0] 橡膠鞋底深炭灰 | [1] 軍靴主皮革暖棕 | [2] 深棕強化鞋頭與後跟 | [3] 軍靴內襯/踝口厚墊深橄欖棕
    // Row 1 (v = 0.50..1.00): [4] 亮米白鞋帶與縫線 | [5] 黃銅金屬扣環/鞋帶孔 | [6] 蔚藍檔案青綠速度徽章翼飾 | [7] 亮白加速尾翼高光

    private static Mesh BuildOrUpdateCombatBootMesh()
    {
        MeshBuilder mb = new MeshBuilder();

        // 座標規劃（未縮放前約 1.0 單位高、0.96 長、0.52 寬，+Z 為鞋頭方向、+Y 為向上）：
        // 1) 厚實齒紋橡膠大底（前掌 + 鞋跟落差）
        AddExtrudedFootLayer(mb, yBot: 0.00f, yTop: 0.13f, scaleXZ: 1.04f, toeExtend: 0.02f, uvCell: 0, capBottom: true, capTop: true);
        // 底部防滑橡膠靴齒（6 條橫向齒塊）
        for (int i = 0; i < 6; i++)
        {
            float z = Mathf.Lerp(-0.34f, 0.36f, i / 5f);
            if (Mathf.Abs(z - (-0.06f)) < 0.06f) continue; // 足弓凹槽留空，一眼看出軍靴鞋跟！
            float w = z < 0f ? 0.42f : 0.48f;
            mb.AddBox(new Vector3(0f, -0.022f, z), new Vector3(w, 0.05f, 0.075f), Quaternion.identity, 0);
        }
        // 加厚鞋跟方塊
        mb.AddBox(new Vector3(0f, 0.03f, -0.26f), new Vector3(0.45f, 0.12f, 0.28f), Quaternion.identity, 0);

        // 2) 中底沿條（深色裝飾沿邊，帶出日系軍靴立體層次）
        AddExtrudedFootLayer(mb, yBot: 0.13f, yTop: 0.175f, scaleXZ: 1.07f, toeExtend: 0.03f, uvCell: 2, capBottom: false, capTop: true);

        // 3) 靴身腳掌主體（圓潤厚實的動漫 Q 版軍靴鞋面 + 足背隆起）
        AddBootVampLoft(mb, uvCellLeather: 1, uvCellToeCap: 2);

        // 4) 腳踝以上高筒靴身（平滑上縮 + 微微前傾，帥氣挺拔）
        AddBootShaftLoft(mb, uvCellShaft: 1, uvCellCuff: 3);

        // 5) 後跟強化皮革護片 + 後跟拉環（Pull Tab）
        mb.AddRoundedCylinder(new Vector3(0f, 0.30f, -0.34f), 0.19f, 0.20f, 0.24f, 14, 2);
        mb.AddBox(new Vector3(0f, 0.99f, -0.25f), new Vector3(0.08f, 0.16f, 0.06f), Quaternion.Euler(-16f, 0f, 0f), 2);
        mb.AddBox(new Vector3(0f, 1.05f, -0.27f), new Vector3(0.08f, 0.05f, 0.09f), Quaternion.identity, 5); // 黃銅拉環鉚釘

        // 6) 正面鞋舌 + 雙排黃銅鞋帶孔 + 交叉米白鞋帶（高對比超搶眼！）
        mb.AddBox(new Vector3(0f, 0.61f, 0.105f), new Vector3(0.21f, 0.50f, 0.11f), Quaternion.Euler(-16f, 0f, 0f), 3);
        int laceRows = 5;
        for (int i = 0; i < laceRows; i++)
        {
            float t = i / (float)(laceRows - 1);
            float y = Mathf.Lerp(0.41f, 0.80f, t);
            float z = Mathf.Lerp(0.21f, 0.085f, t);
            float halfX = Mathf.Lerp(0.115f, 0.132f, t);

            // 左右黃銅鞋帶孔眼
            mb.AddRoundedCylinder(new Vector3(-halfX, y, z), 0.026f, 0.026f, 0.032f, 8, 5, Quaternion.Euler(72f, 0f, 0f));
            mb.AddRoundedCylinder(new Vector3(halfX, y, z), 0.026f, 0.026f, 0.032f, 8, 5, Quaternion.Euler(72f, 0f, 0f));

            // 橫向鞋帶
            mb.AddBox(new Vector3(0f, y, z + 0.024f), new Vector3(halfX * 2.0f, 0.034f, 0.032f), Quaternion.Euler(-16f, 0f, 0f), 4);

            // 交叉斜鞋帶
            if (i < laceRows - 1)
            {
                float ny = Mathf.Lerp(0.41f, 0.80f, (i + 1) / (float)(laceRows - 1));
                float nz = Mathf.Lerp(0.21f, 0.085f, (i + 1) / (float)(laceRows - 1));
                Vector3 a1 = new Vector3(-halfX, y, z + 0.022f);
                Vector3 b1 = new Vector3(halfX, ny, nz + 0.022f);
                Vector3 a2 = new Vector3(halfX, y, z + 0.022f);
                Vector3 b2 = new Vector3(-halfX, ny, nz + 0.022f);
                mb.AddBar(a1, b1, 0.024f, 4);
                mb.AddBar(a2, b2, 0.024f, 4);
            }
        }

        // 7) 腳踝戰術皮帶 + 亮黃銅方扣（軍靴靈魂細節）
        mb.AddRoundedCylinder(new Vector3(0f, 0.72f, -0.09f), 0.245f, 0.245f, 0.085f, 18, 2);
        // 外側黃銅戰術扣環（+X 與 -X 兩側皆有細節，自轉 360° 零死角）
        mb.AddBox(new Vector3(0.25f, 0.72f, -0.06f), new Vector3(0.05f, 0.12f, 0.14f), Quaternion.identity, 5);
        mb.AddBox(new Vector3(-0.25f, 0.72f, -0.06f), new Vector3(0.05f, 0.12f, 0.14f), Quaternion.identity, 5);

        // 8) 雙側小飛翼速度徽章（蔚藍檔案清爽翠綠＋亮白小翼，從俯視一眼就聯想到「移動速度提升！」）
        AddSideSpeedWing(mb, side: 1f);
        AddSideSpeedWing(mb, side: -1f);

        Mesh mesh = mb.ToMesh("CombatBoot_Mesh");

        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(BootMeshPath);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, BootMeshPath);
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

    private static void AddSideSpeedWing(MeshBuilder mb, float side)
    {
        // 三片層疊流線小飛翼貼在靴筒左右外側，尾端向後上方揚起
        float xBase = side * 0.245f;
        mb.AddBox(new Vector3(xBase + side * 0.03f, 0.84f, -0.20f), new Vector3(0.042f, 0.085f, 0.34f), Quaternion.Euler(-24f, side * 12f, side * -8f), 6);
        mb.AddBox(new Vector3(xBase + side * 0.04f, 0.75f, -0.18f), new Vector3(0.038f, 0.072f, 0.28f), Quaternion.Euler(-18f, side * 10f, side * -6f), 7);
        mb.AddBox(new Vector3(xBase + side * 0.03f, 0.67f, -0.15f), new Vector3(0.035f, 0.060f, 0.21f), Quaternion.Euler(-12f, side * 8f, side * -4f), 6);
        // 翼根黃銅鉚扣
        mb.AddRoundedCylinder(new Vector3(xBase + side * 0.015f, 0.77f, -0.04f), 0.045f, 0.045f, 0.04f, 10, 5, Quaternion.Euler(0f, 0f, 90f));
    }

    // 計算標準軍靴平面輪廓點（angle 0..2π；+Z 鞋頭圓潤偏寬、-Z 鞋跟收斂、足弓略收腰）
    private static Vector2 BootFootOutline(float angle, float scaleXZ, float toeExtend)
    {
        float s = Mathf.Sin(angle); // X (-1..1)
        float c = Mathf.Cos(angle); // Z (-1..1), +1 = 鞋頭, -1 = 鞋跟

        float z = c >= 0f ? c * (0.48f + toeExtend) : c * 0.42f;
        // 前掌寬、足弓收腰、鞋跟圓潤
        float halfWidth;
        if (c > 0.15f)
            halfWidth = Mathf.Lerp(0.245f, 0.225f, (c - 0.15f) / 0.85f);
        else if (c > -0.25f)
            halfWidth = 0.215f; // 足弓收腰
        else
            halfWidth = 0.225f; // 鞋跟

        // 鞋頭呈現飽滿圓頭軍靴形狀（超橢圓微調）
        float sx = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.86f);
        return new Vector2(sx * halfWidth * scaleXZ, z * scaleXZ);
    }

    private static void AddExtrudedFootLayer(MeshBuilder mb, float yBot, float yTop, float scaleXZ, float toeExtend, int uvCell, bool capBottom, bool capTop)
    {
        const int segs = 24;
        Vector3[] ringBot = new Vector3[segs];
        Vector3[] ringTop = new Vector3[segs];
        for (int i = 0; i < segs; i++)
        {
            float a = i * Mathf.PI * 2f / segs;
            Vector2 p = BootFootOutline(a, scaleXZ, toeExtend);
            ringBot[i] = new Vector3(p.x, yBot, p.y);
            ringTop[i] = new Vector3(p.x, yTop, p.y);
        }
        mb.AddRingBridge(ringBot, ringTop, uvCell);
        if (capBottom) mb.AddRingCap(ringBot, new Vector3(0f, yBot, 0.03f), invert: true, uvCell);
        if (capTop) mb.AddRingCap(ringTop, new Vector3(0f, yTop, 0.03f), invert: false, uvCell);
    }

    private static void AddBootVampLoft(MeshBuilder mb, int uvCellLeather, int uvCellToeCap)
    {
        const int segs = 24;
        // 5 層平滑收斂的鞋面隆起（從中底向上收弧，形成飽滿圓頭軍靴腳背）
        float[] heights = { 0.175f, 0.245f, 0.325f, 0.395f, 0.445f };
        float[] scalesX = { 1.00f, 0.98f, 0.91f, 0.78f, 0.62f };
        float[] toeMaxZ = { 0.49f, 0.46f, 0.39f, 0.27f, 0.14f };
        float[] heelMinZ = { -0.41f, -0.40f, -0.38f, -0.35f, -0.32f };

        Vector3[][] rings = new Vector3[heights.Length][];
        for (int r = 0; r < heights.Length; r++)
        {
            rings[r] = new Vector3[segs];
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                Vector2 basePt = BootFootOutline(a, 1.0f, 0f);
                float z = basePt.y >= 0f
                    ? (basePt.y / 0.48f) * toeMaxZ[r]
                    : (basePt.y / -0.42f) * heelMinZ[r];
                float x = basePt.x * scalesX[r];
                rings[r][i] = new Vector3(x, heights[r], z);
            }
        }

        for (int r = 0; r < heights.Length - 1; r++)
        {
            // 前緣（z > 0.24）塗上深棕強化鞋頭色，其餘為主皮革暖棕色
            for (int i = 0; i < segs; i++)
            {
                int ni = (i + 1) % segs;
                float avgZ = (rings[r][i].z + rings[r][ni].z + rings[r + 1][i].z + rings[r + 1][ni].z) * 0.25f;
                int cell = avgZ > 0.20f ? uvCellToeCap : uvCellLeather;
                mb.AddQuad(rings[r][i], rings[r][ni], rings[r + 1][ni], rings[r + 1][i], cell);
            }
        }
        mb.AddRingCap(rings[heights.Length - 1], new Vector3(0f, heights[heights.Length - 1], -0.09f), invert: false, uvCellLeather);
    }

    private static void AddBootShaftLoft(MeshBuilder mb, int uvCellShaft, int uvCellCuff)
    {
        const int segs = 20;
        // 腳踝以上高筒靴身（微微向後偏移 centered at z ≈ -0.09）
        float[] ys = { 0.36f, 0.54f, 0.72f, 0.87f, 0.94f, 0.99f };
        float[] rx = { 0.225f, 0.205f, 0.215f, 0.228f, 0.248f, 0.232f }; // 頂部微外翻形成軟墊靴口
        float[] rz = { 0.255f, 0.230f, 0.235f, 0.242f, 0.260f, 0.240f };
        float[] zc = { -0.10f, -0.09f, -0.085f, -0.085f, -0.090f, -0.092f };

        Vector3[][] rings = new Vector3[ys.Length][];
        for (int r = 0; r < ys.Length; r++)
        {
            rings[r] = new Vector3[segs];
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                rings[r][i] = new Vector3(Mathf.Sin(a) * rx[r], ys[r], zc[r] + Mathf.Cos(a) * rz[r]);
            }
        }

        for (int r = 0; r < ys.Length - 1; r++)
        {
            int cell = r >= 3 ? uvCellCuff : uvCellShaft;
            mb.AddRingBridge(rings[r], rings[r + 1], cell);
        }

        // 靴筒頂端內凹口（深橄欖棕內裡，從俯視鏡頭看立體感超棒！）
        Vector3[] innerRim = new Vector3[segs];
        Vector3[] innerHole = new Vector3[segs];
        for (int i = 0; i < segs; i++)
        {
            float a = i * Mathf.PI * 2f / segs;
            innerRim[i] = new Vector3(Mathf.Sin(a) * 0.165f, 0.96f, -0.092f + Mathf.Cos(a) * 0.175f);
            innerHole[i] = new Vector3(Mathf.Sin(a) * 0.150f, 0.78f, -0.092f + Mathf.Cos(a) * 0.160f);
        }
        mb.AddRingBridge(rings[ys.Length - 1], innerRim, uvCellCuff);
        mb.AddRingBridge(innerHole, innerRim, 0);
        mb.AddRingCap(innerHole, new Vector3(0f, 0.78f, -0.092f), invert: false, 0);
    }

    // ==================== 3. 軍靴高質感彩繪貼圖 (512x256, 4x2 圖集) ====================

    private static Texture2D BuildOrUpdateCombatBootTexture()
    {
        const int w = 512, h = 256;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[w * h];

        // 8 個區塊的基準色與高光/陰影漸層（動漫暖皮革軍靴 + 深炭橡膠底 + 黃銅扣 + 蔚藍翠綠翼）
        Color[] baseColors =
        {
            new Color(0.15f, 0.17f, 0.20f), // 0: 橡膠鞋底深炭灰
            new Color(0.45f, 0.28f, 0.17f), // 1: 軍靴主皮革暖栗棕（在青色地板上超高對比！）
            new Color(0.26f, 0.16f, 0.10f), // 2: 深棕強化鞋頭、後跟與皮帶
            new Color(0.28f, 0.30f, 0.22f), // 3: 軍綠橄欖厚墊靴口與鞋舌
            new Color(0.95f, 0.91f, 0.82f), // 4: 亮米白軍靴鞋帶
            new Color(0.92f, 0.74f, 0.26f), // 5: 暖亮黃銅扣環與鞋帶孔
            new Color(0.14f, 0.86f, 0.56f), // 6: 蔚藍檔案清爽翡翠綠小飛翼
            new Color(0.90f, 0.99f, 0.94f)  // 7: 亮白薄荷中翼高光
        };

        int cellW = w / 4;
        int cellH = h / 2;
        for (int y = 0; y < h; y++)
        {
            int row = y / cellH; // 0 = bottom, 1 = top
            float lv = (y % cellH) / (float)cellH;
            for (int x = 0; x < w; x++)
            {
                int col = x / cellW;
                float lu = (x % cellW) / (float)cellW;
                int idx = row * 4 + col;
                Color c = baseColors[idx];

                // 細緻動漫塗裝微漸層（上亮下略深 + 些許皮革/金屬質感紋理）
                float grad = Mathf.Lerp(0.86f, 1.14f, lv);
                float grain = Mathf.Sin(lu * 38f + lv * 24f) * 0.025f;
                if (idx == 1 || idx == 2)
                {
                    // 皮革邊緣微微縫線提亮感
                    float stitch = Mathf.Abs(lv - 0.12f) < 0.03f && ((int)(lu * 18f) % 2 == 0) ? 0.14f : 0f;
                    c = new Color(
                        Mathf.Clamp01(c.r * grad + grain + stitch),
                        Mathf.Clamp01(c.g * grad + grain * 0.8f + stitch * 0.85f),
                        Mathf.Clamp01(c.b * grad + grain * 0.6f + stitch * 0.55f),
                        1f);
                }
                else if (idx == 5)
                {
                    // 黃銅金屬高光帶
                    float sheen = Mathf.Exp(-Mathf.Pow((lv - 0.68f) / 0.18f, 2f)) * 0.26f;
                    c = new Color(Mathf.Clamp01(c.r * grad + sheen), Mathf.Clamp01(c.g * grad + sheen * 0.9f), Mathf.Clamp01(c.b * grad + sheen * 0.5f), 1f);
                }
                else
                {
                    c = new Color(Mathf.Clamp01(c.r * grad + grain), Mathf.Clamp01(c.g * grad + grain), Mathf.Clamp01(c.b * grad + grain), 1f);
                }

                pixels[y * w + x] = c;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), BootTexPath);
        File.WriteAllBytes(fullPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(BootTexPath, ImportAssetOptions.ForceUpdate);
        TextureImporter imp = AssetImporter.GetAtPath(BootTexPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.mipmapEnabled = true;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(BootTexPath);
    }

    private static Material BuildOrUpdateCombatBootMaterial(Texture2D tex)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(BootMatPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, BootMatPath);
        }
        else
        {
            mat.shader = shader;
        }

        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetColor("_SpecColor", new Color(0.28f, 0.25f, 0.22f, 1f));
        mat.SetFloat("_Smoothness", 0.35f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ==================== 4. 簡易程序化幾何建構器 ====================

    private sealed class MeshBuilder
    {
        private readonly List<Vector3> verts = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> tris = new List<int>();

        private static Rect CellUv(int cell)
        {
            int col = cell % 4;
            int row = cell / 4;
            const float pad = 0.025f;
            return new Rect(col * 0.25f + pad, row * 0.5f + pad, 0.25f - pad * 2f, 0.5f - pad * 2f);
        }

        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int cell)
        {
            Rect r = CellUv(cell);
            int s = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            uvs.Add(new Vector2(r.xMin, r.yMin));
            uvs.Add(new Vector2(r.xMax, r.yMin));
            uvs.Add(new Vector2(r.xMax, r.yMax));
            uvs.Add(new Vector2(r.xMin, r.yMax));
            tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
            tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
        }

        public void AddRingBridge(Vector3[] bot, Vector3[] top, int cell)
        {
            int n = bot.Length;
            for (int i = 0; i < n; i++)
            {
                int ni = (i + 1) % n;
                AddQuad(bot[i], bot[ni], top[ni], top[i], cell);
            }
        }

        public void AddRingCap(Vector3[] ring, Vector3 center, bool invert, int cell)
        {
            Rect r = CellUv(cell);
            Vector2 uvC = r.center;
            int n = ring.Length;
            int cIdx = verts.Count;
            verts.Add(center);
            uvs.Add(uvC);
            for (int i = 0; i < n; i++)
            {
                verts.Add(ring[i]);
                uvs.Add(uvC);
            }
            for (int i = 0; i < n; i++)
            {
                int a = cIdx + 1 + i;
                int b = cIdx + 1 + ((i + 1) % n);
                if (invert) { tris.Add(cIdx); tris.Add(b); tris.Add(a); }
                else        { tris.Add(cIdx); tris.Add(a); tris.Add(b); }
            }
        }

        public void AddBox(Vector3 center, Vector3 size, Quaternion rot, int cell)
        {
            Vector3 h = size * 0.5f;
            Vector3[] p =
            {
                new Vector3(-h.x, -h.y, -h.z), new Vector3( h.x, -h.y, -h.z),
                new Vector3( h.x,  h.y, -h.z), new Vector3(-h.x,  h.y, -h.z),
                new Vector3(-h.x, -h.y,  h.z), new Vector3( h.x, -h.y,  h.z),
                new Vector3( h.x,  h.y,  h.z), new Vector3(-h.x,  h.y,  h.z)
            };
            for (int i = 0; i < 8; i++) p[i] = center + rot * p[i];

            AddQuad(p[1], p[0], p[3], p[2], cell); // -Z
            AddQuad(p[4], p[5], p[6], p[7], cell); // +Z
            AddQuad(p[0], p[4], p[7], p[3], cell); // -X
            AddQuad(p[5], p[1], p[2], p[6], cell); // +X
            AddQuad(p[3], p[7], p[6], p[2], cell); // +Y
            AddQuad(p[0], p[1], p[5], p[4], cell); // -Y
        }

        public void AddBar(Vector3 a, Vector3 b, float thickness, int cell)
        {
            Vector3 dir = b - a;
            float len = dir.magnitude;
            if (len < 1e-4f) return;
            Quaternion rot = Quaternion.LookRotation(dir / len, Vector3.up);
            AddBox((a + b) * 0.5f, new Vector3(thickness, thickness, len), rot, cell);
        }

        public void AddRoundedCylinder(Vector3 center, float radBot, float radTop, float height, int segs, int cell, Quaternion? rotOverride = null)
        {
            Quaternion rot = rotOverride ?? Quaternion.identity;
            float hh = height * 0.5f;
            Vector3[] bot = new Vector3[segs];
            Vector3[] top = new Vector3[segs];
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float s = Mathf.Sin(a), c = Mathf.Cos(a);
                bot[i] = center + rot * new Vector3(s * radBot, -hh, c * radBot);
                top[i] = center + rot * new Vector3(s * radTop,  hh, c * radTop);
            }
            AddRingBridge(bot, top, cell);
            AddRingCap(bot, center + rot * new Vector3(0f, -hh, 0f), invert: true, cell);
            AddRingCap(top, center + rot * new Vector3(0f,  hh, 0f), invert: false, cell);
        }

        public Mesh ToMesh(string name)
        {
            Mesh m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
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
