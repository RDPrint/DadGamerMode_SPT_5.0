using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class PlayerSkillHelpers
    {
        internal const int MinSkillLevel = 1;
        internal const int MaxSkillLevel = 20;

        internal static bool IsApplyingInternalSkillChange { get; private set; }

        internal static readonly (string Name, ESkillId Id)[] PhysicalSkillMap = new[]
        {
            ("Endurance", ESkillId.Endurance),
            ("Strength", ESkillId.Strength),
            ("Vitality", ESkillId.Vitality),
            ("Health", ESkillId.Health),
            ("Stress Resistance", ESkillId.StressResistance),
            ("Metabolism", ESkillId.Metabolism),
            ("Immunity", ESkillId.Immunity)
        };

        internal static readonly (string Name, ESkillId Id)[] CombatSkillMap = new[]
        {
            ("Pistol", ESkillId.Pistol),
            ("Revolver", ESkillId.Revolver),
            ("SMG", ESkillId.SMG),
            ("Assault", ESkillId.Assault),
            ("Shotgun", ESkillId.Shotgun),
            ("Sniper", ESkillId.Sniper),
            ("LMG", ESkillId.LMG),
            ("HMG", ESkillId.HMG),
            ("Launcher", ESkillId.Launcher),
            ("Attached Launcher", ESkillId.AttachedLauncher),
            ("Throwing", ESkillId.Throwing),
            ("Melee", ESkillId.Melee),
            ("DMR", ESkillId.DMR),
            ("Recoil Control", ESkillId.RecoilControl),
            ("Aim Drills", ESkillId.AimDrills),
            ("Troubleshooting", ESkillId.TroubleShooting)
        };

        internal static readonly (string Name, ESkillId Id)[] MentalSkillMap = new[]
        {
            ("Perception", ESkillId.Perception),
            ("Intellect", ESkillId.Intellect),
            ("Attention", ESkillId.Attention),
            ("Charisma", ESkillId.Charisma),
            ("Memory", ESkillId.Memory)
        };

        internal static readonly (string Name, ESkillId Id)[] PracticalSkillMap = new[]
        {
            ("Covert Movement", ESkillId.CovertMovement),
            ("Prone Movement", ESkillId.ProneMovement),
            ("Mag Drills", ESkillId.MagDrills),
            ("Search", ESkillId.Search),
            ("Surgery", ESkillId.Surgery),
            ("Light Vests", ESkillId.LightVests),
            ("Heavy Vests", ESkillId.HeavyVests),
            ("Weapon Maintenance", ESkillId.WeaponTreatment),
            ("Hideout Management", ESkillId.HideoutManagement),
            ("Crafting", ESkillId.Crafting)
        };

        internal static readonly string[] PhysicalOptions = BuildOptions("All Physical", PhysicalSkillMap);
        internal static readonly string[] CombatOptions = BuildOptions("All Combat", CombatSkillMap);
        internal static readonly string[] MentalOptions = BuildOptions("All Mental", MentalSkillMap);
        internal static readonly string[] PracticalOptions = BuildOptions("All Practical", PracticalSkillMap);

        internal static readonly string[] WeaponTypeOptions = new[]
        {
            "All Weapons",
            "Assault Rifles",
            "Assault Carbines",
            "SMGs",
            "Shotguns",
            "Marksman Rifles",
            "Sniper Rifles",
            "Machine Guns",
            "Pistols",
            "Revolvers",
            "Grenade Launchers"
        };

        internal static readonly string[] TraderOptions = new[]
        {
            "All Traders",
            "Prapor",
            "Therapist",
            "Fence",
            "Skier",
            "Peacekeeper",
            "Mechanic",
            "Ragman",
            "Jaeger",
            "Lightkeeper",
            "Ref",
            "BTR Driver"
        };

        internal static string PhysicalStatus { get; private set; } = string.Empty;
        internal static float PhysicalStatusTime { get; private set; } = -10f;
        internal static string CombatStatus { get; private set; } = string.Empty;
        internal static float CombatStatusTime { get; private set; } = -10f;
        internal static string MentalStatus { get; private set; } = string.Empty;
        internal static float MentalStatusTime { get; private set; } = -10f;
        internal static string PracticalStatus { get; private set; } = string.Empty;
        internal static float PracticalStatusTime { get; private set; } = -10f;
        internal static string MasteryStatus { get; private set; } = string.Empty;
        internal static float MasteryStatusTime { get; private set; } = -10f;
        internal static string RepStatus { get; private set; } = string.Empty;
        internal static float RepStatusTime { get; private set; } = -10f;
        internal static string UnlockTraderStatus { get; private set; } = string.Empty;
        internal static float UnlockTraderStatusTime { get; private set; } = -10f;

        private static string[] BuildOptions(string allLabel, (string Name, ESkillId Id)[] map)
        {
            string[] options = new string[map.Length + 1];
            options[0] = allLabel;
            for (int i = 0; i < map.Length; i++)
            {
                options[i + 1] = map[i].Name;
            }
            return options;
        }

        internal static float GetSkillXpMultiplier()
        {
            string mult = dadGamerPlugin.SkillXpGainMultiplier.Value;
            if (string.Equals(mult, "50x", StringComparison.OrdinalIgnoreCase))
            {
                return 50f;
            }
            if (string.Equals(mult, "20x", StringComparison.OrdinalIgnoreCase))
            {
                return 20f;
            }
            if (string.Equals(mult, "10x", StringComparison.OrdinalIgnoreCase))
            {
                return 10f;
            }
            if (string.Equals(mult, "5x", StringComparison.OrdinalIgnoreCase))
            {
                return 5f;
            }
            if (string.Equals(mult, "2x", StringComparison.OrdinalIgnoreCase))
            {
                return 2f;
            }
            return 1f;
        }

        internal static void ApplySkillCategory(
            string allLabel,
            (string Name, ESkillId Id)[] map,
            string selection,
            string rawLevelText,
            BepInEx.Configuration.ConfigEntry<string> levelEntry,
            Action<string> setStatus)
        {
            try
            {
                if (!int.TryParse((rawLevelText ?? string.Empty).Trim(), out int parsed))
                {
                    setStatus("Enter 1-20");
                    return;
                }

                int level = Mathf.Clamp(parsed, MinSkillLevel, MaxSkillLevel);
                if (levelEntry != null)
                {
                    levelEntry.Value = level.ToString();
                }

                List<ESkillId> targets = new List<ESkillId>();
                if (string.Equals(selection, allLabel, StringComparison.OrdinalIgnoreCase))
                {
                    for (int i = 0; i < map.Length; i++)
                    {
                        targets.Add(map[i].Id);
                    }
                }
                else
                {
                    for (int i = 0; i < map.Length; i++)
                    {
                        if (string.Equals(selection, map[i].Name, StringComparison.OrdinalIgnoreCase))
                        {
                            targets.Add(map[i].Id);
                            break;
                        }
                    }
                }

                if (targets.Count == 0)
                {
                    setStatus("Unknown skill");
                    return;
                }

                int updated = 0;
                IsApplyingInternalSkillChange = true;
                try
                {
                    GetSkillManagers(out SkillManager sessionSkills, out SkillManager playerSkills);
                    if (sessionSkills != null)
                    {
                        updated += ApplyToSkillManager(sessionSkills, targets, level);
                    }
                    if (playerSkills != null && (sessionSkills == null || playerSkills.Pointer != sessionSkills.Pointer))
                    {
                        updated += ApplyToSkillManager(playerSkills, targets, level);
                    }
                }
                finally
                {
                    IsApplyingInternalSkillChange = false;
                }

                setStatus(updated == 0 ? "Load profile first" : $"Set {selection} -> Lv.{level}");
            }
            catch (Exception e)
            {
                dadGamerPlugin.Logger?.LogError($"DadGamerMode: ApplySkillCategory failed: {e}");
                setStatus("Failed (see log)");
            }
        }

        internal static void ApplyWeaponMastery(string weaponTypeSelection, string rawLevelText)
        {
            try
            {
                if (!int.TryParse((rawLevelText ?? string.Empty).Trim(), out int parsed))
                {
                    SetMasteryStatus("Enter 1-3");
                    return;
                }

                int level = Mathf.Clamp(parsed, 1, 3);
                if (dadGamerPlugin.WeaponMasteryLevelInput != null)
                {
                    dadGamerPlugin.WeaponMasteryLevelInput.Value = level.ToString();
                }

                GlobalConfiguration globalCfg = Singleton<GlobalConfiguration>.Instantiated
                    ? Singleton<GlobalConfiguration>.Instance
                    : null;
                if (globalCfg == null || globalCfg.Mastering == null)
                {
                    SetMasteryStatus("Load game first");
                    return;
                }

                GetSkillManagers(out SkillManager sessionSkills, out SkillManager playerSkills);
                if (sessionSkills == null && playerSkills == null)
                {
                    SetMasteryStatus("Load profile first");
                    return;
                }

                string targetWeapClass = MapWeaponTypeToClass(weaponTypeSelection);
                bool allWeapons = string.IsNullOrEmpty(targetWeapClass);
                ItemFactory factory = Singleton<ItemFactory>.Instantiated ? Singleton<ItemFactory>.Instance : null;

                int updated = 0;
                IsApplyingInternalSkillChange = true;
                try
                {
                    var groups = globalCfg.Mastering;
                    for (int i = 0; i < groups.Length; i++)
                    {
                        GlobalConfiguration.MasteringGroup group = groups[i];
                        if (group == null || string.IsNullOrEmpty(group.Id))
                        {
                            continue;
                        }

                        if (!allWeapons && !GroupMatchesWeaponClass(group, targetWeapClass, factory))
                        {
                            continue;
                        }

                        float targetExp = level <= 1
                            ? 0f
                            : (level == 2 ? group.Level2 : (group.Level2 + group.Level3));

                        if (sessionSkills != null)
                        {
                            ApplyMasteryToManager(sessionSkills, group, targetExp);
                            updated++;
                        }
                        if (playerSkills != null && (sessionSkills == null || playerSkills.Pointer != sessionSkills.Pointer))
                        {
                            ApplyMasteryToManager(playerSkills, group, targetExp);
                            updated++;
                        }
                    }
                }
                finally
                {
                    IsApplyingInternalSkillChange = false;
                }

                SetMasteryStatus(updated > 0 ? $"Set {weaponTypeSelection} -> Lv.{level}" : "No matching weapons");
            }
            catch (Exception e)
            {
                dadGamerPlugin.Logger?.LogError($"DadGamerMode: ApplyWeaponMastery failed: {e}");
                SetMasteryStatus("Failed (see log)");
            }
        }

        internal static void ApplyTraderRep(string traderSelection, string rawRepText)
        {
            try
            {
                if (!double.TryParse((rawRepText ?? string.Empty).Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double rep))
                {
                    SetRepStatus("Enter valid number");
                    return;
                }

                rep = Math.Clamp(rep, -2.0, 10.0);
                if (dadGamerPlugin.TraderRepInput != null)
                {
                    dadGamerPlugin.TraderRepInput.Value = rep.ToString("0.##", CultureInfo.InvariantCulture);
                }

                Profile profile = GetActiveProfile();
                if (profile == null || profile.TradersInfo == null)
                {
                    SetRepStatus("Load profile first");
                    return;
                }

                string targetId = GetTraderId(traderSelection);
                bool allTraders = string.Equals(traderSelection, "All Traders", StringComparison.OrdinalIgnoreCase);

                int updated = 0;
                foreach (var kvp in profile.TradersInfo)
                {
                    Profile.TraderInfo info = kvp.Value;
                    if (info == null)
                    {
                        continue;
                    }

                    string idStr = kvp.Key.ToString();
                    if (!allTraders && !string.Equals(idStr, targetId, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    info.SetStanding(rep);
                    info.UpdateLevel();
                    updated++;
                }

                SetRepStatus(updated > 0 ? $"Set {traderSelection} -> {rep:0.##}" : "Trader not found");
            }
            catch (Exception e)
            {
                dadGamerPlugin.Logger?.LogError($"DadGamerMode: ApplyTraderRep failed: {e}");
                SetRepStatus("Failed (see log)");
            }
        }

        internal static void ApplyTraderUnlock(string traderSelection)
        {
            try
            {
                List<string> ids = new List<string>();
                if (string.Equals(traderSelection, "All Traders", StringComparison.OrdinalIgnoreCase))
                {
                    for (int i = 1; i < TraderOptions.Length; i++)
                    {
                        string id = GetTraderId(TraderOptions[i]);
                        if (!string.IsNullOrEmpty(id))
                        {
                            ids.Add(id);
                        }
                    }
                }
                else
                {
                    string id = GetTraderId(traderSelection);
                    if (!string.IsNullOrEmpty(id))
                    {
                        ids.Add(id);
                    }
                }

                if (ids.Count == 0)
                {
                    SetUnlockTraderStatus("Unknown trader");
                    return;
                }

                PersistUnlockedTraderIds(ids);

                Profile profile = GetActiveProfile();
                if (profile == null || profile.TradersInfo == null)
                {
                    SetUnlockTraderStatus("Saved - applies on load");
                    return;
                }

                int unlocked = UnlockTraderIdsOnProfile(profile, ids);
                SetUnlockTraderStatus(unlocked > 0 ? $"Unlocked: {traderSelection}" : $"Already unlocked: {traderSelection}");
            }
            catch (Exception e)
            {
                dadGamerPlugin.Logger?.LogError($"DadGamerMode: ApplyTraderUnlock failed: {e}");
                SetUnlockTraderStatus("Failed (see log)");
            }
        }

        internal static void SyncPersistedTraderUnlocks(Profile profile)
        {
            if (profile == null || profile.TradersInfo == null || dadGamerPlugin.UnlockedTraderIds == null)
            {
                return;
            }

            string raw = dadGamerPlugin.UnlockedTraderIds.Value;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return;
            }

            string[] ids = raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (ids.Length > 0)
            {
                UnlockTraderIdsOnProfile(profile, ids);
            }
        }

        private static int UnlockTraderIdsOnProfile(Profile profile, IEnumerable<string> ids)
        {
            int count = 0;
            HashSet<string> targetSet = new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);
            foreach (var kvp in profile.TradersInfo)
            {
                Profile.TraderInfo info = kvp.Value;
                if (info == null)
                {
                    continue;
                }

                if (targetSet.Contains(kvp.Key.ToString()) && !info.Unlocked)
                {
                    info.SetUnlocked(true);
                    count++;
                }
            }
            return count;
        }

        private static void PersistUnlockedTraderIds(IEnumerable<string> newIds)
        {
            if (dadGamerPlugin.UnlockedTraderIds == null)
            {
                return;
            }

            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string existing = dadGamerPlugin.UnlockedTraderIds.Value;
            if (!string.IsNullOrWhiteSpace(existing))
            {
                foreach (string part in existing.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    set.Add(part.Trim());
                }
            }

            foreach (string id in newIds)
            {
                if (!string.IsNullOrEmpty(id))
                {
                    set.Add(id);
                }
            }

            dadGamerPlugin.UnlockedTraderIds.Value = string.Join(",", set);
        }

        internal static void SetPhysicalStatus(string msg) { PhysicalStatus = msg; PhysicalStatusTime = Time.unscaledTime; }
        internal static void SetCombatStatus(string msg) { CombatStatus = msg; CombatStatusTime = Time.unscaledTime; }
        internal static void SetMentalStatus(string msg) { MentalStatus = msg; MentalStatusTime = Time.unscaledTime; }
        internal static void SetPracticalStatus(string msg) { PracticalStatus = msg; PracticalStatusTime = Time.unscaledTime; }
        private static void SetMasteryStatus(string msg) { MasteryStatus = msg; MasteryStatusTime = Time.unscaledTime; }
        private static void SetRepStatus(string msg) { RepStatus = msg; RepStatusTime = Time.unscaledTime; }
        private static void SetUnlockTraderStatus(string msg) { UnlockTraderStatus = msg; UnlockTraderStatusTime = Time.unscaledTime; }

        private static Profile GetActiveProfile()
        {
            TarkovApplication app = Singleton<TarkovApplication>.Instantiated
                ? Singleton<TarkovApplication>.Instance
                : UnityEngine.Object.FindFirstObjectByType<TarkovApplication>();
            if (app != null && app.Session != null && app.Session.Profile != null)
            {
                return app.Session.Profile;
            }

            if (Singleton<GameWorld>.Instantiated)
            {
                return Singleton<GameWorld>.Instance?.MainPlayer?.Profile;
            }

            return null;
        }

        private static void GetSkillManagers(out SkillManager sessionSkills, out SkillManager playerSkills)
        {
            TarkovApplication app = Singleton<TarkovApplication>.Instantiated
                ? Singleton<TarkovApplication>.Instance
                : UnityEngine.Object.FindFirstObjectByType<TarkovApplication>();
            sessionSkills = app != null && app.Session != null && app.Session.Profile != null
                ? app.Session.Profile.Skills
                : null;

            playerSkills = Singleton<GameWorld>.Instantiated
                ? Singleton<GameWorld>.Instance?.MainPlayer?.Skills
                : null;
        }

        private static int ApplyToSkillManager(SkillManager manager, List<ESkillId> targets, int level)
        {
            int count = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                Skill skill = manager.GetSkill(targets[i]);
                if (skill != null)
                {
                    skill.SetLevel(level);
                    count++;
                }
            }
            return count;
        }

        private static void ApplyMasteryToManager(SkillManager manager, GlobalConfiguration.MasteringGroup group, float exp)
        {
            if (manager.Mastering != null && manager.Mastering.TryGetValue(group.Id, out Mastering existing) && existing != null)
            {
                existing.SetCurrent(exp, false);
            }
            else
            {
                manager.MasterNewWeapon(group, exp, 0);
            }
        }

        private static string MapWeaponTypeToClass(string selection)
        {
            if (string.Equals(selection, "Assault Rifles", StringComparison.OrdinalIgnoreCase)) return "assaultRifle";
            if (string.Equals(selection, "Assault Carbines", StringComparison.OrdinalIgnoreCase)) return "assaultCarbine";
            if (string.Equals(selection, "SMGs", StringComparison.OrdinalIgnoreCase)) return "smg";
            if (string.Equals(selection, "Shotguns", StringComparison.OrdinalIgnoreCase)) return "shotgun";
            if (string.Equals(selection, "Marksman Rifles", StringComparison.OrdinalIgnoreCase)) return "marksmanRifle";
            if (string.Equals(selection, "Sniper Rifles", StringComparison.OrdinalIgnoreCase)) return "sniperRifle";
            if (string.Equals(selection, "Machine Guns", StringComparison.OrdinalIgnoreCase)) return "machinegun";
            if (string.Equals(selection, "Pistols", StringComparison.OrdinalIgnoreCase)) return "pistol";
            if (string.Equals(selection, "Revolvers", StringComparison.OrdinalIgnoreCase)) return "revolver";
            if (string.Equals(selection, "Grenade Launchers", StringComparison.OrdinalIgnoreCase)) return "grenadeLauncher";
            return string.Empty;
        }

        private static bool GroupMatchesWeaponClass(GlobalConfiguration.MasteringGroup group, string targetClass, ItemFactory factory)
        {
            if (factory == null || factory.ItemTemplates == null || group.Templates == null)
            {
                return false;
            }

            for (int i = 0; i < group.Templates.Length; i++)
            {
                string tplId = group.Templates[i];
                if (string.IsNullOrEmpty(tplId))
                {
                    continue;
                }

                if (factory.ItemTemplates.TryGetValue(tplId, out ItemTemplate tpl) && tpl != null)
                {
                    WeaponTemplate wt = tpl.TryCast<WeaponTemplate>();
                    if (wt != null && string.Equals(wt.weapClass, targetClass, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static string GetTraderId(string traderName)
        {
            if (string.Equals(traderName, "Prapor", StringComparison.OrdinalIgnoreCase)) return Profile.TraderInfo.PRAPOR_TRADER_ID;
            if (string.Equals(traderName, "Therapist", StringComparison.OrdinalIgnoreCase)) return Profile.TraderInfo.TERAPEVT_TRADER_ID;
            if (string.Equals(traderName, "Fence", StringComparison.OrdinalIgnoreCase)) return Profile.TraderInfo.FENCE_ID;
            if (string.Equals(traderName, "Skier", StringComparison.OrdinalIgnoreCase)) return Profile.TraderInfo.SKIER_ID;
            if (string.Equals(traderName, "Peacekeeper", StringComparison.OrdinalIgnoreCase)) return Profile.TraderInfo.PEACEKEEPER_ID;
            if (string.Equals(traderName, "Mechanic", StringComparison.OrdinalIgnoreCase)) return Profile.TraderInfo.MECHANIC_TRADER_ID;
            if (string.Equals(traderName, "Ragman", StringComparison.OrdinalIgnoreCase)) return Profile.TraderInfo.RAGMAN_TRADER_ID;
            if (string.Equals(traderName, "Jaeger", StringComparison.OrdinalIgnoreCase)) return Profile.TraderInfo.JAEGER_TRADER_ID;
            if (string.Equals(traderName, "Lightkeeper", StringComparison.OrdinalIgnoreCase)) return Profile.TraderInfo.LIGHT_KEEPER_TRADER_ID;
            if (string.Equals(traderName, "Ref", StringComparison.OrdinalIgnoreCase)) return Profile.TraderInfo.ARENA_MANAGER_TRADER_ID;
            if (string.Equals(traderName, "BTR Driver", StringComparison.OrdinalIgnoreCase)) return Profile.TraderInfo.BTR_TRADER_ID;
            return string.Empty;
        }
    }

    internal class SkillXpGainMultiplierPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BaseSkill), nameof(BaseSkill.SetCurrent), new[] { typeof(float), typeof(bool) });
        }

        [PatchPrefix]
        private static void Prefix(BaseSkill __instance, ref float value)
        {
            try
            {
                if (PlayerSkillHelpers.IsApplyingInternalSkillChange || __instance == null)
                {
                    return;
                }

                float mult = PlayerSkillHelpers.GetSkillXpMultiplier();
                if (mult <= 1.0001f || value <= __instance.Current)
                {
                    return;
                }

                Player mainPlayer = Singleton<GameWorld>.Instantiated ? Singleton<GameWorld>.Instance?.MainPlayer : null;
                if (mainPlayer == null || mainPlayer.Skills == null)
                {
                    return;
                }

                Skill localSkill = mainPlayer.Skills.GetSkill(__instance.Id);
                if (localSkill == null || localSkill.Pointer != __instance.Pointer)
                {
                    return;
                }

                float delta = value - __instance.Current;
                value = __instance.Current + (delta * mult);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }
}
