using System;
using System.Reflection;
using Comfort.Common;
using RDPrint.DadGamerMode;
using EFT;
using EFT.InventoryLogic.Operations;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class LootSearchHelpers
    {
        internal static bool IsInstantMode()
        {
            return string.Equals(dadGamerPlugin.LootSearchSpeed.Value, "Instant", StringComparison.OrdinalIgnoreCase);
        }

        internal static float GetSpeedMultiplier()
        {
            string speed = dadGamerPlugin.LootSearchSpeed.Value;
            if (string.Equals(speed, "2x Faster", StringComparison.OrdinalIgnoreCase))
            {
                return 2f;
            }
            if (string.Equals(speed, "5x Faster", StringComparison.OrdinalIgnoreCase))
            {
                return 5f;
            }
            if (string.Equals(speed, "10x Faster", StringComparison.OrdinalIgnoreCase))
            {
                return 10f;
            }

            return 1f;
        }

        internal static bool IsLocalPlayerProfile(Profile profile)
        {
            if (profile == null || !Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance == null)
            {
                return false;
            }

            Player mainPlayer = Singleton<GameWorld>.Instance.MainPlayer;
            if (mainPlayer == null)
            {
                return false;
            }

            return string.Equals(mainPlayer.ProfileId, profile.ProfileId, StringComparison.Ordinal);
        }

        internal static bool IsLocalPlayerSkills(SkillManager skills)
        {
            if (skills == null || !Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance == null)
            {
                return false;
            }

            Player mainPlayer = Singleton<GameWorld>.Instance.MainPlayer;
            if (mainPlayer == null || mainPlayer.Skills == null)
            {
                return false;
            }

            return mainPlayer.Skills.Pointer == skills.Pointer;
        }
    }

    internal class SearchInstantPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(SinglePlayerSearchContentOperation), nameof(SinglePlayerSearchContentOperation.ExecuteInternal));
        }

        [PatchPrefix]
        private static void Prefix(SinglePlayerSearchContentOperation __instance)
        {
            try
            {
                if (!dadGamerPlugin.FasterLootSearch.Value || !LootSearchHelpers.IsInstantMode())
                {
                    return;
                }

                if (__instance != null && LootSearchHelpers.IsLocalPlayerProfile(__instance._profile))
                {
                    __instance.Instant = true;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class SearchAttentionSpeedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(SkillManager), "get_AttentionLootSpeedValue");
        }

        [PatchPostfix]
        private static void Postfix(SkillManager __instance, ref float __result)
        {
            try
            {
                if (!dadGamerPlugin.FasterLootSearch.Value || LootSearchHelpers.IsInstantMode())
                {
                    return;
                }

                if (!LootSearchHelpers.IsLocalPlayerSkills(__instance))
                {
                    return;
                }

                float multiplier = LootSearchHelpers.GetSpeedMultiplier();
                if (multiplier > 1f)
                {
                    // Base search divisor is (1 + AttentionLootSpeedValue), so adjust to achieve an exact Nx total rate
                    __result = (multiplier - 1f) + (multiplier * __result);
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class SearchBuffSpeedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(SkillManager), "get_SearchBuffSpeedValue");
        }

        [PatchPostfix]
        private static void Postfix(SkillManager __instance, ref float __result)
        {
            try
            {
                if (!dadGamerPlugin.FasterLootSearch.Value || LootSearchHelpers.IsInstantMode())
                {
                    return;
                }

                if (!LootSearchHelpers.IsLocalPlayerSkills(__instance))
                {
                    return;
                }

                float multiplier = LootSearchHelpers.GetSpeedMultiplier();
                if (multiplier > 1f)
                {
                    __result = multiplier * __result;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }
}
