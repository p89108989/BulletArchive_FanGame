#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// 從 BA 音檔剪出開頭一段存成新的 WAV (原檔不動)：例如 Arisu 的槍聲一個檔案連續四發，遊戲裡一次只射一發
public static class AudioClipTrimmer
{
    // 取 source 的 0 ~ length 秒，最後 fadeOut 秒淡出 (避免直接切斷的爆音)；已存在就覆蓋
    public static AudioClip SaveStart(AudioClip source, float length, float fadeOut, string assetPath)
    {
        if (source == null) return null;

        source.LoadAudioData();
        int channels = source.channels;
        int frames = Mathf.Min(source.samples, Mathf.RoundToInt(length * source.frequency));
        float[] data = new float[source.samples * channels];
        if (!source.GetData(data, 0))
        {
            Debug.LogWarning("[AudioClipTrimmer] 讀不到 " + source.name + " 的波形 (Load Type 需為 Decompress On Load)");
            return null;
        }

        int fadeFrames = Mathf.Clamp(Mathf.RoundToInt(fadeOut * source.frequency), 0, frames);
        using (BinaryWriter writer = new BinaryWriter(File.Create(assetPath)))
        {
            WriteHeader(writer, frames, channels, source.frequency);
            for (int frame = 0; frame < frames; frame++)
            {
                float gain = frame >= frames - fadeFrames && fadeFrames > 0 ? (frames - frame) / (float)fadeFrames : 1f;
                for (int c = 0; c < channels; c++)
                {
                    float sample = Mathf.Clamp(data[frame * channels + c] * gain, -1f, 1f);
                    writer.Write((short)(sample * short.MaxValue));
                }
            }
        }

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
    }

    // 16-bit PCM WAV 檔頭
    private static void WriteHeader(BinaryWriter writer, int frames, int channels, int frequency)
    {
        const int bytesPerSample = 2;
        int dataSize = frames * channels * bytesPerSample;
        writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + dataSize);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
        writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)channels);
        writer.Write(frequency);
        writer.Write(frequency * channels * bytesPerSample);
        writer.Write((short)(channels * bytesPerSample));
        writer.Write((short)(bytesPerSample * 8));
        writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        writer.Write(dataSize);
    }
}
#endif
