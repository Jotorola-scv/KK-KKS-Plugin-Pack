# Tongue Clip Fix

Part of the [KK/KKS Plugin Pack](../README.md). **Optional:** only needed if the tongue pokes through the lower lip or chin while the mouth changes shape, or in MMD motions, KKPE or Timeline expressions.

![Tongue Clip Fix before and after: without the limit the tongue shows below the lower lip when two mouth shapes are added together, with it the tongue stays inside the mouth](../docs/TongueClipFix-before-after.png)

A BepInEx fix for **Koikatsu (KK)** and **Koikatsu Sunshine (KKS)**. It reads the tongue shapes of the head that is loaded, so it is not tied to particular head mods.

## The problem

- **Added mouth shapes.** The game's own mouth shapes always add up to 100%. MMDD (VNGE's MMD player), KKPE and Timeline add them on top of each other instead, for example 100% あ plus 53% え. The tongue then moves by both shapes at once and goes through the lower lip.
- **Sticking the tongue out.** The game and MMDD (ぺろっ) blend the face and the tongue at the same speed. On many head mods the tongue gets past the lips before the mouth has opened.

## The fix

Every frame, after the game, KKPE, MMDD and Timeline have set the shapes:

- The tongue's ordinary shapes are scaled down so they add up to 100% at most, less whatever a tongue-out shape already uses. The face and teeth are not changed by this.
- While a tongue-out shape is only partly on, the mouth opens first and the tongue comes out last. On the way back the tongue goes in before the mouth closes.
- The game's own change into or out of a tongue-out mouth takes 0.3 seconds instead of 0.15, so the movement can be seen.

Tongue-out shapes are found by measuring how far each shape moves the tongue forward on the loaded head. If the mesh cannot be read, mouth patterns 20 and 24 are used. It writes nothing to cards or scenes.

![A minih-style head going from the default mouth to tongue out, in ten steps: without the plugin the tongue cuts through the lip at 70 to 80 percent, with it the mouth opens first](../docs/tongue-clip-fix/tongue-out-steps.png)

*Offline render of the head mesh, front and side. Top: without the plugin. Bottom: with it.*

## Settings

*Plugin settings > Tongue Clip Fix*

| Setting | Default | What it does |
|---|---|---|
| Enabled | on | Turns the whole plugin on or off. |
| Transition time | 0.3 | Seconds the game's own change into or out of a tongue-out mouth takes. |
| Mouth lead | 0.5 | Point in the movement at which the mouth is already fully in the tongue-out shape. |
| Tongue start | 0.45 | Point in the movement at which the tongue starts to come out. |
| Extra mouth open | 0.6 | How far the mouth is held open while the tongue passes the lips. 0 turns it off. |
| Extra open pattern | 26 | Mouth pattern used for that extra opening (26 is the large あ). |
| Limit stacked tongue shapes | on | Limits the tongue when several mouth shapes are added together. |
| Tongue stack limit | 1 | Largest total of the tongue's shapes. 1 is one full shape. |

## Installation

