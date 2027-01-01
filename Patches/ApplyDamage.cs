using System;
using System.Reflection;
using Comfort.Common;
using RDPrint.DadGamerMode;
using EFT;
using EFT.Ballistics;
using EFT.HealthSystem;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class HealthHelpers
    {
        internal const float MinProtectedHealth = 1f;

        [ThreadStatic]
        internal static bool IsForwardingOverflowDamage;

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

        private static readonly EBodyPart[] NonCriticalLimbs = new[]
        {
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

        internal static bool IsNonCriticalLimb(EBodyPart bodyPart)
        {
            return bodyPart != EBodyPart.Head && bodyPart != EBodyPart.Chest;
        }

        internal static bool ShouldProtectNonCriticalLimbsFromDestruction()
        {
            return dadGamerPlugin.CODModeToggle.Value && !dadGamerPlugin.CODBleedingDamageToggle.Value;
        }

        internal static bool HasPoolAbsorptionCapacity(ActiveHealthController controller, EBodyPart excludeLimb)
        {
            if (controller == null)
            {
                return false;
            }

            if (controller.GetBodyPartHealth(EBodyPart.Chest, false).Current > 0.01f)
            {
                return true;
            }

            for (int i = 0; i < NonCriticalLimbs.Length; i++)
            {
                EBodyPart limb = NonCriticalLimbs[i];
                if (limb == excludeLimb)
                {
                    continue;
                }

                if (controller.GetBodyPartHealth(limb, false).Current > MinProtectedHealth + 0.01f)
                {
                    return true;
                }
            }

            return controller.GetBodyPartHealth(EBodyPart.Head, false).Current > 0.01f;
        }

        internal static bool ShouldClampLimbAtOneHp(ActiveHealthController controller, EBodyPart bodyPart)
        {
            if (!ShouldProtectNonCriticalLimbsFromDestruction() || !IsNonCriticalLimb(bodyPart))
            {
                return false;
            }

            if (!dadGamerPlugin.HealthPoolMode.Value)
            {
                return true;
            }

            return HasPoolAbsorptionCapacity(controller, bodyPart);
        }

        private static void ApplyForwardedChunk(ActiveHealthController controller, EBodyPart targetPart, float amount, DamageInfo damageInfo, bool viaApplyDamage)
        {
            if (controller == null || amount <= 0.0001f)
            {
                return;
            }

            if (viaApplyDamage)
            {
                controller.ApplyDamage(targetPart, amount, damageInfo);
            }
            else
            {
                controller.ChangeHealth(targetPart, -amount, damageInfo);
            }
        }

        internal static void ForwardOverflowDamage(ActiveHealthController controller, EBodyPart sourcePart, float overflowDamage, DamageInfo damageInfo, bool viaApplyDamage, float pendingSourceDamage = 0f)
        {
            if (controller == null || overflowDamage <= 0.0001f || float.IsNaN(overflowDamage) || float.IsInfinity(overflowDamage))
            {
                return;
            }

            if (IsForwardingOverflowDamage)
            {
                return;
            }

            IsForwardingOverflowDamage = true;
            try
            {
                if (!dadGamerPlugin.HealthPoolMode.Value)
                {
                    ApplyForwardedChunk(controller, EBodyPart.Chest, overflowDamage, damageInfo, viaApplyDamage);
                    return;
                }

                float remaining = overflowDamage;

                // 1. Drain Thorax (Chest) first
                float chestHp = controller.GetBodyPartHealth(EBodyPart.Chest, false).Current;
                if (chestHp > 0.01f)
                {
                    float chunk = Mathf.Min(remaining, chestHp);
                    ApplyForwardedChunk(controller, EBodyPart.Chest, chunk, damageInfo, viaApplyDamage);
                    remaining -= chunk;
                }

                // 2. Drain buffer above 1 HP on other non-critical limbs before touching Head
                if (remaining > 0.0001f)
                {
                    for (int i = 0; i < NonCriticalLimbs.Length && remaining > 0.0001f; i++)
                    {
                        EBodyPart limb = NonCriticalLimbs[i];
                        if (limb == sourcePart)
                        {
                            continue;
                        }

                        float limbHp = controller.GetBodyPartHealth(limb, false).Current;
                        float aboveFloor = limbHp - MinProtectedHealth;
                        if (aboveFloor > 0.01f)
                        {
                            float chunk = Mathf.Min(remaining, aboveFloor);
                            ApplyForwardedChunk(controller, limb, chunk, damageInfo, viaApplyDamage);
                            remaining -= chunk;
                        }
                    }
                }

                // 3. Drain Head before spending the final 1 HP stubs
                if (remaining > 0.0001f)
                {
                    float headHp = controller.GetBodyPartHealth(EBodyPart.Head, false).Current;
                    if (headHp > 0.01f)
                    {
                        float chunk = Mathf.Min(remaining, headHp);
                        ApplyForwardedChunk(controller, EBodyPart.Head, chunk, damageInfo, viaApplyDamage);
                        remaining -= chunk;
                    }
                }

                // 4. Finally drain remaining 1 HP stubs (source limb last) so total pool can reach 0 HP
                if (remaining > 0.0001f)
                {
                    for (int i = 0; i < NonCriticalLimbs.Length && remaining > 0.0001f; i++)
                    {
                        EBodyPart limb = NonCriticalLimbs[i];
                        if (limb == sourcePart)
                        {
                            continue;
                        }

                        float limbHp = controller.GetBodyPartHealth(limb, false).Current;
                        if (limbHp > 0.01f)
                        {
                            float chunk = Mathf.Min(remaining, limbHp);
                            ApplyForwardedChunk(controller, limb, chunk, damageInfo, viaApplyDamage);
                            remaining -= chunk;
                        }
                    }
                }

                if (remaining > 0.0001f)
                {
                    float availableOnSource = Mathf.Max(0f, controller.GetBodyPartHealth(sourcePart, false).Current - pendingSourceDamage);
                    if (availableOnSource > 0.01f)
                    {
                        float chunk = Mathf.Min(remaining, availableOnSource);
                        ApplyForwardedChunk(controller, sourcePart, chunk, damageInfo, viaApplyDamage);
                    }
                }
            }
            finally
            {
                IsForwardingOverflowDamage = false;
            }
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
        private static bool Prefix(ActiveHealthController __instance, EBodyPart bodyPart, ref float damage, DamageInfo damageInfo, ref float __result)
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

                    if (!HealthHelpers.IsForwardingOverflowDamage)
                    {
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
                    }

                    bool keep1Protected = dadGamerPlugin.Keep1Health.Value && HealthHelpers.IsKeep1HealthProtected(bodyPart);
                    bool codLimbProtected = !keep1Protected
                        && !HealthHelpers.IsForwardingOverflowDamage
                        && HealthHelpers.ShouldClampLimbAtOneHp(__instance, bodyPart);

                    if (keep1Protected || codLimbProtected)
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
                            float overflow = damage;
                            damage = 0f;
                            __result = 0f;
                            if (codLimbProtected)
                            {
                                HealthHelpers.ForwardOverflowDamage(__instance, bodyPart, overflow, damageInfo, viaApplyDamage: true);
                            }
                            return false;
                        }

                        if ((currentHealth.Current - damage) < minAllowed)
                        {
                            float allowedDamage = Mathf.Max(0f, currentHealth.Current - minAllowed);
                            float overflow = Mathf.Max(0f, damage - allowedDamage);
                            damage = allowedDamage;

                            if (codLimbProtected && overflow > 0.0001f)
                            {
                                HealthHelpers.ForwardOverflowDamage(__instance, bodyPart, overflow, damageInfo, viaApplyDamage: true, pendingSourceDamage: allowedDamage);
                            }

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
        private static bool Prefix(ActiveHealthController __instance, EBodyPart bodyPart, ref float value, DamageInfo damageInfo)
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

                bool keep1Protected = dadGamerPlugin.Keep1Health.Value && HealthHelpers.IsKeep1HealthProtected(bodyPart);
                bool codLimbProtected = !keep1Protected
                    && !HealthHelpers.IsForwardingOverflowDamage
                    && HealthHelpers.ShouldClampLimbAtOneHp(__instance, bodyPart);

                if (keep1Protected || codLimbProtected)
                {
                    ValueStruct currentHealth = __instance.GetBodyPartHealth(bodyPart, false);
                    float minAllowed = Mathf.Max(HealthHelpers.MinProtectedHealth, currentHealth.Minimum);

                    float downMult = 1f;
                    if (__instance.BodyState != null
                        && __instance.BodyState.TryGetValue(bodyPart, out var partState)
                        && partState != null
                        && partState.Health != null
                        && partState.Health.DownMult > 0f)
                    {
                        downMult = partState.Health.DownMult;
                    }

                    float effectiveLoss = -value * downMult;

                    if (currentHealth.Current <= minAllowed || currentHealth.AtMinimum)
                    {
                        value = 0f;
                        if (codLimbProtected)
                        {
                            HealthHelpers.ForwardOverflowDamage(__instance, bodyPart, effectiveLoss, damageInfo, viaApplyDamage: false);
                        }
                        return false;
                    }

                    if ((currentHealth.Current - effectiveLoss) < minAllowed)
                    {
                        float maxLoss = Mathf.Max(0f, currentHealth.Current - minAllowed);
                        float overflow = Mathf.Max(0f, effectiveLoss - maxLoss);
                        float clampedDownMult = downMult > 1f ? downMult : 1f;
                        value = -(maxLoss / clampedDownMult);

                        if (codLimbProtected && overflow > 0.0001f)
                        {
                            HealthHelpers.ForwardOverflowDamage(__instance, bodyPart, overflow, damageInfo, viaApplyDamage: false, pendingSourceDamage: maxLoss);
                        }

                        if (maxLoss <= 0.0001f)
                        {
                            value = 0f;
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