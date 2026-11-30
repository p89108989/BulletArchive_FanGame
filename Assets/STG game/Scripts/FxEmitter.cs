using System;
using UnityEngine;

// FxSpriteBurst 裡的一組面片 (例如「星星」「煙團」「火花」)：延遲 delay 秒後同時冒出 count 片，
// 從中心往四周 (水平方向平均分佈再加點隨機) 飛出、可往上拋並受重力；大小、透明度、旋轉、被吃掉的程度隨壽命變化
[Serializable]
public class FxEmitter
{
    [SerializeField, Tooltip("材質 (STG/FxSprite 或 STG/ToonDust)")] private Material material;
    [SerializeField, Tooltip("每片在這兩個顏色之間隨機 (只對 STG/FxSprite 有效)")] private Color colorA = Color.white;
    [SerializeField] private Color colorB = Color.white;

    [Header("Timing")]
    [SerializeField, Min(0)] private int count = 6;
    [SerializeField, Min(0f), Tooltip("播放後幾秒才冒出")] private float delay;
    [SerializeField, Min(0.01f), Tooltip("每片存在幾秒")] private float lifetime = 1f;

    [Header("Motion")]
    [SerializeField, Tooltip("冒出時離中心多遠 (m，最小 ~ 最大)")] private Vector2 startRadius = Vector2.zero;
    [SerializeField, Tooltip("冒出時離地多高 (m)")] private float startHeight;
    [SerializeField, Tooltip("往外飛的初速 (m/s，最小 ~ 最大)")] private Vector2 outwardSpeed = Vector2.zero;
    [SerializeField, Tooltip("往上的初速 (m/s，最小 ~ 最大)")] private Vector2 upwardSpeed = Vector2.zero;
    [SerializeField, Tooltip("重力 (m/s²，往下)")] private float gravity;
    [SerializeField, Min(0f), Tooltip("往外飛的速度每秒衰減多少比例 (越大停得越快)")] private float drag;

    [Header("Look")]
    [SerializeField, Tooltip("一開始的大小 (m，最小 ~ 最大)")] private Vector2 startSize = Vector2.one;
    [SerializeField, Tooltip("消失前的大小 = 一開始的大小 × 這個倍數")] private float endScale = 1f;
    [SerializeField, Min(0f), Tooltip("剛冒出時從 0 長到原本大小的時間 (秒)")] private float popTime = 0.08f;
    [SerializeField, Tooltip("每秒旋轉幾度 (正負隨機)")] private float spinSpeed;
    [SerializeField, Range(0f, 1f), Tooltip("壽命過了多少比例後開始淡出")] private float fadeStart = 0.6f;
    [SerializeField, Range(0f, 1f), Tooltip("壽命過了多少比例後開始被吃掉 (STG/ToonDust 的 _Erode)；1 = 不吃")] private float erodeStart = 1f;
    [SerializeField, Tooltip("平放在地上 (例如地面的圓環)；否則由材質決定朝向")] private bool flatOnGround;

    public Material Material => material;
    public Color ColorA => colorA;
    public Color ColorB => colorB;
    public int Count => count;
    public float Delay => delay;
    public float Lifetime => lifetime;
    public Vector2 StartRadius => startRadius;
    public float StartHeight => startHeight;
    public Vector2 OutwardSpeed => outwardSpeed;
    public Vector2 UpwardSpeed => upwardSpeed;
    public float Gravity => gravity;
    public float Drag => drag;
    public Vector2 StartSize => startSize;
    public float EndScale => endScale;
    public float PopTime => popTime;
    public float SpinSpeed => spinSpeed;
    public float FadeStart => fadeStart;
    public float ErodeStart => erodeStart;
    public bool FlatOnGround => flatOnGround;
}
