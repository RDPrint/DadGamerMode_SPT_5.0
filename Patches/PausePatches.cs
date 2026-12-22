using System.Reflection;
using RDPrint.DadGamerMode.Features;
using EFT;
using EFT.HealthSystem;
using EFT.UI.BattleTimer;
using HarmonyLib;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    internal class PauseTickListenerUpdatePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameWorldUnityTickListener), nameof(GameWorldUnityTickListener.Update));
        }

        [PatchPrefix]
        private static bool Prefix()
        {
            return !PauseComponent.IsPaused;
        }
    }

    internal class PauseTickListenerFixedUpdatePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameWorldUnityTickListener), nameof(GameWorldUnityTickListener.FixedUpdate));
        }

        [PatchPrefix]
        private static bool Prefix()
        {
            return !PauseComponent.IsPaused;
        }
    }

    internal class PauseTickListenerLateUpdatePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameWorldUnityTickListener), nameof(GameWorldUnityTickListener.LateUpdate));
        }

        [PatchPrefix]
        private static bool Prefix()
        {
            return !PauseComponent.IsPaused;
        }
    }

    internal class PauseHealthUpdatePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.ManualUpdate));
        }

        [PatchPrefix]
        private static bool Prefix()
        {
            return !PauseComponent.IsPaused;
        }
    }

    internal class PauseEndByTimerPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(EndByTimerScenario), nameof(EndByTimerScenario.Update));
        }

        [PatchPrefix]
        private static bool Prefix()
        {
            return !PauseComponent.IsPaused;
        }
    }

    internal class PauseGameTimerPastTimePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameTimer), nameof(GameTimer.GetPastTime));
        }

        [PatchPrefix]
        private static bool Prefix(ref Il2CppSystem.TimeSpan __result)
        {
            if (PauseComponent.IsPaused)
            {
                __result = PauseComponent.FrozenPastTime.ToIl2Cpp();
                return false;
            }

            return true;
        }
    }

    internal class PauseTimerPanelPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(TimerPanel), nameof(TimerPanel.UpdateTimer));
        }

        [PatchPrefix]
        private static bool Prefix()
        {
            return !PauseComponent.IsPaused;
        }
    }
}