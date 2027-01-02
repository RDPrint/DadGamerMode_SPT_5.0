using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Configuration;
using RDPrint.DadGamerMode.Features;
using RDPrint.DadGamerMode.Patches;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using VersionChecker;

[assembly: TarkovVersion(48982)]

namespace RDPrint.DadGamerMode
{
    [BepInPlugin("com.rdprint.DadGamerMode", "RDPrint-DadGamerMode", "5.1.0")]
    [BepInDependency("com.sptushonka.core")]
    public class dadGamerPlugin : BasePlugin
    {
        public static ConfigEntry<bool> Godmode { get; set; }
        public static ConfigEntry<bool> Keep1Health { get; set; }
        public static ConfigEntry<string> Keep1HealthSelection { get; set; }
        public string[] Keep1HealthSelectionList = new string[] { "All", "Head And Thorax" };
        public static ConfigEntry<bool> NoEquipmentDurabilityLoss { get; set; }
        public static ConfigEntry<bool> FasterMedSurgery { get; set; }
        public static ConfigEntry<string> MedSurgerySpeed { get; set; }
        private static readonly string[] MedSurgerySpeedList = new string[] { "2x Faster", "5x Faster", "10x Faster", "Instant" };
        public static ConfigEntry<bool> FasterEatingDrinking { get; set; }
        public static ConfigEntry<bool> HealthPoolMode { get; set; }
        public static ConfigEntry<int> HealthPoolHeadshotDamagePercent { get; set; }
        public static ConfigEntry<bool> NoFallingDamage { get; set; }
        public static ConfigEntry<int> CustomHeadDamageModeVal { get; set; }
        public static ConfigEntry<int> CustomDamageModeVal { get; set; }
        public static ConfigEntry<bool> IgnoreHeadShotDamage { get; set; }
        public static ConfigEntry<bool> PercentageHeadShotDamageOnly { get; set; }
        public static ConfigEntry<bool> InfiniteMedicalUses { get; set; }
        public static ConfigEntry<bool> MaxStaminaToggle { get; set; }
        public static ConfigEntry<bool> MaxHydrationToggle { get; set; }
        public static ConfigEntry<bool> MaxEnergyToggle { get; set; }
        public static ConfigEntry<bool> CODModeToggle { get; set; }
        public static ConfigEntry<float> CODModeHealRate { get; set; }
        public static ConfigEntry<float> CODModeHealWait { get; set; }
        public static ConfigEntry<bool> CODBleedingDamageToggle { get; set; }
        public static ConfigEntry<bool> CODAutoHealBleeds { get; set; }
        public static ConfigEntry<bool> CODAutoHealBrokenLimbs { get; set; }
        public static ConfigEntry<string> StaminaRegenRate { get; set; }
        private static readonly string[] StaminaRegenRateList = new string[] { "1x (Normal)", "x2", "x5", "x10" };
        public static ConfigEntry<bool> SecondChanceMode { get; set; }
        public static ConfigEntry<string> SecondChanceRestore { get; set; }
        private static readonly string[] SecondChanceRestoreList = new string[] { "1 HP", "50% HP", "100% HP" };
        public static ConfigEntry<bool> SecondChanceClearDebuffs { get; set; }
        public static ConfigEntry<bool> SecondChanceNotification { get; set; }
        public static ConfigEntry<bool> NoWeaponJams { get; set; }
        public static ConfigEntry<int> WeaponRecoilReduction { get; set; }
        public static ConfigEntry<bool> NoWeaponDurabilityLoss { get; set; }
        public static ConfigEntry<bool> InfiniteAmmo { get; set; }
        public static ConfigEntry<bool> AutoReloadMagazines { get; set; }
        public static ConfigEntry<bool> AutoReloadRequiresAmmo { get; set; }
        public static ConfigEntry<bool> UnlimitedGrenades { get; set; }
        public static ConfigEntry<bool> InstantProductionEnabled { get; set; }
        public static ConfigEntry<bool> InstantConstructionEnabled { get; set; }
        public static ConfigEntry<bool> ToggleReloadUnloadSpeed { get; set; }
        public static ConfigEntry<float> ReloadSpeed { get; set; }
        public static ConfigEntry<float> UnloadSpeed { get; set; }
        public static ConfigEntry<float> enemyDamageMultiplier { get; set; }
        public static ConfigEntry<bool> IgnoreEnemyArmor { get; set; }
        public static ConfigEntry<int> totalWeightReductionPercentage { get; set; }
        public static ConfigEntry<bool> NoConcussionBlurTunnelVision { get; set; }
        public static ConfigEntry<bool> NoArmorPenalties { get; set; }
        public static ConfigEntry<bool> NoFoliageSlowdown { get; set; }
        public static ConfigEntry<bool> NoSwampSlowdown { get; set; }
        public static ConfigEntry<bool> PlayerMovementSpeedEnabled { get; set; }
        public static ConfigEntry<string> MovementSpeedMultiplier { get; set; }
        private static readonly string[] MovementSpeedMultiplierList = new string[] { "2x", "3x", "4x", "5x" };
        public static ConfigEntry<string> SkillXpGainMultiplier { get; set; }
        private static readonly string[] SkillXpGainMultiplierList = new string[] { "1x", "2x", "5x", "10x", "20x", "50x" };
        public static ConfigEntry<string> PhysicalSkillSelection { get; set; }
        public static ConfigEntry<string> PhysicalSkillLevelInput { get; set; }
        public static ConfigEntry<string> CombatSkillSelection { get; set; }
        public static ConfigEntry<string> CombatSkillLevelInput { get; set; }
        public static ConfigEntry<string> MentalSkillSelection { get; set; }
        public static ConfigEntry<string> MentalSkillLevelInput { get; set; }
        public static ConfigEntry<string> PracticalSkillSelection { get; set; }
        public static ConfigEntry<string> PracticalSkillLevelInput { get; set; }
        public static ConfigEntry<string> WeaponMasteryTypeSelection { get; set; }
        public static ConfigEntry<string> WeaponMasteryLevelInput { get; set; }
        public static ConfigEntry<string> TraderRepSelection { get; set; }
        public static ConfigEntry<string> TraderRepInput { get; set; }
        public static ConfigEntry<string> UnlockTraderSelection { get; set; }
        public static ConfigEntry<bool> UnlockTraderApply { get; set; }
        public static ConfigEntry<string> UnlockedTraderIds { get; set; }
        public static ConfigEntry<bool> StormtrooperAimEnabled { get; set; }
        public static ConfigEntry<string> StormtrooperAimAccuracy { get; set; }
        private static readonly string[] StormtrooperAimAccuracyList = new string[] { "25%", "50%", "75%", "100%" };
        public static ConfigEntry<bool> FasterLootSearch { get; set; }
        public static ConfigEntry<string> LootSearchSpeed { get; set; }
        private static readonly string[] LootSearchSpeedList = new string[] { "Instant", "2x Faster", "5x Faster", "10x Faster" };
        public static ConfigEntry<bool> FasterInteractionSpeed { get; set; }
        public static ConfigEntry<string> InteractionSpeed { get; set; }
        private static readonly string[] InteractionSpeedList = new string[] { "2x Faster", "5x Faster", "Instant" };
        public static ConfigEntry<bool> UnlimitedKeyUses { get; set; }
        public static ConfigEntry<bool> FreezeRaidTimer { get; set; }
        public static ConfigEntry<bool> SlowRaidTimerEnabled { get; set; }
        public static ConfigEntry<string> RaidTimerSlowdown { get; set; }
        private static readonly string[] RaidTimerSlowdownList = new string[] { "2x Slower", "3x Slower", "4x Slower", "5x Slower" };
        public static ConfigEntry<bool> PauseEnabled { get; set; }
        public static ConfigEntry<bool> AutoPauseOnFocusLoss { get; set; }
        public static ConfigEntry<KeyboardShortcut> PauseHotkey { get; set; }
        public static ConfigEntry<bool> PauseAudio { get; set; }
        public static ConfigEntry<bool> ShowPauseOverlay { get; set; }
        public static ConfigEntry<string> PauseBannerPosition { get; set; }
        private static readonly string[] PauseBannerPositionList = new string[] { "Top", "Center", "Bottom" };
        public static ConfigEntry<bool> UseAnyExtractionPoint { get; set; }
        public static ConfigEntry<bool> UnlockAnyDoor { get; set; }
        public static ConfigEntry<bool> StoreAnyItemInAnyContainer { get; set; }
        public static ConfigEntry<bool> EnvironmentEnjoyer { get; set; }
        public static ConfigEntry<string> UnlockMapsSelection { get; set; }
        public static ConfigEntry<bool> UnlockMapsApply { get; set; }
        public static ConfigEntry<string> UnlockedMapIds { get; set; }
        public static ConfigEntry<string> WeatherSelection { get; set; }
        public static ConfigEntry<bool> WeatherApply { get; set; }
        public static ConfigEntry<string> TimeOfDaySelection { get; set; }
        public static ConfigEntry<bool> TimeOfDayApply { get; set; }
        public static ConfigEntry<bool> PredatorModeEnabled { get; set; }
        public static ConfigEntry<KeyboardShortcut> PredatorModeHotkey { get; set; }
        public static ConfigEntry<bool> PredatorModeBanner { get; set; }
        public static ConfigEntry<bool> OddJobMode { get; set; }
        public static ConfigEntry<int> OddJobHeightPercent { get; set; }
        public static ConfigEntry<bool> TinyEnemies { get; set; }
        public static ConfigEntry<int> TinyEnemiesHeightPercent { get; set; }
        public static ConfigEntry<bool> BigHeadMode { get; set; }
        public static ConfigEntry<string> BigHeadSize { get; set; }
        private static readonly string[] BigHeadSizeList = new string[] { "2x", "3x", "5x" };
        public static ConfigEntry<bool> LaunchModeEnabled { get; set; }
        public static ConfigEntry<string> LaunchModePower { get; set; }
        private static readonly string[] LaunchModePowerList = new string[] { "2x", "5x", "10x", "20x" };
        public static ConfigEntry<bool> TurboFireRateEnabled { get; set; }
        public static ConfigEntry<int> TurboFireRateBonusPercent { get; set; }
        public static ConfigEntry<bool> MoonJumpEnabled { get; set; }
        public static ConfigEntry<string> MoonJumpMultiplier { get; set; }
        private static readonly string[] MoonJumpMultiplierList = new string[] { "2x", "3x", "4x", "5x", "10x", "15x", "20x" };
        public static ConfigEntry<bool> PaintballMode { get; set; }
        public static ConfigEntry<bool> ConfettiHeadshots { get; set; }
        public static ConfigEntry<bool> PartyHornIgnoreOcclusion { get; set; }
        public static ConfigEntry<bool> KickedInTheNutsMode { get; set; }
        public static ConfigEntry<string> SavedModPreset { get; set; }
        public static ConfigEntry<KeyboardShortcut> ToggleAllModsHotkey { get; set; }

