using UnityEngine;

namespace HVoiceAdder
{
    public partial class Plugin
    {
        private void OnGUI()
        {
            if (!uiVisible) return;
            _windowRect = GUI.Window(WindowId, _windowRect, DrawWindow, PluginName);
        }

        private void DrawWindow(int id)
        {
            GUILayout.BeginVertical();

            // ── ヘッダー ──────────────────────────────────────────────────────
            GUILayout.Label($"{_cfgToggleKey.Value}: UI表示切替");

            // ── プラグイン ON/OFF ─────────────────────────────────────────────
            GUILayout.BeginHorizontal();
            GUILayout.Label("プラグイン:", GUILayout.Width(90f));
            if (GUILayout.Button(pluginEnabled ? "有効 ✓" : "無効 ✗", GUILayout.Width(90f)))
            {
                pluginEnabled = !pluginEnabled;
                _cfgEnabled.Value = pluginEnabled;
                Log($"[UI] Plugin enabled={pluginEnabled}");
            }
            GUILayout.EndHorizontal();

            // ── モード切替 ────────────────────────────────────────────────────
            GUILayout.BeginHorizontal();
            GUILayout.Label("モード:", GUILayout.Width(90f));
            string modeLabel = Settings.Mode == "replace"
                ? "replace（カスタムのみ）"
                : "mix（混在）";
            if (GUILayout.Button(modeLabel, GUILayout.Width(190f)))
            {
                Settings.ToggleMode(Plugin.PluginDir);
                Log($"[UI] Mode changed to {Settings.Mode}");
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);

            // ── スロット情報 ──────────────────────────────────────────────────
            GUILayout.Label("── スロット情報 ──────────────────");
            DrawSlotRow(0, slot0Char, slot0WavCount);
            DrawSlotRow(1, slot1Char, slot1WavCount);

            GUILayout.Space(4f);

            // ── 操作ボタン ────────────────────────────────────────────────────
            GUILayout.Label("── 操作 ───────────────────────────");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("再スキャン", GUILayout.Width(130f)))
            {
                VoiceRegistry.Scan(Plugin.VoiceDir);
                ClearRecentPlays();
                slot0Char = ""; slot0WavCount = 0;
                slot1Char = ""; slot1WavCount = 0;
                Log("[UI] Rescan triggered");
            }
            if (GUILayout.Button("ログ消去", GUILayout.Width(100f)))
            {
                ClearRecentPlays();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);

            // ── 最近の再生ログ ────────────────────────────────────────────────
            GUILayout.Label("── 最近の再生 ─────────────────────");
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(280f));

            var plays = GetRecentPlays();
            for (int i = plays.Length - 1; i >= 0; i--)   // 新しい順に表示
                GUILayout.Label(plays[i]);

            if (plays.Length == 0)
                GUILayout.Label("（まだ再生なし）");

            GUILayout.EndScrollView();

            GUILayout.EndVertical();
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 20f));
        }

        private static void DrawSlotRow(int slot, string chaFolder, int wavCount)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"  スロット{slot}:", GUILayout.Width(80f));
            if (string.IsNullOrEmpty(chaFolder))
                GUILayout.Label("（未ロード）");
            else
                GUILayout.Label($"{chaFolder}   WAV: {wavCount} 件");
            GUILayout.EndHorizontal();
        }
    }
}
