using System;
using System.Reflection;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class StormtrooperAimHelpers
    {
        internal static void GetAimParams(
            string accuracyPreset,
            out float spreadMultiplier,
            out float minAngleDeg,
            out float minTimeCoef)
        {
            if (string.Equals(accuracyPreset, "25%", StringComparison.OrdinalIgnoreCase))
            {
                spreadMultiplier = 6.0f;
                minAngleDeg = 4.5f;
                minTimeCoef = 0.70f;
                return;
            }

            if (string.Equals(accuracyPreset, "50%", StringComparison.OrdinalIgnoreCase))
            {
                spreadMultiplier = 3.5f;
                minAngleDeg = 2.8f;
                minTimeCoef = 0.50f;
                return;
            }

            if (string.Equals(accuracyPreset, "75%", StringComparison.OrdinalIgnoreCase))
            {
                spreadMultiplier = 2.0f;
                minAngleDeg = 1.5f;
                minTimeCoef = 0.35f;
                return;
            }

            spreadMultiplier = 1.0f;
            minAngleDeg = 0f;
            minTimeCoef = 0f;
        }
    }

    internal class StormtrooperAimPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BotAimingData), nameof(BotAimingData.RecalcOffset));
        }

        [PatchPostfix]
        private static void Postfix(BotAimingData __instance)
        {
            try
            {
                if (__instance == null || !dadGamerPlugin.StormtrooperAimEnabled.Value)
                {
                    return;
                }

                StormtrooperAimHelpers.GetAimParams(
                    dadGamerPlugin.StormtrooperAimAccuracy.Value,
                    out float spreadMultiplier,
                    out float minAngleDeg,
                    out float minTimeCoef);

                if (spreadMultiplier <= 1.0001f)
                {
                    return;
                }

                Vector3 offset = __instance._offsetStandart * spreadMultiplier;
                float dist = Mathf.Max(0.5f, __instance.LastDist2Target);
                float minRadius = dist * Mathf.Tan(minAngleDeg * Mathf.Deg2Rad);

                // Normalize bosses/raiders/rogues whose base spread or DIST_TO_SHOOT_NO_OFFSET is near zero
                if (offset.magnitude < minRadius)
                {
                    float radius = UnityEngine.Random.Range(minRadius * 0.65f, minRadius * 1.25f);
                    Vector3 dir = UnityEngine.Random.onUnitSphere;
                    dir.y *= 0.6f;
                    if (dir.sqrMagnitude < 0.0001f)
                    {
                        dir = Vector3.right;
                    }
                    offset = dir.normalized * radius;
                }

                __instance._offsetStandart = offset;
                if (__instance._timeCoef < minTimeCoef)
                {
                    __instance._timeCoef = minTimeCoef;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class StormtrooperEndTargetPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BotAimingData), nameof(BotAimingData.UpdateEndTargetPoint));
        }

        [PatchPrefix]
        private static void Prefix(BotAimingData __instance)
        {
            try
            {
                if (__instance == null || !dadGamerPlugin.StormtrooperAimEnabled.Value)
                {
                    return;
                }

                StormtrooperAimHelpers.GetAimParams(
                    dadGamerPlugin.StormtrooperAimAccuracy.Value,
                    out float spreadMultiplier,
                    out _,
                    out float minTimeCoef);

                if (spreadMultiplier > 1.0001f && __instance._timeCoef < minTimeCoef)
                {
                    // Prevent bosses' fast precicing speed / low MAX_AIMING_UPGRADE_BY_TIME from shrinking scatter to zero
                    __instance._timeCoef = minTimeCoef;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }
}
