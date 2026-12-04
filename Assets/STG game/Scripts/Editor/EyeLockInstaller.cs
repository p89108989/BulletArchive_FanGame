#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// 幫放進場景的 BA 模型加上 EyeLock (固定眼球骨，避免飄眼神時翻白眼，見 EyeLock)。
// 要在模型還是原本姿勢時呼叫，才會記到正確的眼球朝向
public static class EyeLockInstaller
{
    private static readonly string[] EyeBoneNames = { "Bip001 Xtra_eyeL", "Bip001 Xtra_eyeR" };

    public static void ApplyTo(GameObject model)
    {
        List<Transform> eyes = new List<Transform>();
        foreach (Transform bone in model.GetComponentsInChildren<Transform>(true))
        {
            if (System.Array.IndexOf(EyeBoneNames, bone.name) >= 0) eyes.Add(bone);
        }

        if (eyes.Count == 0) return;

        EyeLock eyeLock = model.GetComponent<EyeLock>();
        if (eyeLock == null) eyeLock = model.AddComponent<EyeLock>();
        eyeLock.Configure(eyes.ToArray());
        EditorUtility.SetDirty(eyeLock);
    }
}
#endif
