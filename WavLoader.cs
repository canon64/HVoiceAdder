using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace HVoiceAdder
{
    /// <summary>
    /// WAV ファイルをディスクから読み込み AudioClip に変換する。
    /// 対応フォーマット: 16-bit PCM, 8-bit PCM, 32-bit IEEE float
    /// </summary>
    internal static class WavLoader
    {
        public static AudioClip Load(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    Plugin.LogWarn($"WavLoader: file not found: {path}");
                    return null;
                }

                byte[] data = File.ReadAllBytes(path);

                if (!TryParse(data,
                    out int channels, out int sampleRate, out float[] pcm))
                {
                    Plugin.LogWarn($"WavLoader: parse failed: {path}");
                    return null;
                }

                int sampleCount = pcm.Length / channels;
                var clip = AudioClip.Create(
                    Path.GetFileNameWithoutExtension(path),
                    sampleCount,
                    channels,
                    sampleRate,
                    false);         // stream=false → loadState = Loaded immediately

                clip.SetData(pcm, 0);
                return clip;
            }
            catch (Exception ex)
            {
                Plugin.LogError($"WavLoader.Load exception: {ex.Message} | {path}");
                return null;
            }
        }

        // ─────────────────────────────────────────────────────────────────────

        private static bool TryParse(
            byte[] data,
            out int channels, out int sampleRate, out float[] pcm)
        {
            channels   = 0;
            sampleRate = 0;
            pcm        = null;

            if (data.Length < 44)                              return false;
            if (Encoding.ASCII.GetString(data, 0, 4) != "RIFF") return false;
            if (Encoding.ASCII.GetString(data, 8, 4) != "WAVE") return false;

            int pos = 12;
            int audioFormat  = 0;
            int bitsPerSample = 0;
            int dataSize     = 0;
            int dataOffset   = 0;

            while (pos + 8 <= data.Length)
            {
                string chunkId   = Encoding.ASCII.GetString(data, pos, 4);
                int    chunkSize = BitConverter.ToInt32(data, pos + 4);
                pos += 8;

                if (chunkId == "fmt ")
                {
                    audioFormat   = BitConverter.ToInt16(data, pos);
                    channels      = BitConverter.ToInt16(data, pos + 2);
                    sampleRate    = BitConverter.ToInt32(data, pos + 4);
                    bitsPerSample = BitConverter.ToInt16(data, pos + 14);
                }
                else if (chunkId == "data")
                {
                    dataSize   = chunkSize;
                    dataOffset = pos;
                    break;
                }

                pos += chunkSize;
                if (pos % 2 != 0) pos++;    // WAV チャンクは 2 バイト境界
            }

            if (dataOffset == 0 || channels == 0 || sampleRate == 0)
                return false;

            // ── 16-bit PCM ────────────────────────────────────────────────────
            if (audioFormat == 1 && bitsPerSample == 16)
            {
                int n = dataSize / 2;
                pcm = new float[n];
                for (int i = 0; i < n; i++)
                    pcm[i] = BitConverter.ToInt16(data, dataOffset + i * 2) / 32768f;
                return true;
            }
            // ── 8-bit PCM ─────────────────────────────────────────────────────
            else if (audioFormat == 1 && bitsPerSample == 8)
            {
                int n = dataSize;
                pcm = new float[n];
                for (int i = 0; i < n; i++)
                    pcm[i] = (data[dataOffset + i] - 128) / 128f;
                return true;
            }
            // ── 32-bit IEEE float ─────────────────────────────────────────────
            else if (audioFormat == 3 && bitsPerSample == 32)
            {
                int n = dataSize / 4;
                pcm = new float[n];
                for (int i = 0; i < n; i++)
                    pcm[i] = BitConverter.ToSingle(data, dataOffset + i * 4);
                return true;
            }

            Plugin.LogWarn(
                $"WavLoader: unsupported format " +
                $"(audioFormat={audioFormat}, bits={bitsPerSample})");
            return false;
        }
    }
}
