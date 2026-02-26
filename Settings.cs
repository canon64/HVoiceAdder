using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace HVoiceAdder
{
    internal static class Settings
    {
        [Serializable]
        private class SettingsData
        {
            public string Mode = "mix";
            // "mix"     : ゲームのボイスプールにカスタムWAVを追加（混在）
            // "replace" : カスタムWAVのみを再生（ゲームのオリジナルを除外）
        }

        public static string Mode { get; private set; } = "mix";

        public static void Load(string pluginDir)
        {
            string path = Path.Combine(pluginDir, "Settings.json");
            try
            {
                if (!File.Exists(path))
                {
                    var def  = new SettingsData();
                    var json = JsonUtility.ToJson(def, true);
                    File.WriteAllText(path, json, Encoding.UTF8);
                    Plugin.Log($"Settings.json created at: {path}");
                }
                else
                {
                    var json = File.ReadAllText(path, Encoding.UTF8);
                    var data = JsonUtility.FromJson<SettingsData>(json);
                    Mode = (data.Mode?.ToLower() == "replace") ? "replace" : "mix";
                    Plugin.Log($"Settings loaded: Mode={Mode}");
                }
            }
            catch (Exception ex)
            {
                Plugin.LogError($"Settings.Load failed: {ex.Message}");
            }
        }

        /// <summary>mix ↔ replace を切り替えて Settings.json に保存する。</summary>
        public static void ToggleMode(string pluginDir)
        {
            Mode = (Mode == "replace") ? "mix" : "replace";
            Save(pluginDir);
        }

        private static void Save(string pluginDir)
        {
            string path = Path.Combine(pluginDir, "Settings.json");
            try
            {
                var data = new SettingsData { Mode = Mode };
                File.WriteAllText(path, JsonUtility.ToJson(data, true), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Plugin.LogError($"Settings.Save failed: {ex.Message}");
            }
        }
    }
}
