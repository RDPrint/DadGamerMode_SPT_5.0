using System;
using BepInEx.Logging;
using Comfort.Common;
using RDPrint.DadGamerMode;
using EFT;
using EFT.Ballistics;
using EFT.HealthSystem;
using UnityEngine;

namespace RDPrint.DadGamerMode.Features
{
    internal class CODModeComponent : MonoBehaviour
    {
        public CODModeComponent(IntPtr pointer) : base(pointer)
        {
        }

        private const float HealInterval = 1f;
        private const float CleanupInterval = 0.25f;

        private GameWorld _gameWorld;
        private Player player;
        private ActiveHealthController healthController;
        private float timeSinceLastHit;
        private float timeSinceLastHeal;
        private float _cleanupTimer;
        private bool isRegenerating;
        private bool _subscribed;
        private bool _needsEffectCleanup;
        private GUIStyle _secondChanceTextStyle;

        private Action<Player> _deadOrUnspawnHandler;
        private Action<DamageInfo, EBodyPart, float> _beingHitHandler;
        private Action<IHealthEffect> _effectAddedHandler;

        private static bool _externalCleanupRequested;

        private static readonly EBodyPart[] bodyPartsDict =
        {
            EBodyPart.Stomach,
            EBodyPart.Chest,
            EBodyPart.Head,
            EBodyPart.RightLeg,
            EBodyPart.LeftLeg,
            EBodyPart.LeftArm,
            EBodyPart.RightArm
        };

        private static ManualLogSource Logger => dadGamerPlugin.Logger;

        internal static void Enable(GameWorld gameWorld)
        {
            if (dadGamerPlugin.IsRaid(gameWorld) && gameWorld.gameObject.GetComponent<CODModeComponent>() == null)
            {
                gameWorld.gameObject.AddComponent<CODModeComponent>();
                Logger?.LogDebug("DadGamerMode: CODModeComponent enabled");
            }
        }

        internal static void RequestEffectCleanup()
        {
            _externalCleanupRequested = true;
        }

        private void Start()
        {
            isRegenerating = false;
            timeSinceLastHit = 0f;
            timeSinceLastHeal = 0f;
            _cleanupTimer = CleanupInterval;
            _needsEffectCleanup = true;
            _externalCleanupRequested = false;
            TryInitialize();
        }

        private bool TryInitialize()
        {
            if (_subscribed && player != null && healthController != null)
            {
                return true;
            }

            if (_gameWorld == null)
            {
                _gameWorld = GetComponent<GameWorld>() ?? Singleton<GameWorld>.Instance;
            }

            if (player == null && _gameWorld != null)
            {
                player = _gameWorld.MainPlayer;
            }

            if (healthController == null && player != null)
            {
                healthController = player.ActiveHealthController;
            }

            if (!_subscribed && player != null && healthController != null)
            {
                _deadOrUnspawnHandler ??= Player_OnPlayerDeadOrUnspawn;
                _beingHitHandler ??= Player_BeingHitAction;
                _effectAddedHandler ??= HealthController_EffectAddedEvent;

                player.OnPlayerDeadOrUnspawn += _deadOrUnspawnHandler;
                player.BeingHitAction += _beingHitHandler;
                healthController.EffectAddedEvent += _effectAddedHandler;
                _subscribed = true;
            }

            return player != null && healthController != null;
        }

        internal static bool IsRemovableCODEffect(ActiveHealthController.Effect effectObj)
        {
            if (effectObj == null)
            {
                return false;
            }

            bool suppressStatusDebuffs = !dadGamerPlugin.CODBleedingDamageToggle.Value;

            if ((suppressStatusDebuffs || dadGamerPlugin.CODAutoHealBleeds.Value)
                && (effectObj.TryCast<ActiveHealthController.Bleeding>() != null
                    || effectObj.TryCast<ActiveHealthController.LightBleedingSuppressed>() != null
                    || effectObj.TryCast<ActiveHealthController.HeavyBleedingSuppressed>() != null))
            {
                return true;
            }

            if ((suppressStatusDebuffs || dadGamerPlugin.CODAutoHealBrokenLimbs.Value)
                && (effectObj.TryCast<ActiveHealthController.Fracture>() != null
                    || effectObj.TryCast<ActiveHealthController.FractureSuppressed>() != null))
            {
                return true;
            }

            if (suppressStatusDebuffs || dadGamerPlugin.CODAutoHealBrokenLimbs.Value)
            {
                if (effectObj.TryCast<ActiveHealthController.Pain>() != null
                    || effectObj.TryCast<ActiveHealthController.PainSuppressed>() != null
                    || effectObj.TryCast<ActiveHealthController.Tremor>() != null)
                {
                    return true;
                }
            }

            return false;
        }

