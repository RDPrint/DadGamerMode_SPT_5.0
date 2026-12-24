using System;
using System.Collections.Generic;
using System.Reflection;
using Comfort.Common;
using RDPrint.DadGamerMode;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class ArmorDurabilityHelpers
    {
        internal static bool IsLocalPlayerArmor(ArmorComponent armor)
        {
            if (armor == null || armor.Item == null || !Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance == null)
            {
                return false;
            }

            Player mainPlayer = Singleton<GameWorld>.Instance.MainPlayer;
            if (mainPlayer == null || mainPlayer.InventoryController == null)
            {
                return false;
            }

            IItemOwner owner = armor.Item.Owner;
            return owner != null && owner.Pointer == mainPlayer.InventoryController.Pointer;
        }
    }

    internal class ArmorApplyDurabilityDamagePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ArmorComponent), nameof(ArmorComponent.ApplyDurabilityDamage));
        }

        [PatchPrefix]
        private static bool Prefix(ArmorComponent __instance)
        {
            try
            {
                if (dadGamerPlugin.NoEquipmentDurabilityLoss.Value && ArmorDurabilityHelpers.IsLocalPlayerArmor(__instance))
                {
                    return false;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }

            return true;
        }
    }

    internal class ArmorApplyExplosionDurabilityDamagePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ArmorComponent), nameof(ArmorComponent.ApplyExplosionDurabilityDamage));
        }

        [PatchPrefix]
        private static bool Prefix(ArmorComponent __instance, ref float __result)
        {
            try
            {
                if (dadGamerPlugin.NoEquipmentDurabilityLoss.Value && ArmorDurabilityHelpers.IsLocalPlayerArmor(__instance))
                {
                    __result = 0f;
                    return false;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }

            return true;
        }
    }

    internal class ArmorTryShatterPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ArmorComponent), nameof(ArmorComponent.TryShatter));
        }

        [PatchPrefix]
        private static bool Prefix(ArmorComponent __instance)
        {
            try
            {
                if (dadGamerPlugin.NoEquipmentDurabilityLoss.Value && ArmorDurabilityHelpers.IsLocalPlayerArmor(__instance))
                {
                    return false;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }

            return true;
        }
    }
}
