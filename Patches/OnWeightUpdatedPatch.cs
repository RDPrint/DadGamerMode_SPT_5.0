using System.Reflection;
using RDPrint.DadGamerMode;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace RDPrint.DadGamerMode.Patches
{
    internal class OnWeightUpdatedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(InventoryEquipment), nameof(InventoryEquipment.GetTotalWeight));
        }

        [PatchPostfix]
        internal static void Postfix(ref float __result)
        {
            int totalWeightReduction = dadGamerPlugin.totalWeightReductionPercentage.Value;
            if (totalWeightReduction == 100)
            {
                return;
            }

            __result *= totalWeightReduction / 100f;
        }
    }
}