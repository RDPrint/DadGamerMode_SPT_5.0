using System;
using System.Reflection;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    internal class StoreAnyItemInContainerPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Grid), nameof(Grid.CheckCompatibility), new[] { typeof(Item) });
        }

        [PatchPrefix]
        private static bool Prefix(ref bool __result)
        {
            try
            {
                if (dadGamerPlugin.StoreAnyItemInAnyContainer.Value)
                {
                    __result = true;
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