        internal static ManualLogSource Logger { get; set; }

        internal static bool IsRaid(GameWorld gameWorld)
        {
            return gameWorld != null && (Comfort.Common.Singleton<IBotGame>.Instantiated
                || (gameWorld.TryCast<HideoutGameWorld>() == null && gameWorld.TryCast<NarrateGameWorld>() == null));
        }

        internal static (ConfigEntryBase Entry, object DisabledValue)[] GetManagedModEntries()
        {
            return new (ConfigEntryBase Entry, object DisabledValue)[]
            {
                (Godmode, false),
                (NoFallingDamage, false),
                (Keep1Health, false),
                (IgnoreHeadShotDamage, false),
                (PercentageHeadShotDamageOnly, false),
                (CustomHeadDamageModeVal, 100),
                (CustomDamageModeVal, 100),
                (NoEquipmentDurabilityLoss, false),
                (FasterMedSurgery, false),
                (FasterEatingDrinking, false),
                (HealthPoolMode, false),
                (HealthPoolHeadshotDamagePercent, 100),
                (CODModeToggle, false),
                (StaminaRegenRate, "1x (Normal)"),
                (SecondChanceMode, false),
                (InfiniteAmmo, false),
                (AutoReloadMagazines, false),
                (UnlimitedGrenades, false),
                (NoWeaponJams, false),
                (WeaponRecoilReduction, 0),
                (NoWeaponDurabilityLoss, false),
                (ToggleReloadUnloadSpeed, false),
                (IgnoreEnemyArmor, false),
                (enemyDamageMultiplier, 1f),
                (StormtrooperAimEnabled, false),
                (PlayerMovementSpeedEnabled, false),
                (InfiniteMedicalUses, false),
                (MaxStaminaToggle, false),
                (SkillXpGainMultiplier, "1x"),
                (MaxEnergyToggle, false),
                (MaxHydrationToggle, false),
                (totalWeightReductionPercentage, 100),
                (NoConcussionBlurTunnelVision, false),
                (NoArmorPenalties, false),
                (NoFoliageSlowdown, false),
                (NoSwampSlowdown, false),
                (FasterLootSearch, false),
                (FasterInteractionSpeed, false),
                (UnlimitedKeyUses, false),
                (InstantProductionEnabled, false),
                (InstantConstructionEnabled, false),
                (FreezeRaidTimer, false),
                (SlowRaidTimerEnabled, false),
                (PauseEnabled, false),
                (AutoPauseOnFocusLoss, false),
                (UseAnyExtractionPoint, false),
                (UnlockAnyDoor, false),
                (StoreAnyItemInAnyContainer, false),
                (EnvironmentEnjoyer, false),
                (PredatorModeEnabled, false),
                (OddJobMode, false),
                (TinyEnemies, false),
                (BigHeadMode, false),
                (LaunchModeEnabled, false),
                (TurboFireRateEnabled, false),
                (MoonJumpEnabled, false),
                (PaintballMode, false),
                (ConfettiHeadshots, false),
                (KickedInTheNutsMode, false)
            };
        }

        private static bool IsDisabledValue(object current, object disabled)
        {
            if (current == null || disabled == null)
            {
                return Equals(current, disabled);
            }

            if (current is float cf && disabled is float df)
            {
                return Math.Abs(cf - df) < 0.0001f;
            }

            return Equals(current, disabled);
        }

        internal static void DisableAllMods()
        {
            var entries = GetManagedModEntries();
            var activePairs = new System.Collections.Generic.List<string>();

            for (int i = 0; i < entries.Length; i++)
            {
                ConfigEntryBase entry = entries[i].Entry;
                object disabledVal = entries[i].DisabledValue;
                if (entry == null)
                {
                    continue;
                }

                if (!IsDisabledValue(entry.BoxedValue, disabledVal))
                {
                    string serialized = entry.GetSerializedValue() ?? string.Empty;
                    activePairs.Add($"{entry.Definition.Section}|{entry.Definition.Key}={Uri.EscapeDataString(serialized)}");
                }
            }

            // Only overwrite the saved preset when at least one mod was actually active
            if (activePairs.Count > 0 && SavedModPreset != null)
            {
                SavedModPreset.Value = string.Join(";", activePairs);
            }

            for (int i = 0; i < entries.Length; i++)
            {
                ConfigEntryBase entry = entries[i].Entry;
                if (entry != null && !IsDisabledValue(entry.BoxedValue, entries[i].DisabledValue))
                {
                    entry.BoxedValue = entries[i].DisabledValue;
                }
            }

            TriggerToggleBanner(false);
        }

        internal static bool HasSavedModPreset()
        {
            return SavedModPreset != null && !string.IsNullOrWhiteSpace(SavedModPreset.Value);
        }

        internal static bool HasAnyActiveMod()
        {
            var entries = GetManagedModEntries();
            for (int i = 0; i < entries.Length; i++)
            {
                ConfigEntryBase entry = entries[i].Entry;
                if (entry != null && !IsDisabledValue(entry.BoxedValue, entries[i].DisabledValue))
                {
                    return true;
                }
            }

            return false;
        }

        internal static bool ToggleAllMods()
        {
            if (HasAnyActiveMod())
            {
                DisableAllMods();
                Logger?.LogInfo("DadGamerMode: Disabled all mods via hotkey.");
                return false;
            }

            if (RestoreLastSelectedMods())
            {
                Logger?.LogInfo("DadGamerMode: Restored last selected mods via hotkey.");
                return true;
            }

            return false;
        }

        internal static void TriggerToggleBanner(bool enabled)
        {
            ModToggleHotkeyComponent.ShowBanner(enabled);
        }

        internal static bool RestoreLastSelectedMods()
        {
            if (!HasSavedModPreset())
            {
                return false;
            }

            var entries = GetManagedModEntries();
            var lookup = new System.Collections.Generic.Dictionary<string, ConfigEntryBase>(StringComparer.Ordinal);
            for (int i = 0; i < entries.Length; i++)
            {
                ConfigEntryBase entry = entries[i].Entry;
                if (entry != null)
                {
                    lookup[$"{entry.Definition.Section}|{entry.Definition.Key}"] = entry;
                }
            }

            string[] tokens = SavedModPreset.Value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            int restoredCount = 0;
            for (int i = 0; i < tokens.Length; i++)
            {
                int eqIndex = tokens[i].IndexOf('=');
                if (eqIndex <= 0)
                {
                    continue;
                }

                string id = tokens[i].Substring(0, eqIndex);
                string rawVal = Uri.UnescapeDataString(tokens[i].Substring(eqIndex + 1));
                if (lookup.TryGetValue(id, out ConfigEntryBase entry))
                {
                    try
                    {
                        entry.SetSerializedValue(rawVal);
                        restoredCount++;
                    }
                    catch (Exception e)
                    {
                        Logger?.LogWarning($"DadGamerMode: Could not restore '{id}' = '{rawVal}': {e.Message}");
                    }
                }
            }

            if (restoredCount > 0)
            {
                TriggerToggleBanner(true);
            }

            return restoredCount > 0;
        }

