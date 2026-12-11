using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 氣墊船 ex03：Wakamo 做完 Exs_03 的開場動作 → 船頭前方 (畫面下方) 出現 0.5 秒路線警示 → 船越開越快衝出畫面，
// 撞到玩家扣血並推到左右牆邊。船走後玩家可以用整個場地：正中央出現導彈誘導裝置 (會換色的護盾 + 本體)，四個角落各補彈藥箱；
// 10 顆打不掉的飛彈從很遠的地方飛過來，約 20 秒才進到畫面邊緣，接著一顆接一顆追蹤玩家。
// 打掉裝置 → 飛彈全部爆掉、Wakamo 從上方開回來時扣血；整段沒被飛彈打到 → 玩家拿到攻擊 buff。
// 船的位移由這裡控制 (動作檔裡倒船的位移已拿掉，只留 Wakamo 的動作)；離場期間同物件的 EnemyHealth 透過 IDamageGate 擋掉所有傷害
public class HoverShipGuidedAttack : MonoBehaviour, IDamageGate
{
    [Header("Animation")]
    [SerializeField, Tooltip("氣墊船的 Animator，可留空")] private Animator animator;
    [SerializeField, Min(0f), Tooltip("切換動作的混合時間 (秒)")] private float crossFade = 0.15f;
    [SerializeField, Tooltip("開出去的動作 (原 Exs_03 前段，原地版)")] private string outState = "Exs_03_Out";
    [SerializeField, Tooltip("開回來的動作 (原 Exs_03 最後一段，原地版)")] private string backState = "Exs_03_Back";
    [SerializeField, Tooltip("回來後的待機")] private string idleState = "Normal_Idle";
    [SerializeField, Min(0f), Tooltip("開回來的動作多長 (秒)，等 Wakamo 做完才結束這招")] private float returnAnimationTime = 10f;

    [Header("Ship")]
    [SerializeField, Tooltip("船的受擊判定 (離場時關掉)")] private Collider[] hitboxes = System.Array.Empty<Collider>();
    [SerializeField, Tooltip("船身佔地 (X 寬、Z 長，m)，撞人判定與路線警示用")] private Vector2 footprint = new Vector2(49f, 95f);
    [SerializeField, Min(0f), Tooltip("動作開始後多久船才開始動 (秒) = 原動作裡船開始倒退的時間")] private float departDelay = 0.9f;
    [SerializeField, Min(0f), Tooltip("出發前路線警示顯示多久 (秒)")] private float warningTime = 0.5f;
    [SerializeField, Tooltip("路線警示 (寬 1、長 1 的平面，躺在地上)，可留空")] private Transform laneWarningPrefab;
    [SerializeField, Min(0f), Tooltip("往前開多遠才算開出畫面 (m)")] private float exitDistance = 180f;
    [SerializeField, Min(0.05f), Tooltip("從靜止加速到開出畫面花多久 (秒)")] private float exitDuration = 5f;
    [SerializeField, Min(0f), Tooltip("回場時從原位往上 (船尾方向) 多遠開進來 (m)")] private float returnEntryDistance = 180f;
    [SerializeField, Min(0.05f), Tooltip("減速開回原位花多久 (秒)")] private float returnDuration = 7f;
    [SerializeField, Min(0), Tooltip("船撞到玩家扣多少血 (一趟最多一次)")] private int contactDamage = 4;
    [SerializeField, Min(0.01f), Tooltip("把玩家推到牆邊花多久 (秒)")] private float pushDuration = 0.5f;
    [SerializeField, Min(0f), Tooltip("推到離牆多遠 (m)")] private float wallMargin = 4f;
    [SerializeField, Tooltip("船底的浪花特效 (世界座標粒子)：回場瞬移前先關掉，免得沿著瞬移路線噴滿整個場地")] private ParticleSystem[] waterEffects = System.Array.Empty<ParticleSystem>();

    [Header("Area")]
    [SerializeField, Tooltip("船在場上時玩家的活動範圍最小角 (X, Z)")] private Vector2 areaMin = new Vector2(-109f, 49f);
    [SerializeField, Tooltip("船在場上時玩家的活動範圍最大角 (X, Z)")] private Vector2 areaMax = new Vector2(7.3f, 88.5f);
    [SerializeField, Tooltip("整個場地 (船離場時開放) 的最小角 (X, Z)")] private Vector2 fieldMin = new Vector2(-109f, -9f);
    [SerializeField, Tooltip("整個場地的最大角 (X, Z)")] private Vector2 fieldMax = new Vector2(7.3f, 88.5f);
    [SerializeField, Tooltip("地面高度")] private float groundHeight = 0.31f;

