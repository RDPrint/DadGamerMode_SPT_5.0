using System;
using System.Collections.Generic;
using System.Reflection;
using Comfort.Common;
using Diz.LanguageExtensions;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class InfiniteMedicalHelpers
    {
        private static readonly HashSet<string> ActiveProtectedItemIds = new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<IntPtr> ActiveProtectedItemPointers = new HashSet<IntPtr>();

        internal struct MedUseSnapshot
        {
            public bool Valid;
            public float SavedHp;
            public Item MedItem;
            public string ItemId;
            public IntPtr ItemPointer;
            public InventoryController InvController;
            public ItemAddress OriginalAddress;
            public string TemplateId;
            public bool SpawnedInSession;
            public bool HasBoundKey;
            public EBoundItem BoundKey;
        }

        internal static bool IsMedicalConsumable(Item item)
        {
            if (item == null)
            {
                return false;
            }

            if (item.TryCast<FoodDrink>() != null)
            {
                return false;
            }

            return item.TryCast<Meds>() != null
                || item.TryCast<Stimulator>() != null
                || item.GetItemComponent<MedKitComponent>() != null;
        }

        internal static void MarkProtectedItem(Item item)
        {
            if (item == null)
            {
                return;
            }

            string id = item.Id;
            if (!string.IsNullOrEmpty(id))
            {
                ActiveProtectedItemIds.Add(id);
            }

            if (item.Pointer != IntPtr.Zero)
            {
                ActiveProtectedItemPointers.Add(item.Pointer);
            }
        }

        internal static void UnmarkProtectedItem(string itemId, IntPtr itemPointer)
        {
            if (!string.IsNullOrEmpty(itemId))
            {
                ActiveProtectedItemIds.Remove(itemId);
            }

            if (itemPointer != IntPtr.Zero)
            {
                ActiveProtectedItemPointers.Remove(itemPointer);
            }
        }

        internal static bool IsTrackedProtectedItem(Item item)
        {
            if (item == null)
            {
                return false;
            }

            if (item.Pointer != IntPtr.Zero && ActiveProtectedItemPointers.Contains(item.Pointer))
            {
                return true;
            }

            string id = item.Id;
            return !string.IsNullOrEmpty(id) && ActiveProtectedItemIds.Contains(id);
        }

        internal static bool ShouldPreserveItem(Item item)
        {
            if (!dadGamerPlugin.InfiniteMedicalUses.Value || !IsMedicalConsumable(item))
            {
                return false;
            }

            if (IsTrackedProtectedItem(item))
            {
                return true;
            }

            if (!Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance == null)
            {
                return false;
            }

            Player mainPlayer = Singleton<GameWorld>.Instance.MainPlayer;
            InventoryController playerInv = mainPlayer?.InventoryController;
            if (mainPlayer == null || playerInv == null)
            {
                return false;
            }

            Item handsItem = mainPlayer.HandsController?.Item;
            if (handsItem != null && (handsItem.Pointer == item.Pointer || handsItem.Id == item.Id))
            {
                return true;
            }

            IItemOwner owner = item.Owner;
            if (IsMatchingOwner(owner, playerInv))
            {
                return true;
            }

            ItemAddress currentAddress = item.CurrentAddress;
            if (currentAddress != null)
            {
                IItemOwner parentOwner = currentAddress.GetOwnerOrNull();
                if (IsMatchingOwner(parentOwner, playerInv))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsMatchingOwner(IItemOwner owner, InventoryController playerInv)
        {
            if (owner == null || playerInv == null)
            {
                return false;
            }

            if (owner.Pointer == playerInv.Pointer)
            {
                return true;
            }

            Item ownerRoot = owner.RootItem;
            CompoundItem playerRoot = playerInv.Root;
            return ownerRoot != null && playerRoot != null && ownerRoot.Id == playerRoot.Id;
        }

        internal static bool ShouldPreserveEffect(ActiveHealthController.MedEffect effect)
        {
            if (!dadGamerPlugin.InfiniteMedicalUses.Value || effect == null)
            {
                return false;
            }

            Item medItem = effect.MedItem;
            if (!IsMedicalConsumable(medItem))
            {
                return false;
            }

            if (HealthHelpers.IsLocalPlayer(effect.HealthController))
            {
                return true;
            }

            return ShouldPreserveItem(medItem);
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

        internal static MedUseSnapshot CaptureSnapshot(ActiveHealthController.MedEffect effect)
        {
            MedUseSnapshot snapshot = default;
            if (!ShouldPreserveEffect(effect))
            {
                return snapshot;
            }

            Item medItem = effect.MedItem;
            MarkProtectedItem(medItem);

            InventoryController invController = effect.HealthController?.Player?.InventoryController;
            if (invController == null && Singleton<GameWorld>.Instantiated)
            {
                invController = Singleton<GameWorld>.Instance?.MainPlayer?.InventoryController;
            }

            ItemAddress originalAddress = medItem.CurrentAddress;
            bool hasBoundKey = false;
            EBoundItem boundKey = default;
            var boundItems = invController?.Inventory?.FastAccess?.BoundItems;
            if (boundItems != null)
            {
                foreach (var kvp in boundItems)
                {
                    if (kvp.Value != null && kvp.Value.Id == medItem.Id)
                    {
                        hasBoundKey = true;
                        boundKey = kvp.Key;
                        break;
                    }
                }
            }

            snapshot.Valid = true;
            snapshot.SavedHp = effect._medKit != null ? effect._medKit.HpResource : -1f;
            snapshot.MedItem = medItem;
            snapshot.ItemId = medItem.Id;
            snapshot.ItemPointer = medItem.Pointer;
            snapshot.InvController = invController;
            snapshot.OriginalAddress = originalAddress;
            snapshot.TemplateId = medItem.StringTemplateId;
            snapshot.SpawnedInSession = medItem.SpawnedInSession;
            snapshot.HasBoundKey = hasBoundKey;
            snapshot.BoundKey = boundKey;
            return snapshot;
        }

        internal static void RestoreIfConsumed(ActiveHealthController.MedEffect effect, MedUseSnapshot snapshot)
        {
            if (!snapshot.Valid)
            {
                return;
            }

            try
            {
                if (!dadGamerPlugin.InfiniteMedicalUses.Value)
                {
                    return;
                }

                if (snapshot.SavedHp > 0f && effect?._medKit != null)
                {
                    RestoreHpResource(effect._medKit, snapshot.SavedHp);
                }

                // Fallback replenish if the item was somehow removed despite MedEffectRemoveItemPatch
                if (snapshot.MedItem != null
                    && snapshot.MedItem.CurrentAddress == null
                    && snapshot.InvController != null
                    && snapshot.OriginalAddress != null
                    && !string.IsNullOrEmpty(snapshot.TemplateId)
                    && Singleton<ItemFactory>.Instantiated
                    && Singleton<ItemFactory>.Instance != null)
                {
                    string newId = snapshot.InvController.NextId.ToString();
                    Item replacement = Singleton<ItemFactory>.Instance.CreateItem(newId, snapshot.TemplateId, null);
                    if (replacement != null)
                    {
                        replacement.SpawnedInSession = snapshot.SpawnedInSession;
                        if (snapshot.SavedHp > 0f)
                        {
                            MedKitComponent repMedKit = replacement.GetItemComponent<MedKitComponent>();
                            if (repMedKit != null)
                            {
                                repMedKit.HpResource = snapshot.SavedHp;
                            }
                        }

                        OperationResult<AddResult> addResult = ItemManipulator.AddWithoutRestrictions(replacement, snapshot.OriginalAddress, snapshot.InvController);
                        if (addResult != null && addResult.Succeeded && addResult.Value != null)
                        {
                            addResult.Value.RaiseEvents(snapshot.InvController, CommandStatus.Begin);
                            addResult.Value.RaiseEvents(snapshot.InvController, CommandStatus.Succeed);

                            if (snapshot.HasBoundKey)
                            {
                                OperationResult<BindResult> bindResult = BindResult.Run(snapshot.InvController, replacement, snapshot.BoundKey, false);
                                if (bindResult != null && bindResult.Succeeded && bindResult.Value != null)
                                {
                                    bindResult.Value.RaiseEvents(snapshot.InvController, CommandStatus.Begin);
                                    bindResult.Value.RaiseEvents(snapshot.InvController, CommandStatus.Succeed);
                                }

                                AmmoAndGrenadeHelpers.RegisterPendingGrenadeBind(snapshot.ItemId, snapshot.InvController, replacement, snapshot.BoundKey);
                            }
                        }
                    }
                }
            }
            finally
            {
                UnmarkProtectedItem(snapshot.ItemId, snapshot.ItemPointer);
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
                if (__instance?._medKit != null && InfiniteMedicalHelpers.ShouldPreserveEffect(__instance))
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
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController.MedEffect), nameof(ActiveHealthController.MedEffect.Residue));
        }

        [PatchPrefix]
        private static void Prefix(ActiveHealthController.MedEffect __instance, out InfiniteMedicalHelpers.MedUseSnapshot __state)
        {
            __state = default;
            try
            {
                __state = InfiniteMedicalHelpers.CaptureSnapshot(__instance);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        [PatchPostfix]
        private static void Postfix(ActiveHealthController.MedEffect __instance, InfiniteMedicalHelpers.MedUseSnapshot __state)
        {
            try
            {
                InfiniteMedicalHelpers.RestoreIfConsumed(__instance, __state);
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
        private static bool Prefix(Item item, ref bool __result)
        {
            try
            {
                if (InfiniteMedicalHelpers.ShouldPreserveItem(item))
                {
                    __result = false;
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
