using UnityEngine;

// 讓護盾外皮自動跟隨來源模型部位的顯示狀態：
// 例如 Toki (CH0187) 切換一般女僕裝 (CH0187_A_Body) 與外骨骼裝甲型態 (CH0187_B_Body / CH0187_Machine) 時，
// 護盾會即時同步包覆當下顯示的全身部件，絕不殘留隱藏型態的外框。
[ExecuteAlways]
public class ShieldRimSync : MonoBehaviour
{
    [SerializeField] private Renderer source;
    [SerializeField] private Renderer target;

    public void Bind(Renderer sourceRenderer, Renderer targetRenderer)
    {
        source = sourceRenderer;
        target = targetRenderer;
        Sync();
    }

    private void OnEnable()
    {
        Sync();
    }

    private void LateUpdate()
    {
        Sync();
    }

    public void Sync()
    {
        if (source == null || target == null) return;
        bool shouldShow = source.gameObject.activeInHierarchy && source.enabled;
        if (target.enabled != shouldShow) target.enabled = shouldShow;
    }
}
