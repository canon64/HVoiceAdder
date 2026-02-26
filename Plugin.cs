using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace HVoiceAdder
{
    [BepInPlugin(GUID, PluginName, Version)]
    [BepInProcess("KoikatsuSunshine")]
    public partial class Plugin : BaseUnityPlugin
    {
        public const string GUID       = "com.hvoiceadder.plugin";
        public const string PluginName = "HVoiceAdder";
        public const string Version    = "1.0.0";

        internal static Plugin Instance { get; private set; }

        // ── Config ────────────────────────────────────────────────────────────
        private ConfigEntry<KeyboardShortcut> _cfgToggleKey;
        private ConfigEntry<bool>             _cfgUiVisible;
        internal ConfigEntry<bool>            _cfgEnabled;

        // ── UI 状態 ───────────────────────────────────────────────────────────
        private const int WindowId = 0x48564144;    // "HVAD"
        private Rect    _windowRect = new Rect(20f, 20f, 400f, 520f);
        private Vector2 _scroll;

        internal bool   uiVisible;
        internal bool   pluginEnabled = true;
        internal string slot0Char     = "";
        internal string slot1Char     = "";
        internal int    slot0WavCount;
        internal int    slot1WavCount;

        private readonly Queue<string> _recentPlays = new Queue<string>();
        private const int MaxRecentPlays = 25;

        // ── ファイルパス ──────────────────────────────────────────────────────
        internal static string PluginDir;
        internal static string VoiceDir;

        internal static new ManualLogSource Logger;
        private static string _logFilePath;
        private static readonly object _logLock = new object();

        // ─────────────────────────────────────────────────────────────────────
        private void Awake()
        {
            Instance  = this;
            Logger    = base.Logger;
            PluginDir = Path.GetDirectoryName(Info.Location);
            VoiceDir  = Path.Combine(PluginDir, "voice");
            _logFilePath = Path.Combine(PluginDir, "HVoiceAdder.log");

            File.WriteAllText(_logFilePath,
                $"[{DateTime.Now:HH:mm:ss}] === HVoiceAdder {Version} Started ===\n",
                Encoding.UTF8);

            // BepInEx Config
            _cfgToggleKey = Config.Bind("UI", "ToggleKey",
                new KeyboardShortcut(KeyCode.F10),
                "UI表示を切り替えるキー");
            _cfgUiVisible = Config.Bind("UI", "Visible", false, "起動時のUI表示状態");
            _cfgEnabled   = Config.Bind("General", "Enabled", true, "プラグイン有効/無効");

            uiVisible     = _cfgUiVisible.Value;
            pluginEnabled = _cfgEnabled.Value;

            try
            {
                Settings.Load(PluginDir);
                VoiceRegistry.Scan(VoiceDir);
                var harmony = new Harmony(GUID);
                Patches.Apply(harmony);
                Log($"Init complete. Mode={Settings.Mode}, Enabled={pluginEnabled}");
            }
            catch (Exception ex)
            {
                LogError($"Init failed: {ex}");
            }
        }

        private void Update()
        {
            if (_cfgToggleKey.Value.IsDown())
            {
                uiVisible = !uiVisible;
                _cfgUiVisible.Value = uiVisible;
            }
        }

        // ── UI 状態の更新（Patches から呼ばれる）────────────────────────────
        internal void UpdateSlotInfo(string chaFolder, int slot, int wavCount)
        {
            if (slot == 0) { slot0Char = chaFolder; slot0WavCount = wavCount; }
            else           { slot1Char = chaFolder; slot1WavCount = wavCount; }
        }

        internal void AddRecentPlay(string fileName)
        {
            _recentPlays.Enqueue(fileName);
            while (_recentPlays.Count > MaxRecentPlays)
                _recentPlays.Dequeue();
        }

        internal string[] GetRecentPlays() => _recentPlays.ToArray();

        internal void ClearRecentPlays() => _recentPlays.Clear();

        // ── ログ ──────────────────────────────────────────────────────────────
        internal static void Log(string msg)
        {
            var line = $"[{DateTime.Now:HH:mm:ss.fff}] {msg}";
            Logger.LogInfo(msg);
            lock (_logLock)
                File.AppendAllText(_logFilePath, line + "\n", Encoding.UTF8);
        }

        internal static void LogWarn(string msg)
        {
            var line = $"[{DateTime.Now:HH:mm:ss.fff}] [WARN] {msg}";
            Logger.LogWarning(msg);
            lock (_logLock)
                File.AppendAllText(_logFilePath, line + "\n", Encoding.UTF8);
        }

        internal static void LogError(string msg)
        {
            var line = $"[{DateTime.Now:HH:mm:ss.fff}] [ERROR] {msg}";
            Logger.LogError(msg);
            lock (_logLock)
                File.AppendAllText(_logFilePath, line + "\n", Encoding.UTF8);
        }
    }
}
