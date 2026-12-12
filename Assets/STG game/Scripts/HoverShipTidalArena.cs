using UnityEngine;

// 氣墊船 Boss 戰專用的「潮汐海面」場地控制器 (掛在 Boss_HoverShip 上)：
// 船進場啟用時，在場地上半區 (玩家被限制在下方 Z >= 49，上方 Z < 49 化作潮汐海岸) 平滑湧出潮汐海面；
// Ex03 船離場開放全場地時自動轉為清透淺潮 (方便看清地面警示與中央裝置)；船被擊倒退場時自動退去並清除。
public class HoverShipTidalArena : MonoBehaviour
{
    [SerializeField, Tooltip("潮汐海面覆蓋 Prefab (STG/AnimeTidalWater)")] private GameObject tidalArenaPrefab;
    [SerializeField, Min(0.1f), Tooltip("氣墊船進場時海面湧出的時間 (秒)")] private float floodDuration = 2.2f;
    [SerializeField, Tooltip("海面高度 (略高於地板 0.31m)")] private float waterHeight = 0.36f;

    private static readonly int FloodProgressId = Shader.PropertyToID("_FloodProgress");
    private static readonly int ShallowModeId = Shader.PropertyToID("_ShallowMode");

    private GameObject arenaInstance;
    private Renderer[] waterRenderers;
    private MaterialPropertyBlock block;
    private HoverShipGuidedAttack guidedAttack;
    private float floodProgress;
    private float shallowBlend;

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        guidedAttack = GetComponent<HoverShipGuidedAttack>();
    }

    private void OnEnable()
    {
        if (tidalArenaPrefab == null || arenaInstance != null) return;

        arenaInstance = Instantiate(tidalArenaPrefab, new Vector3(0f, waterHeight, 0f), Quaternion.identity);
        arenaInstance.name = "HoverShip_TidalArena_Runtime";
        arenaInstance.SetActive(true);
        waterRenderers = arenaInstance.GetComponentsInChildren<Renderer>(true);
        floodProgress = 0f;
        shallowBlend = 0f;
        ApplyProps();
    }

    private void Update()
    {
        if (arenaInstance == null) return;

        if (floodProgress < 1f)
        {
            floodProgress = Mathf.Min(1f, floodProgress + Time.deltaTime / Mathf.Max(0.1f, floodDuration));
        }

        // Ex03 氣墊船開出畫面期間，讓潮汐轉為更清透的淺灘狀態，方便玩家衝到上半區打誘導裝置
        bool shipAway = guidedAttack != null && guidedAttack.Absorbs(0, AttackColor.Red);
        float targetShallow = shipAway ? 0.85f : 0f;
        shallowBlend = Mathf.MoveTowards(shallowBlend, targetShallow, Time.deltaTime * 1.4f);

        ApplyProps();
    }

    private void OnDestroy()
    {
        if (arenaInstance != null)
        {
            Destroy(arenaInstance);
            arenaInstance = null;
        }
    }

    private void ApplyProps()
    {
        if (waterRenderers == null) return;
        for (int i = 0; i < waterRenderers.Length; i++)
        {
            Renderer r = waterRenderers[i];
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetFloat(FloodProgressId, floodProgress);
            block.SetFloat(ShallowModeId, shallowBlend);
            r.SetPropertyBlock(block);
        }
    }
}
