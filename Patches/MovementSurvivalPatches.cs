using System;
using System.Reflection;
using Comfort.Common;
using RDPrint.DadGamerMode;
using EFT;
using EFT.CameraControl;
using EFT.HealthSystem;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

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
}
