# Special Eye Hitch Fix

Part of the [KK/KKS Plugin Pack](../README.md). **Optional:** only needed if the game freezes for a moment when a character switches to a special eye such as はぅ (> <) or なごみ.

![Special Eye Hitch Fix before and after: the frame after switching to a special eye took about 990 ms without the plugin and 24 ms with it](../docs/SpecialEyeHitchFix-before-after.png)

A small BepInEx fix for **Koikatsu (KK)** and **Koikatsu Sunshine (KKS)**.

## The problem

When a character switches to one of the special eyes, the game also runs a full cleanup of unused resources (`Resources.UnloadUnusedAssets`). The cleanup goes through everything that is loaded, so in a large Studio scene it can freeze the game for about a second. In an MMDD motion this happens each time the special eye comes in, and also when you drag to that frame by hand.

## The fix

The plugin skips that one cleanup call, in `ChaControl.ChangeGagEyesMaterial`. All other cleanups, such as when loading scenes or changing outfits, run as before. In the test scene, 40 switches added one texture to memory, so skipping it does not pile up special eye textures.

- It writes nothing to cards or scenes.
- *Plugin settings > Special Eye Hitch Fix > Enabled* turns it off.

## Installation

Put `KK_SpecialEyeHitchFix.dll` (Koikatsu / Koikatsu Party) or `KKS_SpecialEyeHitchFix.dll` (Koikatsu Sunshine) into `BepInEx/plugins`. Downloads are on the [Releases](https://github.com/Jotorola-scv/KK-KKS-Plugin-Pack/releases) page. Requires BepInEx 5. Delete the dll to uninstall.

## Testing

- **KKS CharaStudio:** measured in one large scene by moving an MMDD motion to a はぅ frame, twice with and twice without the fix. The next frame took 989.8 and 994.4 ms before, 24.3 and 24.2 ms after. Other frames took about 26 to 29 ms. The length of the freeze depends on the scene.
- **KK CharaStudio:** measured in a scene with one character, by switching to はぅ twice with and twice without the fix. The next frame took 900.5 and 865.7 ms before, 9.2 and 6.4 ms after. The memory option of IllusionFixes described below was turned off for this test.
- Not checked in the maker and main game.

If you use IllusionFixes, its *Resource Unload Optimizations* can already skip this cleanup while enough memory is free. The freeze appears when it lets the cleanup through, for example when less than about 30% of the virtual memory (RAM plus page file) is free.

## Credits

- **Code:** written by **Claude**, Anthropic's AI assistant. **Problem report and direction:** [Jotorola-scv](https://github.com/Jotorola-scv).
- License: MIT

---

## 中文說明

**選用**：角色切換到 はぅ（> <）、なごみ 等特殊眼型時，遊戲會卡一下才需要。適用於 KK 和 KKS。

**問題：** 切換到特殊眼型時，遊戲會順便清理一次未使用的資源（`Resources.UnloadUnusedAssets`），把所有已載入的東西掃過一遍，大型 Studio 場景可能因此卡住約 1 秒。在 MMDD 動作裡，每次接入特殊眼型都會發生，手動拖到該幀也一樣。

**修正：** 插件只略過 `ChaControl.ChangeGagEyesMaterial` 裡的這一次清理。載入場景、換裝等其他清理照舊。在測試場景切換 40 次，貼圖只多了 1 張，特殊眼的貼圖不會一直累積。

- 不會寫入角色卡或場景。
- 可以在插件設定的 *Special Eye Hitch Fix > Enabled* 關閉。

**安裝：** 把 `KK_SpecialEyeHitchFix.dll`（戀活）或 `KKS_SpecialEyeHitchFix.dll`（戀活 Sunshine）放進 `BepInEx/plugins`。下載在 [Releases](https://github.com/Jotorola-scv/KK-KKS-Plugin-Pack/releases)。需要 BepInEx 5。刪除 dll 即可解除安裝。

**測試：** 在 KKS CharaStudio 的一個大型場景，把 MMDD 動作跳到 はぅ 的影格，修正前後各測兩次。下一幀的時間從 989.8 和 994.4 ms 降到 24.3 和 24.2 ms，其他影格約 26 到 29 ms。卡頓長度會隨場景而不同。在 KK CharaStudio 只有一個角色的場景，修正前後各切換兩次，下一幀從 900.5 和 865.7 ms 降到 9.2 和 6.4 ms，測試時關閉了下面提到的 IllusionFixes 記憶體選項。創角和本篇尚未確認。

如果有裝 IllusionFixes，它的 *Resource Unload Optimizations* 在記憶體充足時本來就會略過這類清理。當它放行時才會卡，例如虛擬記憶體（實體記憶體加分頁檔）剩餘不到約 30%。

---

## 日本語の概要

**任意**：はぅ（> <）やなごみなどの特殊な目に切り替わる瞬間にゲームが固まる場合だけ必要です（KK / KKS）。ゲームは特殊な目に切り替えるたびに未使用リソースの解放処理を行い、大きなスタジオシーンでは約 1 秒止まることがあります。このプラグインはその 1 回の処理だけを省きます。シーン読み込みや着替えのときの解放処理はそのままです。`KK_SpecialEyeHitchFix.dll` または `KKS_SpecialEyeHitchFix.dll` を `BepInEx/plugins` に入れてください（[Releases](https://github.com/Jotorola-scv/KK-KKS-Plugin-Pack/releases)）。CharaStudio で切り替え直後のフレームを計測したところ、KKS では約 990 ms から 24 ms、KK では約 880 ms から 8 ms になりました。
