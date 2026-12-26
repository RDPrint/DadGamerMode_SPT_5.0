using System;
using System.Reflection;
using RDPrint.DadGamerMode;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class MedsSpeedHelpers
    {
        internal const float InstantMultiplier = 25f;
        internal const float FoodDrinkMultiplier = 5f;

        internal static float GetMedSurgeryMultiplier()
        {
            string speed = dadGamerPlugin.MedSurgerySpeed.Value;
            if (string.Equals(speed, "Instant", StringComparison.OrdinalIgnoreCase))
            {
                return InstantMultiplier;
            }
            if (string.Equals(speed, "10x Faster", StringComparison.OrdinalIgnoreCase))
            {
                return 10f;
            }
            if (string.Equals(speed, "5x Faster", StringComparison.OrdinalIgnoreCase))
            {
                return 5f;
            }
            if (string.Equals(speed, "2x Faster", StringComparison.OrdinalIgnoreCase))
            {
                return 2f;
            }

            return 1f;
        }

        internal static float GetMultiplierForItem(Item item)
        {
            if (item == null)
            {
                return 1f;
            }

            if (item.TryCast<FoodDrink>() != null)
            {
                return dadGamerPlugin.FasterEatingDrinking.Value ? FoodDrinkMultiplier : 1f;
            }

            return dadGamerPlugin.FasterMedSurgery.Value ? GetMedSurgeryMultiplier() : 1f;
        }
    }

    internal class MedsControllerSpawnPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.MedsController), nameof(Player.MedsController.Spawn));
        }

        [PatchPrefix]
        private static void Prefix(Player.MedsController __instance, ref float animationSpeed)
        {
            try
            {
                if (__instance == null || __instance._player == null || !__instance._player.IsYourPlayer)
                {
                    return;
                }

                float multiplier = MedsSpeedHelpers.GetMultiplierForItem(__instance._item);
                if (multiplier > 1f)
                {
                    animationSpeed *= multiplier;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class DoMedEffectPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.DoMedEffect));
        }

        [PatchPostfix]
        private static void Postfix(ActiveHealthController __instance, Item item, IHealthEffect __result)
        {
            try
            {
                if (__result == null || !HealthHelpers.IsLocalPlayer(__instance))
                {
                    return;
                }

                ActiveHealthController.MedEffect medEffect = __result.TryCast<ActiveHealthController.MedEffect>();
                if (medEffect == null)
                {
                    return;
                }

                float multiplier = MedsSpeedHelpers.GetMultiplierForItem(item);
                if (multiplier <= 1f)
                {
                    return;
                }

                float factor = 1f / multiplier;
                const float minSegment = 0.02f;

                float delay = medEffect.DelayTime > 0f ? Mathf.Max(minSegment, medEffect.DelayTime * factor) : 0f;
                float buildUp = medEffect.BuildUpTime > 0f ? Mathf.Max(minSegment, medEffect.BuildUpTime * factor) : 0f;
                float work = medEffect.WorkStateTime > 0f ? Mathf.Max(minSegment, medEffect.WorkStateTime * factor) : 0f;
                float residue = medEffect.ResidueStateTime > 0f ? Mathf.Max(minSegment, medEffect.ResidueStateTime * factor) : 0f;

                medEffect.DelayTime = delay;
                medEffect.BuildUpTime = buildUp;
                medEffect.WorkStateTime = work;
                medEffect.ResidueStateTime = residue;

                switch (medEffect.State)
                {
                    case EEffectState.Added:
                        medEffect._stateTime = delay;
                        break;
                    case EEffectState.Started:
                        medEffect._stateTime = work;
                        if (work > 0f)
                        {
                            medEffect.SetHealthRatesPerSecond(
                                medEffect._healthPoints / work,
                                medEffect._energyPoints / work,
                                medEffect._hydrationPoints / work,
                                0f);
                        }
                        break;
                    case EEffectState.Residued:
                        medEffect._stateTime = residue;
                        break;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }
}