    [Header("Device")]
    [SerializeField, Tooltip("導彈誘導裝置 (整個場地正中央)")] private EnemyHealth devicePrefab;
    [SerializeField, Tooltip("裝置被打掉的爆炸特效，可留空")] private GameObject deviceDeathEffect;
    [SerializeField, Min(0.1f), Tooltip("爆炸特效存在多久 (秒)")] private float effectLifetime = 3f;
    [SerializeField, Tooltip("裝置被打掉的爆炸聲")] private SoundEffect deviceBreakSound = new SoundEffect();

    [Header("Alarm")]
    [SerializeField, Tooltip("裝置出現後一直響到機制結束 (或玩家被飛彈打中) 的警報 (LoopingSound)，可留空")] private LoopingSound alarm;

    [Header("Missiles")]
    [SerializeField, Tooltip("飛彈外觀 (輪流使用)")] private GuidedMissile[] missilePrefabs = System.Array.Empty<GuidedMissile>();
    [SerializeField, Min(1), Tooltip("飛彈數量")] private int missileCount = 10;
    [SerializeField, Min(0f), Tooltip("飛彈慢慢漂到活動範圍上緣要多久 (秒)，之後才開始追蹤 = 玩家打裝置的時間")] private float approachTime = 20f;
    [SerializeField, Min(0f), Tooltip("每顆飛彈開始追蹤的間隔 (秒)，一顆接一顆來")] private float homingStagger = 0.35f;
    [SerializeField, Min(0f), Tooltip("飛彈從活動範圍左右邊緣再往外多遠出現 (m)；越遠半圓越大、飛得越快 (時間固定 approachTime)")] private float spawnBeyondSide = 60f;
    [SerializeField, Tooltip("追蹤開始時飛彈到達活動範圍上緣再往內多遠 (m)")] private float cruiseIntoField = -5f;
    [SerializeField, Min(0f), Tooltip("飛彈飛行高度 (m)")] private float missileHeight = 30f;

    [Header("Supplies")]
    [SerializeField, Tooltip("彈藥箱")] private GameObject ammoBoxPrefab;
    [SerializeField, Min(0), Tooltip("每個角落幾個")] private int boxesPerCorner = 1;
    [SerializeField, Min(0f), Tooltip("離場地角落 (X、Z) 多遠 (m)")] private float cornerInset = 8f;
    [SerializeField, Min(0f), Tooltip("同一角落的箱子間距 (m)")] private float boxSpacing = 7f;

    [Header("Result")]
    [SerializeField, Min(0), Tooltip("打掉裝置時 Wakamo 回場扣多少血")] private int shipDamageOnDeviceDestroyed = 100;
    [SerializeField, Min(0f), Tooltip("沒被飛彈打到時攻擊 buff 持續幾秒")] private float attackBuffDuration = 30f;

    private readonly List<GuidedMissile> activeMissiles = new List<GuidedMissile>();
    private readonly List<GameObject> spawnedBoxes = new List<GameObject>();
    private bool away;
    private bool playerHitByMissile;

    // 離場期間擋掉所有傷害 (玩家的技能不靠碰撞體也能打到)
    public bool Absorbs(int amount, AttackColor color) => away;

    // 撞到玩家：往船不在的那一側推到牆邊 (Z 不變)
    public static Vector3 SideWallDestination(Vector3 player, float shipX, Vector2 areaMin, Vector2 areaMax, float margin)
    {
        float x = player.x <= shipX ? areaMin.x + margin : areaMax.x - margin;
        return new Vector3(x, player.y, player.z);
    }

