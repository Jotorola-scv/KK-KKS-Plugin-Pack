# Eyelid Stack Fix

Part of the [KK/KKS Plugin Pack](../README.md). **Optional:** only needed if eyelids close too far, or skin shows through the eyeline, in MMD motions, KKPE or Timeline expressions.

![Eyelid Stack Fix before and after: without the plugin a wink pushes the upper lid below the lower lashes and skin cuts into the eyeline, with it the eye closes cleanly](../docs/EyelidStackFix-before-after.png)

A BepInEx fix for **Koikatsu (KK)** and **Koikatsu Sunshine (KKS)**. It works on the face mesh itself, so it is not tied to particular head mods.

## The problem

The game's own eye shapes always add up to 100%. MMDD (VNGE's MMD player), KKPE and Timeline add shapes on top of each other instead, for example a 100% wink, plus what is left of a blink, plus 66% of an angry eye. Two things go wrong:

- **The eye closes past 100%.** The upper lid passes the lower one, the eyeline sinks behind the cheek and the lower lashes end up on the upper lid.
- **Skin shows through the eyeline.** The eyeline is a separate mesh just in front of the skin, and it is only made to stay in front for one shape at a time. Mixed shapes can let small patches of skin through, even when the eye is not closed too far.

## The fix

- Every frame, after the game, KKPE, MMDD and Timeline have set the shapes, the plugin adds up how far they close each eye. Only when an eye would close by more than 100% does it scale the closing shapes back to exactly closed. How far a shape closes the eye is measured on the loaded head. If the eyelids cannot be found, the shape names are used instead.
- While several eye shapes are mixed, the eyeline is moved forward by 0.6 mm. This uses an extra shape, `jotorola_eyeline_push`, on a copy of the eyeline mesh. The existing shapes keep their numbers.
- Shapes for closing both eyes have priority over a wink, so the expression on the other eye stays.
- A single shape at up to 100% is never scaled back.

It writes nothing to cards or scenes.

## Settings

*Plugin settings > Eyelid Stack Fix*

| Setting | Default | What it does |
|---|---|---|
| Enabled | on | Turns the whole plugin on or off. |
| Max closure | 1 | How far stacked shapes may close an eye. Try about 0.95 if the lids still clip a little. |
| Forward push | 0.6 | Millimetres the eyeline moves forward while shapes are mixed. 0 turns it off. |
| Always push | off | Also pushes the eyeline for a single shape, for heads that clip even then. |

## Installation

