#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Toki 光束砲 (Q 裝甲結束時) 的外觀，由 PlayerLoadoutBuilder 呼叫：
// 和 Binah / Perorozilla 同一套卡通光束 (STG/ToonBeam：亮芯 / 主色 / 邊緣三段純色 + 描邊)，藍色；
// BA 原作的光束砲特效 (FX_CH0187_EX02_*) 是幾十個粒子、shader 全部遺失，所以不搬原作特效
public static class TokiCannonFxBuilder
{
    private const string Folder = "Assets/STG game/resources/prefab/Characters";
    private const string BeamPath = Folder + "/Toki_CannonBeam.prefab";
    private const string ChargeOrbPath = Folder + "/Toki_CannonChargeOrb.prefab";

    // 光管粗細 (m)：Toki 模型放大 10 倍，光束要比 Boss 雷射 (6.3 m) 再粗一點才有大招的份量
    private const float BeamWidth = 9f;
    private const float BeamWidthScale = 1f;
    // 發射期間蓋住砲口的卡通光球 (直徑)；光管起點往後退一半，從球裡面射出來
    private const float MuzzleBallDiameter = 12f;

    public static GameObject BuildBeam()
    {
        Material beam = ToonBeamMaterials.GetOrCreate("Toki_Cannon", ToonBeamMaterials.Laser, ToonBeamMaterials.AxisZ, wave: ToonBeamMaterials.BattleCannonWave);
        Material ball = ToonBeamMaterials.GetOrCreate("Battle_LaserBall", ToonBeamMaterials.Laser, ToonBeamMaterials.NoAxis);
        return PerorozillaBeamBuilder.BuildToonBeam(BeamPath, beam, ball, BeamWidth, BeamWidthScale, MuzzleBallDiameter).gameObject;
    }

    // 蓄力光球：直徑 1 的卡通光球 (PlayerArmorForm 依蓄力進度縮放)
    public static GameObject BuildChargeOrb()
    {
        GameObject root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(ChargeOrbPath));
        try
        {
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Ball";
            Object.DestroyImmediate(ball.GetComponent<Collider>());
            ball.transform.SetParent(root.transform, false);
            Renderer renderer = ball.GetComponent<Renderer>();
            renderer.sharedMaterial = ToonBeamMaterials.GetOrCreate("Battle_LaserBall", ToonBeamMaterials.Laser, ToonBeamMaterials.NoAxis);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return PrefabUtility.SaveAsPrefabAsset(root, ChargeOrbPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
#endif
