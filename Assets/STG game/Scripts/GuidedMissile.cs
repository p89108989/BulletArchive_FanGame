using System;
using UnityEngine;

// 氣墊船 ex03 的飛彈 (打不掉)：先照給定的速度飛 (或停在空中) 給玩家時間打誘導裝置，
// 時間到就加速並追蹤玩家；轉向速度有限。追太久沒追到自己爆掉。
// blastRadius > 0 (第九輪的巨大飛彈)：追到或追蹤時間到都會引爆，爆炸範圍內的玩家受傷 (範圍大到基本躲不掉)
public class GuidedMissile : MonoBehaviour
{
    [Header("Homing")]
    [SerializeField, Min(0f), Tooltip("開始追蹤時的速度 (m/s)")] private float startSpeed = 8f;
    [SerializeField, Min(0f), Tooltip("最高速度 (m/s)")] private float maxSpeed = 55f;
    [SerializeField, Min(0f), Tooltip("加速度 (m/s²)")] private float acceleration = 35f;
    [SerializeField, Min(0f), Tooltip("每秒最多轉幾度")] private float turnRate = 150f;
    [SerializeField, Min(0f), Tooltip("瞄準玩家腳底往上多高 (m，場上玩家約 10 m 高)")] private float aimHeight = 4f;
    [SerializeField, Min(0.1f), Tooltip("追蹤多久沒打中就自爆 (秒)")] private float homingLifetime = 6f;

    [Header("Hit")]
    [SerializeField, Min(0.1f), Tooltip("離瞄準點多近算打中 (m)")] private float hitRadius = 4f;
    [SerializeField, Min(1), Tooltip("打中扣多少血")] private int damage = 2;
    [SerializeField, Min(0f), Tooltip("爆炸範圍 (m，水平距離)；0 = 只有追到才傷害，追蹤時間到就直接消失")] private float blastRadius;

    [Header("Visual")]
    [SerializeField, Tooltip("爆炸特效，可留空")] private GameObject explosionPrefab;
    [SerializeField, Min(0.1f), Tooltip("爆炸特效存在多久 (秒)")] private float explosionLifetime = 3f;
    [SerializeField, Min(0.01f), Tooltip("爆炸特效放大幾倍 (巨大飛彈的爆炸要看得出範圍)")] private float explosionScale = 1f;
    [SerializeField, Tooltip("爆炸聲 (十幾顆可能同時炸，minInterval 避免疊太大聲)")] private SoundEffect explosionSound = new SoundEffect();

    private PlayerHealth target;
    private Vector3 cruiseVelocity;
    private Action<GuidedMissile, bool> finished;
    private float homeAt;
    private float giveUpAt;
    private float speed;
    private bool homing;
    private bool done;

    // cruiseVelocity：追蹤前的飛行速度；approachTime 秒後開始追；結束時回報有沒有打中玩家
    public void Launch(PlayerHealth player, Vector3 cruiseVelocity, float approachTime, Action<GuidedMissile, bool> onFinished)
    {
        target = player;
        this.cruiseVelocity = cruiseVelocity;
        finished = onFinished;
        homeAt = Time.time + approachTime;
        homing = false;
        done = false;
        if (cruiseVelocity.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(cruiseVelocity);
    }

    // 誘導裝置被打掉：直接在空中爆掉，不算打中
    public void Defuse()
    {
        Finish(false);
    }

    private void Update()
    {
        if (done) return;

        if (!homing)
        {
            transform.position += cruiseVelocity * Time.deltaTime;
            if (Time.time < homeAt) return;

            homing = true;
            speed = startSpeed;
            giveUpAt = Time.time + homingLifetime;
        }

        if (target == null || target.IsDead)
        {
            Finish(false);
            return;
        }
        if (Time.time >= giveUpAt)
        {
            // 小飛彈追不到就算了；巨大飛彈時間到直接在原地引爆
            Finish(blastRadius > 0f && Blast());
            return;
        }

        Vector3 aim = target.transform.position + Vector3.up * aimHeight;
        Vector3 toAim = aim - transform.position;
        if (toAim.sqrMagnitude <= hitRadius * hitRadius)
        {
            if (blastRadius > 0f) Finish(Blast());
            else
            {
                target.TakeDamage(damage);
                Finish(true);
            }
            return;
        }

        // 機頭 (+Z) 慢慢轉向玩家，邊轉邊加速
        Vector3 forward = Vector3.RotateTowards(transform.forward, toAim.normalized, turnRate * Mathf.Deg2Rad * Time.deltaTime, 0f);
        transform.rotation = Quaternion.LookRotation(forward);
        speed = Mathf.Min(maxSpeed, speed + acceleration * Time.deltaTime);
        transform.position += forward * (speed * Time.deltaTime);
    }

    // 以飛彈正下方為圓心 (只看水平距離，飛彈在空中)；回傳玩家有沒有在範圍內
    private bool Blast()
    {
        Vector3 offset = target.transform.position - transform.position;
        offset.y = 0f;
        if (offset.sqrMagnitude > blastRadius * blastRadius) return false;

        target.TakeDamage(damage);
        return true;
    }

    private void Finish(bool hit)
    {
        if (done) return;

        done = true;
        explosionSound.Play();
        if (explosionPrefab != null)
        {
            GameObject explosion = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            explosion.transform.localScale *= explosionScale;
            explosion.SetActive(true);
            Destroy(explosion, explosionLifetime);
        }
        finished?.Invoke(this, hit);
        Destroy(gameObject);
    }
}
