#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// glb 轉出來的 BA 動畫，旋轉曲線的切線是壞的 (轉檔時把四元數的切線也正規化了)：
// 兩個關鍵影格之間四元數會「鼓起來」，正規化後骨頭轉到別的方向 —— Rio 選角 idle 整個人左右扭、腳在地上滑，手指、眼睛也會亂轉。
// 這裡改用 BA 原始的 .anim (解包資料夾裡，只讀取不修改) 複製一份到專案，曲線路徑對應到 glb 模型的骨架。
// 找不到原始檔時沿用 glb 的動畫 (並警告)
public static class BaClipRepair
{
    // BA 解包輸出：<SourceRoot>/<角色ID>_<名字>/UnityProject/ExportedProject/Assets/_MX/Characters/<角色ID>/Animation/<動畫名>.anim
    private const string SourceRoot = "D:/BA_asset resource/output";
    private const string OutputFolder = "Assets/STG game/resources/model/animation/BA_Repaired";

    private static readonly Dictionary<string, string> sourceByName = new Dictionary<string, string>();
    private static readonly HashSet<string> indexedCharacters = new HashSet<string>();

    // glb 動畫名稱帶雜湊後綴 (CH0331_Formation_Idle--a712...)，原始檔名是後綴前那段
    public static string BaseName(string clipName)
    {
        int suffix = clipName.IndexOf("--");
        return suffix < 0 ? clipName : clipName.Substring(0, suffix);
    }

    // 回傳修好的動畫 (BA_Repaired/<動畫名>.anim)，每次呼叫都從原始檔重新產生；找不到原始檔時回傳 glb 的動畫
    public static AnimationClip Repair(AnimationClip glbClip)
    {
        if (glbClip == null) return null;

        AnimationClip repaired = Import(BaseName(glbClip.name), glbClip);
        if (repaired == null) return glbClip;

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(repaired);
        settings.loopTime = glbClip.isLooping;
        AnimationUtility.SetAnimationClipSettings(repaired, settings);
        EditorUtility.SetDirty(repaired);
        AssetDatabase.SaveAssets();
        return repaired;
    }

    // glb 裡沒有的 BA 動畫 (例如 Toki 裝甲型態的 *02)：直接用名稱從原始檔匯入，循環設定照原作。
    // pathReference = 同一個模型的任一 glb 動畫，用來推算骨頭路徑前面多包的那層；找不到原始檔時回傳 null
    public static AnimationClip Import(string clipName, AnimationClip pathReference)
    {
        string name = clipName;
        string outputPath = OutputFolder + "/" + name + ".anim";
        string source = FindSource(name);
        if (source == null)
        {
            AnimationClip previous = AssetDatabase.LoadAssetAtPath<AnimationClip>(outputPath);
            if (previous != null) return previous;
            Debug.LogWarning("[BaClipRepair] 找不到 BA 原始動畫 " + name);
            return null;
        }

        if (!AssetDatabase.IsValidFolder(OutputFolder)) AssetDatabase.CreateFolder(Path.GetDirectoryName(OutputFolder).Replace('\\', '/'), Path.GetFileName(OutputFolder));
        File.Copy(source, Path.GetFullPath(outputPath), true);
        AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceSynchronousImport);
        AnimationClip repaired = AssetDatabase.LoadAssetAtPath<AnimationClip>(outputPath);
        if (repaired == null)
        {
            Debug.LogWarning("[BaClipRepair] 無法匯入 " + source);
            return null;
        }

        RemapPaths(repaired, pathReference);
        // 原作的動畫事件 (音效、特效) 在這裡沒有接收者，會一直報錯
        AnimationUtility.SetAnimationEvents(repaired, new AnimationEvent[0]);
        EditorUtility.SetDirty(repaired);
        AssetDatabase.SaveAssets();
        return repaired;
    }

    // 原始檔的路徑從 bone_root 開始；glb 模型多包一層 (例如 Echelon_CH0331/bone_root/...)：
    // 用參考動畫找出多包的那層 (前綴)，所有曲線都加上它 (原始檔有、參考動畫沒有的骨頭也一樣)
    private static void RemapPaths(AnimationClip repaired, AnimationClip pathReference)
    {
        EditorCurveBinding[] sourceBindings = AnimationUtility.GetCurveBindings(repaired);
        string prefix = FindPrefix(sourceBindings, pathReference);
        if (string.IsNullOrEmpty(prefix)) return;

        List<EditorCurveBinding> bindings = new List<EditorCurveBinding>();
        List<AnimationCurve> curves = new List<AnimationCurve>();
        foreach (EditorCurveBinding binding in sourceBindings)
        {
            AnimationCurve curve = AnimationUtility.GetEditorCurve(repaired, binding);
            bindings.Add(binding);
            curves.Add(null);
            EditorCurveBinding moved = binding;
            moved.path = prefix + binding.path;
            bindings.Add(moved);
            curves.Add(curve);
        }

        if (bindings.Count > 0) AnimationUtility.SetEditorCurves(repaired, bindings.ToArray(), curves.ToArray());
    }

    private static string FindPrefix(EditorCurveBinding[] sourceBindings, AnimationClip pathReference)
    {
        if (pathReference == null) return null;

        HashSet<string> referencePaths = new HashSet<string>();
        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(pathReference)) referencePaths.Add(binding.path);

        foreach (EditorCurveBinding binding in sourceBindings)
        {
            if (string.IsNullOrEmpty(binding.path) || referencePaths.Contains(binding.path)) continue;

            string suffix = "/" + binding.path;
            foreach (string referencePath in referencePaths)
            {
                if (referencePath.EndsWith(suffix)) return referencePath.Substring(0, referencePath.Length - binding.path.Length);
            }
        }

        return null;
    }

    private static string FindSource(string clipName)
    {
        int underscore = clipName.IndexOf('_');
        if (underscore <= 0) return null;

        string characterId = clipName.Substring(0, underscore);
        if (!indexedCharacters.Contains(characterId)) Index(characterId);
        return sourceByName.TryGetValue(clipName, out string path) && File.Exists(path) ? path : null;
    }

    private static void Index(string characterId)
    {
        indexedCharacters.Add(characterId);
        if (!Directory.Exists(SourceRoot)) return;

        foreach (string characterFolder in Directory.GetDirectories(SourceRoot, characterId + "_*"))
        {
            string animationFolder = Path.Combine(characterFolder, "UnityProject/ExportedProject/Assets/_MX/Characters/" + characterId + "/Animation");
            if (!Directory.Exists(animationFolder)) continue;

            foreach (string file in Directory.GetFiles(animationFolder, "*.anim"))
            {
                sourceByName[Path.GetFileNameWithoutExtension(file)] = file;
            }
        }
    }
}
#endif
