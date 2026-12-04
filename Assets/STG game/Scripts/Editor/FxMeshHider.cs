#if UNITY_EDITOR
using UnityEngine;

// BA 模型的 FX_ 網格 (例如 Rio 的 FX_CH0331_Body：特效用的第二份身體) 在原作 prefab 預設關閉，
// glb 匯入後卻是開的，會和本體疊成兩層。放進場景的 BA 模型都先關掉它們
public static class FxMeshHider
{
    public static void ApplyTo(GameObject model)
    {
        foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (renderer.name.StartsWith("FX_")) renderer.gameObject.SetActive(false);
        }
    }
}
#endif
