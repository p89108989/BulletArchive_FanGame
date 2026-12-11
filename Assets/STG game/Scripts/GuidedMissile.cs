using System;
using UnityEngine;

// 氣墊船 ex03 的飛彈 (打不掉)：先照給定的速度慢慢飛進場 (給玩家時間打誘導裝置)，
// 時間到就加速並追蹤玩家；轉向速度有限，看準時機橫移躲得掉。追太久沒追到自己爆掉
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
    [SerializeField, Min(1), Tooltip("打中扣多少血")] private int damage = 3;

    [Header("Visual")]
    [SerializeField, Tooltip("爆炸特效，可留空")] private GameObject explosionPrefab;
    [SerializeField, Min(0.1f), Tooltip("爆炸特效存在多久 (秒)")] private float explosionLifetime = 3f;
    [SerializeField, Tooltip("爆炸聲 (十幾顆可能同時炸，minInterval 避免疊太大聲)")] private SoundEffect explosionSound = new SoundEffect();

    private PlayerHealth target;
    private Vector3 cruiseVelocity;
    private Action<GuidedMissile, bool> finished;
    private float homeAt;
    private float giveUpAt;
    private float speed;
    private bool homing;
    private bool done;
    private bool alongArc;
    private Vector3 arcFrom;
    private Vector3 arcTo;
    private Vector3 arcCentre;
    private Vector3 arcOffset;
    private float arcSweep;
    private float arcStartTime;
    private float arcDuration;

    // cruiseVelocity：追蹤前的飛行速度；approachTime 秒後開始追；結束時回報有沒有打中玩家
    public void Launch(PlayerHealth player, Vector3 cruiseVelocity, float approachTime, Action<GuidedMissile, bool> onFinished)
    {
        target = player;
        this.cruiseVelocity = cruiseVelocity;
        finished = onFinished;
        homeAt = Time.time + approachTime;
        alongArc = false;
        homing = false;
        done = false;
        if (cruiseVelocity.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(cruiseVelocity);
    }

    // 沿半圓飛 approachTime 秒從 from 到 to (直徑兩端)，半圓凸向 -Z (畫面上方)，之後開始追蹤。
    // 半圓終點的切線朝 +Z，所以開始追蹤時機頭剛好朝向玩家那一側
    public void LaunchAlongArc(PlayerHealth player, Vector3 from, Vector3 to, float approachTime, Action<GuidedMissile, bool> onFinished)
    {
        Launch(player, Vector3.zero, approachTime, onFinished);
        alongArc = true;
        arcFrom = from;
        arcTo = to;
        arcCentre = (from + to) * 0.5f;
        arcOffset = from - arcCentre;
        arcOffset.y = 0f;
        // 轉 +90° 後落在 -Z 側就是正方向，否則反過來轉
        arcSweep = (Quaternion.AngleAxis(90f, Vector3.up) * arcOffset).z <= 0f ? 180f : -180f;
        arcStartTime = Time.time;
        arcDuration = approachTime;
        transform.position = from;
        transform.rotation = Quaternion.LookRotation(ArcTangent(0f));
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
            if (alongArc) MoveAlongArc();
            else transform.position += cruiseVelocity * Time.deltaTime;
            if (Time.time < homeAt) return;

            homing = true;
            speed = startSpeed;
            giveUpAt = Time.time + homingLifetime;
        }

        if (target == null || target.IsDead || Time.time >= giveUpAt)
        {
            Finish(false);
            return;
        }

        Vector3 aim = target.transform.position + Vector3.up * aimHeight;
        Vector3 toAim = aim - transform.position;
        if (toAim.sqrMagnitude <= hitRadius * hitRadius)
        {
            target.TakeDamage(damage);
            Finish(true);
            return;
        }

        // 機頭 (+Z) 慢慢轉向玩家，邊轉邊加速
        Vector3 forward = Vector3.RotateTowards(transform.forward, toAim.normalized, turnRate * Mathf.Deg2Rad * Time.deltaTime, 0f);
        transform.rotation = Quaternion.LookRotation(forward);
        speed = Mathf.Min(maxSpeed, speed + acceleration * Time.deltaTime);
        transform.position += forward * (speed * Time.deltaTime);
    }

    private void MoveAlongArc()
    {
        float k = arcDuration > 0f ? Mathf.Clamp01((Time.time - arcStartTime) / arcDuration) : 1f;
        Vector3 flat = arcCentre + Quaternion.AngleAxis(arcSweep * k, Vector3.up) * arcOffset;
        flat.y = Mathf.Lerp(arcFrom.y, arcTo.y, k);
        transform.position = flat;
        transform.rotation = Quaternion.LookRotation(ArcTangent(k));
    }

    // 圓上 k 處的前進方向 (半徑轉 90°，跟著轉動方向)
    private Vector3 ArcTangent(float k)
    {
        Vector3 radius = Quaternion.AngleAxis(arcSweep * k, Vector3.up) * arcOffset;
        Vector3 tangent = Quaternion.AngleAxis(Mathf.Sign(arcSweep) * 90f, Vector3.up) * radius;
        return tangent.sqrMagnitude > 0.0001f ? tangent.normalized : Vector3.forward;
    }

    private void Finish(bool hit)
    {
        if (done) return;

        done = true;
        explosionSound.Play();
        if (explosionPrefab != null)
        {
            GameObject explosion = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            explosion.SetActive(true);
            Destroy(explosion, explosionLifetime);
        }
        finished?.Invoke(this, hit);
        Destroy(gameObject);
    }
}