        public override void Load()
        {
            Logger = Log;

            if (!TarkovVersion.CheckEftVersion(Logger, MetadataHelper.GetMetadata(this), Config))
            {
                return;
            }

            const string healthCat = "1. Health & Damage";
            const string codCat = "2. COD Regen";
            const string gunplayCat = "3. Gunplay";
            const string combatCat = "4. Combat & AI";
            const string survivalCat = "5. Movement & Survival";
            const string playerCustomCat = "6. Player Customisation";
            const string lootingCat = "7. Looting Tweaks";
            const string hideoutCat = "8. Hideout";
            const string timerCat = "9. Raid Timer";
            const string pauseCat = "10. Pause";
            const string extractCat = "11. Extract";
            const string miscCat = "12. Misc";

            Godmode = Config.Bind("1. Health", "Godmode", false, new ConfigDescription("Makes you invincible to all damage except fall damage",
                null, new ConfigurationManagerAttributes { Category = healthCat, DispName = "Godmode", IsAdvanced = false, Order = 14 }));

            NoFallingDamage = Config.Bind("3. QOL", "No Falling Damage", false, new ConfigDescription("Removes all falling damage and prevents fall fractures/stuns",
                null, new ConfigurationManagerAttributes { Category = healthCat, DispName = "No Falling Damage", IsAdvanced = false, Order = 13 }));

            Keep1Health = Config.Bind("1. Health", "Keep 1 Health", false, new ConfigDescription("Prevents selected body parts from dropping below 1 HP",
                null, new ConfigurationManagerAttributes { Category = healthCat, DispName = "Keep 1 Health", IsAdvanced = false, Order = 12 }));

            Keep1HealthSelection = Config.Bind("1. Health", "Keep 1 Health Selection", "All", new ConfigDescription("Select which body parts Keep 1 Health protects",
                new AcceptableValueList<string>(Keep1HealthSelectionList), new ConfigurationManagerAttributes { Category = healthCat, DispName = "  • Protected Body Parts", IsAdvanced = false, Order = 11 }));

            IgnoreHeadShotDamage = Config.Bind("1. Health", "Ignore Headshot Damage", false, new ConfigDescription("Ignore incoming headshot damage",
                null, new ConfigurationManagerAttributes { Category = healthCat, DispName = "Ignore Headshot Damage", IsAdvanced = false, Order = 10 }));

            PercentageHeadShotDamageOnly = Config.Bind("1. Health", "Percentage Headshot Damage", false, new ConfigDescription("Scale headshot damage separately (overrides All-Body Damage Taken %)",
                null, new ConfigurationManagerAttributes { Category = healthCat, DispName = "Custom Headshot Damage", IsAdvanced = false, Order = 9 }));

            CustomHeadDamageModeVal = Config.Bind("1. Health", "% Damage Received Value (Only Head)", 100, new ConfigDescription("Headshot damage percentage when Custom Headshot Damage is enabled (0% = no damage, 100% = normal)",
                new AcceptableValueRange<int>(0, 100), new ConfigurationManagerAttributes { Category = healthCat, DispName = "  • Headshot Damage Taken %", IsAdvanced = false, ShowRangeAsPercent = true, Order = 8 }));

            CustomDamageModeVal = Config.Bind("1. Health", "% Damage Received Value (All Body)", 100, new ConfigDescription("Incoming damage percentage across all body parts (0% = no damage, 100% = normal)",
                new AcceptableValueRange<int>(0, 100), new ConfigurationManagerAttributes { Category = healthCat, DispName = "All-Body Damage Taken %", IsAdvanced = false, ShowRangeAsPercent = true, Order = 7 }));

            NoEquipmentDurabilityLoss = Config.Bind(healthCat, "No Equipment Durability Loss", false, new ConfigDescription("Prevents equipped armor, ballistic plates, helmets, and visors from taking durability damage when hit",
                null, new ConfigurationManagerAttributes { Category = healthCat, DispName = "No Equipment Durability Loss", IsAdvanced = false, Order = 6 }));

            FasterMedSurgery = Config.Bind(healthCat, "Faster Med & Surgery", false, new ConfigDescription("Speed up medkits, bandages, splints, stimulators, and CMS/Surv12 surgery kits (changeable mid-raid)",
                null, new ConfigurationManagerAttributes { Category = healthCat, DispName = "Faster Med & Surgery", IsAdvanced = false, Order = 5 }));

            MedSurgerySpeed = Config.Bind(healthCat, "Med & Surgery Speed", "2x Faster", new ConfigDescription("Speed preset when Faster Med & Surgery is enabled",
                new AcceptableValueList<string>(MedSurgerySpeedList), new ConfigurationManagerAttributes { Category = healthCat, DispName = "  • Med & Surgery Speed", IsAdvanced = false, Order = 4 }));

            FasterEatingDrinking = Config.Bind(healthCat, "Faster Eating & Drinking", false, new ConfigDescription("Speed up food and drink animations and consumption (5x faster, changeable mid-raid)",
                null, new ConfigurationManagerAttributes { Category = healthCat, DispName = "Faster Eating & Drinking", IsAdvanced = false, Order = 3 }));

            HealthPoolMode = Config.Bind(healthCat, "Health Pool Mode", false, new ConfigDescription("Total Health Pool mode: prevents instant death when Head or Thorax hits 0 HP; overflow damage spreads across remaining limbs and you only die when all body parts reach 0 HP",
                null, new ConfigurationManagerAttributes { Category = healthCat, DispName = "Health Pool Mode", IsAdvanced = false, Order = 2 }));

            HealthPoolHeadshotDamagePercent = Config.Bind(healthCat, "Health Pool Headshot Damage %", 100, new ConfigDescription("Player-only incoming headshot damage multiplier while Health Pool Mode is active (100 = 100% normal, up to 500 = 500% so headshots hit your total HP pool harder without instant-killing you)",
                new AcceptableValueRange<int>(100, 500), new ConfigurationManagerAttributes { Category = healthCat, DispName = "  • Health Pool Headshot Damage %", IsAdvanced = false, ShowRangeAsPercent = false, Order = 1 }));

            CODModeToggle = Config.Bind("2. COD", "CODMode", false, new ConfigDescription("Gradually regenerates lost health over time after avoiding damage",
                null, new ConfigurationManagerAttributes { Category = codCat, DispName = "Enable COD Mode", IsAdvanced = false, Order = 11 }));

            CODModeHealRate = Config.Bind("2. COD", "CODMode Heal Rate", 10f, new ConfigDescription("Health restored per second while regenerating",
                new AcceptableValueRange<float>(0f, 100f), new ConfigurationManagerAttributes { Category = codCat, DispName = "  • Heal Rate (HP/s)", IsAdvanced = false, ShowRangeAsPercent = false, Order = 10 }));

            CODModeHealWait = Config.Bind("2. COD", "CODMode Heal Wait", 10f, new ConfigDescription("Seconds without taking damage before COD Mode regeneration begins",
                new AcceptableValueRange<float>(0f, 600f), new ConfigurationManagerAttributes { Category = codCat, DispName = "  • Heal Delay (Seconds)", IsAdvanced = false, ShowRangeAsPercent = false, Order = 9 }));

            CODBleedingDamageToggle = Config.Bind("2. COD", "CODMode Bleeding Damage", false, new ConfigDescription("When enabled, bleeding and fractures still apply while COD Mode is active",
                null, new ConfigurationManagerAttributes { Category = codCat, DispName = "  • Keep Bleeds & Fractures", IsAdvanced = false, Order = 8 }));

            CODAutoHealBleeds = Config.Bind("2. COD", "CODMode Auto Heal Bleeds", true, new ConfigDescription("Automatically cure light and heavy bleeding when COD Mode heals",
                null, new ConfigurationManagerAttributes { Category = codCat, DispName = "  • Auto-Heal Bleeds", IsAdvanced = false, Order = 7 }));

            CODAutoHealBrokenLimbs = Config.Bind("2. COD", "CODMode Auto Heal Broken Limbs", true, new ConfigDescription("Automatically heal fractures and restore blacked limbs when COD Mode heals",
                null, new ConfigurationManagerAttributes { Category = codCat, DispName = "  • Auto-Heal Broken Limbs", IsAdvanced = false, Order = 6 }));

            StaminaRegenRate = Config.Bind(codCat, "Stamina regen rate", "1x (Normal)", new ConfigDescription("Multiplies stamina, hands stamina, and oxygen regeneration rate (1x = normal, x2 / x5 / x10 = faster regen)",
                new AcceptableValueList<string>(StaminaRegenRateList), new ConfigurationManagerAttributes { Category = codCat, DispName = "Stamina regen rate", IsAdvanced = false, Order = 5 }));

            SecondChanceMode = Config.Bind(codCat, "Second Chance Mode", false, new ConfigDescription("Saves you once per raid from a lethal hit (gunshots, grenades, claymores, mines, or first sniper hit) by restoring Head/Thorax HP and granting 1.5s grace protection (resets each raid; ignored if Godmode or Keep 1 Health is active)",
                null, new ConfigurationManagerAttributes { Category = codCat, DispName = "Second Chance Mode", IsAdvanced = false, Order = 4 }));

            SecondChanceRestore = Config.Bind(codCat, "Second Chance Restore", "1 HP", new ConfigDescription("HP restored to Head and Thorax when Second Chance Mode triggers (never lowers existing higher HP)",
                new AcceptableValueList<string>(SecondChanceRestoreList), new ConfigurationManagerAttributes { Category = codCat, DispName = "  • Second Chance Restore", IsAdvanced = false, Order = 3 }));

            SecondChanceClearDebuffs = Config.Bind(codCat, "Second Chance Clear Debuffs", true, new ConfigDescription("Clears bleeds, fractures, pain, stun, and concussion when Second Chance Mode triggers",
                null, new ConfigurationManagerAttributes { Category = codCat, DispName = "  • Second Chance Clear Debuffs", IsAdvanced = false, Order = 2 }));

            SecondChanceNotification = Config.Bind(codCat, "Second Chance Notification", true, new ConfigDescription("Shows a brief on-screen popup when Second Chance Mode saves you",
                null, new ConfigurationManagerAttributes { Category = codCat, DispName = "  • Second Chance Notification", IsAdvanced = false, Order = 1 }));

            InfiniteAmmo = Config.Bind(gunplayCat, "Infinite Ammo", false, new ConfigDescription("Currently loaded ammo does not diminish when firing (supports magazines, chambers, revolvers, break-actions, and underbarrel launchers)",
                null, new ConfigurationManagerAttributes { Category = gunplayCat, DispName = "Infinite Ammo", IsAdvanced = false, Order = 10 }));

            AutoReloadMagazines = Config.Bind(gunplayCat, "Auto Reload Magazines", false, new ConfigDescription("Automatically refills magazines returned to your rig, pockets, or bag during a reload even with no loose ammo (skips quick-reload drops)",
                null, new ConfigurationManagerAttributes { Category = gunplayCat, DispName = "Auto Reload Magazines", IsAdvanced = false, Order = 9 }));

            AutoReloadRequiresAmmo = Config.Bind(gunplayCat, "Auto Reload Requires Ammo in Inventory", false, new ConfigDescription("When enabled, Auto Reload Magazines only tops up magazines using compatible loose ammo carried in your inventory and depletes that ammo",
                null, new ConfigurationManagerAttributes { Category = gunplayCat, DispName = "  • Requires ammo in inventory", IsAdvanced = false, Order = 8 }));

            UnlimitedGrenades = Config.Bind(gunplayCat, "Unlimited Grenades", false, new ConfigDescription("Replenishes thrown frag, flashbang, smoke, and impact grenades back to your rig/pockets and keeps hotbar binds (excludes tripwires)",
                null, new ConfigurationManagerAttributes { Category = gunplayCat, DispName = "Unlimited Grenades", IsAdvanced = false, Order = 7 }));

            NoWeaponJams = Config.Bind(gunplayCat, "No Weapon Jams / Malfunctions", false, new ConfigDescription("Prevents weapon jams, misfires, failures to feed/eject, and overheat malfunctions",
                null, new ConfigurationManagerAttributes { Category = gunplayCat, DispName = "No Weapon Jams / Malfunctions", IsAdvanced = false, Order = 6 }));

            WeaponRecoilReduction = Config.Bind(gunplayCat, "Weapon Recoil Reduction (%)", 0, new ConfigDescription("Reduce weapon recoil kick (0% = normal recoil, 100% = zero recoil)",
                new AcceptableValueRange<int>(0, 100), new ConfigurationManagerAttributes { Category = gunplayCat, DispName = "Weapon Recoil Reduction %", IsAdvanced = false, ShowRangeAsPercent = true, Order = 5 }));

            NoWeaponDurabilityLoss = Config.Bind(gunplayCat, "No Weapon Durability Loss", false, new ConfigDescription("Keeps weapons at full condition across shots and prevents overheat wear",
                null, new ConfigurationManagerAttributes { Category = gunplayCat, DispName = "No Weapon Durability Loss", IsAdvanced = false, Order = 4 }));

            ToggleReloadUnloadSpeed = Config.Bind("3. QOL", "Enable Reload/Unload Mag Speed", false, new ConfigDescription("Enable custom magazine reload and unload speed multipliers",
                null, new ConfigurationManagerAttributes { Category = gunplayCat, DispName = "Custom Mag Load/Unload Speed", IsAdvanced = false, Order = 3 }));

            ReloadSpeed = Config.Bind("3. QOL", "Reload Mag Speed", 0.85f, new ConfigDescription("Magazine reload time multiplier (0.85 is normal, lower is faster, 0 is instant)",
                new AcceptableValueRange<float>(0f, 0.85f), new ConfigurationManagerAttributes { Category = gunplayCat, DispName = "  • Reload Time Multiplier", IsAdvanced = false, Order = 2 }));

            UnloadSpeed = Config.Bind("3. QOL", "Unload Mag Speed", 0.3f, new ConfigDescription("Magazine unload time multiplier (0.30 is normal, lower is faster, 0 is instant)",
                new AcceptableValueRange<float>(0f, 0.3f), new ConfigurationManagerAttributes { Category = gunplayCat, DispName = "  • Unload Time Multiplier", IsAdvanced = false, Order = 1 }));

            IgnoreEnemyArmor = Config.Bind(combatCat, "Damage ignores enemy armour", false, new ConfigDescription("All shots and explosions from you ignore enemy armor, helmets, face shields, and ballistic plates, dealing full flesh damage without damaging enemy armor durability",
                null, new ConfigurationManagerAttributes { Category = combatCat, DispName = "Damage ignores enemy armour", IsAdvanced = false, Order = 4 }));

            enemyDamageMultiplier = Config.Bind("3. QOL", "Enemy Damage Multiplier", 1f, new ConfigDescription("Increases damage dealt to enemies (1 is normal; does not increase damage done to you)",
                new AcceptableValueRange<float>(1, 20), new ConfigurationManagerAttributes { Category = combatCat, DispName = "Enemy Damage Multiplier", IsAdvanced = false, Order = 3 }));

            StormtrooperAimEnabled = Config.Bind("3. QOL", "Enemy Stormtrooper Aim", false, new ConfigDescription("Reduces aim accuracy for all AI enemies, including raid bosses (changeable mid-raid)",
                null, new ConfigurationManagerAttributes { Category = combatCat, DispName = "Enemy Stormtrooper Aim", IsAdvanced = false, Order = 2 }));

            StormtrooperAimAccuracy = Config.Bind("3. QOL", "Enemy Aim Accuracy", "50%", new ConfigDescription("Accuracy preset for all enemies when Enemy Stormtrooper Aim is enabled (100% is normal)",
                new AcceptableValueList<string>(StormtrooperAimAccuracyList), new ConfigurationManagerAttributes { Category = combatCat, DispName = "  • Enemy Aim Accuracy", IsAdvanced = false, Order = 1 }));

            PlayerMovementSpeedEnabled = Config.Bind(survivalCat, "Player Movement Speed", false, new ConfigDescription("Multiplies your horizontal walking and sprinting speed (changeable mid-raid)",
                null, new ConfigurationManagerAttributes { Category = survivalCat, DispName = "Player Movement Speed", IsAdvanced = false, Order = 11 }));

            MovementSpeedMultiplier = Config.Bind(survivalCat, "Movement Speed Multiplier", "2x", new ConfigDescription("Speed preset when Player Movement Speed is enabled",
                new AcceptableValueList<string>(MovementSpeedMultiplierList), new ConfigurationManagerAttributes { Category = survivalCat, DispName = "  • Movement Speed Multiplier", IsAdvanced = false, Order = 10 }));

            InfiniteMedicalUses = Config.Bind(survivalCat, "Infinite Medical Item Uses", false, new ConfigDescription("Prevents medkits, splints, painkillers, bandages, and injectors from losing uses or being consumed (single-use items stay in your inventory and hotbar)",
                null, new ConfigurationManagerAttributes { Category = survivalCat, DispName = "Infinite Medical Item Uses", IsAdvanced = false, Order = 9 }));

            MaxStaminaToggle = Config.Bind("3. QOL", "Infinite Stamina", false, new ConfigDescription("Stamina and oxygen never drain",
                null, new ConfigurationManagerAttributes { Category = survivalCat, DispName = "Infinite Stamina", IsAdvanced = false, Order = 8 }));

            MaxEnergyToggle = Config.Bind("3. QOL", "Infinite Energy", false, new ConfigDescription("Energy never drains so no eating is required",
                null, new ConfigurationManagerAttributes { Category = survivalCat, DispName = "Infinite Energy", IsAdvanced = false, Order = 7 }));

            MaxHydrationToggle = Config.Bind("3. QOL", "Infinite Hydration", false, new ConfigDescription("Hydration never drains so no drinking is required",
                null, new ConfigurationManagerAttributes { Category = survivalCat, DispName = "Infinite Hydration", IsAdvanced = false, Order = 6 }));

            totalWeightReductionPercentage = Config.Bind("3. QOL", "Item Total Weight % (100 is normal)", 100, new ConfigDescription("Percentage of normal item weight (100% = normal; set before entering raid)",
                new AcceptableValueRange<int>(0, 100), new ConfigurationManagerAttributes { Category = survivalCat, DispName = "Item Weight %", IsAdvanced = false, ShowRangeAsPercent = true, Order = 5 }));

            NoConcussionBlurTunnelVision = Config.Bind(survivalCat, "No Concussion / Blur / Tunnel Vision", false, new ConfigDescription("Disables grenade concussion, ear-ringing, flashbang stun, screen blur, and tunnel vision effects",
                null, new ConfigurationManagerAttributes { Category = survivalCat, DispName = "No Concussion / Blur / Tunnel Vision", IsAdvanced = false, Order = 4 }));

            NoFoliageSlowdown = Config.Bind(survivalCat, "No foliage slowdown", false, new ConfigDescription("Allows moving through trees, bushes, barbed wire, and other foliage obstacles without being slowed down (changeable mid-raid)",
                null, new ConfigurationManagerAttributes { Category = survivalCat, DispName = "No foliage slowdown", IsAdvanced = false, Order = 3 }));

            NoSwampSlowdown = Config.Bind(survivalCat, "No Swamp slowdown", false, new ConfigDescription("Prevents swamps from slowing your movement down or restricting sprinting/jumping (changeable mid-raid)",
                null, new ConfigurationManagerAttributes { Category = survivalCat, DispName = "No Swamp slowdown", IsAdvanced = false, Order = 2 }));

            NoArmorPenalties = Config.Bind(survivalCat, "No Armor / Rig Speed & Turn Penalties", false, new ConfigDescription("Removes movement speed and mouse turn penalties from armor, rigs, and backpacks",
                null, new ConfigurationManagerAttributes { Category = survivalCat, DispName = "No Armor / Rig Speed & Turn Penalties", IsAdvanced = false, Order = 1 }));

            SkillXpGainMultiplier = Config.Bind(playerCustomCat, "Skill XP Gain Multiplier", "1x", new ConfigDescription("Multiplies in-raid character skill XP gain (1x = normal, up to 50x)",
                new AcceptableValueList<string>(SkillXpGainMultiplierList), new ConfigurationManagerAttributes { Category = playerCustomCat, DispName = "Skill XP Gain Multiplier", IsAdvanced = false, Order = 15 }));

            PhysicalSkillSelection = Config.Bind(playerCustomCat, "Physical Skill", "All Physical", new ConfigDescription("Choose a Physical skill (or All Physical) to set below",
                new AcceptableValueList<string>(PlayerSkillHelpers.PhysicalOptions), new ConfigurationManagerAttributes { Category = playerCustomCat, DispName = "Physical Skill", IsAdvanced = false, Order = 14 }));

            PhysicalSkillLevelInput = Config.Bind(playerCustomCat, "Physical Skill Level", "20", new ConfigDescription("Enter a level (1-20) and click Apply",
                null, new ConfigurationManagerAttributes
                {
                    Category = playerCustomCat,
                    DispName = "  • Set Physical Level (1-20)",
                    IsAdvanced = false,
                    HideDefaultButton = true,
                    Order = 13,
                    CustomDrawer = _ => DrawSkillApplyRow(PhysicalSkillLevelInput, () => PlayerSkillHelpers.ApplySkillCategory("All Physical", PlayerSkillHelpers.PhysicalSkillMap, PhysicalSkillSelection.Value, PhysicalSkillLevelInput.Value, PhysicalSkillLevelInput, PlayerSkillHelpers.SetPhysicalStatus), () => PlayerSkillHelpers.PhysicalStatus, () => PlayerSkillHelpers.PhysicalStatusTime)
                }));

            CombatSkillSelection = Config.Bind(playerCustomCat, "Combat Skill", "All Combat", new ConfigDescription("Choose a Combat skill (or All Combat) to set below",
                new AcceptableValueList<string>(PlayerSkillHelpers.CombatOptions), new ConfigurationManagerAttributes { Category = playerCustomCat, DispName = "Combat Skill", IsAdvanced = false, Order = 12 }));

            CombatSkillLevelInput = Config.Bind(playerCustomCat, "Combat Skill Level", "20", new ConfigDescription("Enter a level (1-20) and click Apply",
                null, new ConfigurationManagerAttributes
                {
                    Category = playerCustomCat,
                    DispName = "  • Set Combat Level (1-20)",
                    IsAdvanced = false,
                    HideDefaultButton = true,
                    Order = 11,
                    CustomDrawer = _ => DrawSkillApplyRow(CombatSkillLevelInput, () => PlayerSkillHelpers.ApplySkillCategory("All Combat", PlayerSkillHelpers.CombatSkillMap, CombatSkillSelection.Value, CombatSkillLevelInput.Value, CombatSkillLevelInput, PlayerSkillHelpers.SetCombatStatus), () => PlayerSkillHelpers.CombatStatus, () => PlayerSkillHelpers.CombatStatusTime)
                }));

            MentalSkillSelection = Config.Bind(playerCustomCat, "Mental Skill", "All Mental", new ConfigDescription("Choose a Mental skill (or All Mental) to set below",
                new AcceptableValueList<string>(PlayerSkillHelpers.MentalOptions), new ConfigurationManagerAttributes { Category = playerCustomCat, DispName = "Mental Skill", IsAdvanced = false, Order = 10 }));

            MentalSkillLevelInput = Config.Bind(playerCustomCat, "Mental Skill Level", "20", new ConfigDescription("Enter a level (1-20) and click Apply",
                null, new ConfigurationManagerAttributes
                {
                    Category = playerCustomCat,
                    DispName = "  • Set Mental Level (1-20)",
                    IsAdvanced = false,
                    HideDefaultButton = true,
                    Order = 9,
                    CustomDrawer = _ => DrawSkillApplyRow(MentalSkillLevelInput, () => PlayerSkillHelpers.ApplySkillCategory("All Mental", PlayerSkillHelpers.MentalSkillMap, MentalSkillSelection.Value, MentalSkillLevelInput.Value, MentalSkillLevelInput, PlayerSkillHelpers.SetMentalStatus), () => PlayerSkillHelpers.MentalStatus, () => PlayerSkillHelpers.MentalStatusTime)
                }));

            PracticalSkillSelection = Config.Bind(playerCustomCat, "Practical Skill", "All Practical", new ConfigDescription("Choose a Practical skill (or All Practical) to set below",
                new AcceptableValueList<string>(PlayerSkillHelpers.PracticalOptions), new ConfigurationManagerAttributes { Category = playerCustomCat, DispName = "Practical Skill", IsAdvanced = false, Order = 8 }));

            PracticalSkillLevelInput = Config.Bind(playerCustomCat, "Practical Skill Level", "20", new ConfigDescription("Enter a level (1-20) and click Apply",
                null, new ConfigurationManagerAttributes
                {
                    Category = playerCustomCat,
                    DispName = "  • Set Practical Level (1-20)",
                    IsAdvanced = false,
                    HideDefaultButton = true,
                    Order = 7,
                    CustomDrawer = _ => DrawSkillApplyRow(PracticalSkillLevelInput, () => PlayerSkillHelpers.ApplySkillCategory("All Practical", PlayerSkillHelpers.PracticalSkillMap, PracticalSkillSelection.Value, PracticalSkillLevelInput.Value, PracticalSkillLevelInput, PlayerSkillHelpers.SetPracticalStatus), () => PlayerSkillHelpers.PracticalStatus, () => PlayerSkillHelpers.PracticalStatusTime)
                }));

            WeaponMasteryTypeSelection = Config.Bind(playerCustomCat, "Weapon Mastery Type", "All Weapons", new ConfigDescription("Choose a weapon type (or All Weapons) to set mastery level below",
                new AcceptableValueList<string>(PlayerSkillHelpers.WeaponTypeOptions), new ConfigurationManagerAttributes { Category = playerCustomCat, DispName = "Weapon Mastery Type", IsAdvanced = false, Order = 6 }));

            WeaponMasteryLevelInput = Config.Bind(playerCustomCat, "Weapon Mastery Level", "3", new ConfigDescription("Enter a mastery level (1-3) and click Apply",
                null, new ConfigurationManagerAttributes
                {
                    Category = playerCustomCat,
                    DispName = "  • Set Mastery Level (1-3)",
                    IsAdvanced = false,
                    HideDefaultButton = true,
                    Order = 5,
                    CustomDrawer = _ => DrawSkillApplyRow(WeaponMasteryLevelInput, () => PlayerSkillHelpers.ApplyWeaponMastery(WeaponMasteryTypeSelection.Value, WeaponMasteryLevelInput.Value), () => PlayerSkillHelpers.MasteryStatus, () => PlayerSkillHelpers.MasteryStatusTime, 1)
                }));

            TraderRepSelection = Config.Bind(playerCustomCat, "Trader Reputation", "All Traders", new ConfigDescription("Choose a trader (or All Traders) to set standing/reputation below (client-side only; not persistent across server restarts)",
                new AcceptableValueList<string>(PlayerSkillHelpers.TraderOptions), new ConfigurationManagerAttributes { Category = playerCustomCat, DispName = "Trader Reputation", IsAdvanced = false, Order = 4 }));

            TraderRepInput = Config.Bind(playerCustomCat, "Trader Rep Value", "1.0", new ConfigDescription("Enter a trader reputation value (-2.0 to 10.0) and click Apply (client-side only; not persistent across server restarts)",
                null, new ConfigurationManagerAttributes
                {
                    Category = playerCustomCat,
                    DispName = "  • Set Trader Rep",
                    IsAdvanced = false,
                    HideDefaultButton = true,
                    Order = 3,
                    CustomDrawer = _ => DrawSkillApplyRow(TraderRepInput, () => PlayerSkillHelpers.ApplyTraderRep(TraderRepSelection.Value, TraderRepInput.Value), () => PlayerSkillHelpers.RepStatus, () => PlayerSkillHelpers.RepStatusTime, 6)
                }));

            UnlockTraderSelection = Config.Bind(playerCustomCat, "Unlock Trader", "All Traders", new ConfigDescription("Choose a locked trader (or All Traders) to unlock in the trader menu (client-side only; not permanently saved to the server profile, though auto-reapplied on profile load while installed)",
                new AcceptableValueList<string>(PlayerSkillHelpers.TraderOptions), new ConfigurationManagerAttributes { Category = playerCustomCat, DispName = "Unlock Trader", IsAdvanced = false, Order = 2 }));

            UnlockTraderApply = Config.Bind(playerCustomCat, "Apply Trader Unlock", false, new ConfigDescription("Click Apply to unlock the selected trader (client-side only; not persistent on the server profile)",
                null, new ConfigurationManagerAttributes
                {
                    Category = playerCustomCat,
                    DispName = "  • Apply Trader Unlock",
                    IsAdvanced = false,
                    HideDefaultButton = true,
                    Order = 1,
                    CustomDrawer = _ =>
                    {
                        GUILayout.BeginHorizontal();
                        if (GUILayout.Button("Apply", GUILayout.MinWidth(90f), GUILayout.ExpandWidth(true)))
                        {
                            PlayerSkillHelpers.ApplyTraderUnlock(UnlockTraderSelection.Value);
                        }
                        if (!string.IsNullOrEmpty(PlayerSkillHelpers.UnlockTraderStatus) && Time.unscaledTime - PlayerSkillHelpers.UnlockTraderStatusTime < 4f)
                        {
                            GUILayout.Label(PlayerSkillHelpers.UnlockTraderStatus, GUILayout.ExpandWidth(false));
                        }
                        GUILayout.EndHorizontal();
                    }
                }));

            UnlockedTraderIds = Config.Bind(playerCustomCat, "Unlocked Trader IDs", string.Empty, new ConfigDescription("Internal persisted list of trader IDs unlocked via Unlock Trader",
                null, new ConfigurationManagerAttributes { Category = playerCustomCat, Browsable = false, IsAdvanced = true, Order = 0 }));

            FasterLootSearch = Config.Bind("3. QOL", "Faster Loot Search", false, new ConfigDescription("Speed up searching containers, rigs, pockets, and backpacks (changeable mid-raid)",
                null, new ConfigurationManagerAttributes { Category = lootingCat, DispName = "Faster Loot Search", IsAdvanced = false, Order = 5 }));

            LootSearchSpeed = Config.Bind("3. QOL", "Loot Search Speed", "2x Faster", new ConfigDescription("Search speed preset when Faster Loot Search is enabled",
                new AcceptableValueList<string>(LootSearchSpeedList), new ConfigurationManagerAttributes { Category = lootingCat, DispName = "  • Loot Search Speed", IsAdvanced = false, Order = 4 }));

            FasterInteractionSpeed = Config.Bind(lootingCat, "Faster Container / Key Interaction", false, new ConfigDescription("Speed up opening containers and unlocking/opening doors (changeable mid-raid)",
                null, new ConfigurationManagerAttributes { Category = lootingCat, DispName = "Faster Container / Key Speed", IsAdvanced = false, Order = 3 }));

            InteractionSpeed = Config.Bind(lootingCat, "Container / Key Interaction Speed", "2x Faster", new ConfigDescription("Speed preset when Faster Container / Key Speed is enabled",
                new AcceptableValueList<string>(InteractionSpeedList), new ConfigurationManagerAttributes { Category = lootingCat, DispName = "  • Container / Key Speed", IsAdvanced = false, Order = 2 }));

            UnlimitedKeyUses = Config.Bind(lootingCat, "Unlimited Key & Keycard Uses", false, new ConfigDescription("Prevents keys and door keycards from losing uses or being discarded when unlocking",
                null, new ConfigurationManagerAttributes { Category = lootingCat, DispName = "Unlimited Key & Keycard Uses", IsAdvanced = false, Order = 1 }));

            InstantProductionEnabled = Config.Bind("3. QOL", "Instant Production", false, new ConfigDescription("Produce hideout crafting items instantly (excludes Bitcoin farm and fuel)",
                null, new ConfigurationManagerAttributes { Category = hideoutCat, DispName = "Instant Production", IsAdvanced = false, Order = 2 }));

            InstantConstructionEnabled = Config.Bind("3. QOL", "Instant Construction", false, new ConfigDescription("Construct and upgrade hideout areas instantly",
                null, new ConfigurationManagerAttributes { Category = hideoutCat, DispName = "Instant Construction", IsAdvanced = false, Order = 1 }));

            FreezeRaidTimer = Config.Bind(timerCat, "Freeze Raid Timer", false, new ConfigDescription("Completely stops the raid countdown timer so you never go MIA (takes precedence over Slow Raid Timer)",
                null, new ConfigurationManagerAttributes { Category = timerCat, DispName = "Freeze Raid Timer", IsAdvanced = false, Order = 3 }));

            SlowRaidTimerEnabled = Config.Bind(timerCat, "Slow Raid Timer", false, new ConfigDescription("Slows down the raid countdown timer by the selected multiplier (overridden if Freeze Raid Timer is enabled)",
                null, new ConfigurationManagerAttributes { Category = timerCat, DispName = "Slow Raid Timer", IsAdvanced = false, Order = 2 }));

            RaidTimerSlowdown = Config.Bind(timerCat, "Raid Timer Speed", "2x Slower", new ConfigDescription("Countdown slowdown preset when Slow Raid Timer is enabled",
                new AcceptableValueList<string>(RaidTimerSlowdownList), new ConfigurationManagerAttributes { Category = timerCat, DispName = "  • Raid Timer Speed", IsAdvanced = false, Order = 1 }));

            PauseEnabled = Config.Bind("4. Pause", "Enable Pause", false, new ConfigDescription("Enable the full game pause hotkey during raids (disabled in Hideout)",
                null, new ConfigurationManagerAttributes { Category = pauseCat, DispName = "Enable Pause", IsAdvanced = false, Order = 6 }));

            AutoPauseOnFocusLoss = Config.Bind("4. Pause", "Auto-Pause on Alt-Tab", false, new ConfigDescription("Automatically pause the raid when the game loses window focus (press Pause Hotkey to resume)",
                null, new ConfigurationManagerAttributes { Category = pauseCat, DispName = "Auto-Pause on Alt-Tab", IsAdvanced = false, Order = 5 }));

            PauseHotkey = Config.Bind("4. Pause", "Pause Hotkey", new KeyboardShortcut(KeyCode.End), new ConfigDescription("Hotkey to pause and unpause the entire game and raid timer",
                null, new ConfigurationManagerAttributes { Category = pauseCat, DispName = "Pause Hotkey", IsAdvanced = false, Order = 4 }));

            PauseAudio = Config.Bind("4. Pause", "Mute Audio When Paused", true, new ConfigDescription("Mute all game audio while paused",
                null, new ConfigurationManagerAttributes { Category = pauseCat, DispName = "Mute Audio When Paused", IsAdvanced = false, Order = 3 }));

            ShowPauseOverlay = Config.Bind("4. Pause", "Show Pause Banner", true, new ConfigDescription("Show a PAUSED overlay banner while paused",
                null, new ConfigurationManagerAttributes { Category = pauseCat, DispName = "Show Pause Banner", IsAdvanced = false, Order = 2 }));

            PauseBannerPosition = Config.Bind("4. Pause", "Pause Banner Position", "Top", new ConfigDescription("Choose where the PAUSED banner appears on screen (Top, Center, or Bottom)",
                new AcceptableValueList<string>(PauseBannerPositionList), new ConfigurationManagerAttributes { Category = pauseCat, DispName = "  • Pause Banner Position", IsAdvanced = false, Order = 1 }));

            UseAnyExtractionPoint = Config.Bind(extractCat, "Use any extraction point", false, new ConfigDescription("Allows extracting solo from any active PMC, Scav, or Co-op extraction point regardless of spawn side or faction",
                null, new ConfigurationManagerAttributes { Category = extractCat, DispName = "Use any extraction point", IsAdvanced = false, Order = 1 }));

            UnlockMapsSelection = Config.Bind(miscCat, "Unlock maps", "All Maps", new ConfigDescription("Select an individual map (or All Maps) to clear 'Route Unknown' and unlock it, then click Apply below",
                new AcceptableValueList<string>(MapUnlockHelpers.MapOptions), new ConfigurationManagerAttributes { Category = miscCat, DispName = "Unlock maps", IsAdvanced = false, Order = 29 }));

            UnlockMapsApply = Config.Bind(miscCat, "Apply Map Unlock", false, new ConfigDescription("Click Apply to unlock the map selected in 'Unlock maps' (persists across raids and restarts)",
                null, new ConfigurationManagerAttributes
                {
                    Category = miscCat,
                    DispName = "  • Apply Map Unlock",
                    IsAdvanced = false,
                    HideDefaultButton = true,
                    Order = 28,
                    CustomDrawer = _ =>
                    {
                        GUILayout.BeginHorizontal();
                        if (GUILayout.Button("Apply", GUILayout.MinWidth(90f), GUILayout.ExpandWidth(true)))
                        {
                            MapUnlockHelpers.ApplySelection(UnlockMapsSelection.Value);
                        }
                        if (!string.IsNullOrEmpty(MapUnlockHelpers.LastStatusMessage) && Time.unscaledTime - MapUnlockHelpers.LastStatusTime < 4f)
                        {
                            GUILayout.Label(MapUnlockHelpers.LastStatusMessage, GUILayout.ExpandWidth(false));
                        }
                        GUILayout.EndHorizontal();
                    }
                }));

            UnlockedMapIds = Config.Bind(miscCat, "Unlocked Map IDs", string.Empty, new ConfigDescription("Internal persisted list of map IDs unlocked via Unlock maps",
                null, new ConfigurationManagerAttributes { Category = miscCat, Browsable = false, IsAdvanced = true, Order = 27 }));

            WeatherSelection = Config.Bind(miscCat, "Weather Changer", "Clear Day", new ConfigDescription("Select a weather preset and click Apply below while in a raid",
                new AcceptableValueList<string>(WeatherAndTimeHelpers.WeatherOptions), new ConfigurationManagerAttributes { Category = miscCat, DispName = "Weather", IsAdvanced = false, Order = 26 }));

            WeatherApply = Config.Bind(miscCat, "Apply Weather", false, new ConfigDescription("Click Apply to change the current in-raid weather immediately",
                null, new ConfigurationManagerAttributes
                {
                    Category = miscCat,
                    DispName = "  • Apply Weather",
                    IsAdvanced = false,
                    HideDefaultButton = true,
                    Order = 25,
                    CustomDrawer = _ =>
                    {
                        GUILayout.BeginHorizontal();
                        if (GUILayout.Button("Apply", GUILayout.MinWidth(90f), GUILayout.ExpandWidth(true)))
                        {
                            WeatherAndTimeHelpers.ApplyWeather(WeatherSelection.Value);
                        }
                        if (!string.IsNullOrEmpty(WeatherAndTimeHelpers.WeatherStatus) && Time.unscaledTime - WeatherAndTimeHelpers.WeatherStatusTime < 4f)
                        {
                            GUILayout.Label(WeatherAndTimeHelpers.WeatherStatus, GUILayout.ExpandWidth(false));
                        }
                        GUILayout.EndHorizontal();
                    }
                }));

            TimeOfDaySelection = Config.Bind(miscCat, "In-Game Time", "12:00 (Midday / Day)", new ConfigDescription("Select an in-game time of day (3-hour blocks on 24-hour clock) and click Apply below without affecting the raid countdown timer",
                new AcceptableValueList<string>(WeatherAndTimeHelpers.TimeOfDayOptions), new ConfigurationManagerAttributes { Category = miscCat, DispName = "In-Game Time", IsAdvanced = false, Order = 24 }));

            TimeOfDayApply = Config.Bind(miscCat, "Apply In-Game Time", false, new ConfigDescription("Click Apply to change the in-game sun/sky time without affecting your raid extract timer",
                null, new ConfigurationManagerAttributes
                {
                    Category = miscCat,
                    DispName = "  • Apply In-Game Time",
                    IsAdvanced = false,
                    HideDefaultButton = true,
                    Order = 23,
                    CustomDrawer = _ =>
                    {
                        GUILayout.BeginHorizontal();
                        if (GUILayout.Button("Apply", GUILayout.MinWidth(90f), GUILayout.ExpandWidth(true)))
                        {
                            WeatherAndTimeHelpers.ApplyTimeOfDay(TimeOfDaySelection.Value);
                        }
                        if (!string.IsNullOrEmpty(WeatherAndTimeHelpers.TimeStatus) && Time.unscaledTime - WeatherAndTimeHelpers.TimeStatusTime < 4f)
                        {
                            GUILayout.Label(WeatherAndTimeHelpers.TimeStatus, GUILayout.ExpandWidth(false));
                        }
                        GUILayout.EndHorizontal();
                    }
                }));

            UnlockAnyDoor = Config.Bind(miscCat, "Unlock any door", false, new ConfigDescription("Unlock any key-locked or keycard door, trunk, or locked container without needing the key or keycard in your inventory (excludes non-key power/map-edge doors)",
                null, new ConfigurationManagerAttributes { Category = miscCat, DispName = "Unlock any door", IsAdvanced = false, Order = 22 }));

            StoreAnyItemInAnyContainer = Config.Bind(miscCat, "Store any item in any container", false, new ConfigDescription("Removes item type restrictions on storage containers (secure containers, cases, rigs, backpacks, and pockets) so any item that physically fits can be stored",
                null, new ConfigurationManagerAttributes { Category = miscCat, DispName = "Store any item in any container", IsAdvanced = false, Order = 21 }));

            EnvironmentEnjoyer = Config.Bind(miscCat, "Environment Enjoyer", false, new ConfigDescription("Disables trees and bushes during raids for clear sightlines and higher FPS (changeable mid-raid)",
                null, new ConfigurationManagerAttributes { Category = miscCat, DispName = "Environment Enjoyer", IsAdvanced = false, Order = 20 }));

            PredatorModeEnabled = Config.Bind(miscCat, "Predator Mode", false, new ConfigDescription("Enable full-screen thermal and night vision cycling during raids without equipping goggles (resets to Normal on raid exit)",
                null, new ConfigurationManagerAttributes { Category = miscCat, DispName = "Predator Mode", IsAdvanced = false, Order = 19 }));

            PredatorModeHotkey = Config.Bind(miscCat, "Predator Mode Hotkey", new KeyboardShortcut(KeyCode.H), new ConfigDescription("Hotkey to cycle Normal -> White Hot -> Black Hot -> Fusion -> Rainbow -> Green NVG -> White-Phosphor NVG",
                null, new ConfigurationManagerAttributes { Category = miscCat, DispName = "  • Vision Cycle Hotkey", IsAdvanced = false, Order = 18 }));

            PredatorModeBanner = Config.Bind(miscCat, "Show Vision Mode Banner", true, new ConfigDescription("Show a brief on-screen vision mode name popup when cycling Predator Mode presets",
                null, new ConfigurationManagerAttributes { Category = miscCat, DispName = "  • Show Vision Mode Name Popup", IsAdvanced = false, Order = 17 }));

            OddJobMode = Config.Bind(miscCat, "Odd Job Mode", false, new ConfigDescription("Shrinks your player height, gear, and equipped weapons proportionally while compensating movement speed (changeable mid-raid)",
                null, new ConfigurationManagerAttributes { Category = miscCat, DispName = "Odd Job Mode", IsAdvanced = false, Order = 16 }));

            OddJobHeightPercent = Config.Bind(miscCat, "Odd Job Height %", 25, new ConfigDescription("Player height percentage when Odd Job Mode is enabled (20% = lowest safe height, 50% = half height)",
                new AcceptableValueRange<int>(20, 50), new ConfigurationManagerAttributes { Category = miscCat, DispName = "  • Odd Job Height %", IsAdvanced = false, ShowRangeAsPercent = true, Order = 15 }));

            TinyEnemies = Config.Bind(miscCat, "Tiny Enemies", false, new ConfigDescription("Shrinks all enemies, their gear, weapons, and hitboxes proportionally (changeable mid-raid)",
                null, new ConfigurationManagerAttributes { Category = miscCat, DispName = "Tiny Enemies", IsAdvanced = false, Order = 14 }));

            TinyEnemiesHeightPercent = Config.Bind(miscCat, "Tiny Enemies Height %", 25, new ConfigDescription("Enemy height percentage when Tiny Enemies is enabled (20% = tiny, 50% = half height)",
                new AcceptableValueRange<int>(20, 50), new ConfigurationManagerAttributes { Category = miscCat, DispName = "  • Tiny Enemies Height %", IsAdvanced = false, ShowRangeAsPercent = true, Order = 13 }));

            BigHeadMode = Config.Bind(miscCat, "Big Head Mode", false, new ConfigDescription("Enlarges enemy heads, helmets, and head hitboxes without affecting the player (changeable mid-raid)",
                null, new ConfigurationManagerAttributes { Category = miscCat, DispName = "Big Head Mode (Enemies Only)", IsAdvanced = false, Order = 12 }));

            BigHeadSize = Config.Bind(miscCat, "Big Head Size", "3x", new ConfigDescription("Enemy head and hitbox size multiplier when Big Head Mode is enabled",
                new AcceptableValueList<string>(BigHeadSizeList), new ConfigurationManagerAttributes { Category = miscCat, DispName = "  • Big Head Size", IsAdvanced = false, Order = 11 }));

            LaunchModeEnabled = Config.Bind(miscCat, "Launch Mode (Super Ragdoll)", false, new ConfigDescription("Launches killed enemies backwards and slightly upward with force for comic ragdoll knockback",
                null, new ConfigurationManagerAttributes { Category = miscCat, DispName = "Launch Mode (Super Ragdoll)", IsAdvanced = false, Order = 10 }));

            LaunchModePower = Config.Bind(miscCat, "Ragdoll Launch Power", "10x", new ConfigDescription("Ragdoll knockback power when Launch Mode is enabled",
                new AcceptableValueList<string>(LaunchModePowerList), new ConfigurationManagerAttributes { Category = miscCat, DispName = "  • Ragdoll Launch Power", IsAdvanced = false, Order = 9 }));

            TurboFireRateEnabled = Config.Bind(miscCat, "Turbo Fire Rate", false, new ConfigDescription("Increases your weapon full-auto and semi-auto fire rate (changeable mid-raid)",
                null, new ConfigurationManagerAttributes { Category = miscCat, DispName = "Turbo Fire Rate", IsAdvanced = false, Order = 8 }));

            TurboFireRateBonusPercent = Config.Bind(miscCat, "Fire Rate Boost %", 0, new ConfigDescription("Fire rate boost percentage when Turbo Fire Rate is enabled (0 = weapon's normal fire rate, 100 = +100% / 2x, 500 = +500% / 6x)",
                new AcceptableValueRange<int>(0, 500), new ConfigurationManagerAttributes { Category = miscCat, DispName = "  • Fire Rate Boost %", IsAdvanced = false, ShowRangeAsPercent = false, Order = 7 }));

            MoonJumpEnabled = Config.Bind(miscCat, "Moon Jump", false, new ConfigDescription("Multiplies player jump height with built-in low-gravity slow fall and fall damage protection",
                null, new ConfigurationManagerAttributes { Category = miscCat, DispName = "Moon Jump", IsAdvanced = false, Order = 6 }));

            MoonJumpMultiplier = Config.Bind(miscCat, "Moon Jump Multiplier", "2x", new ConfigDescription("Jump height multiplier when Moon Jump is enabled",
                new AcceptableValueList<string>(MoonJumpMultiplierList), new ConfigurationManagerAttributes { Category = miscCat, DispName = "  • Moon Jump Multiplier", IsAdvanced = false, Order = 5 }));

            PaintballMode = Config.Bind(miscCat, "Paintball Mode", false, new ConfigDescription("All gunfire and explosive grenade blasts/shrapnel leave bright multi-colored GoldenEye-style paint splats on walls, objects, and enemies",
                null, new ConfigurationManagerAttributes { Category = miscCat, DispName = "Paintball Mode", IsAdvanced = false, Order = 4 }));

            ConfettiHeadshots = Config.Bind(miscCat, "Confetti Headshots", false, new ConfigDescription("Headshot kills burst upward into colorful fluttering confetti and play a spatial party horn heard up to 200m away",
                null, new ConfigurationManagerAttributes { Category = miscCat, DispName = "Confetti Headshots", IsAdvanced = false, Order = 3 }));

            PartyHornIgnoreOcclusion = Config.Bind(miscCat, "Party Horn Ignores Occlusion", true, new ConfigDescription("Allows distant Confetti Headshot party horns (up to 200m) to remain audible without wall or terrain muffling",
                null, new ConfigurationManagerAttributes { Category = miscCat, DispName = "  • Party Horn Ignores Occlusion", IsAdvanced = false, Order = 2 }));

            KickedInTheNutsMode = Config.Bind(miscCat, "Kicked in the Nuts Mode", false, new ConfigDescription("Pitch-shifts all AI dialogue lines (Scavs, PMCs, Raiders, Rogues, and Bosses) so everyone sounds hilariously squeaky",
                null, new ConfigurationManagerAttributes { Category = miscCat, DispName = "Kicked in the Nuts Mode", IsAdvanced = false, Order = 1 }));

            SavedModPreset = Config.Bind(miscCat, "Saved Mod Preset", string.Empty, new ConfigDescription("Internal persisted snapshot of your last active DadGamerMode settings before clicking Disable All",
                null, new ConfigurationManagerAttributes { Category = miscCat, Browsable = false, IsAdvanced = true, Order = 0 }));

            ToggleAllModsHotkey = Config.Bind(miscCat, "Toggle All Mods Hotkey", KeyboardShortcut.Empty, new ConfigDescription("Hotkey to toggle all DadGamerMode mods off and restore your last selected mods",
                null, new ConfigurationManagerAttributes { Category = miscCat, Browsable = false, IsAdvanced = true, Order = 0 }));

            AddComponent<ModToggleHotkeyComponent>();

            NoArmorPenalties.SettingChanged += (_, _) => RecalculateEquipmentParamsPatch.RefreshLocalPlayerEquipmentParams();
            NoFoliageSlowdown.SettingChanged += (_, _) => MovementSurvivalHelpers.RefreshLocalPlayerEnvironmentalState();
            NoSwampSlowdown.SettingChanged += (_, _) => MovementSurvivalHelpers.RefreshLocalPlayerEnvironmentalState();
            EnvironmentEnjoyer.SettingChanged += (_, _) => EnvironmentEnjoyerComponent.ApplySettingChanged();
            FasterInteractionSpeed.SettingChanged += (_, _) => LootingTweaksHelpers.ApplyContainerOpenDelay();
            InteractionSpeed.SettingChanged += (_, _) => LootingTweaksHelpers.ApplyContainerOpenDelay();
            UseAnyExtractionPoint.SettingChanged += (_, _) => ExtractHelpers.RefreshInRaid();

            new NewGamePatch().Enable();
            new ApplyDamage().Enable();
            new ChangeHealthPatch().Enable();
            new DestroyBodyPartPatch().Enable();
            new DoPainPatch().Enable();
            new DoFracturePatch().Enable();
            new FractureStartedPatch().Enable();
            new PainStartedPatch().Enable();
            new BleedingStartedPatch().Enable();
            new RestoreBodyPartPatch().Enable();
            new ItemContextInteractionsHealAvailablePatch().Enable();
            new ItemContextInteractionsIsActivePatch().Enable();
            new ItemContextInteractionsIsInteractivePatch().Enable();
            new ItemUiContextUseItemPatch().Enable();
            new GamePlayerOwnerMakeBindActionPatch().Enable();
            new HealthBarButtonOnPointerEnterPatch().Enable();
            new HealthBarButtonOnDropPatch().Enable();
            new PlayerHealthControllerApplyItemListPatch().Enable();
            new PlayerHealthControllerApplyItemSinglePatch().Enable();
            new SurgicalDoMedEffectPatch().Enable();
            new SurgicalMedEffectRestoredPatch().Enable();
            new TryToKillAfterDestroyPartPatch().Enable();
            new KillPatch().Enable();
            new ArmorApplyDurabilityDamagePatch().Enable();
            new ArmorApplyExplosionDurabilityDamagePatch().Enable();
            new ArmorTryShatterPatch().Enable();
            new MedsControllerSpawnPatch().Enable();
            new DoMedEffectPatch().Enable();
            new MedEffectRegularUpdatePatch().Enable();
            new MedEffectResiduePatch().Enable();
            new MedEffectRemoveItemPatch().Enable();
            new PhysicalStaminaRestorationPatch().Enable();
            new PhysicalHandsRestorationPatch().Enable();
            new PhysicalOxygenRestorationPatch().Enable();
            new OnWeightUpdatedPatch().Enable();
            new StormtrooperAimPatch().Enable();
            new StormtrooperEndTargetPatch().Enable();
            new ProceedDamageThroughArmorPatch().Enable();
            new SetShotStatusPatch().Enable();
            new ShotIsShotDeflectedByHeavyArmorPatch().Enable();
            new ApplyExplosionDamageToArmorPatch().Enable();
            new WeaponAllowMalfunctionPatch().Enable();
            new FirearmGetTotalMalfunctionChancePatch().Enable();
            new WeaponRecoilPatch().Enable();
            new WeaponDurabilityLossPatch().Enable();
            new WeaponOnShotDurabilityPatch().Enable();
            new FireOperationProcessSingleShotPatch().Enable();
            new FireCylinderMagPrepareShotPatch().Enable();
            new FireOnlyBarrelPrepareShotPatch().Enable();
            new LauncherFireOnFireEventPatch().Enable();
            new ReloadExternalMagResultRunPatch().Enable();
            new ReloadExternalMagSwitchToIdlingPatch().Enable();
            new PlayerThrowGrenadePatch().Enable();
            new DiscardResultRaiseEventsPatch().Enable();
            new DoContusionPatch().Enable();
            new DoStunPatch().Enable();
            new EffectsUpdateRadialBlurPatch().Enable();
            new EffectsControllerUpdatePatch().Enable();
            new EmptyEffectUpdateRadialBlurPatch().Enable();
            new EmptyEffectControllerUpdatePatch().Enable();
            new RecalculateEquipmentParamsPatch().Enable();
            new MovementDisablesVaultingByObstaclesPatch().Enable();
            new ObstacleColliderTriggerEnterPatch().Enable();
            new MovementRefreshObstacleRestrictionsPatch().Enable();
            new MovementAddStateSpeedLimitPatch().Enable();
            new MovementAddTimedStateSpeedLimitPatch().Enable();
            new MovementChangeSpeedLimitPatch().Enable();
            new MovementChangeTimedSpeedLimitPatch().Enable();
            new BarbedWireAddPenaltyPatch().Enable();
            new SearchInstantPatch().Enable();
            new SearchAttentionSpeedPatch().Enable();
            new SearchBuffSpeedPatch().Enable();
            new WorldInteractiveSmoothOpenPatch().Enable();
            new KeycardDoorSmoothOpenPatch().Enable();
            new LootableContainerSmoothOpenPatch().Enable();
            new WorldInteractiveUnlockOperationPatch().Enable();
            new KeycardDoorUnlockOperationPatch().Enable();
            new InitAllExfiltrationPointsPatch().Enable();
            new EligiblePointsByStringPatch().Enable();
            new ExfilInfiltrationMatchPatch().Enable();
            new ScavExfilInfiltrationMatchPatch().Enable();
            new SharedExfilInfiltrationMatchPatch().Enable();
            new ScavCooperationUpdateStatusPatch().Enable();
            new ScavCooperationMetPatch().Enable();
            new UnlockAnyDoorPatch().Enable();
            new UnlockAnyKeycardDoorPatch().Enable();
            new UnlockAnyCardReaderPatch().Enable();
            new StoreAnyItemInContainerPatch().Enable();
            new SkillXpGainMultiplierPatch().Enable();
            new MapUnlockSetProfilePatch().Enable();
            new MapUnlockRebuildLocationViewsPatch().Enable();
            new PredatorCameraNightVisionPatch().Enable();
            new PredatorCameraThermalVisionPatch().Enable();
            new PlayerMovementSpeedPatch().Enable();
            new OddJobHeadBumpPatch().Enable();
            new OddJobCanStandAtPatch().Enable();
            new MoonJumpPatch().Enable();
            new MoonJumpSlowFallPatch().Enable();
            new TurboFireRatePatch().Enable();
            new TurboSingleFireRatePatch().Enable();
            new LaunchModePlayerOnDeadPatch().Enable();
            new PaintballAddEffectEmitPatch().Enable();
            new PaintballPlayerApplyShotPatch().Enable();
            new ConfettiHeadshotPatch().Enable();
            new SqueakyVoiceSpeechPatch().Enable();
            new SqueakyVoiceBetterSourceReleasePatch().Enable();
            new InstantUpdatePatch().Enable();
            new RDPrint.DadGamerMode.Patches.InstantConstructionPatch().Enable();
            new RDPrint.DadGamerMode.Patches.InstantConstructionInitPatch().Enable();
            new RDPrint.DadGamerMode.Patches.PauseTickListenerUpdatePatch().Enable();
            new RDPrint.DadGamerMode.Patches.PauseTickListenerFixedUpdatePatch().Enable();
            new RDPrint.DadGamerMode.Patches.PauseTickListenerLateUpdatePatch().Enable();
            new RDPrint.DadGamerMode.Patches.PauseHealthUpdatePatch().Enable();
            new RDPrint.DadGamerMode.Patches.PauseEndByTimerPatch().Enable();
            new RDPrint.DadGamerMode.Patches.PauseGameTimerPastTimePatch().Enable();
            new RDPrint.DadGamerMode.Patches.PauseTimerPanelPatch().Enable();

            ConfigMenuStyleHelpers.TryEnable();
        }

