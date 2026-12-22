using System;
using System.Reflection;
using RDPrint.DadGamerMode;
using EFT.Ballistics;
using EFT.HealthSystem;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    internal class ApplyDamage : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.ApplyDamage));
        }

        [PatchPrefix]
        private static bool Prefix(ActiveHealthController __instance, EBodyPart bodyPart, ref float damage, DamageInfo damageInfo, ref float __result)
        {
            try
            {
                if (__instance.Player != null && __instance.Player.IsYourPlayer)
                {
                    ActiveHealthController healthController = __instance.Player.ActiveHealthController;
                    ValueStruct currentHealth = healthController.GetBodyPartHealth(bodyPart, false);

                    if (dadGamerPlugin.Godmode.Value)
                    {
                        damage = 0f;
                        __result = 0f;
                        return false;
                    }

                    if (bodyPart == EBodyPart.Head && dadGamerPlugin.IgnoreHeadShotDamage.Value)
                    {
                        damage = 0f;
                        __result = 0f;
                        return false;
                    }

                    if (bodyPart == EBodyPart.Head && dadGamerPlugin.PercentageHeadShotDamageOnly.Value)
                    {
                        damage = damage * ((float)dadGamerPlugin.CustomHeadDamageModeVal.Value / 100f);
                    }
                    else if (dadGamerPlugin.CustomDamageModeVal.Value != 100)
                    {
                        damage = damage * ((float)dadGamerPlugin.CustomDamageModeVal.Value / 100f);
                    }

                    bool protectPart = dadGamerPlugin.Keep1HealthSelection.Value == "All"
                        || (dadGamerPlugin.Keep1HealthSelection.Value == "Head And Thorax"
                            && (bodyPart == EBodyPart.Head || bodyPart == EBodyPart.Chest));

                    if (dadGamerPlugin.Keep1Health.Value && protectPart)
                    {
                        if ((currentHealth.Current - damage) <= currentHealth.Minimum)
                        {
                            damage = 0f;
                            __result = 0f;
                            return false;
                        }

                        if (currentHealth.AtMinimum && !dadGamerPlugin.CODModeToggle.Value)
                        {
                            damage = 0f;
                            __result = 0f;
                            return false;
                        }
                    }
                }
                else
                {
                    if (__instance.Player != null)
                    {
                        damage = damage * dadGamerPlugin.enemyDamageMultiplier.Value;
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