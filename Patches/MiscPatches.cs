using System;
using System.Reflection;
using Comfort.Common;
using RDPrint.DadGamerMode.Features;
using EFT;
using EFT.CameraControl;
using EFT.Interactive;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class MiscHelpers
    {
        internal static bool IsLocalPlayer(Player player)
        {
            return player != null && player.IsYourPlayer;
        }

        internal static void AddKeylessUnlockAction(GamePlayerOwner owner, WorldInteractiveObject wio, Il2CppSystem.Collections.Generic.List<InteractionAction> actions)
        {
            for (int i = 0; i < actions.Count; i++)
            {
                InteractionAction existing = actions[i];
                if (existing != null && string.Equals(existing.Name, "Unlock", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            var action = new InteractionAction
            {
                Name = "Unlock",
                Disabled = !wio.Operatable,
                Action = (Il2CppSystem.Action)new Action(() =>
                {
                    if (wio == null || wio.DoorState != EDoorState.Locked)
                    {
                        return;
                    }

                    owner?.Player?.MovementContext?.ResetCanUsePropState();
                    wio.LockForInteraction();
                    wio.Unlock();
                })
            };

            actions.Add(action);
        }
    }

    internal class UnlockAnyDoorPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(InteractionContextHelper), nameof(InteractionContextHelper.TryAddUnlock));
        }

        [PatchPostfix]
        private static void Postfix(GamePlayerOwner owner, WorldInteractiveObject worldInteractiveObject, Il2CppSystem.Collections.Generic.List<InteractionAction> actions, ref IResult __result)
        {
            try
            {
                if (!dadGamerPlugin.UnlockAnyDoor.Value || __result == null || __result.Succeed)
                {
                    return;
                }

                if (owner == null || !MiscHelpers.IsLocalPlayer(owner.Player) || worldInteractiveObject == null || actions == null)
                {
                    return;
                }

                // Scope to key-locked and keycard-locked objects (doors, trunks, containers); skip power/map-edge doors without KeyId
                if (string.IsNullOrEmpty(worldInteractiveObject.KeyId) || worldInteractiveObject.DoorState != EDoorState.Locked)
                {
                    return;
                }

                MiscHelpers.AddKeylessUnlockAction(owner, worldInteractiveObject, actions);
                __result = new SuccessfulResult().Cast<IResult>();
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class UnlockAnyKeycardDoorPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(InteractionContextHelper), nameof(InteractionContextHelper.GetAvailableActions),
                new[] { typeof(GamePlayerOwner), typeof(KeycardDoor), typeof(bool) });
        }

        [PatchPostfix]
        private static void Postfix(GamePlayerOwner owner, KeycardDoor door, bool isProxy, AvailableInteractionState __result)
        {
            try
            {
                if (!dadGamerPlugin.UnlockAnyDoor.Value || !isProxy || __result == null || __result.Actions == null)
                {
                    return;
                }

                if (owner == null || !MiscHelpers.IsLocalPlayer(owner.Player) || door == null || door.DoorState != EDoorState.Locked)
                {
                    return;
                }

                if (string.IsNullOrEmpty(door.KeyId))
                {
                    return;
                }

                MiscHelpers.AddKeylessUnlockAction(owner, door, __result.Actions);
                if (__result.Actions.Count > 0)
                {
                    __result.Error = null;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class UnlockAnyCardReaderPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(InteractionContextHelper), nameof(InteractionContextHelper.GetAvailableActions),
                new[] { typeof(GamePlayerOwner), typeof(CardReader), typeof(bool) });
        }

        [PatchPostfix]
        private static void Postfix(GamePlayerOwner owner, CardReader reader, AvailableInteractionState __result)
        {
            try
            {
                if (!dadGamerPlugin.UnlockAnyDoor.Value || __result == null || __result.Actions == null)
                {
                    return;
                }

                if (owner == null || !MiscHelpers.IsLocalPlayer(owner.Player) || reader == null || reader.DoorState != EDoorState.Locked)
                {
                    return;
                }

                bool hasConfiguredKey = !string.IsNullOrEmpty(reader.KeyId) || (reader._keyMap != null && reader._keyMap.Length > 0);
                if (!hasConfiguredKey)
                {
                    return;
                }

                MiscHelpers.AddKeylessUnlockAction(owner, reader, __result.Actions);
                if (__result.Actions.Count > 0)
                {
                    __result.Error = null;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class PredatorCameraNightVisionPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(PlayerCameraController), nameof(PlayerCameraController.OnNightVisionChanged));
        }

        [PatchPrefix]
        private static bool Prefix(PlayerCameraController __instance)
        {
            if (PredatorVisionComponent.IsCustomVisionActive && __instance != null && MiscHelpers.IsLocalPlayer(__instance.Player))
            {
                return false;
            }

            return true;
        }
    }

    internal class PredatorCameraThermalVisionPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(PlayerCameraController), nameof(PlayerCameraController.OnThermalVisionChanged));
        }

        [PatchPrefix]
        private static bool Prefix(PlayerCameraController __instance)
        {
            if (PredatorVisionComponent.IsCustomVisionActive && __instance != null && MiscHelpers.IsLocalPlayer(__instance.Player))
            {
                return false;
            }

            return true;
        }
    }
}
