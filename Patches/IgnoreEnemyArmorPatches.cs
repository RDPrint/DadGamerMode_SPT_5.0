using System;
using System.Reflection;
using EFT;
using EFT.Ballistics;
using EFT.InventoryLogic;
using HarmonyLib;
using Il2CppSystem.Collections.Generic;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class IgnoreEnemyArmorHelpers
    {
        internal static bool IsLocalAttacker(IObserverToPlayerBridge attacker)
        {
            return attacker?.iPlayer != null && attacker.iPlayer.IsYourPlayer;
        }

        internal static bool ShouldIgnoreEnemyArmor(Player targetPlayer, IObserverToPlayerBridge attacker)
        {
            return dadGamerPlugin.IgnoreEnemyArmor.Value
                && targetPlayer != null
                && !targetPlayer.IsYourPlayer
                && IsLocalAttacker(attacker);
        }
    }

    internal class ProceedDamageThroughArmorPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player), nameof(Player.ProceedDamageThroughArmor));
        }

        [PatchPrefix]
        private static bool Prefix(Player __instance, ref DamageInfo damageInfo, ref List<ArmorComponent> __result)
        {
            try
            {
                if (IgnoreEnemyArmorHelpers.ShouldIgnoreEnemyArmor(__instance, damageInfo.Player))
                {
                    damageInfo.BlockedBy = null;
                    damageInfo.DeflectedBy = null;
                    damageInfo.DidArmorDamage = 0f;
                    __result = new List<ArmorComponent>();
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

    internal class SetShotStatusPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player), nameof(Player.SetShotStatus));
        }

        [PatchPrefix]
        private static bool Prefix(Player __instance, Shot shot, ref bool __result)
        {
            try
            {
                if (shot != null && IgnoreEnemyArmorHelpers.ShouldIgnoreEnemyArmor(__instance, shot.Player))
                {
                    shot.BlockedBy = null;
                    shot.DeflectedBy = null;
                    shot.HitArmorItemID = null;
                    __result = false;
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

    internal class ShotIsShotDeflectedByHeavyArmorPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Shot), nameof(Shot.IsShotDeflectedByHeavyArmor));
        }

        [PatchPrefix]
        private static bool Prefix(Shot __instance, ref bool __result)
        {
            try
            {
                if (!dadGamerPlugin.IgnoreEnemyArmor.Value
                    || __instance == null
                    || !IgnoreEnemyArmorHelpers.IsLocalAttacker(__instance.Player))
                {
                    return true;
                }

                BodyPartCollider bpc = __instance.HittedBallisticCollider?.TryCast<BodyPartCollider>();
                if (bpc != null && bpc.playerBridge?.iPlayer != null && bpc.playerBridge.iPlayer.IsYourPlayer)
                {
                    return true;
                }

                __result = false;
                return false;
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }

            return true;
        }
    }

    internal class ApplyExplosionDamageToArmorPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player), nameof(Player.ApplyExplosionDamageToArmor));
        }

        [PatchPrefix]
        private static bool Prefix(Player __instance, DamageInfo damageInfo)
        {
            try
            {
                if (IgnoreEnemyArmorHelpers.ShouldIgnoreEnemyArmor(__instance, damageInfo.Player))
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
