using System.Collections.Generic;
using UnityEngine;

// 受擊閃白的共用核心：記住物件下所有網格材質的基本色，依強度調亮 RGB。
// 以 MaterialPropertyBlock 逐材質覆寫，不改共用材質；敵人 (EnemyHitFlash) 與沙堆 (BinahDune) 共用
public class RendererFlash
{
    // 依序嘗試的基本色屬性：glTF 金屬度材質、URP Lit/Unlit、glTF 高光光澤度材質 (沙堆)
    private static readonly int[] BaseColorIds =
    {
        Shader.PropertyToID("baseColorFactor"),
        Shader.PropertyToID("_BaseColor"),
        Shader.PropertyToID("diffuseFactor"),
    };

    private struct FlashSlot
    {
        public Renderer renderer;
        public int materialIndex;
        public int propertyId;
        public Color originalColor;
    }

    private readonly List<FlashSlot> slots = new List<FlashSlot>();
    private readonly MaterialPropertyBlock propertyBlock = new MaterialPropertyBlock();

    // 只收網格 (粒子特效不反白)；沒有基本色屬性的材質略過
    public RendererFlash(GameObject root)
    {
        foreach (Renderer target in root.GetComponentsInChildren<Renderer>(true))
        {
            if (!(target is MeshRenderer) && !(target is SkinnedMeshRenderer)) continue;

            Material[] materials = target.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null) continue;

                for (int p = 0; p < BaseColorIds.Length; p++)
                {
                    if (!materials[i].HasProperty(BaseColorIds[p])) continue;

                    slots.Add(new FlashSlot
                    {
                        renderer = target,
                        materialIndex = i,
                        propertyId = BaseColorIds[p],
                        originalColor = materials[i].GetColor(BaseColorIds[p]),
                    });
                    break;
                }
            }
        }
    }

    // strength 0 = 原色，1 = brightness 倍；只調 RGB，透明度維持原樣
    public void Apply(float strength, float brightness)
    {
        float multiplier = Mathf.Lerp(1f, brightness, strength);
        for (int i = 0; i < slots.Count; i++)
        {
            FlashSlot slot = slots[i];
            if (slot.renderer == null) continue;

            Color color = slot.originalColor;
            color.r *= multiplier;
            color.g *= multiplier;
            color.b *= multiplier;

            slot.renderer.GetPropertyBlock(propertyBlock, slot.materialIndex);
            propertyBlock.SetColor(slot.propertyId, color);
            slot.renderer.SetPropertyBlock(propertyBlock, slot.materialIndex);
        }
    }
}
