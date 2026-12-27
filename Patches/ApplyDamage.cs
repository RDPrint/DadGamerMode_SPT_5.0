using System;
using System.Reflection;
using Comfort.Common;
using RDPrint.DadGamerMode;
using EFT;
using EFT.HealthSystem;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class HealthHelpers
    {
        internal const float MinProtectedHealth = 1f;

        private static readonly EBodyPart[] AllLimbParts = new[]
        {
            EBodyPart.Head,
            EBodyPart.Chest,
            EBodyPart.Stomach,
            EBodyPart.LeftArm,
            EBodyPart.RightArm,
            EBodyPart.LeftLeg,
            EBodyPart.RightLeg
        };

        internal static bool HasAnyLivingBodyPart(ActiveHealthController controller)
        {
            if (controller == null)
            {
                return false;
            }

            for (int i = 0; i < AllLimbParts.Length; i++)
            {
                ValueStruct hp = controller.GetBodyPartHealth(AllLimbParts[i], false);
                if (hp.Current > 0.01f)
                {
                    return true;
                }
            }

            return false;
        }

        internal static bool IsLocalPlayer(ActiveHealthController controller)
        {
            if (controller == null)
            {
                return false;
            }

            if (controller.Player != null && controller.Player.IsYourPlayer)
            {
                return true;
            }

            if (Singleton<GameWorld>.Instantiated && Singleton<GameWorld>.Instance != null)
            {
                Player mainPlayer = Singleton<GameWorld>.Instance.MainPlayer;
                if (mainPlayer != null && mainPlayer.ActiveHealthController != null && mainPlayer.ActiveHealthController.Pointer == controller.Pointer)
                {
                    return true;
                }
            }

            return false;
        }

        internal static bool IsKeep1HealthProtected(EBodyPart bodyPart)
        {
            string selection = dadGamerPlugin.Keep1HealthSelection.Value;
            if (string.Equals(selection, "All", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (string.Equals(selection, "Head And Thorax", StringComparison.OrdinalIgnoreCase))
            {
                return bodyPart == EBodyPart.Head || bodyPart == EBodyPart.Chest;
            }

            return false;
        }
    }

    internal class ApplyDamage : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.ApplyDamage));
        }

        [PatchPrefix]
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(ActiveHealthController __instance, EBodyPart bodyPart, ref float damage, ref float __result)
        {
            try
            {
                if (HealthHelpers.IsLocalPlayer(__instance))
                {
                    if (dadGamerPlugin.Godmode.Value)
                    {
                        damage = 0f;
                        __result = 0f;
                        return false;
                    }

                    if (SecondChanceHelpers.IsGraceActiveFor(__instance))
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

                    if (dadGamerPlugin.HealthPoolMode.Value && bodyPart == EBodyPart.Head && dadGamerPlugin.HealthPoolHeadshotDamagePercent.Value != 100)
                    {
                        damage *= dadGamerPlugin.HealthPoolHeadshotDamagePercent.Value / 100f;
                    }

                    if (dadGamerPlugin.Keep1Health.Value && HealthHelpers.IsKeep1HealthProtected(bodyPart))
                    {
                        if (float.IsNaN(damage) || float.IsInfinity(damage))
                        {
                            damage = 0f;
                            __result = 0f;
                            return false;
                        }

                        ValueStruct currentHealth = __instance.GetBodyPartHealth(bodyPart, false);
                        float minAllowed = Mathf.Max(HealthHelpers.MinProtectedHealth, currentHealth.Minimum);

                        if (currentHealth.Current <= minAllowed || currentHealth.AtMinimum)
                        {
                            damage = 0f;
                            __result = 0f;
                            return false;
                        }

                        if ((currentHealth.Current - damage) < minAllowed)
                        {
                            damage = Mathf.Max(0f, currentHealth.Current - minAllowed);
                            if (damage <= 0.0001f)
                            {
                                damage = 0f;
                                __result = 0f;
                                return false;
                            }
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

        [PatchPostfix]
        private static void Postfix(ActiveHealthController __instance)
        {
            try
            {
                SecondChanceHelpers.ClearDebuffsIfPending(__instance);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class ChangeHealthPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.ChangeHealth));
        }

        [PatchPrefix]
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(ActiveHealthController __instance, EBodyPart bodyPart, ref float value)
        {
            try
            {
                if (float.IsNaN(value) || float.IsInfinity(value))
                {
                    if (HealthHelpers.IsLocalPlayer(__instance))
                    {
                        value = 0f;
                        return false;
                    }
                    return true;
                }

                if (value >= 0f || !HealthHelpers.IsLocalPlayer(__instance))
                {
                    return true;
                }

                if (dadGamerPlugin.Godmode.Value)
                {
                    value = 0f;
                    return false;
                }

                if (SecondChanceHelpers.IsGraceActiveFor(__instance))
                {
                    value = 0f;
                    return false;
                }

                if (bodyPart == EBodyPart.Head && dadGamerPlugin.IgnoreHeadShotDamage.Value)
                {
                    value = 0f;
                    return false;
                }

                if (dadGamerPlugin.Keep1Health.Value && HealthHelpers.IsKeep1HealthProtected(bodyPart))
                {
                    ValueStruct currentHealth = __instance.GetBodyPartHealth(bodyPart, false);
                    float minAllowed = Mathf.Max(HealthHelpers.MinProtectedHealth, currentHealth.Minimum);

                    if (currentHealth.Current <= minAllowed || currentHealth.AtMinimum)
                    {
                        value = 0f;
                        return false;
                    }

                    float downMult = 1f;
                    if (__instance.BodyState != null
                        && __instance.BodyState.TryGetValue(bodyPart, out var partState)
                        && partState != null
                        && partState.Health != null
                        && partState.Health.DownMult > 0f)
                    {
                        downMult = partState.Health.DownMult;
                    }

                    float effectiveDelta = value * downMult;
                    if ((currentHealth.Current + effectiveDelta) < minAllowed)
                    {
                        float maxLoss = Mathf.Max(0f, currentHealth.Current - minAllowed);
                        if (maxLoss <= 0.0001f)
                        {
                            value = 0f;
                            return false;
                        }

                        float clampedDownMult = downMult > 1f ? downMult : 1f;
                        value = -(maxLoss / clampedDownMult);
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