    public IEnumerator Fire(PlayerHealth player, PlayerStatModifiers stats)
    {
        Vector3 home = transform.position;
        Vector3 forward = transform.forward;
        SetAway(true);
        Play(outState);
        yield return Depart(home);
        yield return Drive(home, home + forward * exitDistance, exitDuration, true, player);
        SetWaterEffects(false);
        PlayerAreaLimiter limiter = FindFirstObjectByType<PlayerAreaLimiter>();
        bool limited = limiter != null && limiter.IsRestricting;
        if (limited) limiter.Restrict(fieldMin, fieldMax);

        SpawnAmmoBoxes();
        EnemyHealth device = SpawnDevice();
        SetAlarm(true);
        LaunchMissiles(player);
        while (activeMissiles.Count > 0 && device != null && !device.IsDead) yield return null;
        SetAlarm(false);

        bool deviceDestroyed = device != null && device.IsDead;
        if (deviceDestroyed) DefuseAll();
        if (device != null) RemoveDevice(device, deviceDestroyed);
        if (!playerHitByMissile && stats != null) stats.ApplyFor(PlayerStatKind.Damage, true, attackBuffDuration);

        // 船要開回來了：玩家回到原本的範圍 (範圍外的會被慢慢推回來)，上半場沒撿的箱子收掉
        if (limited) limiter.Restrict(areaMin, areaMax);
        ClearBoxesOutside(areaMin, areaMax);
        float returnStart = Time.time;
        Play(backState);
        // 先瞬移到畫面上方、隔一幀再開浪花：粒子會補齊兩幀之間的位置，同一幀開的話會沿著瞬移路線噴滿整個場地
        Vector3 entry = home - forward * returnEntryDistance;
        transform.position = entry;
        yield return null;
        SetWaterEffects(true);
        yield return Drive(entry, home, returnDuration, false, player);
        SetAway(false);
        if (deviceDestroyed && TryGetComponent(out EnemyHealth health)) health.TakeDamage(shipDamageOnDeviceDestroyed);

        float remaining = returnAnimationTime - (Time.time - returnStart);
        if (remaining > 0f) yield return new WaitForSeconds(remaining);
        Play(idleState);
    }

    // Wakamo 的開場動作；出發前 warningTime 秒在船頭前方標出要衝過去的路線
    private IEnumerator Depart(Vector3 home)
    {
        float quiet = Mathf.Max(0f, departDelay - warningTime);
        if (quiet > 0f) yield return new WaitForSeconds(quiet);

        Transform warning = ShowLaneWarning(home);
        float shown = Mathf.Min(warningTime, departDelay);
        if (shown > 0f) yield return new WaitForSeconds(shown);
        if (warning != null) Destroy(warning.gameObject);
    }

    // 從船頭到場地下緣、和船一樣寬
    private Transform ShowLaneWarning(Vector3 home)
    {
        if (laneWarningPrefab == null) return null;

        float bow = home.z + footprint.y * 0.5f;
        float length = Mathf.Max(1f, fieldMax.y - bow);
        Transform warning = Instantiate(laneWarningPrefab);
        warning.name = "LaneWarning";
        warning.position = new Vector3(home.x, groundHeight + 0.05f, bow + length * 0.5f);
        warning.rotation = Quaternion.Euler(90f, 0f, 0f);
        warning.localScale = new Vector3(footprint.x, length, 1f);
        warning.gameObject.SetActive(true);
        return warning;
    }

