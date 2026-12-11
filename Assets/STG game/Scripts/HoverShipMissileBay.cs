using System.Collections;
using UnityEngine;

// 氣墊船 ex02 的飛彈艙演出 (使用者 2026-12-10，參考影片)：Exs_02 動作裡 Wakamo 兩側的艙門依序打開，
// 每個艙門打開時從甲板下升起一顆直立的飛彈，停一下後冒出大量白煙往天上射出去 (之後同心圓那兩發就是它們掉下來)。
// 只是外觀，不造成傷害；艙門打開的時間點跟著動作 (由大腦在播 Exs_02 的同時開始)
public class HoverShipMissileBay : MonoBehaviour
{
    [Header("Bays")]
    [SerializeField, Tooltip("艙口中心 (甲板高度)，依打開順序")] private Transform[] bays = System.Array.Empty<Transform>();
    [SerializeField, Tooltip("每個艙門在動作開始後幾秒打開 (秒)，和 bays 對應")] private float[] openTimes = { 1.8f, 3.4f };

    [Header("Missile")]
    [SerializeField, Tooltip("飛彈外觀 (機頭 +Z)")] private Transform missilePrefab;
    [SerializeField, Min(0.1f), Tooltip("飛彈長度 (m)，升起前整顆藏在甲板下")] private float missileLength = 8f;
    [SerializeField, Range(0f, 1f), Tooltip("升起後露出甲板的比例")] private float exposed = 0.6f;
    [SerializeField, Min(0.01f), Tooltip("從甲板下升起花多久 (秒)")] private float riseTime = 0.5f;
    [SerializeField, Min(0f), Tooltip("升起後停多久才發射 (秒)")] private float holdTime = 0.4f;
    [SerializeField, Min(0.01f), Tooltip("往上飛出畫面花多久 (秒)")] private float launchTime = 1.2f;
    [SerializeField, Min(0f), Tooltip("往上飛多高 (m)")] private float launchHeight = 220f;

    [Header("Smoke")]
    [SerializeField, Tooltip("發射時艙口冒出的煙，可留空")] private GameObject launchSmokePrefab;
    [SerializeField, Min(0.1f), Tooltip("煙的大小倍率")] private float launchSmokeScale = 2.5f;
    [SerializeField, Min(0.1f), Tooltip("煙存在多久 (秒)")] private float smokeLifetime = 4f;

    [Header("Sound")]
    [SerializeField, Tooltip("每個艙門打開時的爆炸聲")] private SoundEffect openSound = new SoundEffect();

    // 從 Exs_02 開始時呼叫：所有艙門的飛彈都射出去才結束
    public IEnumerator Play()
    {
        int count = Mathf.Min(bays.Length, openTimes.Length);
        if (count == 0) yield break;

        int running = count;
        for (int i = 0; i < count; i++)
        {
            StartCoroutine(Launch(bays[i], openTimes[i], () => running--));
        }
        while (running > 0) yield return null;
    }

    private IEnumerator Launch(Transform bay, float openTime, System.Action finished)
    {
        if (openTime > 0f) yield return new WaitForSeconds(openTime);

        openSound.Play();
        // 沒有飛彈外觀時仍照時間點開艙 (有聲音)，只是沒有東西升起
        if (missilePrefab == null)
        {
            finished();
            yield break;
        }

        Transform missile = Instantiate(missilePrefab);
        missile.name = "BayMissile";
        missile.gameObject.SetActive(true);
        missile.rotation = Quaternion.LookRotation(Vector3.up, bay.forward);

        // 飛彈中心從「整顆在甲板下」升到「露出 exposed 比例」
        Vector3 hidden = bay.position + Vector3.down * (missileLength * 0.5f);
        Vector3 raised = bay.position + Vector3.up * (missileLength * (exposed - 0.5f));
        for (float t = 0f; t < riseTime; t += Time.deltaTime)
        {
            float k = t / riseTime;
            missile.position = Vector3.Lerp(hidden, raised, 1f - (1f - k) * (1f - k));
            yield return null;
        }
        missile.position = raised;
        if (holdTime > 0f) yield return new WaitForSeconds(holdTime);

        SpawnSmoke(bay.position);
        // 越飛越快 (點火後加速)
        for (float t = 0f; t < launchTime; t += Time.deltaTime)
        {
            float k = t / launchTime;
            missile.position = raised + Vector3.up * (launchHeight * k * k);
            yield return null;
        }

        Destroy(missile.gameObject);
        finished();
    }

    private void SpawnSmoke(Vector3 position)
    {
        if (launchSmokePrefab == null) return;

        GameObject smoke = Instantiate(launchSmokePrefab, position, Quaternion.identity);
        smoke.transform.localScale *= launchSmokeScale;
        smoke.SetActive(true);
        Destroy(smoke, smokeLifetime);
    }
}
