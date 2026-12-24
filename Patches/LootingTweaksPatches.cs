using System;
using System.Reflection;
using RDPrint.DadGamerMode;
using EFT;
using EFT.Interactive;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class LootingTweaksHelpers
    {
        internal const float InstantInteractionMultiplier = 25f;

        private static bool _hasCapturedDefaultDelay;
        private static float _defaultDelayToOpenContainer = 0.4f;

        internal static bool IsInstantInteraction()
        {
            return string.Equals(dadGamerPlugin.InteractionSpeed.Value, "Instant", StringComparison.OrdinalIgnoreCase);
        }

        internal static float GetInteractionMultiplier()
        {
            string speed = dadGamerPlugin.InteractionSpeed.Value;
            if (string.Equals(speed, "Instant", StringComparison.OrdinalIgnoreCase))
            {
                return InstantInteractionMultiplier;
            }
            if (string.Equals(speed, "5x Faster", StringComparison.OrdinalIgnoreCase))
            {
                return 5f;
            }
            if (string.Equals(speed, "2x Faster", StringComparison.OrdinalIgnoreCase))
            {
                return 2f;
            }

            return 1f;
        }

        internal static void ApplyContainerOpenDelay()
        {
            EFTHardSettings settings = EFTHardSettings.Instance;
            if (settings == null)
            {
                return;
            }

            if (!_hasCapturedDefaultDelay)
            {
                _defaultDelayToOpenContainer = settings.DelayToOpenContainer;
                _hasCapturedDefaultDelay = true;
            }

            if (!dadGamerPlugin.FasterInteractionSpeed.Value)
            {
                settings.DelayToOpenContainer = _defaultDelayToOpenContainer;
                return;
            }

            if (IsInstantInteraction())
            {
                settings.DelayToOpenContainer = 0f;
                return;
            }

            float mult = GetInteractionMultiplier();
            settings.DelayToOpenContainer = mult > 1f ? (_defaultDelayToOpenContainer / mult) : _defaultDelayToOpenContainer;
        }

        internal static void BeforeUnlock(KeyComponent key, Player player, out int prevUsages)
        {
            prevUsages = key != null ? key.NumberOfUsages : 0;

            if (!dadGamerPlugin.UnlimitedKeyUses.Value || key == null || player == null || !player.IsYourPlayer)
            {
                return;
            }

            // Temporarily lower NumberOfUsages before UnlockOperation so 1-use keys/keycards are not discarded
            int maxUsages = key.Template != null ? key.Template.MaximumNumberOfUsage : 0;
            if (maxUsages > 0 && prevUsages >= maxUsages - 1)
            {
                key.NumberOfUsages = 0;
            }
        }

        internal static void AfterUnlock(KeyComponent key, Player player, int prevUsages)
        {
            if (!dadGamerPlugin.UnlimitedKeyUses.Value || key == null || player == null || !player.IsYourPlayer)
            {
                return;
            }

            key.NumberOfUsages = prevUsages;
        }
    }

    internal class WorldInteractiveSmoothOpenPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(WorldInteractiveObject), nameof(WorldInteractiveObject.SmoothDoorOpenCoroutine));
        }

        [PatchPrefix]
        private static void Prefix(bool isLocalInteraction, ref float speed)
        {
            if (dadGamerPlugin.FasterInteractionSpeed.Value && isLocalInteraction)
            {
                speed *= LootingTweaksHelpers.GetInteractionMultiplier();
            }
        }
    }

    internal class KeycardDoorSmoothOpenPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(KeycardDoor), nameof(KeycardDoor.SmoothDoorOpenCoroutine));
        }

        [PatchPrefix]
        private static void Prefix(bool isLocalInteraction, ref float speed)
        {
            if (dadGamerPlugin.FasterInteractionSpeed.Value && isLocalInteraction)
            {
                speed *= LootingTweaksHelpers.GetInteractionMultiplier();
            }
        }
    }

    internal class LootableContainerSmoothOpenPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(LootableContainer), nameof(LootableContainer.SmoothDoorOpenCoroutine));
        }

        [PatchPrefix]
        private static void Prefix(bool isLocalInteraction, ref float speed)
        {
            if (dadGamerPlugin.FasterInteractionSpeed.Value && isLocalInteraction)
            {
                speed *= LootingTweaksHelpers.GetInteractionMultiplier();
            }
        }
    }

    internal class WorldInteractiveUnlockOperationPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(WorldInteractiveObject), nameof(WorldInteractiveObject.UnlockOperation));
        }

        [PatchPrefix]
        private static void Prefix(KeyComponent key, Player player, out int __state)
        {
            LootingTweaksHelpers.BeforeUnlock(key, player, out __state);
        }

        [PatchPostfix]
        private static void Postfix(KeyComponent key, Player player, int __state)
        {
            LootingTweaksHelpers.AfterUnlock(key, player, __state);
        }
    }

    internal class KeycardDoorUnlockOperationPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(KeycardDoor), nameof(KeycardDoor.UnlockOperation));
        }

        [PatchPrefix]
        private static void Prefix(KeyComponent key, Player player, out int __state)
        {
            LootingTweaksHelpers.BeforeUnlock(key, player, out __state);
        }

        [PatchPostfix]
        private static void Postfix(KeyComponent key, Player player, int __state)
        {
            LootingTweaksHelpers.AfterUnlock(key, player, __state);
        }
    }
}
