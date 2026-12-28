using System.Reflection;
using RDPrint.DadGamerMode;
using EFT.Hideout;
using HarmonyLib;
using Il2CppSystem.Threading;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    internal class InstantConstructionPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(AreaData), nameof(AreaData.WaitUpgradeTime), new[] { typeof(float), typeof(CancellationToken) });
        }

        [PatchPrefix]
        private static bool Prefix(ref Il2CppSystem.Threading.Tasks.Task __result, AreaData __instance, ref float waitingTime)
        {
            try
            {
                if (dadGamerPlugin.InstantConstructionEnabled.Value)
                {
                    if (__instance == null)
                    {
                        __result = Il2CppSystem.Threading.Tasks.Task.CompletedTask;
                        return false;
                    }

                    if (IsAutoUpgradeStage(__instance))
                    {
                        return true;
                    }

                    waitingTime = 0f;
                    CompleteAreaStage(__instance);
                    __result = Il2CppSystem.Threading.Tasks.Task.CompletedTask;
                    return false;
                }
            }
            catch (System.Exception ex)
            {
                dadGamerPlugin.Logger?.LogError(ex);
            }

            return true;
        }

        internal static bool IsAutoUpgradeStage(AreaData areaData)
        {
            if (areaData == null)
            {
                return false;
            }

            return (areaData.NextStage != null && areaData.NextStage.AutoUpgrade)
                || (areaData.CurrentStage != null && areaData.CurrentStage.AutoUpgrade);
        }

        internal static void CompleteAreaStage(AreaData areaData)
        {
            if (areaData == null || areaData.CurrentStage == null)
            {
                return;
            }

            Stage currentStage = areaData.CurrentStage;
            currentStage.Waiting = false;
            areaData.Status = (areaData.CurrentLevel > 0) ? EAreaStatus.ReadyToInstallUpgrade : EAreaStatus.ReadyToInstallConstruct;
            currentStage.ActionGoing = false;
            currentStage.ActionReady = true;
        }
    }

    internal class InstantConstructionInitPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(AreaData), nameof(AreaData.InitProfileData));
        }

        [PatchPostfix]
        private static void Postfix(AreaData __instance)
        {
            try
            {
                if (dadGamerPlugin.InstantConstructionEnabled.Value
                    && __instance != null
                    && !InstantConstructionPatch.IsAutoUpgradeStage(__instance)
                    && __instance.CurrentStage != null
                    && __instance.CurrentStage.Waiting)
                {
                    InstantConstructionPatch.CompleteAreaStage(__instance);
                }
            }
            catch (System.Exception ex)
            {
                dadGamerPlugin.Logger?.LogError(ex);
            }
        }
    }
}