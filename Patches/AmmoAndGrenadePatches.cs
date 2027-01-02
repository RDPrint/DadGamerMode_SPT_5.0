using System;
using System.Collections.Generic;
using System.Reflection;
using Comfort.Common;
using Diz.LanguageExtensions;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class AmmoAndGrenadeHelpers
    {
        internal struct AmmoInfo
        {
            public string TemplateId;
            public bool SpawnedInSession;
        }

        internal struct PendingMagRefill
        {
            public bool HasPreferredInfo;
            public AmmoInfo PreferredInfo;
        }

        internal struct PendingGrenadeBind
        {
            public InventoryController InvController;
            public Item Replacement;
            public EBoundItem BoundKey;
        }

        private static readonly Dictionary<string, AmmoInfo> _lastKnownMagAmmo = new Dictionary<string, AmmoInfo>();
        private static readonly Dictionary<string, PendingMagRefill> _pendingMagRefills = new Dictionary<string, PendingMagRefill>();
        private static readonly Dictionary<string, PendingGrenadeBind> _pendingGrenadeBinds = new Dictionary<string, PendingGrenadeBind>();

        internal static void ResetRaidState()
        {
            _lastKnownMagAmmo.Clear();
            _pendingMagRefills.Clear();
            _pendingGrenadeBinds.Clear();
        }

        internal static void RegisterPendingGrenadeBind(string oldGrenadeId, InventoryController invController, Item replacement, EBoundItem boundKey)
        {
            if (string.IsNullOrEmpty(oldGrenadeId) || invController == null || replacement == null)
            {
                return;
            }

            _pendingGrenadeBinds[oldGrenadeId] = new PendingGrenadeBind
            {
                InvController = invController,
                Replacement = replacement,
                BoundKey = boundKey
            };
        }

        internal static void TryRefreshPendingGrenadeBind(string oldGrenadeId)
        {
            if (string.IsNullOrEmpty(oldGrenadeId) || !_pendingGrenadeBinds.TryGetValue(oldGrenadeId, out PendingGrenadeBind pending))
            {
                return;
            }

            _pendingGrenadeBinds.Remove(oldGrenadeId);

            if (pending.InvController == null || pending.Replacement == null)
            {
                return;
            }

            var boundItems = pending.InvController.Inventory?.FastAccess?.BoundItems;
            if (boundItems != null && (!boundItems.TryGetValue(pending.BoundKey, out Item currentBound) || currentBound == null || currentBound.Id != pending.Replacement.Id))
            {
                return;
            }

            pending.InvController.RaiseBindItemEvent(new BindItemEventArgs(pending.Replacement, pending.BoundKey, CommandStatus.Begin, pending.InvController));
            pending.InvController.RaiseBindItemEvent(new BindItemEventArgs(pending.Replacement, pending.BoundKey, CommandStatus.Succeed, pending.InvController));
        }

        internal static bool TryGetLocalPlayer(out Player mainPlayer)
        {
            mainPlayer = null;
            if (!Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance == null)
            {
                return false;
            }

            mainPlayer = Singleton<GameWorld>.Instance.MainPlayer;
            return mainPlayer != null && mainPlayer.InventoryController != null;
        }

        internal static bool IsLocalPlayer(Player player)
        {
            return player != null && player.IsYourPlayer;
        }

        internal static bool IsLocalPlayerController(ItemController controller)
        {
            if (controller == null || !TryGetLocalPlayer(out Player mainPlayer))
            {
                return false;
            }

            return controller.Pointer == mainPlayer.InventoryController.Pointer;
        }

        internal static void RememberMagazineAmmo(Magazine mag)
        {
            if (mag == null || string.IsNullOrEmpty(mag.Id) || mag.Count <= 0)
            {
                return;
            }

            Ammo ammo = GetTopAmmoFromMag(mag);
            if (ammo != null && !string.IsNullOrEmpty(ammo.StringTemplateId))
            {
                _lastKnownMagAmmo[mag.Id] = new AmmoInfo
                {
                    TemplateId = ammo.StringTemplateId,
                    SpawnedInSession = ammo.SpawnedInSession
                };
            }
        }

        internal static Ammo GetTopAmmoFromMag(Magazine mag)
        {
            if (mag == null)
            {
                return null;
            }

            StackSlot cartridges = mag.Cartridges;
            if (cartridges != null && cartridges.Count > 0 && cartridges.Last != null)
            {
                Ammo top = cartridges.Last.TryCast<Ammo>();
                if (top != null)
                {
                    return top;
                }
            }

            return mag.FirstRealAmmo()?.TryCast<Ammo>();
        }

        internal static bool TryResolveAmmoForMagazine(Magazine oldMag, Magazine nextMag, Weapon weapon, out AmmoInfo info)
        {
            info = default;
            if (oldMag == null)
            {
                return false;
            }

            // 1. Partial/tactical reload: keep using the top bullet type currently inside the old magazine
            Ammo existing = GetTopAmmoFromMag(oldMag);
            if (existing != null && !string.IsNullOrEmpty(existing.StringTemplateId))
            {
                info = new AmmoInfo
                {
                    TemplateId = existing.StringTemplateId,
                    SpawnedInSession = existing.SpawnedInSession
                };
                return true;
            }

            // 2. Empty magazine: use the last ammo template seen in this specific magazine during the raid
            if (!string.IsNullOrEmpty(oldMag.Id) && _lastKnownMagAmmo.TryGetValue(oldMag.Id, out AmmoInfo cached) && !string.IsNullOrEmpty(cached.TemplateId))
            {
                info = cached;
                return true;
            }

            // 3. Fallback: newly inserted magazine's ammo
            Ammo nextAmmo = GetTopAmmoFromMag(nextMag);
            if (nextAmmo != null && !string.IsNullOrEmpty(nextAmmo.StringTemplateId))
            {
                info = new AmmoInfo
                {
                    TemplateId = nextAmmo.StringTemplateId,
                    SpawnedInSession = nextAmmo.SpawnedInSession
                };
                return true;
            }

            // 4. Fallback: weapon chambered round or default ammo template
            if (weapon != null)
            {
                if (weapon.HasChambers && weapon.Chambers != null)
                {
                    for (int i = 0; i < weapon.Chambers.Length; i++)
                    {
                        Ammo chamberAmmo = weapon.Chambers[i]?.ContainedItem?.TryCast<Ammo>();
                        if (chamberAmmo != null && !string.IsNullOrEmpty(chamberAmmo.StringTemplateId))
                        {
                            info = new AmmoInfo
                            {
                                TemplateId = chamberAmmo.StringTemplateId,
                                SpawnedInSession = chamberAmmo.SpawnedInSession
                            };
                            return true;
                        }
                    }
                }

                AmmoTemplate defTpl = weapon.CurrentAmmoTemplate ?? weapon.Template?.TryCast<WeaponTemplate>()?.DefAmmoTemplate;
                if (defTpl != null && !string.IsNullOrEmpty(defTpl.StringId))
                {
                    info = new AmmoInfo
                    {
                        TemplateId = defTpl.StringId,
                        SpawnedInSession = false
                    };
                    return true;
                }
            }

            return false;
        }

        internal static void QueueMagazineRefill(Magazine oldMag, Magazine nextMag, Weapon weapon)
        {
            if (oldMag == null || string.IsNullOrEmpty(oldMag.Id))
            {
                return;
            }

            bool hasPreferred = TryResolveAmmoForMagazine(oldMag, nextMag, weapon, out AmmoInfo info);
            if (hasPreferred || dadGamerPlugin.AutoReloadRequiresAmmo.Value)
            {
                _pendingMagRefills[oldMag.Id] = new PendingMagRefill
                {
                    HasPreferredInfo = hasPreferred,
                    PreferredInfo = info
                };
            }
        }

        internal static void ClearPendingMagazineRefill(Magazine oldMag)
        {
            if (oldMag != null && !string.IsNullOrEmpty(oldMag.Id))
            {
                _pendingMagRefills.Remove(oldMag.Id);
            }
        }

        internal static void TryProcessPendingMagazineRefill(Player.FirearmController.ReloadExternalMagOperation op)
        {
            if (!dadGamerPlugin.AutoReloadMagazines.Value || op == null || !IsLocalPlayer(op.Player))
            {
                return;
            }

            Player.FirearmController.ReloadExternalMagResult magResult = op.ReloadExternalMagResult;
            if (magResult == null || magResult.MoveOldMagResult == null)
            {
                // Skip quick-reload dropped mags (RemoveOldMagResult) and missing results
                return;
            }

            Magazine oldMag = magResult.MoveOldMagResult.Item?.TryCast<Magazine>();
            if (oldMag == null || string.IsNullOrEmpty(oldMag.Id) || oldMag.TryCast<CylinderMagazine>() != null)
            {
                return;
            }

            if (!_pendingMagRefills.TryGetValue(oldMag.Id, out PendingMagRefill pending))
            {
                return;
            }

            _pendingMagRefills.Remove(oldMag.Id);

            // If the reload was interrupted/cancelled before the magazine moved out of the weapon, don't refill it.
            if (oldMag.CurrentAddress == null || oldMag.Parent?.Container?.ParentItem?.TryCast<Weapon>() != null)
            {
                return;
            }

            InventoryController invController = op.Player.InventoryController;
            if (invController == null || oldMag.Cartridges == null)
            {
                return;
            }

            int missing = oldMag.MaxCount - oldMag.Count;
            if (missing <= 0)
            {
                return;
            }

            if (dadGamerPlugin.AutoReloadRequiresAmmo.Value)
            {
                string preferredTemplateId = pending.HasPreferredInfo ? pending.PreferredInfo.TemplateId : null;
                if (TryRefillMagazineFromInventory(invController, oldMag, preferredTemplateId, missing))
                {
                    RememberMagazineAmmo(oldMag);
                    oldMag.RaiseRefreshEvent(true, true);
                }

                return;
            }

            if (pending.HasPreferredInfo
                && AddRoundsToStackSlot(invController, oldMag.Cartridges, pending.PreferredInfo.TemplateId, missing, pending.PreferredInfo.SpawnedInSession))
            {
                oldMag.RaiseRefreshEvent(true, true);
            }
        }

        private static bool TryRefillMagazineFromInventory(
            InventoryController invController,
            Magazine mag,
            string preferredTemplateId,
            int missing)
        {
            List<Ammo> compatibleAmmo = CollectCompatibleInventoryAmmo(invController, mag, preferredTemplateId);
            if (compatibleAmmo.Count == 0)
            {
                return false;
            }

            int remaining = missing;
            int totalAdded = 0;

            for (int i = 0; i < compatibleAmmo.Count && remaining > 0; i++)
            {
                Ammo sourceAmmo = compatibleAmmo[i];
                if (sourceAmmo == null || sourceAmmo.StackObjectsCount <= 0 || sourceAmmo.CurrentAddress == null)
                {
                    continue;
                }

                int available = sourceAmmo.StackObjectsCount;
                int want = Math.Min(remaining, available);
                int added = AddRoundsToStackSlotCount(invController, mag.Cartridges, sourceAmmo.StringTemplateId, want, sourceAmmo.SpawnedInSession);
                if (added <= 0)
                {
                    continue;
                }

                DepleteAmmoStack(invController, sourceAmmo, added);
                remaining -= added;
                totalAdded += added;
            }

            return totalAdded > 0;
        }

        private static List<Ammo> CollectCompatibleInventoryAmmo(
            InventoryController invController,
            Magazine mag,
            string preferredTemplateId)
        {
            var preferred = new List<Ammo>();
            var fallback = new List<Ammo>();

            InventoryEquipment equipment = invController?.Inventory?.Equipment;
            if (equipment == null || mag == null)
            {
                return preferred;
            }

            EquipmentSlot[] searchSlots =
            {
                EquipmentSlot.TacticalVest,
                EquipmentSlot.Pockets,
                EquipmentSlot.Backpack,
                EquipmentSlot.SecuredContainer,
                EquipmentSlot.ArmorVest
            };

            for (int i = 0; i < searchSlots.Length; i++)
            {
                Item slotItem = equipment.GetSlot(searchSlots[i])?.ContainedItem;
                CompoundItem container = slotItem?.TryCast<CompoundItem>();
                if (container != null)
                {
                    CollectAmmoFromCompound(container, mag, preferredTemplateId, preferred, fallback);
                }
            }

            preferred.AddRange(fallback);
            return preferred;
        }

        private static void CollectAmmoFromCompound(
            CompoundItem container,
            Magazine mag,
            string preferredTemplateId,
            List<Ammo> preferred,
            List<Ammo> fallback)
        {
            if (container == null
                || container.TryCast<Weapon>() != null
                || container.TryCast<Magazine>() != null)
            {
                return;
            }

            if (container.Grids != null)
            {
                var gridSnapshot = new List<Item>();
                for (int g = 0; g < container.Grids.Length; g++)
                {
                    Grid grid = container.Grids[g];
                    GridItemCollection collection = grid?.ContainedItems ?? grid?.ItemCollection;
                    if (collection == null)
                    {
                        continue;
                    }

                    gridSnapshot.Clear();
                    var dict = collection.Items;
                    if (dict != null && dict.Count > 0)
                    {
                        foreach (var kvp in dict)
                        {
                            if (kvp.Key != null)
                            {
                                gridSnapshot.Add(kvp.Key);
                            }
                        }
                    }
                    else
                    {
                        var enumerable = grid.Items;
                        if (enumerable != null)
                        {
                            foreach (Item item in enumerable)
                            {
                                if (item != null)
                                {
                                    gridSnapshot.Add(item);
                                }
                            }
                        }
                    }

                    for (int idx = 0; idx < gridSnapshot.Count; idx++)
                    {
                        ClassifyOrRecurseItem(gridSnapshot[idx], mag, preferredTemplateId, preferred, fallback);
                    }
                }
            }

            if (container.Slots != null)
            {
                for (int s = 0; s < container.Slots.Length; s++)
                {
                    Item nested = container.Slots[s]?.ContainedItem;
                    if (nested != null)
                    {
                        ClassifyOrRecurseItem(nested, mag, preferredTemplateId, preferred, fallback);
                    }
                }
            }
        }

        private static bool IsAmmoCompatibleWithMag(Magazine mag, Ammo ammo)
        {
            StackSlot cartridges = mag?.Cartridges;
            if (cartridges == null || ammo == null)
            {
                return false;
            }

            var filters = cartridges.Filters;
            if (filters != null && filters.Length > 0)
            {
                for (int i = 0; i < filters.Length; i++)
                {
                    ItemFilter filter = filters[i];
                    if (filter != null && filter.CheckItemFilter(ammo) && !filter.CheckItemExcludedFilter(ammo))
                    {
                        return true;
                    }
                }

                return false;
            }

            return cartridges.CheckCompatibility(ammo) || mag.CheckCompatibility(ammo);
        }

        private static void ClassifyOrRecurseItem(
            Item item,
            Magazine mag,
            string preferredTemplateId,
            List<Ammo> preferred,
            List<Ammo> fallback)
        {
            if (item == null)
            {
                return;
            }

            Ammo ammo = item.TryCast<Ammo>();
            if (ammo != null)
            {
                if (ammo.StackObjectsCount > 0
                    && !string.IsNullOrEmpty(ammo.StringTemplateId)
                    && IsAmmoCompatibleWithMag(mag, ammo))
                {
                    if (!string.IsNullOrEmpty(preferredTemplateId)
                        && string.Equals(ammo.StringTemplateId, preferredTemplateId, StringComparison.Ordinal))
                    {
                        preferred.Add(ammo);
                    }
                    else
                    {
                        fallback.Add(ammo);
                    }
                }

                return;
            }

            CompoundItem nestedContainer = item.TryCast<CompoundItem>();
            if (nestedContainer != null)
            {
                CollectAmmoFromCompound(nestedContainer, mag, preferredTemplateId, preferred, fallback);
            }
        }

        private static void DepleteAmmoStack(InventoryController invController, Ammo sourceAmmo, int countUsed)
        {
            if (invController == null || sourceAmmo == null || countUsed <= 0)
            {
                return;
            }

            if (countUsed >= sourceAmmo.StackObjectsCount)
            {
                OperationResult<RemoveResult> removeResult = ItemManipulator.Remove(sourceAmmo, invController, false);
                if (removeResult != null && removeResult.Succeeded && removeResult.Value != null)
                {
                    removeResult.Value.RaiseEvents(invController, CommandStatus.Begin);
                    removeResult.Value.RaiseEvents(invController, CommandStatus.Succeed);
                    return;
                }

                sourceAmmo.StackObjectsCount = 0;
                sourceAmmo.RaiseRefreshEvent(true, true);
                return;
            }

            OperationResult<SplitToNowhereResult> splitResult = ItemManipulator.SplitToNowhere(sourceAmmo, countUsed, invController, false);
            if (splitResult != null && splitResult.Succeeded && splitResult.Value != null)
            {
                splitResult.Value.RaiseEvents(invController, CommandStatus.Begin);
                splitResult.Value.RaiseEvents(invController, CommandStatus.Succeed);
                sourceAmmo.RaiseRefreshEvent(true, false);
                return;
            }

            sourceAmmo.StackObjectsCount -= countUsed;
            sourceAmmo.RaiseRefreshEvent(true, true);
        }

        internal static bool TryCreateAmmo(InventoryController invController, string templateId, int count, bool spawnedInSession, out Ammo ammo)
        {
            ammo = null;
            if (invController == null || string.IsNullOrEmpty(templateId) || !Singleton<ItemFactory>.Instantiated || Singleton<ItemFactory>.Instance == null)
            {
                return false;
            }

            string newId = invController.NextId.ToString();
            Item created = Singleton<ItemFactory>.Instance.CreateItem(newId, templateId, null);
            ammo = created?.TryCast<Ammo>();
            if (ammo == null)
            {
                return false;
            }

            int maxStack = Math.Max(1, ammo.StackMaxSize);
            ammo.IsUsed = false;
            ammo.SpawnedInSession = spawnedInSession;
            ammo.StackObjectsCount = Math.Clamp(count, 1, maxStack);
            return true;
        }

        internal static bool AddRoundsToStackSlot(InventoryController invController, StackSlot slot, string templateId, int countToAdd, bool spawnedInSession)
        {
            return AddRoundsToStackSlotCount(invController, slot, templateId, countToAdd, spawnedInSession) > 0;
        }

        internal static int AddRoundsToStackSlotCount(InventoryController invController, StackSlot slot, string templateId, int countToAdd, bool spawnedInSession)
        {
            if (invController == null || slot == null || string.IsNullOrEmpty(templateId) || countToAdd <= 0)
            {
                return 0;
            }

            int roomInMag = Math.Max(0, slot.MaxCount - slot.Count);
            int remaining = Math.Min(countToAdd, roomInMag);
            if (remaining <= 0)
            {
                return 0;
            }

            int addedCount = 0;

            // Top up existing stack in place when matching template & below StackMaxSize to avoid allocating extra IDs
            if (slot.Count > 0 && slot.Last != null)
            {
                Ammo last = slot.Last.TryCast<Ammo>();
                if (last != null && last.StringTemplateId == templateId && last.StackObjectsCount < last.StackMaxSize)
                {
                    int addToExisting = Math.Min(remaining, last.StackMaxSize - last.StackObjectsCount);
                    if (addToExisting > 0)
                    {
                        last.StackObjectsCount += addToExisting;
                        remaining -= addToExisting;
                        addedCount += addToExisting;
                    }
                }
            }

            while (remaining > 0)
            {
                if (!TryCreateAmmo(invController, templateId, remaining, spawnedInSession, out Ammo freshStack))
                {
                    break;
                }

                OperationResult<ContainerAddResult> addResult = slot.Add(freshStack, false);
                if (addResult == null || addResult.Failed)
                {
                    break;
                }

                remaining -= freshStack.StackObjectsCount;
                addedCount += freshStack.StackObjectsCount;
            }

            return addedCount;
        }

        internal static bool AddSingleRoundToChamber(InventoryController invController, Slot chamberSlot, string templateId, bool spawnedInSession)
        {
            if (invController == null || chamberSlot == null || chamberSlot.ContainedItem != null || string.IsNullOrEmpty(templateId))
            {
                return false;
            }

            if (!TryCreateAmmo(invController, templateId, 1, spawnedInSession, out Ammo freshRound))
            {
                return false;
            }

            OperationResult<ContainerAddResult> addResult = chamberSlot.AddWithoutRestrictions(freshRound);
            return addResult != null && addResult.Succeeded;
        }
    }

    internal class FireOperationProcessSingleShotPatch : ModulePatch
    {
        internal struct SingleShotSnapshot
        {
            public bool Valid;
            public Magazine Mag;
            public int MagCountBefore;
            public string MagAmmoTpl;
            public bool MagFir;
            public bool ChamberHadAmmo;
            public string ChamberAmmoTpl;
            public bool ChamberFir;
        }

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.FireOperationBase), nameof(Player.FirearmController.FireOperationBase.ProcessInventoryOperationsForSingleShot));
        }

        [PatchPrefix]
        private static void Prefix(Player.FirearmController.FireOperationBase __instance, out SingleShotSnapshot __state)
        {
            __state = default;
            try
            {
                if (__instance == null || !AmmoAndGrenadeHelpers.IsLocalPlayer(__instance.Player) || __instance.Weapon == null)
                {
                    return;
                }

                Weapon weapon = __instance.Weapon;
                Magazine mag = weapon.GetCurrentMagazine();
                if (mag != null && mag.TryCast<CylinderMagazine>() != null)
                {
                    mag = null;
                }

                // Always track the top bullet before firing so empty mags keep remembering their ammo type for Auto Reload
                AmmoAndGrenadeHelpers.RememberMagazineAmmo(mag);

                if (!dadGamerPlugin.InfiniteAmmo.Value)
                {
                    return;
                }

                Ammo magAmmo = AmmoAndGrenadeHelpers.GetTopAmmoFromMag(mag);
                Ammo chamberAmmo = (weapon.HasChambers && weapon.Chambers != null && weapon.Chambers.Length > 0)
                    ? weapon.Chambers[0]?.ContainedItem?.TryCast<Ammo>()
                    : null;

                __state = new SingleShotSnapshot
                {
                    Valid = true,
                    Mag = mag,
                    MagCountBefore = mag != null ? mag.Count : 0,
                    MagAmmoTpl = magAmmo?.StringTemplateId,
                    MagFir = magAmmo != null && magAmmo.SpawnedInSession,
                    ChamberHadAmmo = chamberAmmo != null && !chamberAmmo.IsUsed,
                    ChamberAmmoTpl = chamberAmmo?.StringTemplateId,
                    ChamberFir = chamberAmmo != null && chamberAmmo.SpawnedInSession
                };
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        [PatchPostfix]
        private static void Postfix(Player.FirearmController.FireOperationBase __instance, SingleShotSnapshot __state, ref Player.FirearmController.FireOperationBase.SingleShotData __result)
        {
            try
            {
                if (!__state.Valid || !dadGamerPlugin.InfiniteAmmo.Value || __instance == null || __instance.Player == null || __instance.Weapon == null)
                {
                    return;
                }

                if (__result.AmmoToFire == null && __result.FedAmmo == null)
                {
                    return;
                }

                InventoryController invController = __instance.Player.InventoryController;
                Weapon weapon = __instance.Weapon;
                if (invController == null)
                {
                    return;
                }

                if (__state.Mag != null && __state.Mag.Cartridges != null)
                {
                    if (__state.MagCountBefore == 0 && __state.ChamberHadAmmo && weapon.HasChambers && weapon.Chambers != null && weapon.Chambers.Length > 0 && weapon.Chambers[0].ContainedItem == null)
                    {
                        string chamberTpl = __state.ChamberAmmoTpl ?? __result.AmmoToFire?.StringTemplateId;
                        if (AmmoAndGrenadeHelpers.AddSingleRoundToChamber(invController, weapon.Chambers[0], chamberTpl, __state.ChamberFir))
                        {
                            __result.AmmoCountInChamberAfterShot = weapon.ChamberAmmoCount;
                        }
                    }
                    else if (__state.Mag.Count < __state.MagCountBefore)
                    {
                        string tplId = __state.MagAmmoTpl
                            ?? __result.FedAmmo?.StringTemplateId
                            ?? __result.AmmoToFire?.StringTemplateId
                            ?? __state.ChamberAmmoTpl;

                        int delta = __state.MagCountBefore - __state.Mag.Count;
                        if (AmmoAndGrenadeHelpers.AddRoundsToStackSlot(invController, __state.Mag.Cartridges, tplId, delta, __state.MagFir))
                        {
                            __result.AmmoCountInMagAfterShot = __state.Mag.Count;
                            if (weapon.HasChambers)
                            {
                                __result.AmmoCountInChamberAfterShot = weapon.ChamberAmmoCount;
                            }
                        }
                    }
                }
                else if (__state.Mag == null && __state.ChamberHadAmmo && weapon.HasChambers && weapon.Chambers != null && weapon.Chambers.Length > 0 && weapon.Chambers[0].ContainedItem == null)
                {
                    string chamberTpl = __state.ChamberAmmoTpl ?? __result.AmmoToFire?.StringTemplateId;
                    if (AmmoAndGrenadeHelpers.AddSingleRoundToChamber(invController, weapon.Chambers[0], chamberTpl, __state.ChamberFir))
                    {
                        __result.AmmoCountInChamberAfterShot = weapon.ChamberAmmoCount;
                    }
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class FireCylinderMagPrepareShotPatch : ModulePatch
    {
        internal struct CylinderShotSnapshot
        {
            public bool Valid;
            public Slot CamoraSlot;
            public int CamoraIndex;
            public string TemplateId;
            public bool SpawnedInSession;
        }

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.FireCylinderMagOperation), nameof(Player.FirearmController.FireCylinderMagOperation.PrepareShot));
        }

        [PatchPrefix]
        private static void Prefix(Player.FirearmController.FireCylinderMagOperation __instance, out CylinderShotSnapshot __state)
        {
            __state = default;
            try
            {
                if (!dadGamerPlugin.InfiniteAmmo.Value || __instance == null || !AmmoAndGrenadeHelpers.IsLocalPlayer(__instance.Player))
                {
                    return;
                }

                CylinderMagazine cylMag = __instance._cylinderMagazine;
                Weapon weapon = __instance.Weapon;
                if (cylMag == null || weapon == null)
                {
                    return;
                }

                Ammo ammo = cylMag.GetFirstAmmo(!weapon.CylinderHammerClosed);
                if (ammo == null)
                {
                    return;
                }

                Slot camoraSlot = ammo.Parent?.Container?.TryCast<Slot>();
                if (camoraSlot == null || string.IsNullOrEmpty(ammo.StringTemplateId))
                {
                    return;
                }

                __state = new CylinderShotSnapshot
                {
                    Valid = true,
                    CamoraSlot = camoraSlot,
                    CamoraIndex = __instance._camoraIndex,
                    TemplateId = ammo.StringTemplateId,
                    SpawnedInSession = ammo.SpawnedInSession
                };
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        [PatchPostfix]
        private static void Postfix(Player.FirearmController.FireCylinderMagOperation __instance, CylinderShotSnapshot __state)
        {
            try
            {
                if (!__state.Valid || !dadGamerPlugin.InfiniteAmmo.Value || __instance == null || __instance.Player == null)
                {
                    return;
                }

                if (__instance._singleShotData.AmmoToFire == null || __state.CamoraSlot == null || __state.CamoraSlot.ContainedItem != null)
                {
                    return;
                }

                InventoryController invController = __instance.Player.InventoryController;
                if (invController == null)
                {
                    return;
                }

                if (AmmoAndGrenadeHelpers.AddSingleRoundToChamber(invController, __state.CamoraSlot, __state.TemplateId, __state.SpawnedInSession))
                {
                    Weapon weapon = __instance.Weapon;
                    if (weapon?.ShellsInChambers != null && __state.CamoraIndex >= 0 && __state.CamoraIndex < weapon.ShellsInChambers.Length)
                    {
                        weapon.ShellsInChambers[__state.CamoraIndex] = null;
                    }
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class FireOnlyBarrelPrepareShotPatch : ModulePatch
    {
        internal struct ChamberEntry
        {
            public int Index;
            public string TemplateId;
            public bool SpawnedInSession;
        }

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.FireOnlyBarrelFireOperation), nameof(Player.FirearmController.FireOnlyBarrelFireOperation.PrepareShot));
        }

        [PatchPrefix]
        private static void Prefix(Player.FirearmController.FireOnlyBarrelFireOperation __instance, out List<ChamberEntry> __state)
        {
            __state = null;
            try
            {
                if (!dadGamerPlugin.InfiniteAmmo.Value || __instance == null || !AmmoAndGrenadeHelpers.IsLocalPlayer(__instance.Player))
                {
                    return;
                }

                Slot[] chambers = __instance.Weapon?.Chambers;
                if (chambers == null || chambers.Length == 0)
                {
                    return;
                }

                var list = new List<ChamberEntry>(chambers.Length);
                for (int i = 0; i < chambers.Length; i++)
                {
                    Ammo ammo = chambers[i]?.ContainedItem?.TryCast<Ammo>();
                    if (ammo != null && !ammo.IsUsed && !string.IsNullOrEmpty(ammo.StringTemplateId))
                    {
                        list.Add(new ChamberEntry
                        {
                            Index = i,
                            TemplateId = ammo.StringTemplateId,
                            SpawnedInSession = ammo.SpawnedInSession
                        });
                    }
                }

                if (list.Count > 0)
                {
                    __state = list;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        [PatchPostfix]
        private static void Postfix(Player.FirearmController.FireOnlyBarrelFireOperation __instance, List<ChamberEntry> __state)
        {
            try
            {
                if (__state == null || !dadGamerPlugin.InfiniteAmmo.Value || __instance == null || __instance.Player == null || __instance.Weapon?.Chambers == null)
                {
                    return;
                }

                if (__instance._singleShotsData == null || __instance._singleShotsData.Count == 0)
                {
                    return;
                }

                InventoryController invController = __instance.Player.InventoryController;
                if (invController == null)
                {
                    return;
                }

                Slot[] chambers = __instance.Weapon.Chambers;
                for (int i = 0; i < __state.Count; i++)
                {
                    ChamberEntry entry = __state[i];
                    if (entry.Index < 0 || entry.Index >= chambers.Length)
                    {
                        continue;
                    }

                    Slot slot = chambers[entry.Index];
                    if (slot != null && slot.ContainedItem == null)
                    {
                        if (AmmoAndGrenadeHelpers.AddSingleRoundToChamber(invController, slot, entry.TemplateId, entry.SpawnedInSession))
                        {
                            if (__instance.Weapon.ShellsInChambers != null && entry.Index < __instance.Weapon.ShellsInChambers.Length)
                            {
                                __instance.Weapon.ShellsInChambers[entry.Index] = null;
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class LauncherFireOnFireEventPatch : ModulePatch
    {
        internal struct LauncherShotSnapshot
        {
            public bool Valid;
            public Launcher Launcher;
            public Slot Chamber;
            public string TemplateId;
            public bool SpawnedInSession;
        }

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.LauncherFire), nameof(Player.FirearmController.LauncherFire.OnFireEvent));
        }

        [PatchPrefix]
        private static void Prefix(Player.FirearmController.LauncherFire __instance, out LauncherShotSnapshot __state)
        {
            __state = default;
            try
            {
                if (!dadGamerPlugin.InfiniteAmmo.Value || __instance == null || __instance._isShotFired || !AmmoAndGrenadeHelpers.IsLocalPlayer(__instance.Player))
                {
                    return;
                }

                Launcher launcher = __instance.Controller?.UnderbarrelWeapon;
                Slot chamber = launcher?.Chamber;
                Ammo ammo = chamber?.ContainedItem?.TryCast<Ammo>();
                if (chamber == null || ammo == null || string.IsNullOrEmpty(ammo.StringTemplateId))
                {
                    return;
                }

                __state = new LauncherShotSnapshot
                {
                    Valid = true,
                    Launcher = launcher,
                    Chamber = chamber,
                    TemplateId = ammo.StringTemplateId,
                    SpawnedInSession = ammo.SpawnedInSession
                };
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        [PatchPostfix]
        private static void Postfix(Player.FirearmController.LauncherFire __instance, LauncherShotSnapshot __state)
        {
            try
            {
                if (!__state.Valid || !dadGamerPlugin.InfiniteAmmo.Value || __instance == null || __instance.Player == null)
                {
                    return;
                }

                if (__state.Chamber == null || __state.Chamber.ContainedItem != null)
                {
                    return;
                }

                InventoryController invController = __instance.Player.InventoryController;
                if (invController == null)
                {
                    return;
                }

                if (AmmoAndGrenadeHelpers.AddSingleRoundToChamber(invController, __state.Chamber, __state.TemplateId, __state.SpawnedInSession))
                {
                    if (__state.Launcher?.ShellsInChambers != null && __state.Launcher.ShellsInChambers.Length > 0)
                    {
                        __state.Launcher.ShellsInChambers[0] = null;
                    }

                    __instance.FirearmsAnimator?.SetAmmoInChamber(1f);
                    __instance.FirearmsAnimator?.SetShellsInWeapon(0);
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class ReloadExternalMagResultRunPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.ReloadExternalMagResult), nameof(Player.FirearmController.ReloadExternalMagResult.Run));
        }

        [PatchPrefix]
        private static void Prefix(ItemController itemController, Weapon weapon, Magazine nextMagazine, bool quickReload, ItemAddress vestTargetAddress, out Magazine __state)
        {
            __state = null;
            try
            {
                if (!AmmoAndGrenadeHelpers.IsLocalPlayerController(itemController) || weapon == null)
                {
                    return;
                }

                Magazine oldMag = weapon.GetCurrentMagazine();
                AmmoAndGrenadeHelpers.RememberMagazineAmmo(oldMag);
                AmmoAndGrenadeHelpers.RememberMagazineAmmo(nextMagazine);

                if (dadGamerPlugin.AutoReloadMagazines.Value && !quickReload && vestTargetAddress != null && oldMag != null && oldMag.TryCast<CylinderMagazine>() == null)
                {
                    __state = oldMag;
                    AmmoAndGrenadeHelpers.QueueMagazineRefill(oldMag, nextMagazine, weapon);
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        [PatchPostfix]
        private static void Postfix(Magazine __state, Option<Player.FirearmController.ReloadExternalMagResult> __result)
        {
            try
            {
                if (__state != null && (__result == null || __result.Failed))
                {
                    AmmoAndGrenadeHelpers.ClearPendingMagazineRefill(__state);
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class ReloadExternalMagSwitchToIdlingPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.ReloadExternalMagOperation), nameof(Player.FirearmController.ReloadExternalMagOperation.SwitchToIdlingState));
        }

        [PatchPostfix]
        private static void Postfix(Player.FirearmController.ReloadExternalMagOperation __instance)
        {
            try
            {
                AmmoAndGrenadeHelpers.TryProcessPendingMagazineRefill(__instance);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class PlayerThrowGrenadePatch : ModulePatch
    {
        internal struct ThrowSnapshot
        {
            public bool Valid;
            public InventoryController InvController;
            public ThrowWeap Grenade;
            public ItemAddress OriginalAddress;
            public string TemplateId;
            public bool SpawnedInSession;
            public bool HasBoundKey;
            public EBoundItem BoundKey;
        }

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player), nameof(Player.ThrowGrenade));
        }

        [PatchPrefix]
        private static void Prefix(Player __instance, ThrowWeap grenade, bool simulate, out ThrowSnapshot __state)
        {
            __state = default;
            try
            {
                if (simulate || !dadGamerPlugin.UnlimitedGrenades.Value || __instance == null || !__instance.IsYourPlayer || grenade == null)
                {
                    return;
                }

                InventoryController invController = __instance.InventoryController;
                ItemAddress originalAddress = grenade.CurrentAddress ?? grenade.Parent;
                if (invController == null || originalAddress == null || string.IsNullOrEmpty(grenade.StringTemplateId))
                {
                    return;
                }

                bool hasBoundKey = false;
                EBoundItem boundKey = default;
                var boundItems = invController.Inventory?.FastAccess?.BoundItems;
                if (boundItems != null)
                {
                    foreach (var kvp in boundItems)
                    {
                        if (kvp.Value != null && kvp.Value.Id == grenade.Id)
                        {
                            hasBoundKey = true;
                            boundKey = kvp.Key;
                            break;
                        }
                    }
                }

                __state = new ThrowSnapshot
                {
                    Valid = true,
                    InvController = invController,
                    Grenade = grenade,
                    OriginalAddress = originalAddress,
                    TemplateId = grenade.StringTemplateId,
                    SpawnedInSession = grenade.SpawnedInSession,
                    HasBoundKey = hasBoundKey,
                    BoundKey = boundKey
                };
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        [PatchPostfix]
        private static void Postfix(ThrowSnapshot __state, OperationResult<Player.GrenadeThrowResult> __result)
        {
            try
            {
                if (!__state.Valid || !dadGamerPlugin.UnlimitedGrenades.Value || __result == null || __result.Failed)
                {
                    return;
                }

                if (__state.Grenade != null && __state.Grenade.CurrentAddress != null)
                {
                    return;
                }

                if (!Singleton<ItemFactory>.Instantiated || Singleton<ItemFactory>.Instance == null)
                {
                    return;
                }

                string newId = __state.InvController.NextId.ToString();
                Item replacement = Singleton<ItemFactory>.Instance.CreateItem(newId, __state.TemplateId, null);
                if (replacement == null)
                {
                    return;
                }

                replacement.SpawnedInSession = __state.SpawnedInSession;

                OperationResult<AddResult> addResult = ItemManipulator.AddWithoutRestrictions(replacement, __state.OriginalAddress, __state.InvController);
                if (addResult == null || addResult.Failed)
                {
                    // Fallback to another valid throwing slot if original slot became unavailable
                    var throwingSlots = __state.InvController.Inventory?.Equipment?.GrenadeThrowingSlots;
                    if (throwingSlots != null)
                    {
                        foreach (Slot slot in throwingSlots)
                        {
                            CompoundItem containerItem = slot?.ContainedItem?.TryCast<CompoundItem>();
                            if (containerItem?.Grids == null)
                            {
                                continue;
                            }

                            foreach (Grid grid in containerItem.Grids)
                            {
                                GridItemAddress fallbackAddress = grid?.FindLocationForItem(replacement);
                                if (fallbackAddress == null)
                                {
                                    continue;
                                }

                                addResult = ItemManipulator.AddWithoutRestrictions(replacement, fallbackAddress, __state.InvController);
                                if (addResult != null && addResult.Succeeded)
                                {
                                    break;
                                }
                            }

                            if (addResult != null && addResult.Succeeded)
                            {
                                break;
                            }
                        }
                    }
                }

                if (addResult != null && addResult.Succeeded && addResult.Value != null)
                {
                    addResult.Value.RaiseEvents(__state.InvController, CommandStatus.Begin);
                    addResult.Value.RaiseEvents(__state.InvController, CommandStatus.Succeed);

                    if (__state.HasBoundKey)
                    {
                        OperationResult<BindResult> bindResult = BindResult.Run(__state.InvController, replacement, __state.BoundKey, false);
                        if (bindResult != null && bindResult.Succeeded && bindResult.Value != null)
                        {
                            bindResult.Value.RaiseEvents(__state.InvController, CommandStatus.Begin);
                            bindResult.Value.RaiseEvents(__state.InvController, CommandStatus.Succeed);
                        }

                        AmmoAndGrenadeHelpers.RegisterPendingGrenadeBind(__state.Grenade?.Id, __state.InvController, replacement, __state.BoundKey);
                    }
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class DiscardResultRaiseEventsPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(DiscardResult), nameof(DiscardResult.RaiseEvents));
        }

        [PatchPostfix]
        private static void Postfix(DiscardResult __instance, CommandStatus status)
        {
            try
            {
                if (status != CommandStatus.Succeed || (!dadGamerPlugin.UnlimitedGrenades.Value && !dadGamerPlugin.InfiniteMedicalUses.Value) || __instance == null || __instance.Item == null)
                {
                    return;
                }

                AmmoAndGrenadeHelpers.TryRefreshPendingGrenadeBind(__instance.Item.Id);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }
}
