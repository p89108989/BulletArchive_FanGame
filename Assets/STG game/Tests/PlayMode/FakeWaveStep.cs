using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 測試用的波次步驟：記錄每次被執行的時間，執行固定長度後結束
public class FakeWaveStep : MonoBehaviour, IBossWaveStep
{
    public float duration = 0.1f;
    public readonly List<float> startTimes = new List<float>();

    public IEnumerator Perform()
    {
        startTimes.Add(Time.time);
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime) yield return null;
    }
}
