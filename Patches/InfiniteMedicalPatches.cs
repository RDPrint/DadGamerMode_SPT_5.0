using System;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class InfiniteMedicalHelpers
    {
        [ThreadStatic]
        internal static int SuppressRemoveDepth;

        internal static bool ShouldPreserve(ActiveHealthController.MedEffect effect)
        {
            if (!dadGamerPlugin.InfiniteMedicalUses.Value || effect == null || effect._medKit == null || effect.MedItem == null)
            {
                return false;
            }

            if (effect.MedItem.TryCast<FoodDrink>() != null)
            {
                return false;
            }

            if (!Singleton<GameWorld>.Instantiated)
            {
                return false;
            }

            Player mainPlayer = Singleton<GameWorld>.Instance?.MainPlayer;
            if (mainPlayer == null || mainPlayer.InventoryController == null)
            {
                return false;
            }

            IItemOwner owner = effect.MedItem.Owner;
            return owner != null && owner.Pointer == mainPlayer.InventoryController.Pointer;
        }

        internal static void RestoreHpResource(MedKitComponent medKit, float savedHp)
        {
            if (medKit == null || savedHp <= 0f)
            {
                return;
            }

            if (medKit.HpResource != savedHp)
            {
                medKit.HpResource = savedHp;
                medKit.Item?.RaiseRefreshEvent(false, false);
            }
        }
    }

    internal class MedEffectRegularUpdatePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController.MedEffect), nameof(ActiveHealthController.MedEffect.RegularUpdate), new[] { typeof(float) });
        }

        [PatchPrefix]
        private static void Prefix(ActiveHealthController.MedEffect __instance, out float __state)
        {
            __state = -1f;
            try
            {
                if (InfiniteMedicalHelpers.ShouldPreserve(__instance))
                {
                    __state = __instance._medKit.HpResource;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        [PatchPostfix]
        private static void Postfix(ActiveHealthController.MedEffect __instance, float __state)
        {
            try
            {
                if (__state > 0f && dadGamerPlugin.InfiniteMedicalUses.Value && __instance?._medKit != null)
                {
                    InfiniteMedicalHelpers.RestoreHpResource(__instance._medKit, __state);
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class MedEffectResiduePatch : ModulePatch
    {
        internal struct ResidueSnapshot
        {
            public bool Active;
            public float SavedHp;
        }

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController.MedEffect), nameof(ActiveHealthController.MedEffect.Residue));
        }

        [PatchPrefix]
        private static void Prefix(ActiveHealthController.MedEffect __instance, out ResidueSnapshot __state)
        {
            __state = default;
            try
            {
                if (InfiniteMedicalHelpers.ShouldPreserve(__instance))
                {
                    __state = new ResidueSnapshot
                    {
                        Active = true,
                        SavedHp = __instance._medKit.HpResource
                    };
                    InfiniteMedicalHelpers.SuppressRemoveDepth++;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        [PatchFinalizer]
        private static void Finalizer(ActiveHealthController.MedEffect __instance, ResidueSnapshot __state)
        {
            try
            {
                if (__state.Active)
                {
                    if (InfiniteMedicalHelpers.SuppressRemoveDepth > 0)
                    {
                        InfiniteMedicalHelpers.SuppressRemoveDepth--;
                    }

                    if (dadGamerPlugin.InfiniteMedicalUses.Value && __instance?._medKit != null)
                    {
                        InfiniteMedicalHelpers.RestoreHpResource(__instance._medKit, __state.SavedHp);
                    }
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class MedEffectRemoveItemPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MedEffectHelper), nameof(MedEffectHelper.RemoveItem), new[] { typeof(Item) });
        }

        [PatchPrefix]
        private static bool Prefix(ref bool __result)
        {
            if (InfiniteMedicalHelpers.SuppressRemoveDepth > 0 && dadGamerPlugin.InfiniteMedicalUses.Value)
            {
                __result = false;
                return false;
            }

            return true;
        }
    }
}