    // accelerate = 從靜止越開越快 (衝出去)；否則從高速減速停下 (開回來)。途中碰到玩家扣一次血並推開
    private IEnumerator Drive(Vector3 from, Vector3 to, float duration, bool accelerate, PlayerHealth player)
    {
        bool hitPlayer = false;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = elapsed / duration;
            float progress = accelerate ? t * t : 1f - (1f - t) * (1f - t);
            transform.position = Vector3.Lerp(from, to, progress);
            if (!hitPlayer) hitPlayer = TryRunOver(player);
            yield return null;
        }
        transform.position = to;
    }

    private bool TryRunOver(PlayerHealth player)
    {
        if (player == null || contactDamage <= 0) return false;

        Vector3 local = transform.InverseTransformPoint(player.transform.position);
        if (Mathf.Abs(local.x) > footprint.x * 0.5f || Mathf.Abs(local.z) > footprint.y * 0.5f) return false;

        player.TakeDamage(contactDamage);
        if (player.TryGetComponent(out PlayerMovement movement))
        {
            movement.PushTo(SideWallDestination(player.transform.position, transform.position.x, fieldMin, fieldMax, wallMargin), pushDuration);
        }
        return true;
    }

    private void SetWaterEffects(bool on)
    {
        foreach (ParticleSystem effect in waterEffects)
        {
            if (effect == null) continue;
            if (on) effect.Play(true);
            else effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void SetAway(bool value)
    {
        away = value;
        foreach (Collider hitbox in hitboxes)
        {
            if (hitbox != null) hitbox.enabled = !value;
        }
    }

    private Vector3 FieldCentre => new Vector3((fieldMin.x + fieldMax.x) * 0.5f, groundHeight, (fieldMin.y + fieldMax.y) * 0.5f);

    private EnemyHealth SpawnDevice()
    {
        if (devicePrefab == null) return null;

        EnemyHealth device = Instantiate(devicePrefab, FieldCentre, Quaternion.Euler(0f, 180f, 0f));
        device.gameObject.SetActive(true);
        return device;
    }

    private void RemoveDevice(EnemyHealth device, bool destroyed)
    {
        if (destroyed) deviceBreakSound.Play();
        if (destroyed && deviceDeathEffect != null)
        {
            GameObject effect = Instantiate(deviceDeathEffect, device.transform.position, Quaternion.identity);
            effect.SetActive(true);
            Destroy(effect, effectLifetime);
        }
        Destroy(device.gameObject);
    }

    // 整個場地的四個角落，多個時沿 X 往場內排開
    private void SpawnAmmoBoxes()
    {
        spawnedBoxes.Clear();
        if (ammoBoxPrefab == null) return;

        for (int corner = 0; corner < 4; corner++)
        {
            bool left = corner % 2 == 0;
            bool top = corner < 2;
            float x = left ? fieldMin.x + cornerInset : fieldMax.x - cornerInset;
            float z = top ? fieldMin.y + cornerInset : fieldMax.y - cornerInset;
            float inward = left ? 1f : -1f;
            for (int i = 0; i < boxesPerCorner; i++)
            {
                GameObject box = Instantiate(ammoBoxPrefab, new Vector3(x + inward * boxSpacing * i, groundHeight, z), Quaternion.identity);
                box.SetActive(true);
                spawnedBoxes.Add(box);
            }
        }
    }

    private void ClearBoxesOutside(Vector2 min, Vector2 max)
    {
        foreach (GameObject box in spawnedBoxes)
        {
            if (box == null) continue;

            Vector3 p = box.transform.position;
            if (p.x < min.x || p.x > max.x || p.z < min.y || p.z > max.y) Destroy(box);
        }
        spawnedBoxes.Clear();
    }

    // 飛彈從左右兩側外面出現，沿上半圓 (凸向畫面上方) 繞到上緣沿 X 排開的位置，像被誘導過來 (使用者 2026-12-11)。
    // 終點在左半邊的從右邊來、右半邊的從左邊來，路線交叉；每顆剛好在開始追的那一刻抵達
    private void LaunchMissiles(PlayerHealth player)
    {
        activeMissiles.Clear();
        playerHitByMissile = false;
        if (missilePrefabs.Length == 0) return;

        float endZ = areaMin.y + cruiseIntoField;
        float middleX = (areaMin.x + areaMax.x) * 0.5f;

        for (int i = 0; i < missileCount; i++)
        {
            GuidedMissile prefab = missilePrefabs[i % missilePrefabs.Length];
            if (prefab == null) continue;

            float endX = Mathf.Lerp(areaMin.x, areaMax.x, (i + 0.5f) / missileCount);
            float startX = endX < middleX ? areaMax.x + spawnBeyondSide : areaMin.x - spawnBeyondSide;
            Vector3 from = new Vector3(startX, missileHeight, endZ);
            Vector3 to = new Vector3(endX, missileHeight, endZ);
            float homeDelay = approachTime + homingStagger * i;
            GuidedMissile missile = Instantiate(prefab, from, Quaternion.identity);
            missile.gameObject.SetActive(true);
            activeMissiles.Add(missile);
            missile.LaunchAlongArc(player, from, to, homeDelay, HandleMissileFinished);
        }
    }

    private void HandleMissileFinished(GuidedMissile missile, bool hitPlayer)
    {
        activeMissiles.Remove(missile);
        if (!hitPlayer) return;

        playerHitByMissile = true;
        // 已經被打中，警報的提醒沒意義了
        SetAlarm(false);
    }

    private void SetAlarm(bool on)
    {
        if (alarm != null) alarm.SetPlaying(on);
    }

    private void DefuseAll()
    {
        for (int i = activeMissiles.Count - 1; i >= 0; i--)
        {
            if (i < activeMissiles.Count && activeMissiles[i] != null) activeMissiles[i].Defuse();
        }
        activeMissiles.Clear();
    }

    private void Play(string state)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        int hash = Animator.StringToHash(state);
        if (animator.HasState(0, hash)) animator.CrossFadeInFixedTime(hash, crossFade, 0);
    }

    // 大腦被打斷 (船被打倒) 時把場上的東西收掉
    private void OnDisable()
    {
        DefuseAll();
        SetAlarm(false);
        if (away) SetWaterEffects(true);
        SetAway(false);
    }
}
