using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace HVoiceAdder
{
    internal static class Patches
    {
        // Manager.Voice private members
        private static MethodInfo   _playStandby;
        private static PropertyInfo _transTableProp;

        // H シーン開始時に LoadVoice_Postfix が埋めるスロット→キャラ対応
        // [0]=slot0のchaFolder, [1]=slot1のchaFolder
        private static readonly string[] _slotChar = new string[2];

        // ─────────────────────────────────────────────────────────────────────
        public static void Apply(Harmony harmony)
        {
            // ── Manager.Voice のプライベートメンバーを事前取得 ──────────────
            _playStandby = AccessTools.Method(
                typeof(Manager.Voice), "Play_Standby",
                new[] { typeof(AudioSource), typeof(Manager.Voice.Loader) });

            _transTableProp = AccessTools.Property(
                typeof(Manager.Voice), "_transTable");

            if (_playStandby    == null) Plugin.LogError("Play_Standby not found!");
            if (_transTableProp == null) Plugin.LogError("_transTable not found!");

            // ── Patch ①: LoadVoice (private) ────────────────────────────────
            // HVoiceCtrl.LoadVoice(string _chaFolder, int _main)
            var mLoadVoice = AccessTools.Method(
                typeof(HVoiceCtrl), "LoadVoice",
                new[] { typeof(string), typeof(int) });
            harmony.Patch(mLoadVoice,
                postfix: new HarmonyMethod(typeof(Patches), nameof(LoadVoice_Postfix)));

            // ── Patch ②: LoadVoicePtn (private) ─────────────────────────────
            // HVoiceCtrl.LoadVoicePtn(int _mode, int _main)
            var mLoadVoicePtn = AccessTools.Method(
                typeof(HVoiceCtrl), "LoadVoicePtn",
                new[] { typeof(int), typeof(int) });
            harmony.Patch(mLoadVoicePtn,
                postfix: new HarmonyMethod(typeof(Patches), nameof(LoadVoicePtn_Postfix)));

            // ── Patch ③: Manager.Voice.Play(Loader) (public) ────────────────
            var mVoicePlay = AccessTools.Method(
                typeof(Manager.Voice), "Play",
                new[] { typeof(Manager.Voice.Loader) });
            harmony.Patch(mVoicePlay,
                prefix: new HarmonyMethod(typeof(Patches), nameof(VoicePlay_Prefix)));

            Plugin.Log("Patches applied: LoadVoice, LoadVoicePtn, Manager.Voice.Play");
        }

        // ═════════════════════════════════════════════════════════════════════
        // Patch ①  LoadVoice Postfix
        // キャラクター別ボイスデータロード後に呼ばれる。
        // dicVoiceIntos[_main][mode][state][customId] にカスタム VoiceInfo を注入する。
        // ═════════════════════════════════════════════════════════════════════
        static void LoadVoice_Postfix(
            HVoiceCtrl __instance, string _chaFolder, int _main)
        {
            if (Plugin.Instance != null && !Plugin.Instance.pluginEnabled) return;

            try
            {
                // スロット→キャラ対応を記録（LoadVoicePtn_Postfix で使用）
                if (_main >= 0 && _main < _slotChar.Length)
                    _slotChar[_main] = _chaFolder;

                int injected = 0;

                for (int mode = 0; mode < 9; mode++)
                {
                    var stateTable = VoiceRegistry.GetEntriesByState(_chaFolder, mode);
                    if (stateTable == null) continue;

                    // dicVoiceIntos[_main][mode] = Dictionary<int, Dictionary<int, VoiceInfo>>
                    //   外側 key = state (0-3)
                    //   内側 key = voiceId
                    var dicMode = __instance.dicVoiceIntos[_main][mode];

                    foreach (var kv in stateTable)
                    {
                        int state        = kv.Key;
                        var entries      = kv.Value;

                        if (!dicMode.ContainsKey(state)) continue;   // 念のためガード
                        var dicState = dicMode[state];

                        foreach (var entry in entries)
                        {
                            // pathAsset = "CUSTOM_VOICE" → Manager.Voice.Play で検知
                            // nameFile  = フルパス      → loader.asset として流れる
                            var vi = new HVoiceCtrl.VoiceInfo();
                            vi.id               = entry.Id;
                            vi.priority         = 0;
                            vi.pathAsset        = "CUSTOM_VOICE";
                            vi.nameFile         = entry.WavPath;
                            vi.isPlayConditions = (bool[])entry.Conditions.Clone();
                            vi.isOneShot        = false;
                            vi.notOverwrite     = false;
                            vi.face             = -1;
                            vi.eyeneck          = -1;
                            vi.word             = "";
                            vi.isPlay           = false;

                            dicState[entry.Id] = vi;
                            injected++;
                        }
                    }
                }

                if (injected > 0)
                    Plugin.Log($"[LoadVoice] char={_chaFolder} slot={_main}: " +
                               $"injected {injected} VoiceInfo entries");

                // UI へのスロット情報更新
                int totalWavs = 0;
                for (int m = 0; m < 9; m++)
                {
                    var st = VoiceRegistry.GetEntriesByState(_chaFolder, m);
                    if (st != null) foreach (var l in st.Values) totalWavs += l.Count;
                }
                Plugin.Instance?.UpdateSlotInfo(_chaFolder, _main, totalWavs);
            }
            catch (Exception ex)
            {
                Plugin.LogError($"LoadVoice_Postfix: {ex}");
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        // Patch ②  LoadVoicePtn Postfix
        // パターンデータロード後に呼ばれる。
        // dicVoicePtn[slot][mode][*].lstInfo[*].lstVoice にカスタム ID を追加する。
        // _main は「アクティブなヒロインスロット数」（1 または 2）。
        // ═════════════════════════════════════════════════════════════════════
        static void LoadVoicePtn_Postfix(
            HVoiceCtrl __instance, int _mode, int _main)
        {
            if (Plugin.Instance != null && !Plugin.Instance.pluginEnabled) return;

            try
            {
                // _main = スロット数なので 0.._main-1 を対象にする
                for (int slot = 0; slot < _main; slot++)
                {
                    string chaFolder = (slot < _slotChar.Length) ? _slotChar[slot] : null;
                    if (string.IsNullOrEmpty(chaFolder)) continue;

                    var allEntries = VoiceRegistry.GetAllEntries(chaFolder, _mode);
                    if (allEntries == null || allEntries.Count == 0) continue;

                    // dicVoicePtn[slot][_mode] = Dictionary<int, VoicePtn>
                    //   key = patternKey (playVoices % 100)
                    var dicPtnMode = __instance.dicVoicePtn[slot][_mode];

                    int addedCount = 0;
                    foreach (var voicePtn in dicPtnMode.Values)
                    {
                        foreach (var ptnInfo in voicePtn.lstInfo)
                        {
                            // replace モード: 既存 ID を除去してカスタムのみにする
                            if (Settings.Mode == "replace")
                                ptnInfo.lstVoice.Clear();

                            foreach (var entry in allEntries)
                            {
                                if (!ptnInfo.lstVoice.Contains(entry.Id))
                                {
                                    ptnInfo.lstVoice.Add(entry.Id);
                                    addedCount++;
                                }
                            }
                        }
                    }

                    if (addedCount > 0)
                        Plugin.Log($"[LoadVoicePtn] mode={_mode} slot={slot} " +
                                   $"char={chaFolder}: +{addedCount} IDs to lstVoice");
                }
            }
            catch (Exception ex)
            {
                Plugin.LogError($"LoadVoicePtn_Postfix: {ex}");
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        // Patch ③  Manager.Voice.Play(Loader) Prefix
        // loader.bundle == "CUSTOM_VOICE" の場合にディスクから WAV を読み込む。
        // AudioSource を _transTable[no] の子として生成し IsPlay と互換させる。
        // ═════════════════════════════════════════════════════════════════════
        static bool VoicePlay_Prefix(
            Manager.Voice.Loader loader, ref AudioSource __result)
        {
            if (loader == null || loader.bundle != "CUSTOM_VOICE")
                return true;    // 通常処理

            // プラグイン無効時はスキップ（通常再生に戻す）
            if (Plugin.Instance != null && !Plugin.Instance.pluginEnabled)
                return true;

            try
            {
                // _transTable[loader.no] → AudioSource の親 Transform を取得
                var transTable = _transTableProp?.GetValue(null)
                    as Dictionary<int, Transform>;

                if (transTable == null ||
                    !transTable.TryGetValue(loader.no, out Transform vt))
                {
                    Plugin.LogWarn(
                        $"[VoicePlay] _transTable has no entry for no={loader.no}");
                    return false;
                }

                // ディスクから WAV を読み込み AudioClip を生成
                AudioClip clip = WavLoader.Load(loader.asset);
                if (clip == null)
                    return false;   // 読み込み失敗 → 無音（エラーにしない）

                // _transTable[no] の子として AudioSource を生成
                // （これにより Manager.Voice.IsPlay との互換が確保される）
                AudioSource src = Manager.Voice.Create(vt);
                src.clip = clip;

                // Play_Standby で全初期化:
                //   - Sound.ClipAutoRelease（参照カウント管理）
                //   - spatialBlend 自動設定（voiceTrans があれば 3D）
                //   - pitch 設定
                //   - 毎フレーム音量を Voice.GetVolume(no) に追従
                //   - voiceTrans があれば毎フレーム位置を同期
                //   - Voice_Component.Bind（IsPlay 追跡に必須）
                //   - loadState == Loaded 後に Play 実行
                //   - loop=false なら PlayEndDestroy（終了時 GameObject 自動破棄）
                _playStandby?.Invoke(null, new object[] { src, loader });

                string fileName = Path.GetFileName(loader.asset);
                Plugin.Log($"[VoicePlay] {fileName} (no={loader.no})");
                Plugin.Instance?.AddRecentPlay(fileName);

                __result = src;
                return false;   // 元の Play をスキップ
            }
            catch (Exception ex)
            {
                Plugin.LogError($"VoicePlay_Prefix: {ex}");
                return false;
            }
        }
    }
}
