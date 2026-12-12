using System;
using UnityEngine;

// 各角色一般／特殊子彈的火光細線視覺風格 (保留火光細線感，同時依武器做出鮮明區別!)
public enum PlayerShotStyle
{
    Default = 0,
    Handgun = 1,        // Rio：纖細俐落電光手槍彈道
    AssaultRifle = 2,   // Toki：雙軌軍規電漿步槍曳光
    BeamRifle = 3,      // Arisu：鋼彈風粗獷硬邊光束步槍彈
    SniperPiercing = 4, // Wakamo：翡翠綠貫穿狙擊彈＋微閃緋紅妖狐邊緣
}

// 一個角色的武器數值 (CharacterProfile 裡一份，戰鬥開始時由 PlayerLoadout 套到 PlayerLaser)
[Serializable]
public struct CharacterWeaponStats
{
    [Header("Normal Shot")]
    [Tooltip("子彈火光細線風格 (依武器自動切換專屬材質與彈道長度)")] public PlayerShotStyle shotStyle;
    [Tooltip("連射 (按住一直射) 或三連射 (半自動)")] public PlayerShotMode shotMode;
    [Min(0.1f), Tooltip("連射時每秒射出幾發")] public float shotsPerSecond;
    [Min(1), Tooltip("每發的傷害")] public int shotDamage;
    [Min(0f), Tooltip("子彈粗細與命中判定的倍率 (0 = 1 倍；Arisu 的電磁砲比較粗)")] public float shotScale;
    [Min(0f), Tooltip("每發光束的長度 (m，0 = 用 PlayerLaser 的預設)；Wakamo 的子彈是長長一條線")] public float shotLength;
    [Tooltip("子彈的材質，留空用預設 (加亮的光)；粗子彈用一般混合才看得出黃色，加亮疊在淺藍場地上會變白")] public Material shotMaterial;
    [Min(1), Tooltip("三連射：一組幾發")] public int volleyCount;
    [Min(0.01f), Tooltip("三連射：同一組每發的間隔 (秒)")] public float volleyShotInterval;
    [Min(0f), Tooltip("三連射：一組射完到下一組的間隔 (秒)")] public float volleyCooldown;

    [Header("Burst (F)")]
    [Tooltip("綠色光束或綠色全自動子彈")] public PlayerBurstMode burstMode;
    [Min(0.1f), Tooltip("按下 F 後大招持續的時間 (秒)")] public float burstDuration;
    [Min(0f), Tooltip("開啟時藍、黃能量各扣多少 (%)")] public float burstEnergyCost;
    [Min(1), Tooltip("大招每次判定造成的傷害")] public int burstDamagePerTick;
    [Min(0.01f), Tooltip("大招傷害判定間隔 (秒)")] public float burstTickInterval;
    [Min(0.1f), Tooltip("綠色子彈：每秒射出幾發")] public float burstShotsPerSecond;
    [Min(1), Tooltip("綠色子彈：每發的傷害")] public int burstShotDamage;
}