        private static void DrawSkillApplyRow(
            ConfigEntry<string> entry,
            Action onApply,
            Func<string> getStatus,
            Func<float> getStatusTime,
            int maxLength = 2)
        {
            GUILayout.BeginHorizontal();
            string current = entry.Value ?? string.Empty;
            string edited = GUILayout.TextField(current, maxLength, GUILayout.Width(50f));
            if (!string.Equals(edited, current, StringComparison.Ordinal))
            {
                entry.Value = edited;
            }
            if (GUILayout.Button("Apply", GUILayout.MinWidth(70f), GUILayout.ExpandWidth(true)))
            {
                onApply?.Invoke();
            }
            string status = getStatus != null ? getStatus() : string.Empty;
            if (!string.IsNullOrEmpty(status) && getStatusTime != null && Time.unscaledTime - getStatusTime() < 4f)
            {
                GUILayout.Label(status, GUILayout.ExpandWidth(false));
            }
            GUILayout.EndHorizontal();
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
                SecondChanceHelpers.ResetRaidState();
                AmmoAndGrenadeHelpers.ResetRaidState();
                CODModeComponent.Enable(__instance);
                MaxStaminaComponent.Enable(__instance);
                HydrationComponent.Enable(__instance);
                EnergyComponent.Enable(__instance);
                NoFallingDamageComponent.Enable(__instance);
                MagReloadSpeed.Enable(__instance);
                PauseComponent.Enable(__instance);
                PredatorVisionComponent.Enable(__instance);
                EnvironmentEnjoyerComponent.Enable(__instance);
                ArcadeComponent.Enable(__instance);
                PartyAndPaintComponent.Enable(__instance);
                LootingTweaksHelpers.ApplyContainerOpenDelay();
                RecalculateEquipmentParamsPatch.RefreshLocalPlayerEquipmentParams();
            }
        }
    }

    internal class ModToggleHotkeyComponent : MonoBehaviour
    {
        private const float BannerDurationSeconds = 2f;

        private static string _bannerText = string.Empty;
        private static float _bannerRemaining;
        private static bool _bannerEnabled;
        private GUIStyle _bannerStyle;

        public ModToggleHotkeyComponent(IntPtr pointer) : base(pointer)
        {
        }

        internal static void ShowBanner(bool enabled)
        {
            _bannerEnabled = enabled;
            _bannerText = enabled ? "Dad Gamer Mode Enabled" : "Dad Gamer Mode Disabled";
            _bannerRemaining = BannerDurationSeconds;
        }

        private void Update()
        {
            if (_bannerRemaining > 0f)
            {
                _bannerRemaining = Mathf.Max(0f, _bannerRemaining - Time.unscaledDeltaTime);
                if (_bannerRemaining <= 0f)
                {
                    _bannerText = string.Empty;
                }
            }

            if (ConfigMenuStyleHelpers.IsCapturingToggleHotkey)
            {
                if (!ConfigMenuStyleHelpers.IsConfigManagerDisplaying())
                {
                    ConfigMenuStyleHelpers.SetCapturingToggleHotkey(false);
                }
                return;
            }

            KeyboardShortcut shortcut = dadGamerPlugin.ToggleAllModsHotkey.Value;
            if (shortcut.MainKey == KeyCode.None)
            {
                return;
            }

            // Only suppress while actively focused inside an F12 ConfigurationManager text field
            if (ConfigMenuStyleHelpers.IsConfigManagerDisplaying() && GUIUtility.keyboardControl > 0)
            {
                return;
            }

            if (shortcut.IsDown())
            {
                dadGamerPlugin.ToggleAllMods();
            }
        }

        private void OnGUI()
        {
            if (_bannerRemaining <= 0f || string.IsNullOrEmpty(_bannerText))
            {
                return;
            }

            int prevDepth = GUI.depth;
            GUI.depth = -1000;

            if (_bannerStyle == null)
            {
                _bannerStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 16,
                    fontStyle = FontStyle.Bold
                };
            }

            _bannerStyle.normal.textColor = _bannerEnabled
                ? new Color(0.55f, 1f, 0.62f, 1f)
                : new Color(1f, 0.55f, 0.55f, 1f);

            const float width = 320f;
            const float height = 38f;
            float x = (Screen.width - width) * 0.5f;
            float y = 28f;

            GUI.Box(new Rect(x, y, width, height), string.Empty, GUI.skin.box);
            GUI.Label(new Rect(x, y, width, height), _bannerText, _bannerStyle);
            GUI.depth = prevDepth;
        }
    }
}