#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// 戰鬥音效與角色語音的設定 (由 AudioSetupBuilder 呼叫)：
// 建立四個角色的 CharacterVoiceSet；設定砲台、戰車、小 Peroro、兩隻 Boss 的 Prefab；
// 設定戰鬥場景的玩家 (語音、大招聲)、砲台發射器、直升機；選角場景的角色語音。
// 音量偏小的 (槍聲、受擊、直升機…) 是依需求「聽得到就好」
public static class GameplayAudioSetup
{
    private const string VoiceFolder = "Assets/STG game/resources/Audio/Voices";
    private const string PrefabFolder = "Assets/STG game/resources/prefab/";
    private const string SelectionPath = "Assets/STG game/resources/prefab/CharacterSelect/GameSelection.asset";

    private static readonly string[] CharacterIds = { "CH0331", "CH0187", "CH0334", "CH0175" };

    // 受擊聲：連射時至少隔這麼久才再響
    private const float HurtInterval = 0.08f;
    // 直升機一波三顆飛彈依序爆炸，只響第一顆
    private const float MissileWaveInterval = 2f;

    // ---- 角色語音 ----

    public static CharacterVoiceSet[] GetOrCreateVoiceSets()
    {
        if (!AssetDatabase.IsValidFolder(VoiceFolder)) AssetDatabase.CreateFolder("Assets/STG game/resources/Audio", "Voices");

        CharacterVoiceSet[] sets = new CharacterVoiceSet[CharacterIds.Length];
        for (int i = 0; i < CharacterIds.Length; i++)
        {
            string id = CharacterIds[i];
            string lower = id.ToLowerInvariant();
            string path = VoiceFolder + "/Voice_" + id + ".asset";
            CharacterVoiceSet set = AssetDatabase.LoadAssetAtPath<CharacterVoiceSet>(path);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<CharacterVoiceSet>();
                AssetDatabase.CreateAsset(set, path);
            }

            SerializedObject serialized = new SerializedObject(set);
            serialized.FindProperty("characterId").stringValue = id;
            SetSound(serialized, "battleStart", lower + "_battle_in_1", 1f);
            SetSound(serialized, "dash", lower + "_battle_shout_3", 1f);
            SetSound(serialized, "move", lower + "_battle_move_2", 1f);
            SetSound(serialized, "victory", lower + "_battle_victory_1", 1f);
            SetSound(serialized, "select", lower + "_formation_select", 1f);
            SetSound(serialized, "defeat", lower + "_tactic_defeat_1", 1f);
            SetSound(serialized, "damage", lower + "_battle_damage_1", 1f);
            // Arisu 一次只響一發、又短，用連射角色的 0.25 聽起來太小
            // Wakamo 一發一發射、間隔長，也要比連射角色大聲
            SetSound(serialized, "basicAttack", BasicAttackClip(id), id == "CH0334" ? 0.8f : id == "CH0175" ? 0.6f : 0.25f);
            // F 技能 = EX 語音 1、Q 技能 = EX 語音 2 (Arisu 的檔名多一段變化編號，例如 ch0334_exskill_1_1)
            SetSound(serialized, "burstSkill", ExSkillLine(lower, 1), 1f);
            SetSound(serialized, "exSkill", ExSkillLine(lower, 2), 1f);
            // 開 F 的雷射聲只有 Rio (光束大招)；Toki 的 F 綠色連射每發都播槍聲
            SetSound(serialized, "burstStart", id == "CH0331" ? "SE_Laser_02" : null, 1f);
            SetSound(serialized, "burstShot", id == "CH0187" ? TokiShot : null, 0.25f);
            // Wakamo 第 4 發 (×1.5) 的槍聲 (使用者 2026-12-07 指定)；其他角色留空 = 用一般槍聲
            SetSound(serialized, "empoweredShot", id == "CH0175" ? "SFX_CH0175_Public_Hit_01" : null, 0.8f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
            sets[i] = set;
        }

        AssetDatabase.SaveAssets();
        return sets;
    }

    private const string TokiShot = "SFX_Common_AR_One_01";
    private const string ArisuSingleShotPath = "Assets/STG game/resources/Audio/SFX_Common_AR_CH0334_Shot_01_Single.wav";
    // BA 的 Arisu 槍聲一個檔四發 (0.2 秒一發)，遊戲裡一次只射一發：只留第一發 (0.18 秒，下一發之前淡出)
    private const float ArisuShotLength = 0.18f;
    private const float ArisuShotFade = 0.05f;
    private const string ShieldSwitchPath = "Assets/STG game/resources/Audio/UI_Glitter_02_ShieldSwitch.wav";
    // UI_Glitter_02.ogg 的第一個音在 0.50 秒結束、0.60 秒起第二個音：只保留第一個音並柔和淡出，小聲點綴
    private const float ShieldSwitchLength = 0.50f;
    private const float ShieldSwitchFade = 0.18f;

