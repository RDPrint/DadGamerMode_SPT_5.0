using System;
using System.Reflection;
using EFT;
using EFT.Ballistics;
using HarmonyLib;
using RDPrint.DadGamerMode.Features;
using SPTushonka.Reflection.Patching;
using Il2CppSystems.Effects;
using UnityEngine;

namespace RDPrint.DadGamerMode.Patches
{
    internal class PaintballAddEffectEmitPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Effects), nameof(Effects.AddEffectEmit));
        }

        [PatchPrefix]
        private static bool Prefix(
            Effects.Effect effect,
            Vector3 position,
            Vector3 normal,
            BallisticCollider hitCollider,
            float volume,
            bool isKnife,
            bool isGrenade,
            EPointOfView pov)
        {
            try
            {
                if (!dadGamerPlugin.PaintballMode.Value || isKnife)
                {
                    return true;
                }

                string effectName = effect?.Name ?? string.Empty;

                if (isGrenade)
                {
                    // SmallPhysicsObject.StartPartciles emits break particles via EmitGrenade with volume = 0f; real explosions pass volume > 0f.
                    if (volume > 0f
                        && effectName.IndexOf("smoke", StringComparison.OrdinalIgnoreCase) < 0
                        && effectName.IndexOf("stun", StringComparison.OrdinalIgnoreCase) < 0
                        && effectName.IndexOf("flash", StringComparison.OrdinalIgnoreCase) < 0
                        && effectName.IndexOf("zarya", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        PartyAndPaintComponent.SpawnGrenadePaintCluster(position, normal);
                    }

                    return true;
                }

                // Non-collider string effects (e.g. LampController sparks, SniperImitator, or GrenadeCartridge.BlowUp "Grenade_indoor")
                if (hitCollider == null)
                {
                    if (effectName.IndexOf("grenade", StringComparison.OrdinalIgnoreCase) >= 0
                        || effectName.IndexOf("explosion", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        PartyAndPaintComponent.SpawnGrenadePaintCluster(position, normal);
                    }

                    return true;
                }

                if (hitCollider.GetComponentInParent<Player>() != null)
                {
                    return true;
                }

                if (hitCollider.TypeOfMaterial == MaterialType.Glass || hitCollider.TypeOfMaterial == MaterialType.GlassShattered)
                {
                    PartyAndPaintComponent.SpawnPaintGlassSplash(position, normal);
                    return true;
                }

                PartyAndPaintComponent.SpawnPaintSplat(position, normal, hitCollider.transform, false);

                if (effect != null)
                {
                    float distance = Camera.main != null ? Vector3.Distance(Camera.main.transform.position, position) : 10f;
                    effect.PlaySound(position, distance, volume, pov == EPointOfView.FirstPerson, false);
                }

                return false;
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }

            return true;
        }
    }

    internal class PaintballPlayerApplyShotPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player), nameof(Player.ApplyShot));
        }

        [PatchPostfix]
        private static void Postfix(Player __instance, DamageInfo damageInfo)
        {
            try
            {
                if (!dadGamerPlugin.PaintballMode.Value || __instance == null || __instance.IsYourPlayer)
                {
                    return;
                }

                if (damageInfo.DamageType != EDamageType.Bullet
                    && damageInfo.DamageType != EDamageType.GrenadeFragment
                    && damageInfo.DamageType != EDamageType.Explosion
                    && damageInfo.DamageType != EDamageType.Blunt)
                {
                    return;
                }

                Vector3 hitPos = damageInfo.HitPoint.sqrMagnitude > 0.001f
                    ? damageInfo.HitPoint
                    : __instance.Position + Vector3.up * 1.1f;

                Vector3 hitNormal = damageInfo.HitNormal.sqrMagnitude > 0.001f
                    ? damageInfo.HitNormal.normalized
                    : (damageInfo.Direction.sqrMagnitude > 0.001f ? -damageInfo.Direction.normalized : Vector3.up);

                Transform attachTo = damageInfo.HitCollider != null
                    ? damageInfo.HitCollider.transform
                    : __instance.Transform.Original;

                PartyAndPaintComponent.SpawnPaintSplat(hitPos, hitNormal, attachTo, true);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class ConfettiHeadshotPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player), nameof(Player.OnBeenKilledByAggressor));
        }

        [PatchPostfix]
        private static void Postfix(Player __instance, EBodyPart bodyPart)
        {
            try
            {
                if (!dadGamerPlugin.ConfettiHeadshots.Value || __instance == null || bodyPart != EBodyPart.Head)
                {
                    return;
                }

                Vector3 headPos = __instance.PlayerBones != null && __instance.PlayerBones.Head != null
                    ? __instance.PlayerBones.Head.position + Vector3.up * 0.08f
                    : __instance.Position + Vector3.up * 1.55f;

                PartyAndPaintComponent.TriggerConfettiHeadshot(headPos);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class SqueakyVoiceSpeechPatch : ModulePatch
    {
        private const float SqueakyPitch = 1.65f;

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player), nameof(Player.PlaySpeechFromTime));
        }

        [PatchPostfix]
        private static void Postfix(Player __instance)
        {
            try
            {
                if (__instance == null || __instance.SpeechSource == null)
                {
                    return;
                }

                float pitch = dadGamerPlugin.KickedInTheNutsMode.Value && !__instance.IsYourPlayer
                    ? SqueakyPitch
                    : 1f;

                __instance.SpeechSource.SetPitch(pitch);
                if (__instance.SpeechSource.Source1 != null)
                {
                    __instance.SpeechSource.Source1.pitch = pitch;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class SqueakyVoiceBetterSourceReleasePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BetterSource), nameof(BetterSource.Release), Type.EmptyTypes);
        }

        [PatchPostfix]
        private static void Postfix(BetterSource __instance)
        {
            try
            {
                if (__instance == null)
                {
                    return;
                }

                __instance.SetPitch(1f);
                if (__instance.Source1 != null)
                {
                    __instance.Source1.pitch = 1f;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }
}
