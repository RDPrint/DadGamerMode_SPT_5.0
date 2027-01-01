using System;
using System.Reflection;
using Comfort.Common;
using RDPrint.DadGamerMode;
using EFT;
using EFT.HealthSystem;
using EFT.InputSystem;
using EFT.InventoryLogic;
using EFT.NetworkPackets;
using EFT.UI;
using EFT.UI.DragAndDrop;
using EFT.UI.Health;
using HarmonyLib;
using Il2CppInterop.Runtime;
using JsonType;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class SecondChanceHelpers
    {
        private const float GraceDurationSeconds = 1.5f;
        private const float BannerDurationSeconds = 2.5f;

        private static bool _hasSecondChance = true;
        private static float _graceRemaining;
        private static bool _pendingPostfixClear;
        private static string _bannerText = string.Empty;
        private static float _bannerRemaining;

        internal static void ResetRaidState()
        {
            _hasSecondChance = true;
            _graceRemaining = 0f;
            _pendingPostfixClear = false;
            _bannerText = string.Empty;
            _bannerRemaining = 0f;
        }

        internal static void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || Features.PauseComponent.IsPaused)
            {
                return;
            }

            if (_graceRemaining > 0f)
            {
                _graceRemaining = Mathf.Max(0f, _graceRemaining - deltaTime);
                if (_graceRemaining <= 0f)
                {
                    _pendingPostfixClear = false;
                }
            }

            if (_bannerRemaining > 0f)
            {
                _bannerRemaining = Mathf.Max(0f, _bannerRemaining - deltaTime);
                if (_bannerRemaining <= 0f)
                {
                    _bannerText = string.Empty;
                }
            }
        }

        internal static bool TryGetBanner(out string text)
        {
            if (!string.IsNullOrEmpty(_bannerText) && _bannerRemaining > 0f && dadGamerPlugin.SecondChanceNotification.Value)
            {
                text = _bannerText;
                return true;
            }

            text = null;
            return false;
        }

        internal static bool IsGraceActiveFor(ActiveHealthController controller)
        {
            return _graceRemaining > 0f && HealthHelpers.IsLocalPlayer(controller);
        }

        internal static bool TryHandleLethalPrevent(ActiveHealthController controller)
        {
            if (!HealthHelpers.IsLocalPlayer(controller))
            {
                return false;
            }

            if (_graceRemaining > 0f)
            {
                return true;
            }

            if (!dadGamerPlugin.SecondChanceMode.Value || !_hasSecondChance)
            {
                return false;
            }

            _hasSecondChance = false;
            _graceRemaining = GraceDurationSeconds;
            _pendingPostfixClear = dadGamerPlugin.SecondChanceClearDebuffs.Value;

            if (_pendingPostfixClear)
            {
                ClearAllNegativeEffects(controller);
            }

            string restorePreset = dadGamerPlugin.SecondChanceRestore.Value;
            RestoreCriticalPart(controller, EBodyPart.Head, restorePreset);
            RestoreCriticalPart(controller, EBodyPart.Chest, restorePreset);

            if (dadGamerPlugin.SecondChanceNotification.Value)
            {
                _bannerText = "SECOND CHANCE ACTIVATED!";
                _bannerRemaining = BannerDurationSeconds;
            }

            dadGamerPlugin.Logger?.LogInfo($"DadGamerMode: Second Chance Mode saved player ({restorePreset})");
            return true;
        }

        internal static void ClearDebuffsIfPending(ActiveHealthController controller)
        {
            if (!_pendingPostfixClear || !IsGraceActiveFor(controller))
            {
                return;
            }

            _pendingPostfixClear = false;
            ClearAllNegativeEffects(controller);
        }

        private static void ClearAllNegativeEffects(ActiveHealthController controller)
        {
            if (controller == null)
            {
                return;
            }

            foreach (EBodyPart part in (EBodyPart[])Enum.GetValues(typeof(EBodyPart)))
            {
                controller.RemoveNegativeEffects(part);
            }
        }

        private static void RestoreCriticalPart(ActiveHealthController controller, EBodyPart part, string restorePreset)
        {
            if (controller == null || controller.BodyState == null)
            {
                return;
            }

            if (!controller.BodyState.TryGetValue(part, out var bodyPartState) || bodyPartState == null)
            {
                return;
            }

            bool wasDestroyed = bodyPartState.IsDestroyed;
            if (wasDestroyed)
            {
                controller.FullRestoreBodyPart(part);
            }

            HealthValue health = bodyPartState.Health;
            if (health == null || health.Maximum <= 0f)
            {
                return;
            }

            float targetHp = 1f;
            if (string.Equals(restorePreset, "100% HP", StringComparison.OrdinalIgnoreCase))
            {
                targetHp = health.Maximum;
            }
            else if (string.Equals(restorePreset, "50% HP", StringComparison.OrdinalIgnoreCase))
            {
                targetHp = Mathf.Max(1f, health.Maximum * 0.5f);
            }

            targetHp = Mathf.Clamp(targetHp, 1f, health.Maximum);
            if (wasDestroyed && health.Current > targetHp)
            {
                health.Current = 0f;
            }

            if (health.Current < targetHp)
            {
                controller.ChangeHealth(part, targetHp - health.Current, default(EFT.Ballistics.DamageInfo));
                if (health.Current < targetHp)
                {
                    health.Current = targetHp;
                }
            }
        }
    }

    internal class DestroyBodyPartPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.DestroyBodyPart));
        }

        [PatchPrefix]
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(ActiveHealthController __instance, EBodyPart bodyPart)
        {
            try
            {
                if (HealthHelpers.IsLocalPlayer(__instance))
                {
                    if (dadGamerPlugin.Godmode.Value)
                    {
                        return false;
                    }

                    if (bodyPart == EBodyPart.Head && dadGamerPlugin.IgnoreHeadShotDamage.Value)
                    {
                        return false;
                    }

                    if (dadGamerPlugin.Keep1Health.Value && HealthHelpers.IsKeep1HealthProtected(bodyPart))
                    {
                        return false;
                    }

                    if (HealthHelpers.ShouldClampLimbAtOneHp(__instance, bodyPart))
                    {
                        return false;
                    }

                    if (SecondChanceHelpers.IsGraceActiveFor(__instance))
                    {
                        return false;
                    }

                    if ((bodyPart == EBodyPart.Head || bodyPart == EBodyPart.Chest)
                        && !(dadGamerPlugin.HealthPoolMode.Value && HealthHelpers.HasAnyLivingBodyPart(__instance))
                        && SecondChanceHelpers.TryHandleLethalPrevent(__instance))
                    {
                        return false;
                    }
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }

            return true;
        }
    }

    internal class TryToKillAfterDestroyPartPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.TryToKillAfterDestroyPart));
        }

        [PatchPrefix]
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(ActiveHealthController __instance, EBodyPart bodyPart)
        {
            try
            {
                if (!HealthHelpers.IsLocalPlayer(__instance))
                {
                    return true;
                }

                if (dadGamerPlugin.Godmode.Value)
                {
                    return false;
                }

                if (bodyPart == EBodyPart.Head && dadGamerPlugin.IgnoreHeadShotDamage.Value)
                {
                    return false;
                }

                if (dadGamerPlugin.Keep1Health.Value)
                {
                    return false;
                }

                if (dadGamerPlugin.HealthPoolMode.Value && HealthHelpers.HasAnyLivingBodyPart(__instance))
                {
                    return false;
                }

                if (SecondChanceHelpers.TryHandleLethalPrevent(__instance))
                {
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

    internal class KillPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.Kill));
        }

        [PatchPrefix]
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(ActiveHealthController __instance)
        {
            try
            {
                if (!HealthHelpers.IsLocalPlayer(__instance))
                {
                    return true;
                }

                if (dadGamerPlugin.Godmode.Value || dadGamerPlugin.Keep1Health.Value)
                {
                    return false;
                }

                if (dadGamerPlugin.HealthPoolMode.Value && HealthHelpers.HasAnyLivingBodyPart(__instance))
                {
                    return false;
                }

                if (SecondChanceHelpers.TryHandleLethalPrevent(__instance))
                {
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

    internal static class CODDebuffBlockHelpers
    {
        internal static bool ShouldBlockDebuff(ActiveHealthController healthController)
        {
            return dadGamerPlugin.CODModeToggle.Value
                && !dadGamerPlugin.CODBleedingDamageToggle.Value
                && HealthHelpers.IsLocalPlayer(healthController);
        }
    }

    internal class DoPainPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.DoPain));
        }

        [PatchPrefix]
        private static bool Prefix(ActiveHealthController __instance)
        {
            try
            {
                if (CODDebuffBlockHelpers.ShouldBlockDebuff(__instance))
                {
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

    internal class DoFracturePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.DoFracture));
        }

        [PatchPrefix]
        private static bool Prefix(ActiveHealthController __instance)
        {
            try
            {
                if (CODDebuffBlockHelpers.ShouldBlockDebuff(__instance))
                {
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

    internal static class EffectStartedHelpers
    {
        internal static bool HandleStartedPrefix(ActiveHealthController.Effect effect)
        {
            try
            {
                if (effect == null
                    || !CODDebuffBlockHelpers.ShouldBlockDebuff(effect.HealthController)
                    || !Features.CODModeComponent.IsRemovableCODEffect(effect))
                {
                    return true;
                }

                // Suppress Started() side effects (sound, pain, drain) while letting State reach Started
                // so CODModeComponent.ClearStatusDebuffs() runs ForceRemove() and fires EffectRemovedEvent for the HUD.
                Features.CODModeComponent.RequestEffectCleanup();
                return false;
            }
            catch (Exception e)
            {
                dadGamerPlugin.Logger?.LogError(e);
            }

            return true;
        }
    }

    internal class FractureStartedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController.Fracture), nameof(ActiveHealthController.Fracture.Started));
        }

        [PatchPrefix]
        private static bool Prefix(ActiveHealthController.Fracture __instance)
        {
            return EffectStartedHelpers.HandleStartedPrefix(__instance);
        }
    }

    internal class PainStartedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController.Pain), nameof(ActiveHealthController.Pain.Started));
        }

        [PatchPrefix]
        private static bool Prefix(ActiveHealthController.Pain __instance)
        {
            return EffectStartedHelpers.HandleStartedPrefix(__instance);
        }
    }

    internal class BleedingStartedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController.Bleeding), nameof(ActiveHealthController.Bleeding.Started));
        }

        [PatchPrefix]
        private static bool Prefix(ActiveHealthController.Bleeding __instance)
        {
            return EffectStartedHelpers.HandleStartedPrefix(__instance);
        }
    }

    internal class RestoreBodyPartPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.RestoreBodyPart), new[] { typeof(EBodyPart), typeof(float) });
        }

        [PatchPrefix]
        private static bool Prefix(ActiveHealthController __instance, EBodyPart bodyPart, float healthPenalty, ref bool __result)
        {
            try
            {
                if (!dadGamerPlugin.HealthPoolMode.Value
                    || (bodyPart != EBodyPart.Head && bodyPart != EBodyPart.Chest)
                    || !HealthHelpers.IsLocalPlayer(__instance)
                    || __instance.BodyState == null)
                {
                    return true;
                }

                if (!__instance.BodyState.TryGetValue(bodyPart, out var bodyState)
                    || bodyState == null
                    || !bodyState.IsDestroyed)
                {
                    __result = false;
                    return false;
                }

                HealthValue oldHealth = bodyState.Health;
                bodyState.IsDestroyed = false;

                float reducePenalty = __instance._skills?.SurgeryReducePenalty != null
                    ? (float)__instance._skills.SurgeryReducePenalty
                    : 0f;
                float effectivePenalty = healthPenalty + (1f - healthPenalty) * reducePenalty;
                float maxHp = oldHealth != null ? oldHealth.Maximum : 1f;
                float newMax = Mathf.Max(1f, Mathf.Ceil(maxHp * effectivePenalty));

                bodyState.Health = new HealthValue(1f, newMax, 0f);
                __instance.NetworkSyncDestroyedBodyPart(bodyPart, (EDamageType)256);
                __instance.NetworkSyncBodyHealth(bodyPart);

                if (oldHealth != null)
                {
                    __instance.BodyPartRestoredEventField?.Invoke(bodyPart, oldHealth.CurrentAndMaximum);
                }

                __result = true;
                return false;
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }

            return true;
        }
    }

    internal static class SurgicalHealHelpers
    {
        private static bool _inCustomApplyItem;

        internal static bool TryGetSurgicalKit(
            ActiveHealthController activeHealth,
            Item item,
            out Meds meds,
            out HealthEffectsComponent healthEffects,
            out MedKitComponent medKit,
            out DamageEffectSpecification spec)
        {
            meds = null;
            healthEffects = null;
            medKit = null;
            spec = null;

            if (!dadGamerPlugin.HealthPoolMode.Value
                || activeHealth == null
                || item == null
                || !HealthHelpers.IsLocalPlayer(activeHealth))
            {
                return false;
            }

            meds = item.TryCast<Meds>();
            if (meds == null)
            {
                return false;
            }

            healthEffects = meds.HealthEffectsComponent ?? meds.GetItemComponent<HealthEffectsComponent>();
            medKit = meds.MedKitComponent ?? meds.GetItemComponent<MedKitComponent>();
            if (healthEffects?.DamageEffects == null
                || !healthEffects.DamageEffects.TryGetValue(EDamageEffectType.DestroyedPart, out spec)
                || spec == null)
            {
                return false;
            }

            if (medKit != null && medKit.HpResource < spec.Cost)
            {
                return false;
            }

            return true;
        }

        internal static bool TryGetDestroyedVitalPart(ActiveHealthController activeHealth, out EBodyPart bodyPart)
        {
            bodyPart = EBodyPart.Head;
            if (activeHealth?.BodyState == null)
            {
                return false;
            }

            if (activeHealth.BodyState.TryGetValue(EBodyPart.Head, out var headState)
                && headState != null
                && headState.IsDestroyed)
            {
                bodyPart = EBodyPart.Head;
                return true;
            }

            if (activeHealth.BodyState.TryGetValue(EBodyPart.Chest, out var chestState)
                && chestState != null
                && chestState.IsDestroyed)
            {
                bodyPart = EBodyPart.Chest;
                return true;
            }

            return false;
        }

        internal static bool IsDestroyedVitalPart(ActiveHealthController activeHealth, EBodyPart bodyPart)
        {
            if (activeHealth?.BodyState == null
                || (bodyPart != EBodyPart.Head && bodyPart != EBodyPart.Chest))
            {
                return false;
            }

            return activeHealth.BodyState.TryGetValue(bodyPart, out var state)
                && state != null
                && state.IsDestroyed;
        }

        internal static bool TryCanUseSurgicalOnVital(
            ActiveHealthController activeHealth,
            Item item,
            out Meds meds,
            out EBodyPart targetPart)
        {
            targetPart = EBodyPart.Head;
            if (!TryGetSurgicalKit(activeHealth, item, out meds, out _, out _, out _))
            {
                return false;
            }

            return TryGetDestroyedVitalPart(activeHealth, out targetPart);
        }

        private static int GetAnimationVariant(Item item)
        {
            var animVariants = item?.GetItemComponent<AnimationVariantsComponent>();
            if (animVariants != null && animVariants.VariantsNumber > 0)
            {
                return UnityEngine.Random.Range(0, animVariants.VariantsNumber);
            }

            return 0;
        }

        private static Callback<IMedsController> GetApplyItemCallback(bool isListOverload)
        {
            var c = PlayerHealthController.__c.__9;
            if (c == null)
            {
                return null;
            }

            var existing = isListOverload
                ? PlayerHealthController.__c.__9__7_0
                : PlayerHealthController.__c.__9__7_1;
            if (existing != null)
            {
                return existing;
            }

            Action<Result<IMedsController>> managed = isListOverload
                ? c._ApplyItem_b__7_0
                : c._ApplyItem_b__7_1;
            var converted = DelegateSupport.ConvertDelegate<Callback<IMedsController>>(managed);
            if (isListOverload)
            {
                PlayerHealthController.__c.__9__7_0 = converted;
            }
            else
            {
                PlayerHealthController.__c.__9__7_1 = converted;
            }

            return converted;
        }

        internal static bool TryApplySurgicalToVital(
            PlayerHealthController phc,
            Item item,
            EBodyPart bodyPart)
        {
            if (_inCustomApplyItem
                || !TryGetSurgicalKit(phc, item, out Meds meds, out _, out _, out _)
                || !IsDestroyedVitalPart(phc, bodyPart))
            {
                return false;
            }

            IResult ready = phc.ReadyToApplyItem(meds);
            if (ready == null || ready.Failed)
            {
                return false;
            }

            Player player = phc.Player;
            if (player == null)
            {
                return false;
            }

            int variant = GetAnimationVariant(meds);
            var cb = GetApplyItemCallback(false);
            _inCustomApplyItem = true;
            try
            {
                player.SetInHands(meds, bodyPart, variant, cb);
            }
            finally
            {
                _inCustomApplyItem = false;
            }

            return true;
        }

        internal static bool TryApplySurgicalToVitalList(
            PlayerHealthController phc,
            Item item,
            OneAndList<EBodyPart> bodyParts)
        {
            if (_inCustomApplyItem
                || bodyParts == null
                || bodyParts.Length <= 0)
            {
                return false;
            }

            EBodyPart firstPart = bodyParts[0];
            if (!TryGetSurgicalKit(phc, item, out Meds meds, out _, out _, out _)
                || !IsDestroyedVitalPart(phc, firstPart))
            {
                return false;
            }

            IResult ready = phc.ReadyToApplyItem(meds);
            if (ready == null || ready.Failed)
            {
                return false;
            }

            Player player = phc.Player;
            if (player == null)
            {
                return false;
            }

            int variant = GetAnimationVariant(meds);
            var cb = GetApplyItemCallback(true);
            _inCustomApplyItem = true;
            try
            {
                player.SetInHands(meds, bodyParts, variant, cb);
            }
            finally
            {
                _inCustomApplyItem = false;
            }

            return true;
        }

        internal static Item GetDraggedItem(ItemUiContext uiContext, PointerEventData eventData)
        {
            Item draggedItem = uiContext?._dragItemContext?.Item;
            if (draggedItem != null)
            {
                return draggedItem;
            }

            var draggedView = eventData?.pointerDrag?.GetComponent<DraggedItemView>();
            return draggedView?.ItemContext?.Item;
        }
    }

    internal class ItemContextInteractionsHealAvailablePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.PropertyGetter(
                typeof(ItemContextInteractionsSwitcher),
                nameof(ItemContextInteractionsSwitcher.HealAvailable));
        }

        [PatchPostfix]
        private static void Postfix(ItemContextInteractionsSwitcher __instance, ref bool __result)
        {
            try
            {
                if (__result || __instance == null || !dadGamerPlugin.HealthPoolMode.Value)
                {
                    return;
                }

                ActiveHealthController activeHealth = __instance._healthController?.TryCast<ActiveHealthController>();
                if (activeHealth != null
                    && SurgicalHealHelpers.TryCanUseSurgicalOnVital(activeHealth, __instance._item, out _, out _))
                {
                    __result = true;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class ItemContextInteractionsIsActivePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(ItemContextInteractionsSwitcher),
                nameof(ItemContextInteractionsSwitcher.IsActive),
                new[] { typeof(EItemInfoButton) });
        }

        [PatchPostfix]
        private static void Postfix(
            ItemContextInteractionsSwitcher __instance,
            EItemInfoButton button,
            ref bool __result)
        {
            try
            {
                if (__result
                    || button != EItemInfoButton.Use
                    || __instance == null
                    || !dadGamerPlugin.HealthPoolMode.Value)
                {
                    return;
                }

                ActiveHealthController activeHealth = __instance._healthController?.TryCast<ActiveHealthController>();
                if (activeHealth != null
                    && SurgicalHealHelpers.TryCanUseSurgicalOnVital(activeHealth, __instance._item, out _, out _))
                {
                    __result = true;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class ItemContextInteractionsIsInteractivePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(ItemContextInteractionsSwitcher),
                nameof(ItemContextInteractionsSwitcher.IsInteractive),
                new[] { typeof(EItemInfoButton) });
        }

        [PatchPostfix]
        private static void Postfix(
            ItemContextInteractionsSwitcher __instance,
            EItemInfoButton button,
            ref IResult __result)
        {
            try
            {
                if (button != EItemInfoButton.Use
                    || (__result != null && __result.Succeed)
                    || __instance == null
                    || !dadGamerPlugin.HealthPoolMode.Value)
                {
                    return;
                }

                ActiveHealthController activeHealth = __instance._healthController?.TryCast<ActiveHealthController>();
                if (activeHealth != null
                    && !__instance.IsBeingExamined
                    && !__instance.PlayerBusy
                    && !__instance.IsBlockInteractionsForItem
                    && SurgicalHealHelpers.TryCanUseSurgicalOnVital(activeHealth, __instance._item, out _, out _))
                {
                    __result = SuccessfulResult.New;
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class ItemUiContextUseItemPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(ItemUiContext),
                nameof(ItemUiContext.UseItem),
                new[] { typeof(Item) });
        }

        [PatchPrefix]
        private static bool Prefix(ItemUiContext __instance, Item item)
        {
            try
            {
                if (!dadGamerPlugin.HealthPoolMode.Value || __instance == null || item == null)
                {
                    return true;
                }

                PlayerHealthController phc = __instance._healthController?.TryCast<PlayerHealthController>();
                if (phc == null || !HealthHelpers.IsLocalPlayer(phc))
                {
                    return true;
                }

                // Prefer vanilla priority when other parts (limbs) can already be treated by this kit.
                IResult vanillaParts = phc.HasPartsToApply(item);
                if (vanillaParts != null && vanillaParts.Succeed)
                {
                    return true;
                }

                if (SurgicalHealHelpers.TryCanUseSurgicalOnVital(phc, item, out Meds meds, out EBodyPart targetPart)
                    && SurgicalHealHelpers.TryApplySurgicalToVital(phc, meds, targetPart))
                {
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

    internal class GamePlayerOwnerMakeBindActionPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(GamePlayerOwner),
                nameof(GamePlayerOwner.TranslateCommand),
                new[] { typeof(ECommand) });
        }

        [PatchPrefix]
        private static bool Prefix(GamePlayerOwner __instance, ECommand command, ref InputNode.ETranslateResult __result)
        {
            try
            {
                if (!dadGamerPlugin.HealthPoolMode.Value
                    || __instance == null
                    || command < ECommand.SelectFastSlot4
                    || command > ECommand.SelectFastSlot0)
                {
                    return true;
                }

                Player player = __instance.Player ?? GamePlayerOwner._myPlayer;
                PlayerHealthController phc = player?.ActiveHealthController?.TryCast<PlayerHealthController>();
                if (phc == null || !HealthHelpers.IsLocalPlayer(phc) || !__instance.CanUseMeds())
                {
                    return true;
                }

                EBoundItem boundSlot = (EBoundItem)((int)EBoundItem.Item4 + ((int)command - (int)ECommand.SelectFastSlot4));
                Item boundItem = player.Inventory?.FastAccess?.GetBoundItem(boundSlot);
                if (boundItem == null)
                {
                    return true;
                }

                IResult vanillaParts = phc.HasPartsToApply(boundItem);
                if (vanillaParts != null && vanillaParts.Succeed)
                {
                    return true;
                }

                if (SurgicalHealHelpers.TryCanUseSurgicalOnVital(phc, boundItem, out Meds meds, out EBodyPart targetPart)
                    && SurgicalHealHelpers.TryApplySurgicalToVital(phc, meds, targetPart))
                {
                    __result = InputNode.ETranslateResult.Block;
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

    internal class HealthBarButtonOnPointerEnterPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(HealthBarButton),
                nameof(HealthBarButton.OnPointerEnter),
                new[] { typeof(PointerEventData) });
        }

        [PatchPostfix]
        private static void Postfix(HealthBarButton __instance, PointerEventData eventData)
        {
            try
            {
                if (!dadGamerPlugin.HealthPoolMode.Value
                    || __instance == null
                    || (__instance._bodyPart != EBodyPart.Head && __instance._bodyPart != EBodyPart.Chest))
                {
                    return;
                }

                ActiveHealthController activeHealth = __instance._healthController?.TryCast<ActiveHealthController>();
                Item draggedItem = SurgicalHealHelpers.GetDraggedItem(__instance._uiContext, eventData);
                if (activeHealth != null
                    && draggedItem != null
                    && SurgicalHealHelpers.IsDestroyedVitalPart(activeHealth, __instance._bodyPart)
                    && SurgicalHealHelpers.TryGetSurgicalKit(activeHealth, draggedItem, out _, out _, out _, out _)
                    && __instance._animator != null
                    && __instance._animator.isActiveAndEnabled)
                {
                    __instance._animator.SetTrigger(HealthBarButton._highlighted);
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class HealthBarButtonOnDropPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(HealthBarButton),
                nameof(HealthBarButton.OnDrop),
                new[] { typeof(PointerEventData) });
        }

        [PatchPrefix]
        private static bool Prefix(HealthBarButton __instance, PointerEventData eventData)
        {
            try
            {
                if (!dadGamerPlugin.HealthPoolMode.Value
                    || __instance == null
                    || (__instance._bodyPart != EBodyPart.Head && __instance._bodyPart != EBodyPart.Chest))
                {
                    return true;
                }

                PlayerHealthController phc = __instance._healthController?.TryCast<PlayerHealthController>();
                Item draggedItem = SurgicalHealHelpers.GetDraggedItem(__instance._uiContext, eventData);
                if (phc != null
                    && draggedItem != null
                    && SurgicalHealHelpers.TryApplySurgicalToVital(phc, draggedItem, __instance._bodyPart))
                {
                    __instance.OnDraggingStop();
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

    internal class PlayerHealthControllerApplyItemListPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(PlayerHealthController),
                nameof(PlayerHealthController.ApplyItem),
                new[] { typeof(Item), typeof(OneAndList<EBodyPart>), typeof(Il2CppSystem.Nullable<float>) });
        }

        [PatchPrefix]
        private static bool Prefix(
            PlayerHealthController __instance,
            Item item,
            OneAndList<EBodyPart> bodyParts,
            ref bool __result)
        {
            try
            {
                if (SurgicalHealHelpers.TryApplySurgicalToVitalList(__instance, item, bodyParts))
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

    internal class PlayerHealthControllerApplyItemSinglePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(PlayerHealthController),
                nameof(PlayerHealthController.ApplyItem),
                new[] { typeof(Item), typeof(EBodyPart), typeof(Il2CppSystem.Nullable<float>) });
        }

        [PatchPrefix]
        private static bool Prefix(
            PlayerHealthController __instance,
            Item item,
            EBodyPart bodyPart,
            ref bool __result)
        {
            try
            {
                if (SurgicalHealHelpers.TryApplySurgicalToVital(__instance, item, bodyPart))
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

    internal class SurgicalDoMedEffectPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(ActiveHealthController),
                nameof(ActiveHealthController.DoMedEffect),
                new[] { typeof(Item), typeof(EBodyPart), typeof(Il2CppSystem.Nullable<float>) });
        }

        [HarmonyPriority(Priority.First)]
        [PatchPostfix]
        private static void Postfix(
            ActiveHealthController __instance,
            Item item,
            EBodyPart bodyPart,
            Il2CppSystem.Nullable<float> amount,
            ref IHealthEffect __result)
        {
            try
            {
                if (__result != null
                    || !dadGamerPlugin.HealthPoolMode.Value
                    || !SurgicalHealHelpers.IsDestroyedVitalPart(__instance, bodyPart)
                    || !SurgicalHealHelpers.TryGetSurgicalKit(
                        __instance,
                        item,
                        out Meds meds,
                        out HealthEffectsComponent healthEffects,
                        out MedKitComponent medKit,
                        out DamageEffectSpecification spec))
                {
                    return;
                }

                float workTime = healthEffects.UseTimeFor(bodyPart);
                if (workTime <= 0f)
                {
                    workTime = healthEffects.UseTime > 0f ? healthEffects.UseTime : 16f;
                }

                float actualAmount = amount.HasValue
                    ? amount.Value
                    : (medKit != null ? Mathf.Min(medKit.HpResource, Mathf.Max(1f, spec.Cost)) : 1f);

                Il2CppSystem.Nullable<float> delayTime = spec.Delay > 0f
                    ? new Il2CppSystem.Nullable<float>(spec.Delay)
                    : default;
                Il2CppSystem.Nullable<float> residueTime = spec.FadeOut > 0f
                    ? new Il2CppSystem.Nullable<float>(spec.FadeOut)
                    : default;

                ActiveHealthController.MedEffect created = __instance.AddEffect<ActiveHealthController.MedEffect>(
                    bodyPart,
                    delayTime,
                    new Il2CppSystem.Nullable<float>(workTime),
                    residueTime,
                    new Il2CppSystem.Nullable<float>(1f),
                    (Action<ActiveHealthController.MedEffect>)(e => e.Init(meds, actualAmount)));

                __result = created?.TryCast<IHealthEffect>();
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class SurgicalMedEffectRestoredPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(ActiveHealthController.MedEffect),
                nameof(ActiveHealthController.MedEffect.Restored));
        }

        [PatchPrefix]
        private static void Prefix(ActiveHealthController.MedEffect __instance, out float __state)
        {
            __state = __instance?._medKit != null ? __instance._medKit.HpResource : -1f;
        }

        [PatchPostfix]
        private static void Postfix(ActiveHealthController.MedEffect __instance, float __state)
        {
            try
            {
                if (!dadGamerPlugin.HealthPoolMode.Value || __instance == null)
                {
                    return;
                }

                ActiveHealthController health = __instance.HealthController;
                if (!SurgicalHealHelpers.IsDestroyedVitalPart(health, __instance.BodyPart)
                    || !HealthHelpers.IsLocalPlayer(health))
                {
                    return;
                }

                HealthEffectsComponent healthEffects = __instance._healthEffects;
                if (healthEffects?.DamageEffects == null
                    || !healthEffects.DamageEffects.TryGetValue(EDamageEffectType.DestroyedPart, out var spec)
                    || spec == null)
                {
                    return;
                }

                float minPenalty = Mathf.Clamp(spec.HealthPenaltyMin / 100f, 0.01f, 1f);
                float maxPenalty = Mathf.Clamp(spec.HealthPenaltyMax / 100f, minPenalty, 1f);
                float healthPenalty = UnityEngine.Random.Range(minPenalty, maxPenalty);

                health.RestoreBodyPart(__instance.BodyPart, healthPenalty);

                if (!dadGamerPlugin.InfiniteMedicalUses.Value
                    && __instance._medKit != null
                    && __state > 0f
                    && __instance._medKit.HpResource >= __state)
                {
                    float mult = __instance._itemResourceUsageMultiplier > 0f
                        ? __instance._itemResourceUsageMultiplier
                        : 1f;
                    float cost = Mathf.Max(0f, spec.Cost * mult);
                    __instance._medKit.HpResource = Mathf.Max(0f, __instance._medKit.HpResource - cost);
                    health.NetworkSyncEffectMedResource(__instance, __instance._medKit.HpResource);
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }
}
