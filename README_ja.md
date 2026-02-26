# HVoiceAdder

コイカツサンシャインのHシーンに、カスタムWAVファイルをキャラクター・モード・興奮度別で追加する BepInEx プラグイン。

## 必要環境

- コイカツサンシャイン
- BepInEx 5.x

## インストール

1. `HVoiceAdder.dll` を `BepInEx/plugins/HVoiceAdder/` に入れる
2. ゲームを一度起動すると `voice/` フォルダ構造が自動生成される

## カスタムボイスの追加

以下の場所にWAVファイルを配置する：

```
BepInEx/plugins/HVoiceAdder/voice/
└── c{XX}/          ← キャラクターフォルダ（例: c13, c24）
    └── {mode}/     ← シーンモード（下記参照）
        └── {state}/  ← 興奮度 0〜3
            └── *.wav
```

### モード一覧

| フォルダ名 | 説明 |
|-----------|------|
| `aibu_start` | 愛撫開始 |
| `aibu` | 愛撫 |
| `houshi` | 奉仕（手コキ/フェラ） |
| `sonyu` | 挿入 |
| `masturbation` | オナニー |
| `peeping` | 覗き |
| `lesbian` | レズビアン |
| `houshi_3p` | 奉仕（3P） |
| `sonyu_3p` | 挿入（3P） |

### 興奮度（state）

| フォルダ名 | 説明 |
|-----------|------|
| `0` | 控えめ |
| `1` | 通常 |
| `2` | 興奮 |
| `3` | 絶頂 |

### 条件サブフォルダ（任意）

特定の条件下でのみ再生したい場合、stateフォルダの中にさらにサブフォルダを作る：

| フォルダ名 | 条件 |
|-----------|------|
| `first_insert` | 初挿入（股間・アナル両方初） |
| `virgin` | 股間処女かつ未挿入 |
| `anal_virgin` | アナル処女かつ未挿入 |
| `insert_ok` | 挿入OK状態 |
| `before_org` | 股間絶頂0回 |
| `before_anal_org` | アナル絶頂0回 |
| `after_org` | 股間絶頂1回以上 |
| `after_anal_org` | アナル絶頂1回以上 |
| `kokan` | 股間挿入中 |
| `no_condom` | コンドームなし |
| `anal` | アナル挿入中 |
| `girlfriend` | 彼女フラグ |

stateフォルダ直下（サブフォルダなし）に置いたWAVは条件なしで再生される。

### 対応WAVフォーマット

- 16-bit PCM
- 8-bit PCM
- 32-bit IEEE float

## 設定

初回起動時にプラグインフォルダへ `Settings.json` が自動生成される。

| キー | 値 | 説明 |
|-----|-----|------|
| `Mode` | `mix` / `replace` | `mix`: 既存ボイスプールにカスタムWAVを追加。`replace`: カスタムWAVのみ再生。 |

モードはゲーム内UIからも切り替え可能。

## UI

**F10** でオーバーレイウィンドウを開く。

- プラグインの有効/無効切替
- mix / replace モード切替
- スロット情報・WAV件数の確認
- voiceフォルダの再スキャン
- 最近の再生ログ

## ソースからのビルド

```bash
dotnet build HVoiceAdder.csproj -c Release
```

`KoikatsuSunshine_Data/Managed/` および `BepInEx/core/` の参照DLLが必要。詳細は `HVoiceAdder.csproj` を参照。
