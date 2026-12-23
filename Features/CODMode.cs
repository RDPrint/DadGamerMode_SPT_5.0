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

        private GameWorld _gameWorld;
        private Player player;
        private ActiveHealthController healthController;
        private float timeSinceLastHit;
        private float timeSinceLastHeal;
        private bool isRegenerating;
        private bool _subscribed;

        private Action<Player> _deadOrUnspawnHandler;
        private Action<DamageInfo, EBodyPart, float> _beingHitHandler;
        private Action<IHealthEffect> _effectAddedHandler;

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
            if (Singleton<IBotGame>.Instantiated && gameWorld != null && gameWorld.gameObject.GetComponent<CODModeComponent>() == null)
            {
                gameWorld.gameObject.AddComponent<CODModeComponent>();
                Logger?.LogDebug("DadGamerMode: CODModeComponent enabled");
            }
        }

        private void Start()
        {
            isRegenerating = false;
            timeSinceLastHit = 0f;
            timeSinceLastHeal = 0f;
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

        private void HealthController_EffectAddedEvent(IHealthEffect effect)
        {
            if (effect == null || healthController == null)
            {
                return;
            }

            if (dadGamerPlugin.CODModeToggle.Value && !dadGamerPlugin.CODBleedingDamageToggle.Value)
            {
                if (effect is ActiveHealthController.Bleeding
                    || effect is ActiveHealthController.Fracture
                    || effect is ActiveHealthController.Pain
                    || effect is ActiveHealthController.Tremor)
                {
                    if (effect is ActiveHealthController.Effect effectObj)
                    {
                        healthController.RemoveEffectFromList(effectObj);
                    }
                }
            }
        }

        private void Update()
        {
            if (PauseComponent.IsPaused)
            {
                return;
            }

            if (!TryInitialize())
            {
                return;
            }

            if (dadGamerPlugin.CODModeToggle.Value)
            {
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
        }

        private void StartHealing()
        {
            if (isRegenerating && dadGamerPlugin.CODModeToggle.Value && healthController != null && healthController.BodyState != null)
            {
                float healRate = dadGamerPlugin.CODModeHealRate.Value;

                foreach (var limb in bodyPartsDict)
                {
                    if (healthController.BodyState.TryGetValue(limb, out var bodyPartState) && bodyPartState != null)
                    {
                        HealthValue currentHealth = bodyPartState.Health;
                        if (currentHealth != null && !currentHealth.AtMaximum && !bodyPartState.IsDestroyed)
                        {
                            currentHealth.Current = Mathf.Min(currentHealth.Current + healRate, currentHealth.Maximum);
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

        private void OnDestroy()
        {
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