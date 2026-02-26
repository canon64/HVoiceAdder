using System;
using System.Collections.Generic;
using System.IO;

namespace HVoiceAdder
{
    internal class VoiceEntry
    {
        public int    Id;
        public string WavPath;
        public bool[] Conditions;   // bool[15], maps to HVoiceCtrl.VoiceInfo.isPlayConditions
    }

    internal static class VoiceRegistry
    {
        // [chaFolder_lower][mode][state] -> list of VoiceEntry
        private static readonly Dictionary<string,
            Dictionary<int,
                Dictionary<int, List<VoiceEntry>>>> _table
            = new Dictionary<string,
                Dictionary<int,
                    Dictionary<int, List<VoiceEntry>>>>(
                StringComparer.OrdinalIgnoreCase);

        // customId -> wavPath  (for quick existence check)
        private static readonly Dictionary<int, string> _idToPath
            = new Dictionary<int, string>();

        private static int _nextId = 90000;

        // ── mode フォルダ名 → mode インデックス（0-8）────────────────────────
        private static readonly Dictionary<string, int> _modeMap
            = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "aibu_start",   0 },
            { "aibu",         1 },
            { "houshi",       2 },
            { "sonyu",        3 },
            { "masturbation", 4 },
            { "peeping",      5 },
            { "lesbian",      6 },
            { "houshi_3p",    7 },
            { "sonyu_3p",     8 },
        };

        // ── 条件フォルダ名 → cond インデックス（0-14）────────────────────────
        // 根拠: HVoiceCtrl.IsVoiceConditionsSonyu の cond_0..14
        private static readonly Dictionary<string, int> _condMap
            = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "first_insert",    0  },   // 初挿入（股間+アナル両方初）
            { "virgin",          1  },   // 股間処女かつ未挿入
            { "anal_virgin",     2  },   // アナル処女かつ未挿入
            { "insert_ok",       3  },   // 挿入OK状態
            { "before_org",      4  },   // 股間絶頂0回
            { "before_anal_org", 5  },   // アナル絶頂0回
            { "after_org",       8  },   // 股間絶頂1回
            { "after_anal_org",  9  },   // アナル絶頂1回
            { "kokan",           10 },   // 股間挿入中
            { "no_condom",       11 },   // コンドームなし
            { "anal",            12 },   // アナル挿入中
            { "girlfriend",      14 },   // 彼女フラグ
        };

        // ─────────────────────────────────────────────────────────────────────
        /// <summary>
        /// voice/ フォルダを走査してエントリを構築する。
        /// 構造: voice/c{XX}/{mode}/{state}/[条件フォルダ/]*.wav
        /// </summary>
        public static void Scan(string voiceDir)
        {
            _table.Clear();
            _idToPath.Clear();
            _nextId = 90000;

            if (!Directory.Exists(voiceDir))
            {
                Plugin.Log($"VoiceRegistry: voice dir not found ({voiceDir}). No custom voices.");
                return;
            }

            int totalWavs = 0;

            foreach (string chaDir in Directory.GetDirectories(voiceDir))
            {
                string chaFolder = Path.GetFileName(chaDir).ToLower();
                if (!chaFolder.StartsWith("c")) continue;

                var chaTable = new Dictionary<int, Dictionary<int, List<VoiceEntry>>>();
                _table[chaFolder] = chaTable;

                foreach (string modeDir in Directory.GetDirectories(chaDir))
                {
                    string modeName = Path.GetFileName(modeDir);
                    if (!_modeMap.TryGetValue(modeName, out int modeIdx)) continue;

                    var stateTable = new Dictionary<int, List<VoiceEntry>>();
                    chaTable[modeIdx] = stateTable;

                    foreach (string stateDir in Directory.GetDirectories(modeDir))
                    {
                        if (!int.TryParse(Path.GetFileName(stateDir), out int state)) continue;
                        if (state < 0 || state > 3) continue;

                        var entries = new List<VoiceEntry>();
                        stateTable[state] = entries;

                        // state フォルダ直下の WAV = 条件なし
                        foreach (string wav in Directory.GetFiles(
                            stateDir, "*.wav", SearchOption.TopDirectoryOnly))
                        {
                            AddEntry(entries, wav, new bool[15]);
                            totalWavs++;
                        }

                        // 条件サブフォルダ
                        foreach (string condDir in Directory.GetDirectories(stateDir))
                        {
                            string condName = Path.GetFileName(condDir);
                            bool[] conds = new bool[15];

                            if (_condMap.TryGetValue(condName, out int condIdx))
                                conds[condIdx] = true;
                            else
                                Plugin.LogWarn(
                                    $"Unknown condition folder: '{condName}' " +
                                    $"in {stateDir} — treated as no-condition");

                            foreach (string wav in Directory.GetFiles(
                                condDir, "*.wav", SearchOption.TopDirectoryOnly))
                            {
                                AddEntry(entries, wav, conds);
                                totalWavs++;
                            }
                        }
                    }
                }
            }

            Plugin.Log($"VoiceRegistry.Scan complete: {totalWavs} WAVs, " +
                       $"{_table.Count} characters");
        }

        private static void AddEntry(List<VoiceEntry> list, string wavPath, bool[] conds)
        {
            int id = _nextId++;
            var entry = new VoiceEntry
            {
                Id         = id,
                WavPath    = wavPath,
                Conditions = conds,
            };
            list.Add(entry);
            _idToPath[id] = wavPath;
        }

        // ── アクセサ ──────────────────────────────────────────────────────────

        /// <summary>
        /// (chaFolder, mode) の [state -> List<VoiceEntry>] を返す。
        /// 存在しなければ null。
        /// </summary>
        public static Dictionary<int, List<VoiceEntry>> GetEntriesByState(
            string chaFolder, int mode)
        {
            if (!_table.TryGetValue(chaFolder.ToLower(), out var chaTable)) return null;
            if (!chaTable.TryGetValue(mode, out var stateTable)) return null;
            return stateTable;
        }

        /// <summary>
        /// (chaFolder, mode) の全 VoiceEntry（全 state 合算）を返す。
        /// 存在しなければ null。
        /// </summary>
        public static List<VoiceEntry> GetAllEntries(string chaFolder, int mode)
        {
            var stateTable = GetEntriesByState(chaFolder, mode);
            if (stateTable == null) return null;

            var all = new List<VoiceEntry>();
            foreach (var list in stateTable.Values)
                all.AddRange(list);
            return all;
        }

        public static bool IsCustomId(int id) => _idToPath.ContainsKey(id);
    }
}
