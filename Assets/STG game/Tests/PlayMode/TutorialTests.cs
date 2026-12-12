using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 教學模式 (使用者 2026-12-11)：左上教學目標 (完成的劃線變灰)、左下 Rio 對話框、畫面說明的聚光燈、教學流程
public class TutorialTests
{
    private readonly List<Object> created = new List<Object>();

    private T Track<T>(T obj) where T : Object
    {
        created.Add(obj);
        return obj;
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        for (int i = created.Count - 1; i >= 0; i--)
        {
            if (created[i] != null) Object.Destroy(created[i]);
        }
        created.Clear();
        foreach (EnemyHealth enemy in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)) Object.Destroy(enemy.gameObject);
    }

    private static Text NewText(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 20;
        return text;
    }

    // ---- 教學目標 ----

    private TutorialObjectiveList NewObjectives()
    {
        GameObject root = Track(new GameObject("Objectives", typeof(RectTransform)));
        root.SetActive(false);
        Text title = NewText("Title", root.transform);
        GameObject row = new GameObject("Row", typeof(RectTransform));
        row.transform.SetParent(root.transform, false);
        NewText("Label", row.transform);
        GameObject strike = new GameObject("Strike", typeof(RectTransform));
        strike.transform.SetParent(row.transform, false);
        strike.AddComponent<Image>();
        row.SetActive(false);

        TutorialObjectiveList list = root.AddComponent<TutorialObjectiveList>();
        TestUtil.SetField(list, "panel", root);
        TestUtil.SetField(list, "titleLabel", title);
        TestUtil.SetField(list, "rowTemplate", (RectTransform)row.transform);
        root.SetActive(true);
        return list;
    }

    [UnityTest]
    public IEnumerator Objectives_CompletedOnesAreStruckThroughAndGrey()
    {
        TutorialObjectiveList list = NewObjectives();
        yield return null;

        list.Show("移動", "W", "A", "Shift");
        Assert.AreEqual(3, list.Count);
        Assert.IsFalse(list.AllComplete);

        list.Complete(1);
        Assert.IsTrue(list.IsComplete(1));
        Assert.IsFalse(list.IsComplete(0));
        Text label = list.RowLabel(1);
        Image strike = list.RowStrike(1);
        Assert.IsTrue(strike.gameObject.activeSelf, "struck through");
        Assert.Greater(strike.rectTransform.sizeDelta.x, 0f);
        Assert.Less(label.color.r, 0.8f, "greyed out");
        Assert.IsFalse(list.RowStrike(0).gameObject.activeSelf);

        list.Complete(0);
        list.Complete(2);
        Assert.IsTrue(list.AllComplete);

        list.Show("攻擊", "射擊");
        Assert.AreEqual(1, list.Count);
        Assert.IsFalse(list.AllComplete, "a new step starts fresh");
        Assert.IsFalse(list.RowStrike(0).gameObject.activeSelf);
    }

    // ---- 對話框 ----

    private TutorialDialogue NewDialogue(out Text line)
    {
        GameObject root = Track(new GameObject("Dialogue", typeof(RectTransform)));
        root.SetActive(false);
        GameObject panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(root.transform, false);
        line = NewText("Line", panel.transform);
        TutorialDialogue dialogue = root.AddComponent<TutorialDialogue>();
        TestUtil.SetField(dialogue, "panel", panel);
        TestUtil.SetField(dialogue, "lineLabel", line);
        TestUtil.SetField(dialogue, "charactersPerSecond", 40f);
        TestUtil.SetField(dialogue, "autoHoldSeconds", 0.2f);
        root.SetActive(true);
        return dialogue;
    }

    // 要等玩家按的台詞：打字中按一下 = 直接顯示整句，再按一下才往下
    [UnityTest]
    public IEnumerator Dialogue_WaitsForInput_FirstPressCompletesTheLine()
    {
        TutorialDialogue dialogue = NewDialogue(out Text line);
        yield return null;
        Time.timeScale = 0f;

        bool done = false;
        dialogue.StartCoroutine(Run(dialogue.Say("老師，你來了。這裡是模擬訓練場。", true), () => done = true));
        yield return null;
        yield return null;
        Assert.IsTrue(dialogue.IsShowing);
        Assert.Less(line.text.Length, "老師，你來了。這裡是模擬訓練場。".Length, "still typing (unscaled time, even when paused)");

        dialogue.Advance();
        yield return null;
        Assert.AreEqual("老師，你來了。這裡是模擬訓練場。", line.text);
        Assert.IsFalse(done);

        dialogue.Advance();
        yield return null;
        yield return null;
        Assert.IsTrue(done);
    }

    // 遊玩中的台詞：打完字停一下自己往下 (不擋操作)
    [UnityTest]
    public IEnumerator Dialogue_AutoLine_MovesOnByItself()
    {
        TutorialDialogue dialogue = NewDialogue(out Text line);
        yield return null;

        bool done = false;
        dialogue.StartCoroutine(Run(dialogue.Say("做得很好，老師。", false), () => done = true));
        yield return new WaitForSecondsRealtime(1.2f);

        Assert.IsTrue(done);
        Assert.AreEqual("做得很好，老師。", line.text);
    }

    // 點一下推進對話時有 UI 點擊音 (使用者 2026-12-11)
    [UnityTest]
    public IEnumerator Dialogue_Advance_PlaysAClickSound()
    {
        TutorialDialogue dialogue = NewDialogue(out _);
        AudioClip click = Track(AudioClip.Create("Click", 100, 1, 44100, false));
        TestUtil.SetField(dialogue, "clickSound", click);
        int clicks = 0;
        System.Action<AudioClip> counter = clip => { if (clip == click) clicks++; };
        GameAudio.OnSfxPlayed += counter;
        try
        {
            yield return null;
            dialogue.StartCoroutine(dialogue.Say("老師。", true));
            yield return null;

            dialogue.Advance();
            Assert.AreEqual(1, clicks);
        }
        finally
        {
            GameAudio.OnSfxPlayed -= counter;
        }
    }

    private static IEnumerator Run(IEnumerator routine, System.Action finished)
    {
        yield return routine;
        finished();
    }

    // ---- 開場特寫 ----

    // 天空盒的四個角 (45°、135°...) 水平看過去會穿幫 (使用者 2026-12-11 回報破圖)：
    // 特寫時把角色暫時轉到臉朝正東西南北，鏡頭正對天空盒一面的中央；拉回遊玩視角後角色轉回原本方向
    [UnityTest]
    public IEnumerator OpeningCamera_LooksAlongASkyboxFace_AndRestoresThePlayer()
    {
        GameObject player = Track(new GameObject("Player"));
        player.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
        GameObject head = new GameObject("Bip001 Head");
        head.transform.SetParent(player.transform, false);
        head.transform.localPosition = new Vector3(0f, 7f, 0f);
        head.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward); // 臉朝外的軸 (up) = 角色正面
        Camera camera = Track(new GameObject("Cam")).AddComponent<Camera>();
        camera.transform.position = new Vector3(0f, 60f, -40f);

        GameObject go = Track(new GameObject("Opening"));
        go.SetActive(false);
        TutorialOpeningCamera opening = go.AddComponent<TutorialOpeningCamera>();
        TestUtil.SetField(opening, "playCamera", camera);
        TestUtil.SetField(opening, "player", player.transform);
        TestUtil.SetField(opening, "returnDuration", 0.1f);
        go.SetActive(true);
        yield return null;

        opening.FocusFace();
        float yaw = Mathf.Repeat(camera.transform.eulerAngles.y, 90f);
        Assert.That(Mathf.Min(yaw, 90f - yaw), Is.LessThan(0.5f), "camera looks straight at a skybox face, not a corner");
        Vector3 toCamera = camera.transform.position - head.transform.position;
        toCamera.y = 0f;
        Assert.Greater(Vector3.Dot(toCamera.normalized, player.transform.forward), 0.99f, "still in front of her face");

        yield return opening.ReturnToPlay();
        Assert.AreEqual(200f, player.transform.eulerAngles.y, 0.5f, "turned back afterwards");
        Assert.AreEqual(new Vector3(0f, 60f, -40f), camera.transform.position);
    }

    // ---- 聚光燈 ----

    [UnityTest]
    public IEnumerator Spotlight_DarkensEverythingButTheTarget()
    {
        GameObject rootObject = Track(new GameObject("Spotlight", typeof(RectTransform)));
        RectTransform root = (RectTransform)rootObject.transform;
        root.sizeDelta = new Vector2(1000f, 500f);
        root.pivot = new Vector2(0.5f, 0.5f);
        Image[] shades = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            GameObject shade = new GameObject("Shade" + i, typeof(RectTransform));
            shade.transform.SetParent(root, false);
            shades[i] = shade.AddComponent<Image>();
        }
        TutorialSpotlight spotlight = rootObject.AddComponent<TutorialSpotlight>();
        TestUtil.SetField(spotlight, "root", root);
        TestUtil.SetField(spotlight, "top", shades[0]);
        TestUtil.SetField(spotlight, "bottom", shades[1]);
        TestUtil.SetField(spotlight, "left", shades[2]);
        TestUtil.SetField(spotlight, "right", shades[3]);

        // 目標：root 座標 x -400 ~ -200、y -200 ~ -100 (左下角附近)
        RectTransform target = (RectTransform)new GameObject("Target", typeof(RectTransform)).transform;
        target.SetParent(root, false);
        target.sizeDelta = new Vector2(200f, 100f);
        target.anchoredPosition = new Vector2(-300f, -150f);
        yield return null;

        spotlight.Focus(target, 0f);

        Assert.IsTrue(spotlight.IsShowing);
        Assert.AreEqual(1000f, shades[0].rectTransform.rect.width, 0.5f, "top strip spans the width");
        Assert.AreEqual(350f, shades[0].rectTransform.rect.height, 0.5f, "top strip: from the target's top (-100) to the screen top (250)");
        Assert.AreEqual(50f, shades[1].rectTransform.rect.height, 0.5f, "bottom strip: -250 to -200");
        Assert.AreEqual(100f, shades[2].rectTransform.rect.width, 0.5f, "left strip: -500 to -400");
        Assert.AreEqual(100f, shades[2].rectTransform.rect.height, 0.5f, "side strips are as tall as the hole");
        Assert.AreEqual(700f, shades[3].rectTransform.rect.width, 0.5f, "right strip: -200 to 500");

        spotlight.Hide();
        Assert.IsFalse(spotlight.IsShowing);
    }

    // ---- 盾兵反彈 (教學偵測用) ----

    [UnityTest]
    public IEnumerator EnergyShield_Deflect_RaisesAnEvent()
    {
        GameObject go = Track(new GameObject("Shield"));
        go.AddComponent<EnemyHealth>();
        EnergyShield shield = go.AddComponent<EnergyShield>();
        shield.Setup(BulletPolarity.Blue, null);
        int deflects = 0;
        shield.OnDeflected += () => deflects++;
        yield return null;

        Assert.IsFalse(shield.TryDeflect(BulletPolarity.Yellow, Vector3.zero));
        Assert.IsTrue(shield.TryDeflect(BulletPolarity.Blue, Vector3.zero));
        Assert.AreEqual(1, deflects);
    }

    // ---- 教學流程 ----

    private PlayerHealth NewPlayer()
    {
        GameObject go = Track(new GameObject("Player"));
        go.SetActive(false);
        go.tag = "Player";
        PlayerHealth health = go.AddComponent<PlayerHealth>();
        go.AddComponent<PlayerPolarity>();
        go.AddComponent<PlayerActionLock>();
        go.SetActive(true);
        return health;
    }

    private TutorialDirector NewDirector(bool tutorial, PlayerHealth player, GameObject[] disabled, GameObject turretPrefab = null)
    {
        GameSelection selection = Track(ScriptableObject.CreateInstance<GameSelection>());
        if (tutorial) selection.SelectTutorial("CH0331");
        else selection.Select("CH0331", new BossProfile[0], false);

        GameObject go = Track(new GameObject("Tutorial"));
        go.SetActive(false);
        TutorialDirector director = go.AddComponent<TutorialDirector>();
        TestUtil.SetField(director, "gameSelection", selection);
        TestUtil.SetField(director, "player", player);
        TestUtil.SetField(director, "disabledObjects", disabled);
        TestUtil.SetField(director, "objectives", NewObjectives());
        TestUtil.SetField(director, "dialogue", NewDialogue(out _));
        if (turretPrefab != null) TestUtil.SetField(director, "turretPrefab", turretPrefab);
        go.SetActive(true);
        return director;
    }

    // 教學模式：場上的砲台、直升機、戰車、Boss 倒數等全部關掉；玩家先沒有護盾、不能攻擊
    [UnityTest]
    public IEnumerator Tutorial_TurnsOffTheBattle_NoShieldNoAttack()
    {
        PlayerHealth player = NewPlayer();
        GameObject turrets = Track(new GameObject("Enemy"));
        TutorialDirector director = NewDirector(true, player, new[] { turrets });
        yield return null;

        Assert.IsTrue(director.IsTutorial);
        Assert.IsFalse(turrets.activeSelf);
        Assert.IsTrue(player.GetComponent<PlayerPolarity>().IsShieldSuppressed);
        Assert.IsTrue(player.GetComponent<PlayerActionLock>().IsLocked);
    }

    [UnityTest]
    public IEnumerator NotTutorial_LeavesTheBattleAlone()
    {
        PlayerHealth player = NewPlayer();
        GameObject turrets = Track(new GameObject("Enemy"));
        TutorialDirector director = NewDirector(false, player, new[] { turrets });
        yield return null;

        Assert.IsFalse(director.IsTutorial);
        Assert.IsTrue(turrets.activeSelf);
        Assert.IsFalse(player.GetComponent<PlayerPolarity>().IsShieldSuppressed);
        Assert.IsFalse(player.GetComponent<PlayerActionLock>().IsLocked);
    }

    // 第 1 階段：W A S D Shift 都按過才進第 2 階段 (生成砲台、解鎖攻擊)
    [UnityTest]
    public IEnumerator MoveLesson_AllKeysPressed_ThenTheAttackLessonSpawnsATurret()
    {
        PlayerHealth player = NewPlayer();
        GameObject turretPrefab = Track(new GameObject("TurretPrefab"));
        turretPrefab.SetActive(false);
        turretPrefab.AddComponent<EnemyHealth>();
        TutorialDirector director = NewDirector(true, player, new GameObject[0], turretPrefab);
        TestUtil.SetField(director, "praiseHoldSeconds", 0f);
        yield return null;

        director.StartLessons();
        yield return null;
        Assert.AreEqual(1, director.CurrentLesson);

        for (int i = 0; i < 4; i++) director.NotifyMoveKey(i);
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.AreEqual(1, director.CurrentLesson, "Shift not pressed yet");

        director.NotifyMoveKey(4);
        float timeout = Time.realtimeSinceStartup + 5f;
        while (director.CurrentLesson < 2 && Time.realtimeSinceStartup < timeout) yield return null;

        Assert.AreEqual(2, director.CurrentLesson);
        Assert.IsNotNull(director.Turret, "a turret to shoot at");
        Assert.IsFalse(player.GetComponent<PlayerActionLock>().IsLocked, "attack unlocked");
    }

    // 教學中玩家完全無敵 (不扣血、不死亡)，但受到傷害時依然觸發 OnDamaged 讓 PlayerHitFlash 閃爍
    [UnityTest]
    public IEnumerator Tutorial_PlayerIsInvincible_ButStillTriggersHitFlash()
    {
        PlayerHealth player = NewPlayer();
        NewDirector(true, player, new GameObject[0]);
        yield return null;

        int hitEvents = 0;
        player.OnDamaged += () => hitEvents++;
        int before = player.CurrentHealth;
        player.TakeUnavoidableDamage(player.MaxHealth + 5);

        Assert.IsFalse(player.IsDead);
        Assert.AreEqual(before, player.CurrentHealth, "no HP lost in tutorial");
        Assert.AreEqual(1, hitEvents, "still raises OnDamaged so PlayerHitFlash blinks");
    }

    // ---- 第 5 階段：警示圈 / 第 6 階段：掉落道具 (使用者 2026-12-13) ----

    private GameObject NewStrikePrefab()
    {
        GameObject root = Track(new GameObject("StrikePrefab"));
        root.SetActive(false);
        Renderer ring = NewQuad(root.transform);
        Renderer fill = NewQuad(root.transform);
        AreaStrike strike = root.AddComponent<AreaStrike>();
        TestUtil.SetField(strike, "ringRenderer", ring);
        TestUtil.SetField(strike, "fillRenderer", fill);
        TestUtil.SetField(strike, "fillDisc", fill.transform);
        return root;
    }

    private static Renderer NewQuad(Transform parent)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.transform.SetParent(parent, false);
        return quad.GetComponent<Renderer>();
    }

    private TutorialDirector StartAtLesson(int lesson, PlayerHealth player)
    {
        TutorialDirector director = NewDirector(true, player, new GameObject[0]);
        TestUtil.SetField(director, "firstLesson", lesson);
        TestUtil.SetField(director, "praiseHoldSeconds", 0f);
        TestUtil.SetField(director, "areaMin", new Vector2(-1000f, -1000f));
        TestUtil.SetField(director, "areaMax", new Vector2(1000f, 1000f));
        return director;
    }

    // 第 6 階段：警示圈依序練習 紅 (必須躲開) → 藍 (脈衝) → 黃 (烈焰)；被打中的不算，三色都無傷通過才進第 7 階段 (掉落道具)
    [UnityTest]
    public IEnumerator WarningLesson_OnlyDodgedCirclesCount()
    {
        PlayerHealth player = NewPlayer();
        player.gameObject.AddComponent<CapsuleCollider>();
        TutorialDirector director = StartAtLesson(6, player);
        TestUtil.SetField(director, "warningStrikePrefab", NewStrikePrefab());
        TestUtil.SetField(director, "warningStrikeSeconds", 0.25f);
        TestUtil.SetField(director, "warningFirstDelay", 0f);
        TestUtil.SetField(director, "warningInterval", 0.05f);
        yield return null;

        director.StartLessons();
        yield return null;
        Assert.AreEqual(6, director.CurrentLesson);

        // 第一個 (紅色) 不動：被打中，不算過關
        HashSet<int> seen = new HashSet<int>();
        List<BulletPolarity> spawnedPolarities = new List<BulletPolarity>();
        AreaStrike first = null;
        float timeout = Time.realtimeSinceStartup + 3f;
        while (first == null && Time.realtimeSinceStartup < timeout)
        {
            first = Object.FindAnyObjectByType<AreaStrike>();
            yield return null;
        }
        Assert.IsNotNull(first, "a warning circle under the player");
        Assert.AreEqual(BulletPolarity.None, first.Polarity, "first circle is red");
        seen.Add(first.GetInstanceID());
        spawnedPolarities.Add(first.Polarity);
        Vector3 offset = first.transform.position - player.transform.position;
        offset.y = 0f;
        Assert.Less(offset.magnitude, 1f, "dropped on the player");
        int before = player.CurrentHealth;
        int hitCount = 0;
        player.OnDamaged += () => hitCount++;
        yield return new WaitForSeconds(0.4f);
        Assert.AreEqual(before, player.CurrentHealth, "tutorial player takes no HP loss");
        Assert.Greater(hitCount, 0, "standing still still registers a hit (and flashes)");
        Assert.AreEqual(6, director.CurrentLesson, "a hit does not count");

        // 之後每個圈一出現就跑開 (應依序再出 紅 → 藍 → 黃)
        timeout = Time.realtimeSinceStartup + 10f;
        while (director.CurrentLesson == 6 && Time.realtimeSinceStartup < timeout)
        {
            foreach (AreaStrike strike in Object.FindObjectsByType<AreaStrike>(FindObjectsSortMode.None))
            {
                if (seen.Add(strike.GetInstanceID()))
                {
                    spawnedPolarities.Add(strike.Polarity);
                    player.transform.position += new Vector3(60f, 0f, 0f);
                }
            }
            yield return null;
        }

        Assert.AreEqual(7, director.CurrentLesson);
        CollectionAssert.AreEqual(
            new[] { BulletPolarity.None, BulletPolarity.None, BulletPolarity.Blue, BulletPolarity.Yellow },
            spawnedPolarities,
            "1 hit red + dodged red, blue, yellow");
    }

    // 第 7 階段：醫療包、能量箱、手槍、拉麵、軍靴、Q 技能補充道具共 6 個寬間距排開，全部撿完才進第 8 階段 (UI 介紹)
    [UnityTest]
    public IEnumerator ItemLesson_AllSixPickedUp_ThenTheUiTour()
    {
        PlayerHealth player = NewPlayer();
        TutorialDirector director = StartAtLesson(7, player);
        foreach (string field in new[] { "healPackPrefab", "energyBoxPrefab", "buffBoxPrefab", "chargePickupPrefab" })
        {
            GameObject prefab = Track(new GameObject(field));
            prefab.SetActive(false);
            TestUtil.SetField(director, field, prefab);
        }
        yield return null;

        director.StartLessons();
        yield return null;
        Assert.AreEqual(7, director.CurrentLesson);
        GameObject heal = GameObject.Find("healPackPrefab(Clone)");
        GameObject box = GameObject.Find("energyBoxPrefab(Clone)");
        GameObject dmg = GameObject.Find("buffBoxPrefab_Damage(Clone)");
        GameObject rate = GameObject.Find("buffBoxPrefab_FireRate(Clone)");
        GameObject speed = GameObject.Find("buffBoxPrefab_MoveSpeed(Clone)");
        GameObject charge = GameObject.Find("chargePickupPrefab(Clone)");
        Assert.IsNotNull(heal);
        Assert.IsNotNull(box);
        Assert.IsNotNull(dmg);
        Assert.IsNotNull(rate);
        Assert.IsNotNull(speed);
        Assert.IsNotNull(charge);
        Assert.Greater(Vector3.Distance(heal.transform.position, box.transform.position), 12f, "widely spaced horizontally");
        Assert.Greater(Vector3.Distance(box.transform.position, rate.transform.position), 10f, "front and back rows spaced apart");

        Object.Destroy(box);
        Object.Destroy(dmg);
        Object.Destroy(rate);
        Object.Destroy(speed);
        Object.Destroy(charge);
        yield return new WaitForSecondsRealtime(0.2f);
        Assert.AreEqual(7, director.CurrentLesson, "the heal pack is still on the ground");

        Object.Destroy(heal);
        float timeout = Time.realtimeSinceStartup + 8f;
        while (director.CurrentLesson == 7 && Time.realtimeSinceStartup < timeout) yield return null;
        Assert.AreEqual(8, director.CurrentLesson);
    }

    // 第 5 階段：生成黃盾與綠盾小雞，打破屬性盾即進第 6 階段（不再需要偵測盾兵反彈）
    [UnityTest]
    public IEnumerator SpecialEnemyLesson_BreaksYellowAndGreenShields_WithoutRequiringDeflect()
    {
        PlayerHealth player = NewPlayer();
        TutorialDirector director = StartAtLesson(5, player);

        GameObject chickenPrefab = Track(new GameObject("ChickenPrefab"));
        chickenPrefab.SetActive(false);
        chickenPrefab.AddComponent<EnemyHealth>();
        ColorShield shieldTemplate = chickenPrefab.AddComponent<ColorShield>();
        TestUtil.SetField(shieldTemplate, "shieldHealth", 10);
        PeroroMinion minionTemplate = chickenPrefab.AddComponent<PeroroMinion>();
        GameObject boltPrefab = Track(new GameObject("BoltPrefab"));
        boltPrefab.SetActive(false);
        boltPrefab.AddComponent<EnemyBullet>();
        TestUtil.SetField(minionTemplate, "boltPrefab", boltPrefab);
        TestUtil.SetField(director, "chickenPrefab", chickenPrefab);
        yield return null;

        director.StartLessons();
        yield return null;
        Assert.AreEqual(5, director.CurrentLesson);

        ColorShield[] shields = Object.FindObjectsByType<ColorShield>(FindObjectsSortMode.None);
        Assert.AreEqual(2, shields.Length, "spawns both Yellow and Green shielded chickens");

        foreach (ColorShield s in shields)
        {
            if (s.Color == AttackColor.Yellow)
                s.Absorbs(10, AttackColor.Blue);
            else if (s.Color == AttackColor.Green)
                s.Absorbs(10, AttackColor.Green);
        }

        float timeout = Time.realtimeSinceStartup + 8f;
        while (director.CurrentLesson == 5 && Time.realtimeSinceStartup < timeout) yield return null;
        Assert.AreEqual(6, director.CurrentLesson, "advances to warning lesson without needing shield deflection");
    }
}
