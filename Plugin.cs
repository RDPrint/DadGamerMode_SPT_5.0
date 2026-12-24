using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Configuration;
using RDPrint.DadGamerMode.Features;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using VersionChecker;

[assembly: TarkovVersion(48982)]

namespace RDPrint.DadGamerMode
{
    [BepInPlugin("com.rdprint.DadGamerMode", "RDPrint-DadGamerMode", "5.0.2")]
    [BepInDependency("com.sptushonka.core")]
    public class dadGamerPlugin : BasePlugin
    {
        public static ConfigEntry<bool> Godmode { get; set; }
        public static ConfigEntry<bool> Keep1Health { get; set; }
        public static ConfigEntry<string> Keep1HealthSelection { get; set; }
        public string[] Keep1HealthSelectionList = new string[] { "All", "Head And Thorax" };
        public static ConfigEntry<bool> NoFallingDamage { get; set; }
        public static ConfigEntry<int> CustomHeadDamageModeVal { get; set; }
        public static ConfigEntry<int> CustomDamageModeVal { get; set; }
        public static ConfigEntry<bool> IgnoreHeadShotDamage { get; set; }
        public static ConfigEntry<bool> PercentageHeadShotDamageOnly { get; set; }
        public static ConfigEntry<bool> MaxStaminaToggle { get; set; }
        public static ConfigEntry<bool> MaxHydrationToggle { get; set; }
        public static ConfigEntry<bool> MaxEnergyToggle { get; set; }
        public static ConfigEntry<bool> CODModeToggle { get; set; }
        public static ConfigEntry<float> CODModeHealRate { get; set; }
        public static ConfigEntry<float> CODModeHealWait { get; set; }
        public static ConfigEntry<bool> CODBleedingDamageToggle { get; set; }
        public static ConfigEntry<bool> CODAutoHealBleeds { get; set; }
        public static ConfigEntry<bool> CODAutoHealBrokenLimbs { get; set; }
        public static ConfigEntry<bool> InstantProductionEnabled { get; set; }
        public static ConfigEntry<bool> InstantConstructionEnabled { get; set; }
        public static ConfigEntry<bool> ToggleReloadUnloadSpeed { get; set; }
        public static ConfigEntry<float> ReloadSpeed { get; set; }
        public static ConfigEntry<float> UnloadSpeed { get; set; }
        public static ConfigEntry<float> enemyDamageMultiplier { get; set; }
        public static ConfigEntry<int> totalWeightReductionPercentage { get; set; }
        public static ConfigEntry<bool> StormtrooperAimEnabled { get; set; }
        public static ConfigEntry<string> StormtrooperAimAccuracy { get; set; }
        private static readonly string[] StormtrooperAimAccuracyList = new string[] { "25%", "50%", "75%", "100%" };
        public static ConfigEntry<bool> FasterLootSearch { get; set; }
        public static ConfigEntry<string> LootSearchSpeed { get; set; }
        private static readonly string[] LootSearchSpeedList = new string[] { "Instant", "2x Faster", "5x Faster", "10x Faster" };
        public static ConfigEntry<bool> PauseEnabled { get; set; }
        public static ConfigEntry<bool> AutoPauseOnFocusLoss { get; set; }
        public static ConfigEntry<KeyboardShortcut> PauseHotkey { get; set; }
        public static ConfigEntry<bool> PauseAudio { get; set; }
        public static ConfigEntry<bool> ShowPauseOverlay { get; set; }

        internal static ManualLogSource Logger { get; set; }

