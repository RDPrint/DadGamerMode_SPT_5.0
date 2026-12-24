using System;
using System.Reflection;
using RDPrint.DadGamerMode;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class StaminaRegenHelpers
    {
        internal static float GetRegenMultiplier()
        {
            string rate = dadGamerPlugin.StaminaRegenRate.Value;
            if (string.Equals(rate, "x10", StringComparison.OrdinalIgnoreCase)
                || string.Equals(rate, "10x", StringComparison.OrdinalIgnoreCase))
            {
                return 10f;
            }
            if (string.Equals(rate, "x5", StringComparison.OrdinalIgnoreCase)
                || string.Equals(rate, "5x", StringComparison.OrdinalIgnoreCase))
            {
                return 5f;
            }
            if (string.Equals(rate, "x2", StringComparison.OrdinalIgnoreCase)
                || string.Equals(rate, "2x", StringComparison.OrdinalIgnoreCase))
            {
                return 2f;
            }

            return 1f;
        }

        internal static bool IsLocalPhysical(Physical physical)
        {
            return physical != null && physical._player != null && physical._player.IsYourPlayer;
        }
    }

    internal class PhysicalStaminaRestorationPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Physical), nameof(Physical.GetStaminaRestorationFunc));
        }

        [PatchPostfix]
        private static void Postfix(Physical __instance, ref float __result)
        {
            try
            {
                if (!StaminaRegenHelpers.IsLocalPhysical(__instance))
                {
                    return;
                }

                float mult = StaminaRegenHelpers.GetRegenMultiplier();
                if (mult > 1f)
                {
                    __result *= mult;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class PhysicalHandsRestorationPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Physical), nameof(Physical.GetHandsRestorationFunc));
        }

        [PatchPostfix]
        private static void Postfix(Physical __instance, ref float __result)
        {
            try
            {
                if (!StaminaRegenHelpers.IsLocalPhysical(__instance))
                {
                    return;
                }

                float mult = StaminaRegenHelpers.GetRegenMultiplier();
                if (mult > 1f)
                {
                    __result *= mult;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class PhysicalOxygenRestorationPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Physical), nameof(Physical.GetOxygenRestorationFunc));
        }

        [PatchPostfix]
        private static void Postfix(Physical __instance, ref float __result)
        {
            try
            {
                if (!StaminaRegenHelpers.IsLocalPhysical(__instance))
                {
                    return;
                }

                float mult = StaminaRegenHelpers.GetRegenMultiplier();
                if (mult > 1f)
                {
                    __result *= mult;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }
}
