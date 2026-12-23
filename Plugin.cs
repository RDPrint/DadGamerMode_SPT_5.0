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
    [BepInPlugin("com.rdprint.DadGamerMode", "RDPrint-DadGamerMode", "5.0.1")]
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

            Godmode = Config.Bind("1. Health", "Godmode", false, new ConfigDescription("Makes You Invincible Except for Fall Damage",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 9 }));

            Keep1Health = Config.Bind("1. Health", "Keep 1 Health", false, new ConfigDescription("Enable To Keep Body Parts Above 1 Health",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 8 }));

            Keep1HealthSelection = Config.Bind("1. Health", "Keep 1 Health Selection", "All", new ConfigDescription("Select which body parts to keep above 1 health",
                new AcceptableValueList<string>(Keep1HealthSelectionList), new ConfigurationManagerAttributes { IsAdvanced = false, Order = 7 }));

            IgnoreHeadShotDamage = Config.Bind("1. Health", "Ignore Headshot Damage", false, new ConfigDescription("Ignore Headshot Damage",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 6 }));

            PercentageHeadShotDamageOnly = Config.Bind("1. Health", "Percentage Headshot Damage", false, new ConfigDescription("Toggle Percentage Headshot Damage, will override all body percentage",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 5 }));

            CustomHeadDamageModeVal = Config.Bind("1. Health", "% Damage Received Value (Only Head)", 100, new ConfigDescription("Set a Damage Threshold Limit and needs Percentage Headshot Damage toggled",
                new AcceptableValueRange<int>(0, 100), new ConfigurationManagerAttributes { IsAdvanced = false, ShowRangeAsPercent = true, Order = 4 }));

            CustomDamageModeVal = Config.Bind("1. Health", "% Damage Received Value (All Body)", 100, new ConfigDescription("Set a Damage Threshold Limit",
                new AcceptableValueRange<int>(0, 100), new ConfigurationManagerAttributes { IsAdvanced = false, ShowRangeAsPercent = true, Order = 3 }));

            CODModeToggle = Config.Bind("2. COD", "CODMode", false, new ConfigDescription("Gradually heals all your damage over time including bleeds and fractures",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 6 }));

            CODModeHealRate = Config.Bind("2. COD", "CODMode Heal Rate", 10f, new ConfigDescription("Sets How Fast You Heal",
                new AcceptableValueRange<float>(0f, 100f), new ConfigurationManagerAttributes { IsAdvanced = false, ShowRangeAsPercent = false, Order = 5 }));

            CODModeHealWait = Config.Bind("2. COD", "CODMode Heal Wait", 10f, new ConfigDescription("Sets How Long You Have to Wait in Seconds with no damage before healing starts",
                new AcceptableValueRange<float>(0f, 600f), new ConfigurationManagerAttributes { IsAdvanced = false, ShowRangeAsPercent = false, Order = 4 }));

            CODBleedingDamageToggle = Config.Bind("2. COD", "CODMode Bleeding Damage", false, new ConfigDescription("You still get bleeding and fractures for COD Mode",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 3 }));

            CODAutoHealBleeds = Config.Bind("2. COD", "CODMode Auto Heal Bleeds", true, new ConfigDescription("Automatically cure light and heavy bleeding when COD Mode heals",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 2 }));

            CODAutoHealBrokenLimbs = Config.Bind("2. COD", "CODMode Auto Heal Broken Limbs", true, new ConfigDescription("Automatically heal fractures and restore broken/blacked limbs when COD Mode heals",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 1 }));

            NoFallingDamage = Config.Bind("3. QOL", "No Falling Damage", false, new ConfigDescription("No Falling Damage",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 15 }));

            MaxStaminaToggle = Config.Bind("3. QOL", "Infinite Stamina", false, new ConfigDescription("Stamina Never Drains",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 14 }));

            MaxEnergyToggle = Config.Bind("3. QOL", "Infinite Energy", false, new ConfigDescription("Energy Never Drains so no eating",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 13 }));

            MaxHydrationToggle = Config.Bind("3. QOL", "Infinite Hydration", false, new ConfigDescription("Hydration never drains so no drinking",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 12 }));

            InstantProductionEnabled = Config.Bind("3. QOL", "Instant Production", false, new ConfigDescription("Produce Items Instantly",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 11 }));

            InstantConstructionEnabled = Config.Bind("3. QOL", "Instant Construction", false, new ConfigDescription("Construct Hideout Upgrades Instantly",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 10 }));

            ToggleReloadUnloadSpeed = Config.Bind("3. QOL", "Enable Reload/Unload Mag Speed", false, new ConfigDescription("Enable the options for setting the mag reload/unload speed",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 9 }));

            ReloadSpeed = Config.Bind("3. QOL", "Reload Mag Speed", 0.85f, new ConfigDescription("Magazine Reload Speed Multiplier (smaller is faster)",
                new AcceptableValueRange<float>(0f, 0.85f), new ConfigurationManagerAttributes { IsAdvanced = false, Order = 8 }));

            UnloadSpeed = Config.Bind("3. QOL", "Unload Mag Speed", 0.3f, new ConfigDescription("Magazine Unload Speed Multiplier (smaller is faster)",
                new AcceptableValueRange<float>(0f, 0.3f), new ConfigurationManagerAttributes { IsAdvanced = false, Order = 7 }));

            enemyDamageMultiplier = Config.Bind("3. QOL", "Enemy Damage Multiplier", 1f, new ConfigDescription("Multiply Damage Given to Enemies (Default is 1)",
                new AcceptableValueRange<float>(1, 20), new ConfigurationManagerAttributes { IsAdvanced = false, Order = 6 }));

            totalWeightReductionPercentage = Config.Bind("3. QOL", "Item Total Weight % (100 is normal)", 100, new ConfigDescription("Percentage to reduce the items total weight. Must set before raid",
                new AcceptableValueRange<int>(0, 100), new ConfigurationManagerAttributes { IsAdvanced = false, Order = 5 }));

            StormtrooperAimEnabled = Config.Bind("3. QOL", "Enemy Stormtrooper Aim", false, new ConfigDescription("Reduces aim accuracy for all AI enemies, including raid bosses (changeable mid-raid)",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 4 }));

            StormtrooperAimAccuracy = Config.Bind("3. QOL", "Enemy Aim Accuracy", "50%", new ConfigDescription("Accuracy preset for all enemies when Enemy Stormtrooper Aim is enabled (100% is normal)",
                new AcceptableValueList<string>(StormtrooperAimAccuracyList), new ConfigurationManagerAttributes { IsAdvanced = false, Order = 3 }));

            FasterLootSearch = Config.Bind("3. QOL", "Faster Loot Search", false, new ConfigDescription("Speed up searching containers, rigs, pockets, and backpacks (changeable mid-raid)",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 2 }));

            LootSearchSpeed = Config.Bind("3. QOL", "Loot Search Speed", "2x Faster", new ConfigDescription("Search speed preset when Faster Loot Search is enabled",
                new AcceptableValueList<string>(LootSearchSpeedList), new ConfigurationManagerAttributes { IsAdvanced = false, Order = 1 }));

            PauseEnabled = Config.Bind("4. Pause", "Enable Pause", false, new ConfigDescription("Enable the full game pause hotkey during raids",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 5 }));

            AutoPauseOnFocusLoss = Config.Bind("4. Pause", "Auto-Pause on Alt-Tab", false, new ConfigDescription("Automatically pause the raid when the game loses window focus (e.g. Alt-Tab)",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 4 }));

            PauseHotkey = Config.Bind("4. Pause", "Pause Hotkey", new KeyboardShortcut(KeyCode.End), new ConfigDescription("Hotkey to pause and unpause the entire game and raid timer",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 3 }));

            PauseAudio = Config.Bind("4. Pause", "Mute Audio When Paused", true, new ConfigDescription("Mute all game audio while paused",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 2 }));

            ShowPauseOverlay = Config.Bind("4. Pause", "Show Pause Banner", true, new ConfigDescription("Show a PAUSED overlay banner while paused",
                null, new ConfigurationManagerAttributes { IsAdvanced = false, Order = 1 }));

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