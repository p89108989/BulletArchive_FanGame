using System.Collections;
using UnityEngine;

// 一組無人機的外觀輔助 (掛在 PlayerDroneStrike 派出的無人機組上)：
// 1. 繞圈半徑：原作動畫的繞圈半徑跟模型大小綁在一起，放大到俯視鏡頭看得到時，繞圈也會大到離目標很遠。
//    動畫每幀取樣後 (LateUpdate)，把每台無人機的水平位置乘上 OrbitScale，貼著目標外圍轉，無人機本身大小不變
// 2. 開火：Fire 時在 LateUpdate 完成縮放與繞圈校正後，從「實際白色機身內側槍口」朝目標連開 shotsPerVolley 發火光，
//    讓火花精準落在無人機與目標物之間（不會因為 bone_dron_L 的 bind-pose 偏移而跑去目標另一側）
// 3. 只用其中幾台：hiddenDrones 每幀縮成 0
public class DroneSortieVisual : MonoBehaviour
{
    [SerializeField, Tooltip("各台無人機的骨骼 (繞圈時移動的節點，父節點在繞圈中心)")] private Transform[] drones = System.Array.Empty<Transform>();
    [SerializeField, Tooltip("不使用的無人機骨骼：每幀縮成 0 藏起來 (模型裡多台共用一個網格，動畫每幀會把大小寫回去)")] private Transform[] hiddenDrones = System.Array.Empty<Transform>();
    [SerializeField, Min(0.1f), Tooltip("機身大小倍率：只放大無人機本身，繞圈路徑與高度不變 (俯視鏡頭很遠，照動畫比例太小)")] private float bodyScale = 1f;
    [SerializeField, Tooltip("實際渲染機身中心相對於 drones 骨骼的本地偏移（在 DroneSortie_CH0158.prefab 設為 -0.0619, 0, 0.001）")]
    private Vector3 meshCenterLocalOffset = Vector3.zero;
    [SerializeField, Min(0f), Tooltip("機身半徑在 drones 骨骼本地空間的比例（DroneSortie_CH0158.prefab 約 0.0218），用來把火光推到機身內側槍口")]
    private float meshRadiusLocal = 0f;
    [SerializeField, Tooltip("開火的火光 Prefab，可留空")] private GameObject muzzleFlashPrefab;
    [SerializeField, Min(0.01f), Tooltip("火光的縮放")] private float flashScale = 1f;
    [SerializeField, Min(0.5f), Tooltip("火光 Prefab 設計對應的射程 (m)，用來依機身槍口到目標的實際距離縮放")] private float referenceFireDistance = 4.2f;
    [SerializeField, Min(1), Tooltip("每次轟炸每台無人機連開幾發")] private int shotsPerVolley = 3;
    [SerializeField, Min(0f), Tooltip("連發的間隔 (秒)")] private float shotInterval = 0.07f;

    private Vector3[] written;
    private Vector3[] writtenScale;
    private int pendingShots;
    private Vector3 pendingTarget;

    // 水平方向的繞圈縮放 (1 = 照原動畫)
    public float OrbitScale { get; set; } = 1f;

    private void LateUpdate()
    {
        SyncDroneTransforms();

        // 等 LateUpdate 完成縮放與繞圈調整後再生成火光，確保火光座標與畫面上的無人機 100% 同步
        while (pendingShots > 0)
        {
            pendingShots--;
            SpawnVolleyFlash(pendingTarget);
        }
    }

    private void SyncDroneTransforms()
    {
        if (written == null || written.Length != drones.Length)
        {
            written = new Vector3[drones.Length];
            writtenScale = new Vector3[drones.Length];
        }

        for (int i = 0; i < hiddenDrones.Length; i++)
        {
            if (hiddenDrones[i] != null) hiddenDrones[i].localScale = Vector3.zero;
        }

        ApplyBodyScale();
        if (Mathf.Approximately(OrbitScale, 1f)) return;

        for (int i = 0; i < drones.Length; i++)
        {
            Transform drone = drones[i];
            if (drone == null) continue;

            // 這幀動畫沒有重新寫入 (位置還是上次縮放後的結果) 就不要再縮一次
            if (drone.localPosition == written[i]) continue;

            // 在無人機組根物件的座標裡只縮水平 (x / z)：骨頭的父節點 (bone_root) 是 Z 朝上匯入、轉了 90 度，
            // 直接縮它的區域 x / z 會連高度一起壓扁，無人機就跑到地板下面
            Vector3 relative = transform.InverseTransformPoint(drone.position);
            drone.position = transform.TransformPoint(new Vector3(relative.x * OrbitScale, relative.y, relative.z * OrbitScale));
            written[i] = drone.localPosition;
        }
    }

    // 動畫寫回大小後再乘上倍率；這幀沒被動畫改過 (還是上次乘過的結果) 就不再乘
    private void ApplyBodyScale()
    {
        if (Mathf.Approximately(bodyScale, 1f)) return;

        for (int i = 0; i < drones.Length; i++)
        {
            Transform drone = drones[i];
            if (drone == null || drone.localScale == writtenScale[i]) continue;

            drone.localScale *= bodyScale;
            writtenScale[i] = drone.localScale;
        }
    }

    // 每台無人機朝 target 連開幾發
    public void Fire(Vector3 target)
    {
        if (muzzleFlashPrefab != null && isActiveAndEnabled) StartCoroutine(Volley(target));
    }

    private IEnumerator Volley(Vector3 target)
    {
        for (int shot = 0; shot < shotsPerVolley; shot++)
        {
            pendingTarget = target;
            pendingShots++;

            if (shot < shotsPerVolley - 1 && shotInterval > 0f)
                yield return new WaitForSeconds(shotInterval);
        }
    }

    private void SpawnVolleyFlash(Vector3 target)
    {
        if (muzzleFlashPrefab == null) return;

        for (int i = 0; i < drones.Length; i++)
        {
            Transform drone = drones[i];
            if (drone == null) continue;

            // 取得實際渲染出的白色無人機中心與半徑（而非帶有 bind-pose 偏移的 bone_dron_L 原點）
            Vector3 visualCenter = drone.TransformPoint(meshCenterLocalOffset);
            Vector3 toTarget = target - visualCenter;
            float dist = toTarget.magnitude;
            Vector3 dir = dist > 0.0001f ? toTarget / dist : transform.forward;

            // 火光從機身朝向目標的內側邊緣（藍眼槍口位置）往前射出，始終位於無人機與目標之間
            float visualRadius = meshRadiusLocal * Mathf.Abs(drone.lossyScale.x);
            float barrelPush = Mathf.Min(visualRadius * 1.05f, dist * 0.45f);
            Vector3 muzzlePos = visualCenter + dir * barrelPush;
            float gapToTarget = Mathf.Max(0.8f, dist - barrelPush);
            float distScale = Mathf.Clamp(gapToTarget / Mathf.Max(0.5f, referenceFireDistance), 0.45f, 1.5f);

            Quaternion rotation = Quaternion.LookRotation(dir, Vector3.up);
            GameObject flash = Instantiate(muzzleFlashPrefab, muzzlePos, rotation);
            flash.transform.localScale = muzzleFlashPrefab.transform.localScale * (flashScale * distScale);
            flash.SetActive(true);
        }
    }
}
