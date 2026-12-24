using System;
using System.Collections.Generic;
using System.Reflection;
using RDPrint.DadGamerMode;
using EFT.Hideout;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    internal class InstantUpdatePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ItemsProducerBase), nameof(ItemsProducerBase.Update));
        }

        [PatchPrefix]
        private static bool Prefix(ItemsProducerBase __instance, float deltaTime)
        {
            if (!dadGamerPlugin.InstantProductionEnabled.Value)
            {
                return true;
            }

            try
            {
                if (__instance == null || __instance.ProducingItems == null)
                {
                    return false;
                }

                var itemsToComplete = new List<KeyValuePair<string, ProducingItemController>>();
                foreach (var kvp in __instance.ProducingItems)
                {
                    if (kvp.Key != "5d5589c1f934db045e6c5492" && kvp.Key != "5d5c205bd582a50d042a3c0e")
                    {
                        itemsToComplete.Add(new KeyValuePair<string, ProducingItemController>(kvp.Key, kvp.Value));
                    }
                }

                foreach (var kvp in itemsToComplete)
                {
                    if (__instance.Schemes != null && __instance.Schemes.TryGetValue(kvp.Key, out var scheme))
                    {
                        __instance.CompleteProduction(kvp.Value, scheme);
                    }
                }
            }
            catch (Exception ex)
            {
                dadGamerPlugin.Logger?.LogError($"Unexpected error during InstantProduction: {ex.Message}");
            }

            return true;
        }
    }

    internal static class ItemsProducerExtensions
    {
        public static void CompleteProduction(this ItemsProducerBase __instance, ProducingItemController producingItem, BaseHideoutScheme scheme)
        {
            if (__instance == null || producingItem == null || scheme == null)
            {
                dadGamerPlugin.Logger?.LogError("CompleteProduction: __instance, producingItem, or scheme is null.");
                return;
            }

            try
            {
                if (producingItem._producingProcess == null)
                {
                    dadGamerPlugin.Logger?.LogError("CompleteProduction: producingItem._producingProcess is null.");
                    return;
                }

                producingItem._producingProcess.Progress = 1.0;

                Item item = __instance.CreateCompleteItem(scheme);
                if (item == null)
                {
                    dadGamerPlugin.Logger?.LogError("CompleteProduction: item is null.");
                    return;
                }

                if (__instance.ProducingItems != null && __instance.ProducingItems.ContainsKey(producingItem.SchemeId))
                {
                    __instance.BeforeProductionComplete(producingItem.SchemeId);
                    __instance.CompleteItemsStorage.AddItem(scheme._id, item);
                    __instance.ProducingItems.Remove(producingItem.SchemeId);
                    __instance.SetDetailsData();
                }
                else
                {
                    dadGamerPlugin.Logger?.LogError($"SchemeId {producingItem.SchemeId} not found in ProducingItems.");
                }
            }
            catch (Exception ex)
            {
                dadGamerPlugin.Logger?.LogError($"Unexpected error during CompleteProduction: {ex.Message}");
            }
        }
    }
}