Put `KK_TongueClipFix.dll` (Koikatsu / Koikatsu Party) or `KKS_TongueClipFix.dll` (Koikatsu Sunshine) into `BepInEx/plugins`. Downloads are on the [Releases](https://github.com/Jotorola-scv/KK-KKS-Plugin-Pack/releases) page. Requires BepInEx 5. Delete the dll to uninstall.

## Limitations

- A still pose with the tongue half out (for example 50% in KKPE) is changed too: the mouth opens and the tongue comes out less. Turn *Enabled* off for such a pose.
- A head whose tongue already clips with one full mouth shape is not repaired.

## Testing

- **KKS CharaStudio:** checked on an MMDD motion at the frame in the image, with ぺろっ at 70% and 100%, and with stacked KKPE shapes on a second character.
- **KK:** compiles from the same source, **not tested in game yet**. Feedback is welcome.
- Not checked in the maker and main game.
- **Offline, on one exported KKS head:** of 1028 sampled frames of an MMD motion, 5 clipped without the stack limit and none with it. Of 84 vowel pairs, 43 clipped without it and none with it.

## Credits

- **Code:** written by **Claude**, Anthropic's AI assistant. **Problem report, direction and in-game testing:** [Jotorola-scv](https://github.com/Jotorola-scv).
- Works alongside KKPE by Joan6694 and VNGE's MMDD. It is not affiliated with those projects.
- License: MIT

---

## 中文說明

**選用**：嘴型切換、MMD 動作、KKPE 或 Timeline 的表情裡，舌頭會從下唇或下巴穿出來時才需要。適用於 KK 和 KKS，直接讀取目前頭模的舌頭形狀，不限定特定頭模。

**問題：**

- **嘴型相加：** 遊戲本身的嘴型總和永遠是 100%。MMDD（VNGE 的 MMD 播放器）、KKPE 和 Timeline 則是直接相加，例如 あ 100% 加 え 53%。舌頭同時做兩份位移，就會穿出下唇。
- **伸舌頭：** 遊戲和 MMDD 的 ぺろっ 讓臉和舌頭用同樣的速度變化。很多模組頭的嘴還沒張開，舌頭就已經伸到嘴唇外。

**修正：** 每一幀在遊戲、KKPE、MMDD 和 Timeline 設定完形狀後：

- 把舌頭的一般形狀等比例縮小，總和不超過 100%，並扣掉伸舌形狀已佔的份量。臉和牙齒不會因此改變。
- 伸舌形狀只開到一半時，嘴先張開，舌頭最後才伸出。收回時舌頭先進去，嘴才合上。
- 遊戲本身切換進出伸舌嘴型的時間，從 0.15 秒改成 0.3 秒，動作才看得清楚。

伸舌形狀是從目前載入的頭模量出來的，讀不到網格時改用 20 和 24 號嘴型。不會寫入角色卡或場景。

**設定**（插件設定 > Tongue Clip Fix）：*Enabled* 開關；*Transition time*（預設 0.3 秒）；*Mouth lead*（嘴在哪個進度前完全張開）；*Tongue start*（舌頭從哪個進度開始伸出）；*Extra mouth open*（舌頭通過時嘴額外張開多少，0 為關閉）；*Extra open pattern*（額外張開用的嘴型，預設 26）；*Limit stacked tongue shapes*（限制嘴型相加時的舌頭）；*Tongue stack limit*（預設 1，等於一個完整形狀）。

**安裝：** 把 `KK_TongueClipFix.dll`（戀活）或 `KKS_TongueClipFix.dll`（戀活 Sunshine）放進 `BepInEx/plugins`。下載在 [Releases](https://github.com/Jotorola-scv/KK-KKS-Plugin-Pack/releases)。需要 BepInEx 5。刪除 dll 即可解除安裝。

**限制：** 用 KKPE 固定在半伸舌（例如 50%）的靜態姿勢也會被改變，這種情況請關閉 *Enabled*。單一嘴型開到 100% 就會穿的頭修不好。

**測試：** 已在 KKS CharaStudio 確認對比圖的 MMDD 影格、ぺろっ 70% 和 100%，以及另一個角色的 KKPE 嘴型相加。**KK 版尚未在遊戲內測試**，歡迎回報。創角和本篇尚未確認。離線用一顆匯出的 KKS 頭模計算：一段 MMD 動作抽樣 1028 格，沒有限制時 5 格穿模，有限制時 0 格；84 組母音組合從 43 組穿模降到 0 組。

---

## 日本語の概要

**任意**：口の形の切り替え、MMD モーション、KKPE、Timeline の表情で、舌が下唇やあごを突き抜ける場合だけ必要です（KK / KKS）。MMDD・KKPE・Timeline は口のシェイプをそのまま足し合わせるため、舌が動きすぎることがあります。このプラグインは舌のシェイプの合計を 100% までに抑えます。舌を出すときは先に口を開き、舌を最後に出します。カードやシーンには何も保存しません。`KK_TongueClipFix.dll` または `KKS_TongueClipFix.dll` を `BepInEx/plugins` に入れてください（[Releases](https://github.com/Jotorola-scv/KK-KKS-Plugin-Pack/releases)）。KKS の CharaStudio で確認済み、KK はゲーム内未確認です。
