# DadGamerMode (SPT 5.0)

This is an updated community port of **SPT Dad Gamer Mode** for **Single Player Tarkov (SPT) 5.0** (Escape from Tarkov `1.3.5.1` / build `48982`, Unity 6 IL2CPP, BepInEx 6 / BepInXDX, .NET 10).

> **Credits & Ownership Notice**  
> All original code and the original idea are the property of **[dvize](https://github.com/dvize/DadGamerMode)**.  
> This fork and update exist solely to keep the mod working on SPT 5.0.

---

## Features (Configuration Manager)

Open the BepInEx Configuration Manager in-game (**F12** by default) and look for **RDPrint-DadGamerMode 5.0.16** to configure:

- **1. Health & Damage**
  - **Godmode**: Invincible to all damage except fall damage.
  - **No Falling Damage**: Removes fall damage and prevents fall fractures/stuns (leaves EFT's weight-based safe fall height untouched when disabled).
  - **Keep 1 Health** (`Protected Body Parts`: `All` / `Head And Thorax`): Prevents selected body parts from dropping below 1 HP.
  - **Ignore Headshot Damage**: Negates incoming headshot damage.
  - **Custom Headshot Damage** / **Headshot Damage Taken %** / **All-Body Damage Taken %**: Scale incoming damage percentages independently.
  - **No Equipment Durability Loss**: Prevents equipped armor, ballistic plates, helmets, and visors from taking durability damage when hit.
  - **Faster Med & Surgery** (`Med & Surgery Speed`: `2x Faster`, `5x Faster`, `10x Faster`, `Instant`): Speeds up medkits, bandages, splints, stims, and CMS/Surv12 surgery kits.
  - **Faster Eating & Drinking**: Speeds up food and drink animations and consumption (5x faster).
  - **Health Pool Mode** (`Health Pool Headshot Damage %`: `100%–500%`): Prevents instant death when Head or Thorax hits `0 HP`; overflow damage spreads across remaining limbs until all body parts reach `0 HP`, with optional headshot multiplier scaling.
- **2. COD Regen**
  - **Enable COD Mode**: Automatically regenerates body part HP over time after avoiding damage for **Heal Delay (Seconds)**.
  - **Keep Bleeds & Fractures**: Toggle whether bleeding and fractures still apply while COD Mode is active.
  - **Auto-Heal Bleeds**: Automatically cures light and heavy bleeding when COD Mode heals.
  - **Auto-Heal Broken Limbs**: Automatically cures fractures and restores blacked limbs when COD Mode heals.
  - **Stamina regen rate** (`1x (Normal)`, `x2`, `x5`, `x10`): Multiplies stamina, hands stamina, and oxygen regeneration rate.
  - **Second Chance Mode** (`Second Chance Restore`: `1 HP` / `50% HP` / `100% HP`, `Second Chance Clear Debuffs`, `Second Chance Notification`): Saves you once per raid from a lethal hit (gunshots, grenades, claymores, mines, or first sniper hit) by restoring Head/Thorax HP and granting 1.5s grace protection (resets each raid).
- **3. Gunplay**
  - **Infinite Ammo**: Currently loaded ammo does not diminish when firing (supports magazines, chambers, revolvers, break-actions, and underbarrel launchers).
  - **Auto Reload Magazines**: Automatically refills magazines returned to your rig, pockets, or bag during a reload even with no loose ammo (skips quick-reload drops).
  - **Unlimited Grenades**: Replenishes thrown frag, flashbang, smoke, and impact grenades back to your rig/pockets and keeps hotbar binds (excludes tripwires).
  - **No Weapon Jams / Malfunctions**: Disables weapon misfires, failures to feed/eject, and overheat malfunctions.
  - **Weapon Recoil Reduction %** (`0%–100%`): Reduces weapon recoil kick (`0%` = normal, `100%` = zero recoil).
  - **No Weapon Durability Loss**: Keeps weapons at full durability and prevents overheat wear.
  - **Custom Mag Load/Unload Speed** (`Reload Time Multiplier`, `Unload Time Multiplier`): Adjust magazine load/unload time multipliers.
- **4. Combat & AI**
  - **Damage ignores enemy armour**: All shots and explosions from you ignore enemy armor, helmets, face shields, and ballistic plates, dealing full flesh damage without damaging enemy armor durability.
  - **Enemy Damage Multiplier**: Scale damage dealt to enemies.
  - **Enemy Stormtrooper Aim** & **Enemy Aim Accuracy** (`25%`, `50%`, `75%`, `100%`): Reduces aim accuracy for all AI enemies including raid bosses, changeable live mid-raid.
- **5. Movement & Survival**
  - **Player Movement Speed** (`Movement Speed Multiplier`: `2x`, `3x`, `4x`, `5x`): Multiplies horizontal walking and sprinting speed live mid-raid.
  - **Infinite Stamina / Energy / Hydration**: Prevents stamina, oxygen, energy, and hydration drain.
  - **Item Weight %**: Scale total carried equipment weight (set before entering raid).
  - **No Concussion / Blur / Tunnel Vision**: Disables grenade concussion, ear-ringing, flashbang stun, screen blur, and tunnel vision effects.
  - **No Armor / Rig Speed & Turn Penalties**: Removes movement speed and mouse sensitivity penalties from armor, rigs, and backpacks.
- **6. Looting Tweaks**
  - **Faster Loot Search** & **Loot Search Speed** (`Instant`, `2x Faster`, `5x Faster`, `10x Faster`): Speeds up or makes instant searching containers, rigs, pockets, and backpacks, changeable live mid-raid.
  - **Faster Container / Key Speed** & **Container / Key Speed** (`2x Faster`, `5x Faster`, `Instant`): Speeds up opening containers and unlocking/opening doors.
  - **Unlimited Key & Keycard Uses**: Prevents keys and door keycards from losing uses or being discarded when unlocking.
- **7. Hideout**
  - **Instant Production / Instant Construction**: Instantly completes hideout item crafting (excluding Bitcoin farm/fuel) and hideout area construction/upgrades.
- **8. Raid Timer**
  - **Freeze Raid Timer**: Completely stops the raid countdown timer (takes precedence over Slow Raid Timer).
  - **Slow Raid Timer** & **Raid Timer Speed** (`2x Slower`, `3x Slower`, `4x Slower`, `5x Slower`): Slows down the raid countdown timer cleanly on the fly.
- **9. Pause**
  - **Enable Pause**: Enables full in-raid pausing.
  - **Auto-Pause on Alt-Tab**: Automatically pauses the raid when the game loses window focus (e.g., Alt-Tab).
  - **Pause Hotkey** (default: **`End`**): Selectable hotkey to freeze/unfreeze the entire game during a raid (disabled in Hideout). Freezes simulation, AI, physics, health/effect ticks, player input, and game audio, and pauses the raid countdown timer and time-of-day until resumed.
  - **Mute Audio When Paused**: Mutes all game audio while paused.
  - **Show Pause Banner**: Displays a centered `PAUSED` banner with elapsed pause time and the resume hotkey (configurable **Pause Banner Position**: `Top`, `Center`, `Bottom`).
- **10. Extract**
  - **Use any extraction point**: Allows extracting solo from any active PMC, Scav, or Co-op extraction point regardless of spawn side or faction.
- **11. Misc**
  - **Unlock maps** (`All Maps` or individual maps + **Apply Map Unlock** button): Clears `Route Unknown` and unlocks the selected map(s) immediately, persisting across raids and restarts.
  - **Unlock any door**: Unlock any key-locked or keycard door, card reader, trunk, or locked container without needing the key or keycard in your inventory (excludes non-key power/map-edge doors).
  - **Predator Mode** (`Vision Cycle Hotkey`, default **`H`**, plus `Show Vision Mode Name Popup`): Cycles full-screen thermal and night vision views (`Normal → White Hot → Black Hot → Fusion → Rainbow → Green NVG → White-Phosphor NVG`) without needing goggles, and resets to Normal on raid exit.
  - **Odd Job Mode** (`20%–50%` height slider) & **Tiny Enemies** (`20%–50%` height slider): Proportionally shrinks your player (plus gear/weapons, with speed compensation) or enemies.
  - **Big Head Mode (Enemies Only)** (`2x`, `3x`, `5x`): Enlarges enemy heads, helmets, and head hitboxes without affecting the player.
  - **Launch Mode (Super Ragdoll)** (`2x–20x`), **Turbo Fire Rate** (`2x`, `3x`, `5x`, `10x`), and **Moon Jump** (`2x–5x`).
  - **Paintball Mode**: All gunfire and explosive grenade blasts/shrapnel leave multi-colored, surface-clipped paint splatters (with wall drips, enemy armor/limb splats, and stretched paint droplets).
  - **Confetti Headshots** (with **Party Horn Ignores Occlusion**): Any headshot kill bursts upward into fluttering confetti and plays a 3D party horn heard up to 200m away.
  - **Kicked in the Nuts Mode**: Pitch-shifts all AI dialogue across Scavs, PMCs, Raiders, Rogues, and Bosses.

---

## Installation

1. Download `DadGamerMode-v5.0.16.zip` from the [Releases](https://github.com/RDPrint/DadGamerMode_SPT_5.0/releases) page.
2. Extract the archive into your SPT root directory (e.g., `D:\SPT\`) so that the plugin files are placed at:
   `BepInEx\plugins\RDPrint.DadGamerMode\RDPrint.DadGamerMode.dll`
3. Launch the game and open the Configuration Manager (**F12** by default) to configure **RDPrint-DadGamerMode 5.0.16**.

---

## Changelog

### v5.0.16 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **Health Pool Mode (`1. Health & Damage`)**: Added **Health Pool Mode** and **Health Pool Headshot Damage %** (`100%–500%`). Prevents instant death when Head or Thorax reaches `0 HP`; overflow damage spreads across your remaining limbs and you only die once all body parts reach `0 HP`.

### v5.0.15 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **Predator Mode Fix (`11. Misc`)**: Fixed **Predator Mode** thermal and night vision presets failing to activate in SPT 5.0 since `v5.0.12` (caused by an incorrect `UnityEngine.Object` cast check on EFT's `ThermalVisionController` / `NightVisionController`).
- **Menu & Misc Updates**: Moved **No Falling Damage** directly under **Godmode** in **1. Health & Damage** (existing `.cfg` settings carry over automatically), and added a `10x` option to **Fire Rate Multiplier** under **Turbo Fire Rate** (`11. Misc`).
- **Unofficial FIKA Joining-Client / Headless Support**: Updated raid detection so client-side raid components initialize on FIKA joining clients (`ClientNetworkGameWorld`) while keeping **Pause** solo/host-only (see release notes for which features work vs. remain host/SPT-solo only).

### v5.0.14 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **Unlock Maps (`11. Misc`)**: Added an **Unlock maps** dropdown (`All Maps` or individual maps) and **Apply Map Unlock** button to clear `Route Unknown` and unlock maps immediately, persisting across raids and game restarts.
- **Confetti Headshots Party Horn Fix (`11. Misc`)**: Fixed the spatial party horn sound not playing in SPT 5.0 by initializing `BetterAudio.PlayAtPoint` from `PlayOptions.Default` with a 3D `AudioSource` fallback.
- **Paintball Glass Fix (`11. Misc`)**: Fixed shooting glass leaving paint splat decals floating in mid-air after the glass shatters; glass impacts now burst into colored paint droplets while letting the glass break normally.
- **Extract Mid-Raid Toggle Fix (`10. Extract`)**: Fixed toggling **Use any extraction point** mid-raid throwing a duplicate dictionary key error in `ExtractionTimersPanel.SetTime` instead of refreshing the extract list cleanly.

### v5.0.13 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **Faster Med & Surgery Movement Lock Fix (`1. Health & Damage`)**: Fixed CMS/Surv12 surgery kits and leg splints keeping you locked in place for the normal unscaled duration in the background after the sped-up animation finished, and ensured early cancellation does not consume a charge prematurely. Also synchronized active start/work state timers and per-second heal/energy/hydration rates across medkits, bandages, stimulators, and **Faster Eating & Drinking**.

### v5.0.12 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **Mod Compatibility & Stability**:
  - Improved compatibility with third-party ballistics, armor, metabolism, audio, and health/HUD mods across **Damage ignores enemy armour**, **COD Regen**, **Second Chance Mode**, **Infinite Energy / Hydration**, **Kicked in the Nuts Mode**, and the **F12** settings menu.
  - **Instant Construction** in the Hideout now completes directly on the main game thread for cleaner stability.
- **Paintball, Visual & QoL Fixes**:
  - **Paintball Mode & Confetti Headshots** now load their textures and particle pools on demand (eliminating unnecessary startup/Hideout memory and load work when turned off) and track moving enemies/doors without attaching extra objects onto pooled character models.
  - Fixed breakable props occasionally triggering grenade paint splatters, preserved flickering/broken lamp spark effects, and added grenade paint splatters to 40mm underbarrel grenade launcher blasts.
  - **Second Chance Mode** (`1 HP` and `50% HP` presets) now restores the exact chosen HP amount even if Head or Thorax was already blacked out, and syncs health updates immediately to the HUD.
  - Turning **Tiny Enemies** or **Big Head Mode** off mid-raid (or leaving a raid) now cleanly resets all modified bot models, **Predator Mode** handles raid-exit cleanup more safely, and **Pause** ignores hotkeys while typing in menu search boxes and applies **Mute Audio When Paused** live while paused.

### v5.0.11 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **New Features — Classic Cheat Modes (`11. Misc`)**:
  - **Paintball Mode**: All gunfire and explosive grenade blasts/shrapnel leave bright, surface-clipped GoldenEye-style paint splatters across walls, objects, and enemies while preserving bullet impact sounds.
  - **Confetti Headshots** (with **Party Horn Ignores Occlusion**): Headshot kills launch a classic upward burst of fluttering rainbow confetti and play a spatial party horn heard up to 200m away.
  - **Kicked in the Nuts Mode**: Pitch-shifts all AI dialogue across Scavs, PMCs, Raiders, Rogues, and Bosses while safely restoring pooled audio sources.
- **Menu & Fixes**:
  - **Collapsible F12 Sections**: All 11 sections in Configuration Manager now start collapsed and expand/collapse cleanly on click (auto-expanding during search).
  - **Unlimited Grenades Hotbar Fix**: Fixed thrown bound grenades (`4–9`) hiding their hotbar icon until opening the inventory.

### v5.0.10 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **New Features — Movement & Arcade Modes (`5. Movement & Survival` & `11. Misc`)**:
  - **Player Movement Speed** (`2x`, `3x`, `4x`, `5x`): Multiplies horizontal walk/sprint speed live mid-raid.
  - **Odd Job Mode** (`20%–50%` slider) & **Tiny Enemies** (`20%–50%` slider): Proportionally shrinks you (including gear/weapons, with speed compensation) or enemies.
  - **Big Head Mode (Enemies Only)** (`2x`, `3x`, `5x`): Enlarges enemy heads, helmets, and head hitboxes without affecting the player.
  - **Launch Mode (Super Ragdoll)** (`2x–20x`), **Turbo Fire Rate** (`2x`, `3x`, `5x`, `10x`), and **Moon Jump** (`2x–5x`).
- **New Feature — Damage ignores enemy armour (`4. Combat & AI`)**: All shots and explosions from you bypass enemy armor, helmets, face shields, and ballistic plates, dealing full flesh damage directly without degrading enemy armor durability.
- **New Feature — Second Chance Mode (`2. COD Regen`)**: Saves you once per raid from a fatal hit (gunshots, grenades, claymores, landmines, or first boundary sniper hit) by restoring Head/Thorax HP (`1 HP`, `50% HP`, or `100% HP`), optionally clearing negative debuffs, granting a 1.5s grace window against multi-hit blasts, and showing a brief popup. Resets automatically at the start of every raid.
- **Pause, Menu & Fixes**: Added **Pause Banner Position** (`Top`, `Center`, `Bottom`) and +50% larger Pause banner; increased F12 section header size with underlined headings; fixed Odd Job jump judder and scaled crouch-to-stand clearance; fixed Second Chance clearing debuffs applied by the saving hit; fixed toggling **Use any extraction point** mid-raid preserving remaining raid time; and added stability guards across Raid, Auto Reload, and Hideout patches.

### v5.0.9 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **Slow / Freeze Raid Timer Extraction Fix (`8. Raid Timer`)**: Updated **Slow Raid Timer** and **Freeze Raid Timer** to extend `SessionTime` and the escape deadline instead of shifting `_start` (`PastTime`), so extraction countdowns complete immediately when the HUD extract timer reaches `00:00` regardless of the raid timer multiplier.

### v5.0.8 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **COD Regen Death Fix (`2. COD Regen`)**: Fixed **Enable COD Mode** accidentally blocking body part destruction and fatal damage even when **Godmode** and **Keep 1 Health** were turned off. Players using COD Regen now die normally to lethal damage and keep blacked limbs until COD regeneration starts after **Heal Delay**.

### v5.0.7 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **Misc (`11. Misc`)**:
  - **Unlock any door**: Unlock key doors, keycard doors/readers, car trunks, and locked containers without needing the key in your inventory (excludes non-key power and map-edge doors).
  - **Predator Mode** (default hotkey **`H`**, optional **Show Vision Mode Name Popup**): Cycle through full-screen thermal (`White Hot`, `Black Hot`, `Fusion`, `Rainbow`) and night vision (`Green`, `White Phosphor`) modes without equipping goggles.
- **Menu & Bug Fixes**:
  - Bold section headers and added spacing between sections in the **F12** settings menu for easier reading.
  - Improved screen blur removal for **No Concussion / Blur / Tunnel Vision**, prevented the Predator Mode hotkey from triggering while typing in menus, and tidied up several stability checks across consecutive raids and the Hideout.

### v5.0.6 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **Gunplay (`3. Gunplay`)**: Added three new options:
  - **Infinite Ammo**: Currently loaded ammo never diminishes when firing across box magazines, internal magazines, bolt-actions/chambers, revolvers, break-action shotguns, and underbarrel grenade launchers.
  - **Auto Reload Magazines**: Automatically tops up empty and partial magazines returned to your rig, pockets, or backpack during a reload—even without loose ammo—while preserving last-used ammo types and skipping quick-reload ground drops.
  - **Unlimited Grenades**: Automatically replenishes thrown frag, flashbang, smoke, and impact grenades back into your rig/pockets and restores their `4–9` hotbar keybinds (excludes tripwires).

### v5.0.5 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **Raid Timer Smoothness Fix (`8. Raid Timer`)**: Cached only the main raid timer HUD panel instead of re-scanning all `TimerPanel` objects every second (leaving extract timers unaffected), and switched raid timer slowdown tracking to EFT's internal `Stopwatch` clock with exact sub-tick accumulation to stop hitching.

### v5.0.4 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **Extract (`10. Extract`)**: Added **Use any extraction point** so solo players can extract from any active PMC, Scav, or Co-op extraction point without needing a Scav partner or matching spawn side.
- **Stamina Regen (`2. COD Regen`)**: Added **Stamina regen rate** dropdown (`1x (Normal)`, `x2`, `x5`, `x10`) to boost stamina, hands stamina, and oxygen regeneration speed.
- **Tooltip Clarity**: Clarified tooltips for `Enemy Damage Multiplier`, `Reload/Unload Time Multiplier`, damage sliders, `Instant Production`, `Enable Pause`, and `Auto-Pause on Alt-Tab`.

### v5.0.3 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **Health & Damage**: Added **No Equipment Durability Loss** (prevents equipped armor, plates, helmets, and visors from taking durability damage), **Faster Med & Surgery** (`2x Faster`, `5x Faster`, `10x Faster`, `Instant`), and a separate **Faster Eating & Drinking** toggle.
- **Gunplay (`3. Gunplay`)**: Added **No Weapon Jams / Malfunctions**, **Weapon Recoil Reduction %** (`0%–100%`), and **No Weapon Durability Loss**, and moved magazine reload/unload options into this section.
- **Movement & Survival (`5. Movement & Survival`)**: Added **No Concussion / Blur / Tunnel Vision** and **No Armor / Rig Speed & Turn Penalties**.
- **Looting Tweaks (`6. Looting Tweaks`)**: Renamed from `Looting & Magazines`, added **Faster Container / Key Speed** (`2x Faster`, `5x Faster`, `Instant`) and **Unlimited Key & Keycard Uses**.
- **Raid Timer (`8. Raid Timer`)**: Added **Freeze Raid Timer** (takes precedence) and **Slow Raid Timer** (`2x Slower`, `3x Slower`, `4x Slower`, `5x Slower`).

### v5.0.2 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **Menu Readability Overhaul**: Split the crowded `3. QOL` category into clean, focused sections (**3. Combat & AI**, **4. Movement & Survival**, **5. Looting & Magazines**, **6. Hideout**), renamed and indented dependent sub-options (`  • ...`), and clarified labels (`Keep Bleeds & Fractures`, `Reload/Unload Time Multiplier`) while preserving existing `.cfg` keys so user settings carry over automatically.

### v5.0.1 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **New Feature — Faster Loot Search (`3. QOL`)**: Added a **Faster Loot Search** toggle and **Loot Search Speed** dropdown (`Instant`, `2x Faster`, `5x Faster`, `10x Faster`) to speed up searching containers, rigs, pockets, and backpacks (changeable live mid-raid).
- **New Feature — Auto-Pause on Alt-Tab (`4. Pause`)**: Added an **Auto-Pause on Alt-Tab** toggle that automatically pauses the raid if the game loses window focus.
- **Keep 1 Health Hardening**: Increased Harmony patch priority (`Priority.First`) and added `NaN`/`Infinity` damage guards so other health or combat mods cannot bypass **Keep 1 Health** protection.

### v5.0.0 (SPT 5.0 / EFT `1.3.5.1.48982`)
- **COD Mode Bleed & Limb Fix + Toggles (`2. COD`)**: Fixed COD Mode curing of light bleeds, heavy bleeds, fractures, and broken/blacked limbs under IL2CPP, and added separate **CODMode Auto Heal Bleeds** and **CODMode Auto Heal Broken Limbs** checkboxes.
- **Keep 1 Health & Multi-Raid Fix**: Fixed **Keep 1 Health** (both `"All"` and `"Head And Thorax"` modes) so protected body parts clamp cleanly at **1 HP** and cannot be dropped below 1 HP or killed via spillover damage (`ChangeHealth` / `SpreadOverDamage`) or lethal checks (`Kill`), and hardened raid components across consecutive raids.
- **New Feature — Enemy Stormtrooper Aim (`3. QOL`)**: Added an **Enemy Stormtrooper Aim** toggle and **Enemy Aim Accuracy** dropdown (`25%`, `50%`, `75%`, `100%`) that scales AI aim scatter (including raid bosses) live mid-raid.
- Ported from SPT 4.1.7 (Mono / BepInEx 5 / .NET Framework) to **SPT 5.0** (**IL2CPP / BepInXDX / .NET 10**):
  - Migrated plugin entry point from `BaseUnityPlugin` (`Awake`) to `BasePlugin` (`Load`), referencing `BepInEx.Unity.IL2CPP` and `SPTushonka.Modules` (`5.0.0`).
  - Added required `IntPtr` IL2CPP constructors to all `MonoBehaviour` components (`CODModeComponent`, `EnergyComponent`, `HydrationComponent`, `NoFallingDamageComponent`, `MaxStaminaComponent`, `MagReloadSpeed`, `PauseComponent`).
  - Updated `EnergyChangedEvent` / `HydrationChangedEvent` handlers (`(float, IHealthEffect)`) and `InstantConstructionPatch` (`AreaData.WaitUpgradeTime` + `AreaData.InitProfileData` using `Il2CppSystem.Threading.Tasks.Task` conversions).
  - Updated `PauseComponent` and `PausePatches` for IL2CPP (`GameWorldUnityTickListener`, `GameTimer._start`/`_escape`, `TimerPanel._dateTime`, `Il2CppSystem.DateTime`/`TimeSpan` conversions, Unity 6 `FindFirstObjectByType`/`FindObjectsByType`), and `BepInEx.Unity.IL2CPP.Configuration.KeyboardShortcut`.
  - Updated `[assembly: TarkovVersion(48982)]` and version check (`Environment.ProcessPath`).
  - Built and verified with `SPTushonka.Analyzers.IL2CPP` (`0` warnings, `0` errors).

---

## License

MIT License — see [LICENSE.txt](LICENSE.txt). Original mod by **dvize**.