        private void RemoveEffectCleanly(ActiveHealthController.Effect effectObj)
        {
            if (effectObj == null || healthController == null)
            {
                return;
            }

            if (effectObj.State == EEffectState.Removed)
            {
                healthController.RemoveEffectFromBodyPart(effectObj);
                healthController.RemoveEffectFromList(effectObj);
                return;
            }

            bool wasExisting = effectObj.Existing;
            if (!wasExisting)
            {
                // Promote pre-Started effects so ForceRemove() executes Removed() and fires EffectRemovedEvent
                effectObj.State = EEffectState.Started;
            }

            effectObj.ForceRemove();

            // Ensure detached or pre-start effects never linger in _bodyPartEffects / BodyPartHealHelper / UI
            if (healthController._effects != null && healthController._effects.Contains(effectObj))
            {
                healthController.RemoveEffectFromBodyPart(effectObj);
                healthController.RemoveEffectFromList(effectObj);
                healthController.EffectRemovedEventField?.Invoke(effectObj);
            }
        }

        private void ClearStatusDebuffs()
        {
            if (healthController == null)
            {
                return;
            }

            bool healBleeds = dadGamerPlugin.CODAutoHealBleeds.Value;
            bool healBrokenLimbs = dadGamerPlugin.CODAutoHealBrokenLimbs.Value;
            bool clearPainTremor = !dadGamerPlugin.CODBleedingDamageToggle.Value;

            if (healBleeds || healBrokenLimbs || clearPainTremor)
            {
                var effects = healthController._effects;
                if (effects != null)
                {
                    for (int i = effects.Count - 1; i >= 0; i--)
                    {
                        if (i >= effects.Count)
                        {
                            continue;
                        }

                        ActiveHealthController.Effect effectObj = effects[i];
                        if (IsRemovableCODEffect(effectObj))
                        {
                            RemoveEffectCleanly(effectObj);
                        }
                    }
                }

                // Sweep per-body-part heal helpers too in case an effect bypassed _effects
                var helpers = healthController._bodyPartHelpers;
                if (helpers != null)
                {
                    for (int h = 0; h < helpers.Count; h++)
                    {
                        var helper = helpers[h];
                        if (helper == null)
                        {
                            continue;
                        }

                        var helperEffects = helper._effects;
                        if (helperEffects != null)
                        {
                            for (int i = helperEffects.Count - 1; i >= 0; i--)
                            {
                                if (i >= helperEffects.Count)
                                {
                                    continue;
                                }

                                ActiveHealthController.Effect effectObj = helperEffects[i];
                                if (IsRemovableCODEffect(effectObj))
                                {
                                    RemoveEffectCleanly(effectObj);
                                    if (i < helperEffects.Count && helperEffects[i] != null && helperEffects[i].Pointer == effectObj.Pointer)
                                    {
                                        helper.RemoveEffect(effectObj);
                                    }
                                }
                            }
                        }

                        bool resetHelperCache = false;
                        if ((clearPainTremor || healBrokenLimbs) && helper._hasFracture)
                        {
                            helper._hasFracture = false;
                            resetHelperCache = true;
                        }
                        if ((clearPainTremor || healBleeds) && helper._hasLightBleeding)
                        {
                            helper._hasLightBleeding = false;
                            resetHelperCache = true;
                        }
                        if ((clearPainTremor || healBleeds) && helper._hasHeavyBleeding)
                        {
                            helper._hasHeavyBleeding = false;
                            resetHelperCache = true;
                        }

                        if (resetHelperCache)
                        {
                            helper.ResetCache();
                        }
                    }
                }
            }
        }

        private void RestoreDestroyedLimbs()
        {
            if (healthController == null || !dadGamerPlugin.CODAutoHealBrokenLimbs.Value || healthController.BodyState == null)
            {
                return;
            }

            foreach (var limb in bodyPartsDict)
            {
                if ((limb == EBodyPart.Head || limb == EBodyPart.Chest) && !dadGamerPlugin.HealthPoolMode.Value)
                {
                    continue;
                }

                if (healthController.BodyState.TryGetValue(limb, out var bodyPartState)
                    && bodyPartState != null
                    && bodyPartState.IsDestroyed)
                {
                    healthController.RestoreBodyPart(limb, 1f);
                }
            }
        }

        private void HealthController_EffectAddedEvent(IHealthEffect effect)
        {
            if (effect == null || healthController == null)
            {
                return;
            }

            if (dadGamerPlugin.CODModeToggle.Value && !dadGamerPlugin.CODBleedingDamageToggle.Value)
            {
                ActiveHealthController.Effect effectObj = effect.TryCast<ActiveHealthController.Effect>();
                if (IsRemovableCODEffect(effectObj))
                {
                    // Defer removal to Update() so we do not re-enter Effect.NextState() mid-transition
                    _needsEffectCleanup = true;
                }
            }
        }