    private static string BasicAttackClip(string id)
    {
        switch (id)
        {
            case "CH0187": return TokiShot;
            // 使用者 2026-12-07 指定
            case "CH0175": return "SFX_Ch0175_Hit_Start_01";
            case "CH0334": return ArisuSingleShot() != null ? System.IO.Path.GetFileNameWithoutExtension(ArisuSingleShotPath) : null;
            default: return "SFX_Common_HG_Suppressed_01";
        }
    }

    private static AudioClip ArisuSingleShot()
    {
        AudioClip existing = AssetDatabase.LoadAssetAtPath<AudioClip>(ArisuSingleShotPath);
        if (existing != null) return existing;

        return AudioClipTrimmer.SaveStart(FindClip("SFX_Common_AR_CH0334_Shot_01"), ArisuShotLength, ArisuShotFade, ArisuSingleShotPath);
    }

    private static AudioClip ShieldSwitchClip()
    {
        AudioClip existing = AssetDatabase.LoadAssetAtPath<AudioClip>(ShieldSwitchPath);
        if (existing != null) return existing;

        return AudioClipTrimmer.SaveStart(FindClip("UI_Glitter_02"), ShieldSwitchLength, ShieldSwitchFade, ShieldSwitchPath);
    }

    // ---- Prefab ----

    public static void ApplyPrefabs()
    {
        EditPrefab("EnemyTurret", root =>
        {
            Configure(root.GetComponent<EnemyHealth>(), so =>
            {
                SetSound(so, "hurtSound", "SFX_Common_Hit_Mech_Short_01", 0.35f, HurtInterval);
                // 使用者 2026-12-11：改用 HoverCraft 共用的 SFX_Obstacles 小爆炸，和戰車區分
                SetSound(so, "deathSound", "SFX_Obstacles_Explosion_S_02", 0.8f, 0.1f);
            });
        });

        // 盾兵是機器人：用電子爆炸 (能量盾破掉的 SE_Electric_04 是使用者指定，不動)
        EditPrefab("ShieldTrooper/ShieldTrooper", root =>
        {
            Configure(root.GetComponent<EnemyHealth>(), so => SetSound(so, "deathSound", "SFX_Obstacles_prop_Electronic_Explosion_03", 0.8f, 0.1f));
        });

        EditPrefab("Tank", root =>
        {
            Configure(root.GetComponent<EnemyHealth>(), so => SetSound(so, "hurtSound", "SFX_Common_Hit_Mech_Short_01", 0.35f, HurtInterval));
            LoopingSound loop = GetOrAdd<LoopingSound>(root);
            Configure(loop, so =>
            {
                so.FindProperty("clip").objectReferenceValue = FindClip("SFX_HeavyTank_Common_Loop");
                so.FindProperty("volume").floatValue = 0.5f;
            });
            Configure(root.GetComponent<TankCharge>(), so => so.FindProperty("moveSound").objectReferenceValue = loop);
        });

        EditPrefab("Peroro_Minion", root =>
        {
            Configure(root.GetComponent<EnemyHealth>(), so =>
            {
                SetSound(so, "hurtSound", "SFX_Common_Hit_Mech_Short_01", 0.35f, HurtInterval);
                SetSound(so, "deathSound", "SFX_Perorozilla_Explosion_Splash_02_0", 0.8f);
            });
            Configure(root.GetComponent<ColorShield>(), so => SetSound(so, "breakSound", "SFX_Obstacles_prop_Electronic_Explosion_03", 0.6f));
            Configure(root.GetComponent<PeroroMinion>(), so => SetSound(so, "boltSound", "SFX_Perorozilla_Laser", 0.5f, 0.05f));
        });

        EditPrefab("Boss_Binah", root =>
        {
            Configure(root.GetComponent<EnemyHealth>(), so => SetSound(so, "deathSound", "SFX_Binah_Death", 1f));
            Configure(root.GetComponent<BossDebrisAttack>(), so =>
            {
                SetSound(so, "attackSound", "SFX_Binah_NomalSkill_EXP_01", 0.8f);
                SetSound(so, "landSound", "SFX_Obstacles_Explosion_M_03", 0.5f, 0.05f);
            });
            Configure(root.GetComponent<BinahDragonCharge>(), so => SetSound(so, "chargeSound", "SFX_Obstacles_Explosion_M_02", 0.8f));
            Configure(root.GetComponent<BinahReposition>(), so =>
            {
                SetSound(so, "moveSound", "SFX_Binah_Dying", 0.8f);
                SetSound(so, "splashSound", "SE_SandBlow_03", 0.8f);
            });
            Configure(root.GetComponent<BinahLaneBeamAttack>(), so =>
            {
                SetSound(so, "chargeSound", "SFX_Binah_EX1_02", 1f);
                SetSound(so, "fireSound", "SFX_Binah_EX3_03", 1f);
            });
            Configure(root.GetComponent<BinahCannonMechanic>(), so =>
            {
                SetSound(so, "chargeSound", "SFX_Binah_EX1_02", 1f);
                SetSound(so, "fireSound", "SFX_Binah_EX3_03", 1f);
            });
            Configure(GetOrAdd<PlaySoundOnStart>(root), so => SetSound(so, "sound", "SFX_Binah_Start", 1f));
        });

        EditPrefab("Boss_Perorozilla", root =>
        {
            Configure(root.GetComponent<BossLaserAttack>(), so =>
            {
                SetSound(so, "chargeSound", "SFX_Perorozilla_EX1_Beam_01", 1f);
                SetSound(so, "fireSound", "SFX_Perorozilla_EX1_Beam_02", 1f);
            });
            Configure(root.GetComponent<BossSummonAttack>(), so => SetSound(so, "summonSound", "SFX_Perorozilla_EX3_0", 1f));
            Configure(root.GetComponent<BossDebrisAttack>(), so =>
            {
                SetSound(so, "attackSound", "SFX_Perorozilla_EX2", 0.8f);
                SetSound(so, "landSound", "SFX_Obstacles_prop_Desert_Rock4", 0.5f, 0.05f);
            });
        });
    }

