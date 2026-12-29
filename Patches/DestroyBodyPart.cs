using System;
using System.Reflection;
using RDPrint.DadGamerMode;
using EFT;
using EFT.HealthSystem;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class SecondChanceHelpers
    {
        private const float GraceDurationSeconds = 1.5f;
        private const float BannerDurationSeconds = 2.5f;

        private static bool _hasSecondChance = true;
        private static float _graceRemaining;
        private static bool _pendingPostfixClear;
        private static string _bannerText = string.Empty;
        private static float _bannerRemaining;

        internal static void ResetRaidState()
        {
            _hasSecondChance = true;
            _graceRemaining = 0f;
            _pendingPostfixClear = false;
            _bannerText = string.Empty;
            _bannerRemaining = 0f;
        }

        internal static void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || Features.PauseComponent.IsPaused)
            {
                return;
            }

            if (_graceRemaining > 0f)
            {
                _graceRemaining = Mathf.Max(0f, _graceRemaining - deltaTime);
                if (_graceRemaining <= 0f)
                {
                    _pendingPostfixClear = false;
                }
            }

            if (_bannerRemaining > 0f)
            {
                _bannerRemaining = Mathf.Max(0f, _bannerRemaining - deltaTime);
                if (_bannerRemaining <= 0f)
                {
                    _bannerText = string.Empty;
                }
            }
        }

        internal static bool TryGetBanner(out string text)
        {
            if (!string.IsNullOrEmpty(_bannerText) && _bannerRemaining > 0f && dadGamerPlugin.SecondChanceNotification.Value)
            {
                text = _bannerText;
                return true;
            }

            text = null;
            return false;
        }

        internal static bool IsGraceActiveFor(ActiveHealthController controller)
        {
            return _graceRemaining > 0f && HealthHelpers.IsLocalPlayer(controller);
        }

        internal static bool TryHandleLethalPrevent(ActiveHealthController controller)
        {
            if (!HealthHelpers.IsLocalPlayer(controller))
            {
                return false;
            }

            if (_graceRemaining > 0f)
            {
                return true;
            }

            if (!dadGamerPlugin.SecondChanceMode.Value || !_hasSecondChance)
            {
                return false;
            }

            _hasSecondChance = false;
            _graceRemaining = GraceDurationSeconds;
            _pendingPostfixClear = dadGamerPlugin.SecondChanceClearDebuffs.Value;

            if (_pendingPostfixClear)
            {
                ClearAllNegativeEffects(controller);
            }

            string restorePreset = dadGamerPlugin.SecondChanceRestore.Value;
            RestoreCriticalPart(controller, EBodyPart.Head, restorePreset);
            RestoreCriticalPart(controller, EBodyPart.Chest, restorePreset);

            if (dadGamerPlugin.SecondChanceNotification.Value)
            {
                _bannerText = "SECOND CHANCE ACTIVATED!";
                _bannerRemaining = BannerDurationSeconds;
            }

            dadGamerPlugin.Logger?.LogInfo($"DadGamerMode: Second Chance Mode saved player ({restorePreset})");
            return true;
        }

        internal static void ClearDebuffsIfPending(ActiveHealthController controller)
        {
            if (!_pendingPostfixClear || !IsGraceActiveFor(controller))
            {
                return;
            }

            _pendingPostfixClear = false;
            ClearAllNegativeEffects(controller);
        }

        private static void ClearAllNegativeEffects(ActiveHealthController controller)
        {
            if (controller == null)
            {
                return;
            }

            foreach (EBodyPart part in (EBodyPart[])Enum.GetValues(typeof(EBodyPart)))
            {
                controller.RemoveNegativeEffects(part);
            }
        }

        private static void RestoreCriticalPart(ActiveHealthController controller, EBodyPart part, string restorePreset)
        {
            if (controller == null || controller.BodyState == null)
            {
                return;
            }

            if (!controller.BodyState.TryGetValue(part, out var bodyPartState) || bodyPartState == null)
            {
                return;
            }

            bool wasDestroyed = bodyPartState.IsDestroyed;
            if (wasDestroyed)
            {
                controller.FullRestoreBodyPart(part);
            }

            HealthValue health = bodyPartState.Health;
            if (health == null || health.Maximum <= 0f)
            {
                return;
            }

            float targetHp = 1f;
            if (string.Equals(restorePreset, "100% HP", StringComparison.OrdinalIgnoreCase))
            {
                targetHp = health.Maximum;
            }
            else if (string.Equals(restorePreset, "50% HP", StringComparison.OrdinalIgnoreCase))
            {
                targetHp = Mathf.Max(1f, health.Maximum * 0.5f);
            }

            targetHp = Mathf.Clamp(targetHp, 1f, health.Maximum);
            if (wasDestroyed && health.Current > targetHp)
            {
                health.Current = 0f;
            }

            if (health.Current < targetHp)
            {
                controller.ChangeHealth(part, targetHp - health.Current, default(EFT.Ballistics.DamageInfo));
                if (health.Current < targetHp)
                {
                    health.Current = targetHp;
                }
            }
        }
    }

    internal class DestroyBodyPartPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.DestroyBodyPart));
        }

        [PatchPrefix]
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(ActiveHealthController __instance, EBodyPart bodyPart)
        {
            try
            {
                if (HealthHelpers.IsLocalPlayer(__instance))
                {
                    if (dadGamerPlugin.Godmode.Value)
                    {
                        return false;
                    }

                    if (bodyPart == EBodyPart.Head && dadGamerPlugin.IgnoreHeadShotDamage.Value)
                    {
                        return false;
                    }

                    if (dadGamerPlugin.Keep1Health.Value && HealthHelpers.IsKeep1HealthProtected(bodyPart))
                    {
                        return false;
                    }

                    if (SecondChanceHelpers.IsGraceActiveFor(__instance))
                    {
                        return false;
                    }

                    if ((bodyPart == EBodyPart.Head || bodyPart == EBodyPart.Chest)
                        && !(dadGamerPlugin.HealthPoolMode.Value && HealthHelpers.HasAnyLivingBodyPart(__instance))
                        && SecondChanceHelpers.TryHandleLethalPrevent(__instance))
                    {
                        return false;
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

    internal class TryToKillAfterDestroyPartPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.TryToKillAfterDestroyPart));
        }

        [PatchPrefix]
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(ActiveHealthController __instance, EBodyPart bodyPart)
        {
            try
            {
                if (!HealthHelpers.IsLocalPlayer(__instance))
                {
                    return true;
                }

                if (dadGamerPlugin.Godmode.Value)
                {
                    return false;
                }

                if (bodyPart == EBodyPart.Head && dadGamerPlugin.IgnoreHeadShotDamage.Value)
                {
                    return false;
                }

                if (dadGamerPlugin.Keep1Health.Value)
                {
                    return false;
                }

                if (dadGamerPlugin.HealthPoolMode.Value && HealthHelpers.HasAnyLivingBodyPart(__instance))
                {
                    return false;
                }

                if (SecondChanceHelpers.TryHandleLethalPrevent(__instance))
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

    internal class KillPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.Kill));
        }

        [PatchPrefix]
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(ActiveHealthController __instance)
        {
            try
            {
                if (!HealthHelpers.IsLocalPlayer(__instance))
                {
                    return true;
                }

                if (dadGamerPlugin.Godmode.Value || dadGamerPlugin.Keep1Health.Value)
                {
                    return false;
                }

                if (dadGamerPlugin.HealthPoolMode.Value && HealthHelpers.HasAnyLivingBodyPart(__instance))
                {
                    return false;
                }

                if (SecondChanceHelpers.TryHandleLethalPrevent(__instance))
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

    internal class DoPainPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.DoPain));
        }

        [PatchPrefix]
        private static bool Prefix(ActiveHealthController __instance)
        {
            try
            {
                if (dadGamerPlugin.CODModeToggle.Value
                    && !dadGamerPlugin.CODBleedingDamageToggle.Value
                    && HealthHelpers.IsLocalPlayer(__instance))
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

    internal class DoFracturePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.DoFracture));
        }

        [PatchPrefix]
        private static bool Prefix(ActiveHealthController __instance)
        {
            try
            {
                if (dadGamerPlugin.CODModeToggle.Value
                    && !dadGamerPlugin.CODBleedingDamageToggle.Value
                    && HealthHelpers.IsLocalPlayer(__instance))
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