        public override void Load()
        {
            Logger = Log;

            if (!TarkovVersion.CheckEftVersion(Logger, MetadataHelper.GetMetadata(this), Config))
            {
                return;
            }

            const string healthCat = "1. Health & Damage";
            const string codCat = "2. COD Regen";
            const string combatCat = "3. Combat & AI";
            const string survivalCat = "4. Movement & Survival";
            const string lootingCat = "5. Looting & Magazines";
            const string hideoutCat = "6. Hideout";
            const string pauseCat = "7. Pause";

            Godmode = Config.Bind("1. Health", "Godmode", false, new ConfigDescription("Makes you invincible to all damage except fall damage",
                null, new ConfigurationManagerAttributes { Category = healthCat, DispName = "Godmode", IsAdvanced = false, Order = 7 }));

            Keep1Health = Config.Bind("1. Health", "Keep 1 Health", false, new ConfigDescription("Prevents selected body parts from dropping below 1 HP",
                null, new ConfigurationManagerAttributes { Category = healthCat, DispName = "Keep 1 Health", IsAdvanced = false, Order = 6 }));

            Keep1HealthSelection = Config.Bind("1. Health", "Keep 1 Health Selection", "All", new ConfigDescription("Select which body parts Keep 1 Health protects",
                new AcceptableValueList<string>(Keep1HealthSelectionList), new ConfigurationManagerAttributes { Category = healthCat, DispName = "  • Protected Body Parts", IsAdvanced = false, Order = 5 }));

            IgnoreHeadShotDamage = Config.Bind("1. Health", "Ignore Headshot Damage", false, new ConfigDescription("Ignore incoming headshot damage",
                null, new ConfigurationManagerAttributes { Category = healthCat, DispName = "Ignore Headshot Damage", IsAdvanced = false, Order = 4 }));

            PercentageHeadShotDamageOnly = Config.Bind("1. Health", "Percentage Headshot Damage", false, new ConfigDescription("Scale headshot damage separately (overrides All-Body Damage Taken %)",
                null, new ConfigurationManagerAttributes { Category = healthCat, DispName = "Custom Headshot Damage", IsAdvanced = false, Order = 3 }));

            CustomHeadDamageModeVal = Config.Bind("1. Health", "% Damage Received Value (Only Head)", 100, new ConfigDescription("Headshot damage percentage when Custom Headshot Damage is enabled",
                new AcceptableValueRange<int>(0, 100), new ConfigurationManagerAttributes { Category = healthCat, DispName = "  • Headshot Damage Taken %", IsAdvanced = false, ShowRangeAsPercent = true, Order = 2 }));

            CustomDamageModeVal = Config.Bind("1. Health", "% Damage Received Value (All Body)", 100, new ConfigDescription("Incoming damage percentage across all body parts (100% is normal)",
                new AcceptableValueRange<int>(0, 100), new ConfigurationManagerAttributes { Category = healthCat, DispName = "All-Body Damage Taken %", IsAdvanced = false, ShowRangeAsPercent = true, Order = 1 }));

            CODModeToggle = Config.Bind("2. COD", "CODMode", false, new ConfigDescription("Gradually regenerates lost health over time after avoiding damage",
                null, new ConfigurationManagerAttributes { Category = codCat, DispName = "Enable COD Mode", IsAdvanced = false, Order = 6 }));

            CODModeHealRate = Config.Bind("2. COD", "CODMode Heal Rate", 10f, new ConfigDescription("Health restored per second while regenerating",
                new AcceptableValueRange<float>(0f, 100f), new ConfigurationManagerAttributes { Category = codCat, DispName = "  • Heal Rate (HP/s)", IsAdvanced = false, ShowRangeAsPercent = false, Order = 5 }));

            CODModeHealWait = Config.Bind("2. COD", "CODMode Heal Wait", 10f, new ConfigDescription("Seconds without taking damage before COD Mode regeneration begins",
                new AcceptableValueRange<float>(0f, 600f), new ConfigurationManagerAttributes { Category = codCat, DispName = "  • Heal Delay (Seconds)", IsAdvanced = false, ShowRangeAsPercent = false, Order = 4 }));

            CODBleedingDamageToggle = Config.Bind("2. COD", "CODMode Bleeding Damage", false, new ConfigDescription("When enabled, bleeding and fractures still apply while COD Mode is active",
                null, new ConfigurationManagerAttributes { Category = codCat, DispName = "  • Keep Bleeds & Fractures", IsAdvanced = false, Order = 3 }));

            CODAutoHealBleeds = Config.Bind("2. COD", "CODMode Auto Heal Bleeds", true, new ConfigDescription("Automatically cure light and heavy bleeding when COD Mode heals",
                null, new ConfigurationManagerAttributes { Category = codCat, DispName = "  • Auto-Heal Bleeds", IsAdvanced = false, Order = 2 }));

            CODAutoHealBrokenLimbs = Config.Bind("2. COD", "CODMode Auto Heal Broken Limbs", true, new ConfigDescription("Automatically heal fractures and restore blacked limbs when COD Mode heals",
                null, new ConfigurationManagerAttributes { Category = codCat, DispName = "  • Auto-Heal Broken Limbs", IsAdvanced = false, Order = 1 }));

            enemyDamageMultiplier = Config.Bind("3. QOL", "Enemy Damage Multiplier", 1f, new ConfigDescription("Multiply damage dealt to enemies (1 is normal)",
                new AcceptableValueRange<float>(1, 20), new ConfigurationManagerAttributes { Category = combatCat, DispName = "Enemy Damage Multiplier", IsAdvanced = false, Order = 3 }));

            StormtrooperAimEnabled = Config.Bind("3. QOL", "Enemy Stormtrooper Aim", false, new ConfigDescription("Reduces aim accuracy for all AI enemies, including raid bosses (changeable mid-raid)",
                null, new ConfigurationManagerAttributes { Category = combatCat, DispName = "Enemy Stormtrooper Aim", IsAdvanced = false, Order = 2 }));

            StormtrooperAimAccuracy = Config.Bind("3. QOL", "Enemy Aim Accuracy", "50%", new ConfigDescription("Accuracy preset for all enemies when Enemy Stormtrooper Aim is enabled (100% is normal)",
                new AcceptableValueList<string>(StormtrooperAimAccuracyList), new ConfigurationManagerAttributes { Category = combatCat, DispName = "  • Enemy Aim Accuracy", IsAdvanced = false, Order = 1 }));

            NoFallingDamage = Config.Bind("3. QOL", "No Falling Damage", false, new ConfigDescription("Removes all falling damage",
                null, new ConfigurationManagerAttributes { Category = survivalCat, DispName = "No Falling Damage", IsAdvanced = false, Order = 5 }));

            MaxStaminaToggle = Config.Bind("3. QOL", "Infinite Stamina", false, new ConfigDescription("Stamina and oxygen never drain",
                null, new ConfigurationManagerAttributes { Category = survivalCat, DispName = "Infinite Stamina", IsAdvanced = false, Order = 4 }));

            MaxEnergyToggle = Config.Bind("3. QOL", "Infinite Energy", false, new ConfigDescription("Energy never drains so no eating is required",
                null, new ConfigurationManagerAttributes { Category = survivalCat, DispName = "Infinite Energy", IsAdvanced = false, Order = 3 }));

            MaxHydrationToggle = Config.Bind("3. QOL", "Infinite Hydration", false, new ConfigDescription("Hydration never drains so no drinking is required",
                null, new ConfigurationManagerAttributes { Category = survivalCat, DispName = "Infinite Hydration", IsAdvanced = false, Order = 2 }));

            totalWeightReductionPercentage = Config.Bind("3. QOL", "Item Total Weight % (100 is normal)", 100, new ConfigDescription("Percentage of normal item weight (100% = normal; set before entering raid)",
                new AcceptableValueRange<int>(0, 100), new ConfigurationManagerAttributes { Category = survivalCat, DispName = "Item Weight %", IsAdvanced = false, ShowRangeAsPercent = true, Order = 1 }));

            FasterLootSearch = Config.Bind("3. QOL", "Faster Loot Search", false, new ConfigDescription("Speed up searching containers, rigs, pockets, and backpacks (changeable mid-raid)",
                null, new ConfigurationManagerAttributes { Category = lootingCat, DispName = "Faster Loot Search", IsAdvanced = false, Order = 5 }));

            LootSearchSpeed = Config.Bind("3. QOL", "Loot Search Speed", "2x Faster", new ConfigDescription("Search speed preset when Faster Loot Search is enabled",
                new AcceptableValueList<string>(LootSearchSpeedList), new ConfigurationManagerAttributes { Category = lootingCat, DispName = "  • Loot Search Speed", IsAdvanced = false, Order = 4 }));

            ToggleReloadUnloadSpeed = Config.Bind("3. QOL", "Enable Reload/Unload Mag Speed", false, new ConfigDescription("Enable custom magazine reload and unload speed multipliers",
                null, new ConfigurationManagerAttributes { Category = lootingCat, DispName = "Custom Mag Load/Unload Speed", IsAdvanced = false, Order = 3 }));

            ReloadSpeed = Config.Bind("3. QOL", "Reload Mag Speed", 0.85f, new ConfigDescription("Magazine reload time multiplier (lower is faster, 0 is instant)",
                new AcceptableValueRange<float>(0f, 0.85f), new ConfigurationManagerAttributes { Category = lootingCat, DispName = "  • Reload Time Multiplier", IsAdvanced = false, Order = 2 }));

            UnloadSpeed = Config.Bind("3. QOL", "Unload Mag Speed", 0.3f, new ConfigDescription("Magazine unload time multiplier (lower is faster, 0 is instant)",
                new AcceptableValueRange<float>(0f, 0.3f), new ConfigurationManagerAttributes { Category = lootingCat, DispName = "  • Unload Time Multiplier", IsAdvanced = false, Order = 1 }));

            InstantProductionEnabled = Config.Bind("3. QOL", "Instant Production", false, new ConfigDescription("Produce hideout crafting items instantly",
                null, new ConfigurationManagerAttributes { Category = hideoutCat, DispName = "Instant Production", IsAdvanced = false, Order = 2 }));

            InstantConstructionEnabled = Config.Bind("3. QOL", "Instant Construction", false, new ConfigDescription("Construct and upgrade hideout areas instantly",
                null, new ConfigurationManagerAttributes { Category = hideoutCat, DispName = "Instant Construction", IsAdvanced = false, Order = 1 }));

            PauseEnabled = Config.Bind("4. Pause", "Enable Pause", false, new ConfigDescription("Enable the full game pause hotkey during raids",
                null, new ConfigurationManagerAttributes { Category = pauseCat, DispName = "Enable Pause", IsAdvanced = false, Order = 5 }));

            AutoPauseOnFocusLoss = Config.Bind("4. Pause", "Auto-Pause on Alt-Tab", false, new ConfigDescription("Automatically pause the raid when the game loses window focus (e.g. Alt-Tab)",
                null, new ConfigurationManagerAttributes { Category = pauseCat, DispName = "Auto-Pause on Alt-Tab", IsAdvanced = false, Order = 4 }));

            PauseHotkey = Config.Bind("4. Pause", "Pause Hotkey", new KeyboardShortcut(KeyCode.End), new ConfigDescription("Hotkey to pause and unpause the entire game and raid timer",
                null, new ConfigurationManagerAttributes { Category = pauseCat, DispName = "Pause Hotkey", IsAdvanced = false, Order = 3 }));

            PauseAudio = Config.Bind("4. Pause", "Mute Audio When Paused", true, new ConfigDescription("Mute all game audio while paused",
                null, new ConfigurationManagerAttributes { Category = pauseCat, DispName = "Mute Audio When Paused", IsAdvanced = false, Order = 2 }));

            ShowPauseOverlay = Config.Bind("4. Pause", "Show Pause Banner", true, new ConfigDescription("Show a PAUSED overlay banner while paused",
                null, new ConfigurationManagerAttributes { Category = pauseCat, DispName = "Show Pause Banner", IsAdvanced = false, Order = 1 }));

            new NewGamePatch().Enable();
            new RDPrint.DadGamerMode.Patches.ApplyDamage().Enable();
            new RDPrint.DadGamerMode.Patches.ChangeHealthPatch().Enable();
            new RDPrint.DadGamerMode.Patches.DestroyBodyPartPatch().Enable();
            new RDPrint.DadGamerMode.Patches.TryToKillAfterDestroyPartPatch().Enable();
            new RDPrint.DadGamerMode.Patches.KillPatch().Enable();
            new RDPrint.DadGamerMode.Patches.OnWeightUpdatedPatch().Enable();
            new RDPrint.DadGamerMode.Patches.StormtrooperAimPatch().Enable();
            new RDPrint.DadGamerMode.Patches.SearchInstantPatch().Enable();
            new RDPrint.DadGamerMode.Patches.SearchAttentionSpeedPatch().Enable();
            new RDPrint.DadGamerMode.Patches.SearchBuffSpeedPatch().Enable();
            new RDPrint.DadGamerMode.Patches.InstantUpdatePatch().Enable();
            new RDPrint.DadGamerMode.Patches.InstantConstructionPatch().Enable();
            new RDPrint.DadGamerMode.Patches.InstantConstructionInitPatch().Enable();
            new RDPrint.DadGamerMode.Patches.PauseTickListenerUpdatePatch().Enable();
            new RDPrint.DadGamerMode.Patches.PauseTickListenerFixedUpdatePatch().Enable();
            new RDPrint.DadGamerMode.Patches.PauseTickListenerLateUpdatePatch().Enable();
            new RDPrint.DadGamerMode.Patches.PauseHealthUpdatePatch().Enable();
            new RDPrint.DadGamerMode.Patches.PauseEndByTimerPatch().Enable();
            new RDPrint.DadGamerMode.Patches.PauseGameTimerPastTimePatch().Enable();
            new RDPrint.DadGamerMode.Patches.PauseTimerPanelPatch().Enable();
        }

        internal class NewGamePatch : ModulePatch
        {
            protected override MethodBase GetTargetMethod()
            {
                return AccessTools.Method(typeof(GameWorld), nameof(GameWorld.OnGameStarted));
            }

            [PatchPostfix]
            private static void PatchPostfix(GameWorld __instance)
            {
                CODModeComponent.Enable(__instance);
                MaxStaminaComponent.Enable(__instance);
                HydrationComponent.Enable(__instance);
                EnergyComponent.Enable(__instance);
                NoFallingDamageComponent.Enable(__instance);
                MagReloadSpeed.Enable(__instance);
                PauseComponent.Enable(__instance);
            }
        }
    }
}