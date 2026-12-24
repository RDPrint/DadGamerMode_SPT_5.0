using System;
using System.Reflection;
using Comfort.Common;
using RDPrint.DadGamerMode;
using EFT;
using EFT.Animations;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class GunplayHelpers
    {
        internal static bool IsLocalPlayerWeapon(Weapon weapon)
        {
            if (weapon == null || !Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance == null)
            {
                return false;
            }

            Player mainPlayer = Singleton<GameWorld>.Instance.MainPlayer;
            if (mainPlayer == null || mainPlayer.InventoryController == null)
            {
                return false;
            }

            IItemOwner owner = weapon.Owner;
            return owner != null && owner.Pointer == mainPlayer.InventoryController.Pointer;
        }

        internal static bool IsLocalPlayerPwa(ProceduralWeaponAnimation pwa)
        {
            if (pwa == null || !Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance == null)
            {
                return false;
            }

            Player mainPlayer = Singleton<GameWorld>.Instance.MainPlayer;
            if (mainPlayer == null || mainPlayer.ProceduralWeaponAnimation == null)
            {
                return false;
            }

            return mainPlayer.ProceduralWeaponAnimation.Pointer == pwa.Pointer;
        }
    }

    internal class WeaponAllowMalfunctionPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Weapon), "get_AllowMalfunction");
        }

        [PatchPostfix]
        private static void Postfix(Weapon __instance, ref bool __result)
        {
            try
            {
                if (dadGamerPlugin.NoWeaponJams.Value && GunplayHelpers.IsLocalPlayerWeapon(__instance))
                {
                    __result = false;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class FirearmGetTotalMalfunctionChancePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController), nameof(Player.FirearmController.GetTotalMalfunctionChance));
        }

        [PatchPrefix]
        private static bool Prefix(Player.FirearmController __instance, ref float __result)
        {
            try
            {
                if (dadGamerPlugin.NoWeaponJams.Value && __instance != null && __instance._player != null && __instance._player.IsYourPlayer)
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

    internal class WeaponRecoilPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ProceduralWeaponAnimation), nameof(ProceduralWeaponAnimation.Shoot));
        }

        [PatchPrefix]
        private static void Prefix(ProceduralWeaponAnimation __instance, ref float str)
        {
            try
            {
                int reduction = dadGamerPlugin.WeaponRecoilReduction.Value;
                if (reduction <= 0 || !GunplayHelpers.IsLocalPlayerPwa(__instance))
                {
                    return;
                }

                float factor = Mathf.Clamp01(1f - (reduction / 100f));
                str *= factor;
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class WeaponDurabilityLossPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Weapon), nameof(Weapon.GetDurabilityLossOnShot));
        }

        [PatchPrefix]
        private static bool Prefix(Weapon __instance, ref float modsBurnRatio, ref float __result)
        {
            try
            {
                if (dadGamerPlugin.NoWeaponDurabilityLoss.Value && GunplayHelpers.IsLocalPlayerWeapon(__instance))
                {
                    modsBurnRatio = 0f;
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

    internal class WeaponOnShotDurabilityPatch : ModulePatch
    {
        internal struct DurabilitySnapshot
        {
            public bool Valid;
            public float Durability;
            public float MaxDurability;
        }

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Weapon), nameof(Weapon.OnShot));
        }

        [PatchPrefix]
        private static void Prefix(Weapon __instance, out DurabilitySnapshot __state)
        {
            __state = default;
            try
            {
                if (dadGamerPlugin.NoWeaponDurabilityLoss.Value
                    && GunplayHelpers.IsLocalPlayerWeapon(__instance)
                    && __instance.Repairable != null)
                {
                    __state = new DurabilitySnapshot
                    {
                        Valid = true,
                        Durability = __instance.Repairable.Durability,
                        MaxDurability = __instance.Repairable.MaxDurability
                    };
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        [PatchPostfix]
        private static void Postfix(Weapon __instance, DurabilitySnapshot __state)
        {
            try
            {
                if (__state.Valid && __instance != null && __instance.Repairable != null)
                {
                    __instance.Repairable.Durability = __state.Durability;
                    __instance.Repairable.MaxDurability = __state.MaxDurability;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }
}
