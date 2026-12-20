**Optional fix.** When a character switches to a special eye such as はぅ (> <), the game also cleans up all unused resources, which can freeze a large scene for about a second. This plugin skips that one cleanup. In one large KKS CharaStudio scene, the frame after the switch went from about 990 ms to 24 ms. In a KK CharaStudio scene with one character it went from about 880 ms to 8 ms, with the memory option of IllusionFixes turned off.

Not checked in the maker and main game. [README](https://github.com/Jotorola-scv/KK-KKS-Plugin-Pack/tree/main/SpecialEyeHitchFix)

**Download:** `KK_SpecialEyeHitchFix.dll` (Koikatsu / Koikatsu Party) or `KKS_SpecialEyeHitchFix.dll` (Koikatsu Sunshine). Put it into `BepInEx/plugins`.

---

**選用修正。** 角色切換到 はぅ（> <）等特殊眼型時，遊戲會順便清理所有未使用的資源，大型場景可能卡住約 1 秒。插件只略過這一次清理。在一個大型 KKS CharaStudio 場景，切換後那一幀從約 990 ms 降到 24 ms。在只有一個角色的 KK CharaStudio 場景，從約 880 ms 降到 8 ms，測試時關閉了 IllusionFixes 的記憶體選項。

創角和本篇尚未確認。[說明](https://github.com/Jotorola-scv/KK-KKS-Plugin-Pack/tree/main/SpecialEyeHitchFix#中文說明)

**下載：** `KK_SpecialEyeHitchFix.dll`（戀活）或 `KKS_SpecialEyeHitchFix.dll`（戀活 Sunshine），放進 `BepInEx/plugins`。
