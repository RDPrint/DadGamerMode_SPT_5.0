using System;
using System.Reflection;
using EFT;
using EFT.Interactive;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class ArcadeGameplayHelpers
    {
        internal static float GetMovementSpeedMultiplier()
        {
            float mult = 1f;

            if (dadGamerPlugin.OddJobMode.Value)
            {
                float oddJobScale = Mathf.Clamp(dadGamerPlugin.OddJobHeightPercent.Value / 100f, 0.20f, 0.50f);
                mult *= 1f / oddJobScale;
            }

            if (dadGamerPlugin.PlayerMovementSpeedEnabled.Value)
            {
                string speed = dadGamerPlugin.MovementSpeedMultiplier.Value;
                if (string.Equals(speed, "5x", StringComparison.OrdinalIgnoreCase))
                {
                    mult *= 5f;
                }
                else if (string.Equals(speed, "4x", StringComparison.OrdinalIgnoreCase))
                {
                    mult *= 4f;
                }
                else if (string.Equals(speed, "3x", StringComparison.OrdinalIgnoreCase))
                {
                    mult *= 3f;
                }
                else if (string.Equals(speed, "2x", StringComparison.OrdinalIgnoreCase))
                {
                    mult *= 2f;
                }
            }

            return mult;
        }

        internal static float GetMoonJumpMultiplier()
        {
            string mult = dadGamerPlugin.MoonJumpMultiplier.Value;
            if (string.Equals(mult, "20x", StringComparison.OrdinalIgnoreCase))
            {
                return 50f;
            }
            if (string.Equals(mult, "15x", StringComparison.OrdinalIgnoreCase))
            {
                return 30f;
            }
            if (string.Equals(mult, "10x", StringComparison.OrdinalIgnoreCase))
            {
                return 10f;
            }
            if (string.Equals(mult, "5x", StringComparison.OrdinalIgnoreCase))
            {
                return 5f;
            }
            if (string.Equals(mult, "4x", StringComparison.OrdinalIgnoreCase))
            {
                return 4f;
            }
            if (string.Equals(mult, "3x", StringComparison.OrdinalIgnoreCase))
            {
                return 3f;
            }
            if (string.Equals(mult, "2x", StringComparison.OrdinalIgnoreCase))
            {
                return 2f;
            }

            return 1f;
        }

        internal static float GetTurboFireRateMultiplier()
        {
            string mult = dadGamerPlugin.TurboFireRateMultiplier.Value;
            if (string.Equals(mult, "10x", StringComparison.OrdinalIgnoreCase))
            {
                return 10f;
            }
            if (string.Equals(mult, "5x", StringComparison.OrdinalIgnoreCase))
            {
                return 5f;
            }
            if (string.Equals(mult, "3x", StringComparison.OrdinalIgnoreCase))
            {
                return 3f;
            }
            if (string.Equals(mult, "2x", StringComparison.OrdinalIgnoreCase))
            {
                return 2f;
            }

            return 1f;
        }

        internal static float GetLaunchVelocity()
        {
            string mult = dadGamerPlugin.LaunchModePower.Value;
            if (string.Equals(mult, "20x", StringComparison.OrdinalIgnoreCase))
            {
                return 95f;
            }
            if (string.Equals(mult, "10x", StringComparison.OrdinalIgnoreCase))
            {
                return 55f;
            }
            if (string.Equals(mult, "5x", StringComparison.OrdinalIgnoreCase))
            {
                return 30f;
            }
            if (string.Equals(mult, "2x", StringComparison.OrdinalIgnoreCase))
            {
                return 15f;
            }

            return 0f;
        }

        internal static Vector3 ComputeLaunchDirection(Vector3 hitDirection, Vector3 fallbackAway)
        {
            Vector3 horiz = new Vector3(hitDirection.x, 0f, hitDirection.z);
            if (horiz.sqrMagnitude < 0.0001f)
            {
                horiz = new Vector3(fallbackAway.x, 0f, fallbackAway.z);
            }

            Vector3 baseDir = horiz.sqrMagnitude > 0.0001f ? horiz.normalized : Vector3.forward;
            return (baseDir + Vector3.up * 0.42f).normalized;
        }
    }

    internal class PlayerMovementSpeedPatch : ModulePatch
    {
        internal struct SpeedLimitSnapshot
        {
            public bool Valid;
            public float SavedLimit;
        }

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MovementContext), nameof(MovementContext.DirectApplyMotion));
        }

        [PatchPrefix]
        private static void Prefix(MovementContext __instance, ref Vector3 motion, out SpeedLimitSnapshot __state)
        {
            __state = default;
            try
            {
                if ((!dadGamerPlugin.PlayerMovementSpeedEnabled.Value && !dadGamerPlugin.OddJobMode.Value)
                    || __instance == null
                    || __instance._player == null
                    || !__instance._player.IsYourPlayer)
                {
                    return;
                }

                float mult = ArcadeGameplayHelpers.GetMovementSpeedMultiplier();
                if (mult <= 1.0001f)
                {
                    return;
                }

                motion.x *= mult;
                motion.z *= mult;

                if (__instance.CharacterController != null && __instance.CharacterController.SpeedLimit > 0f)
                {
                    __state = new SpeedLimitSnapshot
                    {
                        Valid = true,
                        SavedLimit = __instance.CharacterController.SpeedLimit
                    };
                    __instance.CharacterController.SpeedLimit *= mult;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        [PatchPostfix]
        private static void Postfix(MovementContext __instance, SpeedLimitSnapshot __state)
        {
            try
            {
                if (__state.Valid && __instance?.CharacterController != null)
                {
                    __instance.CharacterController.SpeedLimit = __state.SavedLimit;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class OddJobHeadBumpPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MovementContext), nameof(MovementContext.HeadBump));
        }

        [PatchPrefix]
        private static bool Prefix(MovementContext __instance, float velocity, ref bool __result)
        {
            try
            {
                if (!dadGamerPlugin.OddJobMode.Value || __instance == null || __instance._player == null || !__instance._player.IsYourPlayer)
                {
                    return true;
                }

                if (velocity <= 0f)
                {
                    __result = false;
                    return false;
                }

                float scale = Mathf.Clamp(dadGamerPlugin.OddJobHeightPercent.Value / 100f, 0.20f, 0.50f);
                float headHeight = __instance.CharacterController != null
                    ? __instance.CharacterController.height * scale
                    : 1.6f * scale;
                Vector3 checkPos = __instance._player.Position + Vector3.up * Mathf.Max(0.15f, headHeight);
                __result = Physics.CheckSphere(checkPos, 0.15f * scale, __instance._groundMask);
                return false;
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }

            return true;
        }
    }

    internal class OddJobCanStandAtPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MovementContext), nameof(MovementContext.CanStandAt));
        }

        [PatchPrefix]
        private static bool Prefix(MovementContext __instance, float h, ref bool __result)
        {
            try
            {
                if (!dadGamerPlugin.OddJobMode.Value || __instance == null || __instance._player == null || !__instance._player.IsYourPlayer)
                {
                    return true;
                }

                if (!__instance.IsInPronePose && h <= __instance.PoseLevel)
                {
                    __result = true;
                    return false;
                }

                float scale = Mathf.Clamp(dadGamerPlugin.OddJobHeightPercent.Value / 100f, 0.20f, 0.50f);
                float fullHeight = __instance.CharacterController != null
                    ? __instance.CharacterController.height * scale
                    : 1.6f * scale;
                float targetPose = Mathf.Clamp01(h);
                float scaledHeight = Mathf.Lerp(fullHeight * 0.55f, fullHeight, targetPose);
                float bottomOffset = Mathf.Min(0.10f * scale, scaledHeight * 0.25f);
                float halfHeight = Mathf.Max(0.03f, (scaledHeight - bottomOffset) * 0.5f);
                Vector3 center = __instance._player.Position + Vector3.up * (bottomOffset + halfHeight);
                float halfWidth = 0.18f * scale;
                __result = !Physics.CheckBox(
                    center,
                    new Vector3(halfWidth, halfHeight, halfWidth),
                    __instance.PlayerTransform.rotation,
                    __instance._groundMask,
                    QueryTriggerInteraction.Ignore);
                return false;
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }

            return true;
        }
    }

    internal class MoonJumpPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(JumpPlayerState), nameof(JumpPlayerState.Enter));
        }

        [PatchPostfix]
        private static void Postfix(JumpPlayerState __instance)
        {
            try
            {
                if (!dadGamerPlugin.MoonJumpEnabled.Value
                    || __instance == null
                    || __instance.MovementContext == null
                    || __instance.MovementContext._player == null
                    || !__instance.MovementContext._player.IsYourPlayer)
                {
                    return;
                }

                float heightMult = ArcadeGameplayHelpers.GetMoonJumpMultiplier();
                if (heightMult > 1f)
                {
                    __instance._skilledBoost *= Mathf.Sqrt(heightMult);
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class MoonJumpSlowFallPatch : ModulePatch
    {
        private const float SlowFallGravityScale = 0.25f;
        private const float MaxSlowFallSpeed = 3.2f;

        private struct GravityState
        {
            public float SlowFallDelta;
            public float OrigX;
            public float OrigZ;
            public bool PreserveHorizontal;
        }

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MovementContext), nameof(MovementContext.ApplyGravity));
        }

        [PatchPrefix]
        private static void Prefix(MovementContext __instance, ref Vector3 motion, ref float deltaTime, bool stickToGround, out GravityState __state)
        {
            __state = default;
            try
            {
                if (!dadGamerPlugin.MoonJumpEnabled.Value
                    || !stickToGround
                    || __instance == null
                    || __instance._player == null
                    || !__instance._player.IsYourPlayer
                    || __instance.IsGrounded)
                {
                    return;
                }

                __state.OrigX = motion.x;
                __state.OrigZ = motion.z;
                __state.PreserveHorizontal = true;

                if (motion.y <= 0f)
                {
                    __state.SlowFallDelta = deltaTime;
                    deltaTime *= SlowFallGravityScale;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        [PatchPostfix]
        private static void Postfix(ref Vector3 motion, GravityState __state)
        {
            if (__state.PreserveHorizontal)
            {
                motion.x = __state.OrigX;
                motion.z = __state.OrigZ;
            }

            if (__state.SlowFallDelta > 0f)
            {
                float minMotionY = -MaxSlowFallSpeed * __state.SlowFallDelta;
                if (motion.y < minMotionY)
                {
                    motion.y = minMotionY;
                }
            }
        }
    }

    internal class TurboFireRatePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.AutomaticFireOperation), nameof(Player.FirearmController.AutomaticFireOperation.Update));
        }

        [PatchPrefix]
        private static void Prefix(Player.FirearmController.AutomaticFireOperation __instance, ref float deltaTime)
        {
            try
            {
                if (!dadGamerPlugin.TurboFireRateEnabled.Value
                    || __instance == null
                    || __instance.Player == null
                    || !__instance.Player.IsYourPlayer)
                {
                    return;
                }

                float mult = ArcadeGameplayHelpers.GetTurboFireRateMultiplier();
                if (mult > 1f)
                {
                    deltaTime *= mult;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class TurboSingleFireRatePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.FireOperation), nameof(Player.FirearmController.FireOperation.Update));
        }

        [PatchPrefix]
        private static void Prefix(Player.FirearmController.FireOperation __instance, ref float deltaTime)
        {
            try
            {
                if (!dadGamerPlugin.TurboFireRateEnabled.Value
                    || __instance == null
                    || __instance.Player == null
                    || !__instance.Player.IsYourPlayer)
                {
                    return;
                }

                float mult = ArcadeGameplayHelpers.GetTurboFireRateMultiplier();
                if (mult > 1f)
                {
                    deltaTime *= mult;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class LaunchModePlayerOnDeadPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player), nameof(Player.OnDead));
        }

        [PatchPostfix]
        private static void Postfix(Player __instance)
        {
            try
            {
                if (!dadGamerPlugin.LaunchModeEnabled.Value || __instance == null || __instance.IsYourPlayer)
                {
                    return;
                }

                float velocity = ArcadeGameplayHelpers.GetLaunchVelocity();
                if (velocity <= 0f)
                {
                    return;
                }

                Corpse corpse = __instance.Corpse;
                CorpseRagdoll ragdoll = corpse != null ? corpse.Ragdoll : null;
                if (ragdoll == null)
                {
                    return;
                }

                Vector3 hitDir = __instance.LastDamageInfo.Direction;
                Vector3 fallbackAway = Vector3.zero;
                if (Comfort.Common.Singleton<GameWorld>.Instantiated && Comfort.Common.Singleton<GameWorld>.Instance?.MainPlayer != null)
                {
                    fallbackAway = __instance.Position - Comfort.Common.Singleton<GameWorld>.Instance.MainPlayer.Position;
                }

                Vector3 launchVel = ArcadeGameplayHelpers.ComputeLaunchDirection(hitDir, fallbackAway) * velocity;

                // CorpseRagdoll.Start() already ran synchronously inside CreateCorpse(), so apply velocity directly now
                // and clear _hasImpulse so WorkingCycle's TryToApplyImpulse() does not override it next frame.
                ragdoll._hasImpulse = false;

                var spawners = ragdoll._rigidbodySpawners;
                if (spawners == null)
                {
                    return;
                }

                for (int i = 0; i < spawners.Length; i++)
                {
                    Rigidbody rb = spawners[i]?.Rigidbody;
                    if (rb != null && !rb.isKinematic)
                    {
                        rb.WakeUp();
                        rb.linearDamping = 0.05f;
                        rb.angularDamping = 0.05f;
                        rb.AddForce(launchVel - rb.linearVelocity, ForceMode.VelocityChange);
                    }
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }
}
