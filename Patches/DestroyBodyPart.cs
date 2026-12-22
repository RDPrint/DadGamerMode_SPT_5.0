using System;
using System.Reflection;
using RDPrint.DadGamerMode;
using EFT;
using EFT.HealthSystem;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    internal class DestroyBodyPartPatch : ModulePatch
    {
        private static readonly EBodyPart[] critBodyParts = { EBodyPart.Stomach, EBodyPart.Head, EBodyPart.Chest };

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.DestroyBodyPart));
        }

        [PatchPrefix]
        private static bool Prefix(ActiveHealthController __instance, EBodyPart bodyPart, EDamageType damageType)
        {
            try
            {
                if (__instance.Player != null && __instance.Player.IsYourPlayer)
                {
                    if (dadGamerPlugin.CODModeToggle.Value && !dadGamerPlugin.CODBleedingDamageToggle.Value)
                    {
                        return false;
                    }

                    if (dadGamerPlugin.CODModeToggle.Value && dadGamerPlugin.CODBleedingDamageToggle.Value)
                    {
                        if (Array.Exists(critBodyParts, element => element == bodyPart))
                        {
                            return false;
                        }
                    }

                    if (dadGamerPlugin.Keep1Health.Value)
                    {
                        if (dadGamerPlugin.Keep1HealthSelection.Value == "Head And Thorax" && (bodyPart == EBodyPart.Head || bodyPart == EBodyPart.Chest))
                        {
                            return false;
                        }
                        else if (dadGamerPlugin.Keep1HealthSelection.Value == "All")
                        {
                            return false;
                        }
                    }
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