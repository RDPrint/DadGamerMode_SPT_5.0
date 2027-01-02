using System;
using System.Reflection;
using Comfort.Common;
using RDPrint.DadGamerMode;
using EFT;
using EFT.CameraControl;
using EFT.HealthSystem;
using EFT.Interactive;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace RDPrint.DadGamerMode.Patches
{
    internal class DoContusionPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.DoContusion));
        }

        [PatchPrefix]
        private static bool Prefix(ActiveHealthController __instance)
        {
            try
            {
                if (dadGamerPlugin.NoConcussionBlurTunnelVision.Value && HealthHelpers.IsLocalPlayer(__instance))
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

    internal class DoStunPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.DoStun));
        }

        [PatchPrefix]
        private static bool Prefix(ActiveHealthController __instance)
        {
            try
            {
                if (dadGamerPlugin.NoConcussionBlurTunnelVision.Value && HealthHelpers.IsLocalPlayer(__instance))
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

    internal class EffectsUpdateRadialBlurPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(EffectsController), nameof(EffectsController.UpdateRadialBlur));
        }

        [PatchPrefix]
        private static bool Prefix()
        {
            return !dadGamerPlugin.NoConcussionBlurTunnelVision.Value;
        }
    }

    internal class EffectsControllerUpdatePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(EffectsController), nameof(EffectsController.Update));
        }

        [PatchPostfix]
        private static void Postfix(EffectsController __instance)
        {
            try
            {
                if (__instance == null || !dadGamerPlugin.NoConcussionBlurTunnelVision.Value)
                {
                    return;
                }

                if (__instance._radialBlur != null)
                {
                    __instance._radialBlur.amount = 0f;
                }

                if (__instance._vignette != null)
                {
                    __instance._vignette.darkness = 0f;
                }

                if (__instance._doubleVision != null)
                {
                    __instance._doubleVision.amount = 0f;
                }

                if (__instance._blur != null)
                {
                    __instance._blur._value = 0f;
                    __instance._blur._power = 0f;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class EmptyEffectUpdateRadialBlurPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(EmptyEffectController), nameof(EmptyEffectController.UpdateRadialBlur));
        }

        [PatchPrefix]
        private static bool Prefix()
        {
            return !dadGamerPlugin.NoConcussionBlurTunnelVision.Value;
        }
    }

    internal class EmptyEffectControllerUpdatePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(EmptyEffectController), nameof(EmptyEffectController.Update));
        }

        [PatchPostfix]
        private static void Postfix(EmptyEffectController __instance)
        {
            try
            {
                if (__instance == null || !dadGamerPlugin.NoConcussionBlurTunnelVision.Value)
                {
                    return;
                }

                if (__instance._radialBlur != null)
                {
                    __instance._radialBlur.Amount = 0f;
                    __instance._radialBlur.IsEnabled = false;
                }

                if (__instance._vignette != null)
                {
                    __instance._vignette.Darkness = 0f;
                    __instance._vignette.IsEnabled = false;
                }

                if (__instance._doubleVision != null)
                {
                    __instance._doubleVision.Amount = 0f;
                    __instance._doubleVision.IsEnabled = false;
                }

                if (__instance._fastBlur != null)
                {
                    __instance._fastBlur._value = 0f;
                    __instance._fastBlur._power = 0f;
                    __instance._fastBlur.IsEnabled = false;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class RecalculateEquipmentParamsPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player), nameof(Player.RecalculateEquipmentParams));
        }

        [PatchPostfix]
        private static void Postfix(Player __instance)
        {
            try
            {
                if (__instance == null || !__instance.IsYourPlayer || !dadGamerPlugin.NoArmorPenalties.Value)
                {
                    return;
                }

                __instance.RemoveStateSpeedLimit(Player.ESpeedLimit.Armor);
                __instance.RemoveMouseSensitivityModifier(Player.EMouseSensitivityModifier.Armor);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        internal static void RefreshLocalPlayerEquipmentParams()
        {
            if (!Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance == null)
            {
                return;
            }

            Player mainPlayer = Singleton<GameWorld>.Instance.MainPlayer;
            if (mainPlayer != null)
            {
                mainPlayer.RecalculateEquipmentParams();
            }
        }
    }

    internal static class MovementSurvivalHelpers
    {
        internal static bool IsLocalMovementContext(MovementContext mc)
        {
            return mc != null && mc._player != null && mc._player.IsYourPlayer;
        }

        internal static bool IsLocalBridge(IObserverToPlayerBridge bridge)
        {
            return bridge != null && bridge.iPlayer != null && bridge.iPlayer.IsYourPlayer;
        }

        internal static bool IsLocalPlayerCollider(Collider col)
        {
            if (col == null || !Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance == null)
            {
                return false;
            }

            Player mainPlayer = Singleton<GameWorld>.Instance.MainPlayer;
            if (mainPlayer == null)
            {
                return false;
            }

            Transform playerRoot = mainPlayer.Transform?.Original;
            return playerRoot != null && (col.transform == playerRoot || col.transform.IsChildOf(playerRoot));
        }

        internal static bool ShouldBlockEnvironmentalSpeedLimit(MovementContext mc, Player.ESpeedLimit cause)
        {
            if (!IsLocalMovementContext(mc))
            {
                return false;
            }

            if (cause == Player.ESpeedLimit.Swamp)
            {
                if (!dadGamerPlugin.NoSwampSlowdown.Value)
                {
                    return false;
                }

                mc.RemoveStateSpeedLimit(cause);
                return true;
            }

            if (cause == Player.ESpeedLimit.BarbedWire)
            {
                if (!dadGamerPlugin.NoFoliageSlowdown.Value)
                {
                    return false;
                }

                mc.RemoveStateSpeedLimit(cause);
                return true;
            }

            return false;
        }

        internal static void ClearFoliageState(MovementContext mc)
        {
            if (mc == null)
            {
                return;
            }

            mc._bushZoneCount = 0;
            mc._disablesVaultingByObstacles = false;
            RemoveObstaclesBySwampFlag(mc, removeSwamp: false);
            mc.RemoveStateSpeedLimit(Player.ESpeedLimit.BarbedWire);
        }

        internal static void ClearSwampState(MovementContext mc)
        {
            if (mc == null)
            {
                return;
            }

            RemoveObstaclesBySwampFlag(mc, removeSwamp: true);
            mc.RemoveStateSpeedLimit(Player.ESpeedLimit.Swamp);
        }

        private static void RemoveObstaclesBySwampFlag(MovementContext mc, bool removeSwamp)
        {
            var entered = mc?._enteredObstacles;
            if (entered == null || entered.Count == 0)
            {
                return;
            }

            for (int i = entered.Count - 1; i >= 0; i--)
            {
                ObstacleCollider obstacle = entered[i];
                if (obstacle == null || obstacle._hasSwampSpeedLimit == removeSwamp)
                {
                    entered.RemoveAt(i);
                }
            }
        }

        internal static void RefreshLocalPlayerEnvironmentalState()
        {
            bool clearFoliage = dadGamerPlugin.NoFoliageSlowdown.Value;
            bool clearSwamp = dadGamerPlugin.NoSwampSlowdown.Value;
            if ((!clearFoliage && !clearSwamp)
                || !Singleton<GameWorld>.Instantiated
                || Singleton<GameWorld>.Instance == null)
            {
                return;
            }

            Player mainPlayer = Singleton<GameWorld>.Instance.MainPlayer;
            MovementContext mc = mainPlayer != null ? mainPlayer.MovementContext : null;
            if (mc == null)
            {
                return;
            }

            if (clearFoliage)
            {
                ClearFoliageState(mc);
            }

            if (clearSwamp)
            {
                ClearSwampState(mc);
            }

            mc.RefreshObstacleRestrictions();
            mc.UpdateSpeedLimit();
        }
    }

    internal class MovementDisablesVaultingByObstaclesPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.PropertyGetter(typeof(MovementContext), nameof(MovementContext.DisablesVaultingByObstacles));
        }

        [PatchPostfix]
        private static void Postfix(MovementContext __instance, ref bool __result)
        {
            try
            {
                if (dadGamerPlugin.NoFoliageSlowdown.Value && MovementSurvivalHelpers.IsLocalMovementContext(__instance))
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

    internal class ObstacleColliderTriggerEnterPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ObstacleCollider), nameof(ObstacleCollider.OnTriggerEnter), new[] { typeof(Collider) });
        }

        [PatchPrefix]
        private static bool Prefix(ObstacleCollider __instance, Collider col)
        {
            try
            {
                if (__instance == null || !MovementSurvivalHelpers.IsLocalPlayerCollider(col))
                {
                    return true;
                }

                if (__instance._hasSwampSpeedLimit)
                {
                    return !dadGamerPlugin.NoSwampSlowdown.Value;
                }

                if (dadGamerPlugin.NoFoliageSlowdown.Value)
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

    internal class MovementRefreshObstacleRestrictionsPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MovementContext), nameof(MovementContext.RefreshObstacleRestrictions));
        }

        [PatchPrefix]
        private static void Prefix(MovementContext __instance)
        {
            try
            {
                if (!MovementSurvivalHelpers.IsLocalMovementContext(__instance))
                {
                    return;
                }

                if (dadGamerPlugin.NoFoliageSlowdown.Value)
                {
                    MovementSurvivalHelpers.ClearFoliageState(__instance);
                }

                if (dadGamerPlugin.NoSwampSlowdown.Value)
                {
                    MovementSurvivalHelpers.ClearSwampState(__instance);
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class MovementAddStateSpeedLimitPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MovementContext), nameof(MovementContext.AddStateSpeedLimit), new[] { typeof(float), typeof(Player.ESpeedLimit) });
        }

        [PatchPrefix]
        private static bool Prefix(MovementContext __instance, Player.ESpeedLimit cause)
        {
            try
            {
                return !MovementSurvivalHelpers.ShouldBlockEnvironmentalSpeedLimit(__instance, cause);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
                return true;
            }
        }
    }

    internal class MovementAddTimedStateSpeedLimitPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MovementContext), nameof(MovementContext.AddStateSpeedLimit), new[] { typeof(float), typeof(Player.ESpeedLimit), typeof(float) });
        }

        [PatchPrefix]
        private static bool Prefix(MovementContext __instance, Player.ESpeedLimit cause)
        {
            try
            {
                return !MovementSurvivalHelpers.ShouldBlockEnvironmentalSpeedLimit(__instance, cause);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
                return true;
            }
        }
    }

    internal class MovementChangeSpeedLimitPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MovementContext), nameof(MovementContext.ChangeSpeedLimit), new[] { typeof(float), typeof(Player.ESpeedLimit) });
        }

        [PatchPrefix]
        private static bool Prefix(MovementContext __instance, Player.ESpeedLimit cause)
        {
            try
            {
                return !MovementSurvivalHelpers.ShouldBlockEnvironmentalSpeedLimit(__instance, cause);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
                return true;
            }
        }
    }

    internal class MovementChangeTimedSpeedLimitPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MovementContext), nameof(MovementContext.ChangeSpeedLimit), new[] { typeof(float), typeof(Player.ESpeedLimit), typeof(float) });
        }

        [PatchPrefix]
        private static bool Prefix(MovementContext __instance, Player.ESpeedLimit cause)
        {
            try
            {
                return !MovementSurvivalHelpers.ShouldBlockEnvironmentalSpeedLimit(__instance, cause);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
                return true;
            }
        }
    }

    internal class BarbedWireAddPenaltyPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BarbedWire), nameof(BarbedWire.AddPenalty), new[] { typeof(IObserverToPlayerBridge) });
        }

        [PatchPrefix]
        private static bool Prefix(IObserverToPlayerBridge player)
        {
            try
            {
                if (dadGamerPlugin.NoFoliageSlowdown.Value && MovementSurvivalHelpers.IsLocalBridge(player))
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