Put `KK_EyelidStackFix.dll` (Koikatsu / Koikatsu Party) or `KKS_EyelidStackFix.dll` (Koikatsu Sunshine) into `BepInEx/plugins`. Downloads are on the [Releases](https://github.com/Jotorola-scv/KK-KKS-Plugin-Pack/releases) page. Requires BepInEx 5. Delete the dll to uninstall.

## Limitations

- A head that already clips with one wink or blink alone is not repaired by the closure limit. *Always push* may help.
- A full blink plus a strong angry eye can show a very thin line under the eyeline in close-ups, because of the forward push. Set *Forward push* to 0 if it bothers you.
- Mouth and eyebrows are not touched.

## Testing

- **KKS CharaStudio:** both fixes checked with 1.1.0 on an MMDD motion at the frames in the image. 1.1.1 checked with stacked KKPE shapes (wink, blink and angry eye) on the same head mod.
- **KK CharaStudio:** 1.1.1 checked on one head with stacked KKPE shapes (wink, blink and angry eye), with the plugin on and off.
- Not checked during continuous playback, or in the maker and main game.
- **Offline, on KKS head meshes:** in a sample of 79 heads, a wink plus a blink left 22.3% of the eyeline covered by skin without the plugin and 9.4% with it, the same as a blink alone on those heads. A few heads (up to 4 of 79) got slightly worse with a smile plus a blink. These numbers are for the closure limit only, without the forward push.

## Credits

- **Code:** written by **Claude**, Anthropic's AI assistant. **Problem report, direction and in-game testing:** [Jotorola-scv](https://github.com/Jotorola-scv).
- Works alongside KKPE by Joan6694 and VNGE's MMDD. It is not affiliated with those projects.
- License: MIT

---

## 中文說明

**選用**：在 MMD 動作、KKPE 或 Timeline 的表情裡，眼皮壓得太低或皮膚穿出眼線時才需要。適用於 KK 和 KKS，直接處理臉部網格，不限定特定頭模。

**問題：** 遊戲本身的眼部形狀總和永遠是 100%。MMDD（VNGE 的 MMD 播放器）、KKPE 和 Timeline 則是直接相加，例如 wink 100%、眨眼殘值，再加上怒眼 66%。結果有兩種：

- **眼睛閉超過 100%：** 上眼皮越過下眼皮，眼線沉到臉頰後面，下睫毛跑到上眼皮。
- **皮膚穿出眼線：** 眼線是貼在皮膚前面的另一層網格，只保證單一形狀時在前面。混合多個形狀時，即使沒有閉過頭，皮膚也可能局部鑽出來。

**修正：**

- 每一幀在遊戲、KKPE、MMDD 和 Timeline 設定完形狀後，分別加總兩眼的閉合量。只有超過 100% 時才縮小，讓眼睛剛好閉上。閉合量從目前載入的頭模量出來，找不到眼皮時改用形狀名稱判斷。
- 混合多個眼部形狀時，把眼線往前推 0.6 mm。做法是在眼線網格的複本加一個 `jotorola_eyeline_push` 形狀，原有形狀的編號不變。
- 閉雙眼的形狀優先於 wink，所以另一隻眼的表情會保留。
- 單一形狀在 100% 以內時不會被縮小。

不會寫入角色卡或場景。

**設定**（插件設定 > Eyelid Stack Fix）：*Enabled* 開關；*Max closure*（預設 1，眼皮還有一點穿插時可試 0.95）；*Forward push*（預設 0.6 mm，0 為關閉）；*Always push*（單一形狀也推，給單獨使用就會穿的頭模）。

**安裝：** 把 `KK_EyelidStackFix.dll`（戀活）或 `KKS_EyelidStackFix.dll`（戀活 Sunshine）放進 `BepInEx/plugins`。下載在 [Releases](https://github.com/Jotorola-scv/KK-KKS-Plugin-Pack/releases)。需要 BepInEx 5。刪除 dll 即可解除安裝。

**限制：** 單獨 wink 或眨眼就會穿模的頭，閉合上限修不好，可以試試 *Always push*。完全閉眼再疊強烈的怒眼時，眼線前推可能在特寫露出很細的一條線，在意的話把 *Forward push* 設為 0。不處理嘴巴和眉毛。

**測試：** KKS CharaStudio 已用 1.1.0 在 MMDD 動作的對比圖影格確認兩個修正都有效，1.1.1 也在同一個頭模上用疊加的 KKPE wink、眨眼和怒眼確認。KK CharaStudio 已用 1.1.1 在一顆頭上疊加 KKPE 的 wink、眨眼和怒眼，開關插件對照確認。連續播放、創角和本篇尚未確認。離線抽測 79 顆 KKS 頭模：wink 加眨眼時，眼線被皮膚蓋住的比例從 22.3% 降到 9.4%，和這些頭單獨眨眼時相同；笑眼加眨眼時，最多有 4 顆略微變差。這些數字只計算閉合上限，不含眼線前推。

---

## 日本語の概要

**任意**：MMD モーション、KKPE、Timeline の表情で、まぶたが閉じすぎたり、肌がアイラインを突き抜けたりする場合だけ必要です（KK / KKS）。MMDD・KKPE・Timeline は目のシェイプをそのまま足し合わせるため、合計が 100% を超えることがあります。このプラグインは両目の閉じ具合を毎フレーム合計し、100% を超えた分だけ縮小します。複数のシェイプが混ざっている間は、アイラインを 0.6 mm 前に出します。カードやシーンには何も保存しません。`KK_EyelidStackFix.dll` または `KKS_EyelidStackFix.dll` を `BepInEx/plugins` に入れてください（[Releases](https://github.com/Jotorola-scv/KK-KKS-Plugin-Pack/releases)）。KKS と KK の CharaStudio で確認済みです。