    // ---- 場景 (在目前的 Active 場景操作) ----

    public static void ApplyBattleScene()
    {
        CharacterVoiceSet[] sets = GetOrCreateVoiceSets();
        PlayerLaser laser = Find<PlayerLaser>();
        if (laser != null)
        {
            ApplySkillSounds(laser.gameObject);
            ApplyWakamoSounds(laser.gameObject);
            PlayerVoice voice = GetOrAdd<PlayerVoice>(laser.gameObject);
            Configure(voice, so =>
            {
                SetArray(so.FindProperty("voiceSets"), sets);
                so.FindProperty("gameSelection").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameSelection>(SelectionPath);
                so.FindProperty("battleFlow").objectReferenceValue = Find<BattleFlow>();
            });
        }

        Configure(Find<EnemyBulletSpawner>(), so => SetSound(so, "fireSound", "SE_Laser_01", 0.35f, 0.05f));
        Configure(Find<CornerBarrage>(), so => SetSound(so, "fireSound", "SE_Laser_01", 0.35f, 0.05f));

        ApacheGunship apache = Find<ApacheGunship>();
        if (apache == null) return;

        LoopingSound rotor = GetOrAdd<LoopingSound>(apache.gameObject);
        Configure(rotor, so =>
        {
            so.FindProperty("clip").objectReferenceValue = FindClip("SFX_Common_Helicopter");
            so.FindProperty("volume").floatValue = 0.3f;
        });
        Configure(apache, so =>
        {
            so.FindProperty("rotorSound").objectReferenceValue = rotor;
            SetSound(so, "missileLaunchSound", "SFX_Common_Heli_Shot_01", 0.4f);
            SetSound(so, "missileExplosionSound", "SFX_Explosion_Blue_01", 0.8f, MissileWaveInterval);
        });
        Configure(apache.GetComponent<EnemyHealth>(), so => SetSound(so, "hurtSound", "SFX_Common_Hit_Mech_Short_01", 0.35f, HurtInterval));
    }