        private void Update()
        {
            if (PauseComponent.IsPaused)
            {
                return;
            }

            Patches.SecondChanceHelpers.Tick(Time.unscaledDeltaTime);

            if (!TryInitialize())
            {
                return;
            }

            if (dadGamerPlugin.CODModeToggle.Value)
            {
                if (!dadGamerPlugin.CODBleedingDamageToggle.Value)
                {
                    _cleanupTimer += Time.unscaledDeltaTime;
                    if (_needsEffectCleanup || _externalCleanupRequested || _cleanupTimer >= CleanupInterval)
                    {
                        _needsEffectCleanup = false;
                        _externalCleanupRequested = false;
                        _cleanupTimer = 0f;
                        ClearStatusDebuffs();
                    }
                }

                timeSinceLastHit += Time.unscaledDeltaTime;

                if (timeSinceLastHit >= dadGamerPlugin.CODModeHealWait.Value)
                {
                    if (!isRegenerating)
                    {
                        isRegenerating = true;
                    }

                    timeSinceLastHeal += Time.unscaledDeltaTime;
                    if (timeSinceLastHeal >= HealInterval)
                    {
                        timeSinceLastHeal = 0f;
                        StartHealing();
                    }
                }
            }
            else if (isRegenerating || timeSinceLastHit > 0f || timeSinceLastHeal > 0f)
            {
                isRegenerating = false;
                timeSinceLastHit = 0f;
                timeSinceLastHeal = 0f;
            }
        }

        private void LateUpdate()
        {
            if (PauseComponent.IsPaused
                || !dadGamerPlugin.CODModeToggle.Value
                || dadGamerPlugin.CODBleedingDamageToggle.Value
                || (!_needsEffectCleanup && !_externalCleanupRequested)
                || !TryInitialize())
            {
                return;
            }

            _needsEffectCleanup = false;
            _externalCleanupRequested = false;
            _cleanupTimer = 0f;
            ClearStatusDebuffs();
        }

        private void StartHealing()
        {
            if (isRegenerating && dadGamerPlugin.CODModeToggle.Value && healthController != null && healthController.BodyState != null)
            {
                ClearStatusDebuffs();
                RestoreDestroyedLimbs();

                float healRate = dadGamerPlugin.CODModeHealRate.Value;

                foreach (var limb in bodyPartsDict)
                {
                    if (healthController.BodyState.TryGetValue(limb, out var bodyPartState) && bodyPartState != null)
                    {
                        HealthValue currentHealth = bodyPartState.Health;
                        if (currentHealth != null && !currentHealth.AtMaximum && !bodyPartState.IsDestroyed)
                        {
                            float delta = Mathf.Min(healRate, currentHealth.Maximum - currentHealth.Current);
                            if (delta > 0f)
                            {
                                healthController.ChangeHealth(limb, delta, default(DamageInfo));
                            }
                        }
                    }
                }
            }
        }

        private void Disable()
        {
            if (_subscribed)
            {
                if (player != null)
                {
                    if (_deadOrUnspawnHandler != null)
                    {
                        player.OnPlayerDeadOrUnspawn -= _deadOrUnspawnHandler;
                    }
                    if (_beingHitHandler != null)
                    {
                        player.BeingHitAction -= _beingHitHandler;
                    }
                }

                if (healthController != null && _effectAddedHandler != null)
                {
                    healthController.EffectAddedEvent -= _effectAddedHandler;
                }

                _subscribed = false;
            }

            player = null;
            healthController = null;
        }

        private void OnGUI()
        {
            if (!Patches.SecondChanceHelpers.TryGetBanner(out string bannerText))
            {
                return;
            }

            if (_secondChanceTextStyle == null)
            {
                _secondChanceTextStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 16,
                    fontStyle = FontStyle.Bold
                };
                _secondChanceTextStyle.normal.textColor = new Color(1f, 0.78f, 0.28f, 1f);
            }

            const float width = 320f;
            const float height = 36f;
            float x = (Screen.width - width) * 0.5f;
            float y = 72f;

            GUI.Box(new Rect(x, y, width, height), string.Empty, GUI.skin.box);
            GUI.Label(new Rect(x, y, width, height), bannerText, _secondChanceTextStyle);
        }

        private void OnDestroy()
        {
            Patches.SecondChanceHelpers.ResetRaidState();
            Disable();
        }

        private void Player_BeingHitAction(DamageInfo arg1, EBodyPart arg2, float arg3)
        {
            timeSinceLastHit = 0f;
            timeSinceLastHeal = 0f;
            isRegenerating = false;
        }

        private void Player_OnPlayerDeadOrUnspawn(Player deadPlayer)
        {
            Disable();
        }
    }
}