    // Arisu / Toki 技能的音效 (使用者 2026-12-05 指定的 BA 音檔)；會中途停的長音檔用 LoopingSound (子物件)
    private static void ApplySkillSounds(GameObject player)
    {
        Configure(player.GetComponent<PlayerPolarity>(), so =>
        {
            AudioClip clip = ShieldSwitchClip();
            SerializedProperty prop = so.FindProperty("switchSound");
            prop.FindPropertyRelative("clip").objectReferenceValue = clip;
            prop.FindPropertyRelative("volume").floatValue = 0.25f;
            prop.FindPropertyRelative("minInterval").floatValue = 0.05f;
        });
        Configure(player.GetComponent<PlayerOrbLauncher>(), so => SetSound(so, "launchSound", "SFX_Common_RG_aris_Attack", 0.8f));
        Configure(player.GetComponent<PlayerFullBurst>(), so =>
        {
            SetSound(so, "startSound", null, 1f);
            so.FindProperty("chargeLoop").objectReferenceValue = Loop(player, "Sound_ArisuCharge", "SE_HODLaser_01", 0.8f);
            so.FindProperty("beamLoop").objectReferenceValue = Loop(player, "Sound_ArisuBeam", "SE_Laser_05", 0.6f);
            SetSound(so, "missileSound", "SFX_Common_AR_CH0334_AttackStart_03", 0.6f);
        });
        Configure(player.GetComponent<PlayerArmorForm>(), so =>
        {
            SetSound(so, "landSound", "SFX_Common_CH0187_B03_Reload_01", 1f);
            // 原作 CH0187_EX1 時間軸：外骨骼落地的音效 (SFX_CH0187_Ex01_Drop) 在 1.5 秒
            so.FindProperty("landSoundDelay").floatValue = 1.5f;
            so.FindProperty("gunLoop").objectReferenceValue = Loop(player, "Sound_TokiArmorGun", "SE_MGShot_03", 0.5f);
            // 光束砲用 Rio F 的雷射聲
            SetSound(so, "cannonSound", "SE_Laser_02", 1f);
        });
    }

    // Wakamo (第一版，使用者沒指定，先用 BA 的 Wakamo 音效)：換彈 = 狙擊槍拉槍栓 (從 BA 輸出複製到 resources/Audio)，
    // Q 掛印記 = 她的技能氣場聲、引爆 = 她的爆炸命中聲
    private static void ApplyWakamoSounds(GameObject player)
    {
        Configure(player.GetComponent<PlayerMagazine>(), so => SetSound(so, "reloadSound", "SFX_Common_CH0161_SR_Bolt_Reload_01", 0.8f));
        Configure(player.GetComponent<PlayerDetonationMark>(), so =>
        {
            SetSound(so, "markSound", "SFX_CH0175_Public_Aura_Start_01", 0.8f);
            SetSound(so, "detonateSound", "SFX_CH0175_Hit_Explosion", 0.8f);
        });
    }

    private static LoopingSound Loop(GameObject player, string name, string clipName, float volume)
    {
        Transform child = player.transform.Find(name);
        if (child == null)
        {
            child = new GameObject(name).transform;
            child.SetParent(player.transform, false);
        }

        LoopingSound loop = GetOrAdd<LoopingSound>(child.gameObject);
        Configure(loop, so =>
        {
            so.FindProperty("clip").objectReferenceValue = FindClip(clipName);
            so.FindProperty("volume").floatValue = volume;
        });
        return loop;
    }

    public static void ApplyCharacterSelectScene()
    {
        CharacterVoiceSet[] sets = GetOrCreateVoiceSets();
        Configure(Find<CharacterSelectScreen>(), so => SetArray(so.FindProperty("voiceSets"), sets));
    }

    // ---- 小工具 ----

    private static void EditPrefab(string name, System.Action<GameObject> edit)
    {
        string path = PrefabFolder + name + ".prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void Configure(Object target, System.Action<SerializedObject> edit)
    {
        if (target == null) return;

        SerializedObject serialized = new SerializedObject(target);
        edit(serialized);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetSound(SerializedObject serialized, string field, string clipName, float volume, float minInterval = 0f)
    {
        SerializedProperty sound = serialized.FindProperty(field);
        if (sound == null)
        {
            Debug.LogWarning("[GameplayAudioSetup] " + serialized.targetObject.GetType().Name + " 沒有欄位 " + field);
            return;
        }

        // clipName 留空 = 這個角色不用這個聲音
        sound.FindPropertyRelative("clip").objectReferenceValue = string.IsNullOrEmpty(clipName) ? null : FindClip(clipName);
        sound.FindPropertyRelative("volume").floatValue = volume;
        sound.FindPropertyRelative("minInterval").floatValue = minInterval;
    }

    // chxxxx_exskill_n，沒有的話用第一個變化 chxxxx_exskill_n_1
    private static string ExSkillLine(string lowerId, int index)
    {
        string name = lowerId + "_exskill_" + index;
        foreach (string guid in AssetDatabase.FindAssets(name + " t:AudioClip"))
        {
            if (System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid)) == name) return name;
        }

        return name + "_1";
    }

    // 依檔名 (不含副檔名) 在整個專案找音檔
    private static AudioClip FindClip(string name)
    {
        foreach (string guid in AssetDatabase.FindAssets(name + " t:AudioClip"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        Debug.LogWarning("[GameplayAudioSetup] 找不到音檔 " + name);
        return null;
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }

    private static T Find<T>() where T : Component
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }

        return null;
    }

    private static void SetArray(SerializedProperty property, Object[] values)
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
#endif
