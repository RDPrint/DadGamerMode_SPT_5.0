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

        private static Player player;
        private static ActiveHealthController healthController;
        private static float timeSinceLastHit;
        private static float timeSinceLastHeal;
        private static bool isRegenerating;
        private static float newHealRate;
        private static HealthValue currentHealth;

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
            player = Singleton<GameWorld>.Instance.MainPlayer;
            healthController = player != null ? player.ActiveHealthController : null;
            isRegenerating = false;
            timeSinceLastHit = 0f;
            timeSinceLastHeal = 0f;
            newHealRate = 0f;
            currentHealth = null;

            if (player != null)
            {
                player.OnPlayerDeadOrUnspawn += Player_OnPlayerDeadOrUnspawn;
                player.BeingHitAction += Player_BeingHitAction;
            }

            if (healthController != null)
            {
                healthController.EffectAddedEvent += HealthController_EffectAddedEvent;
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

            if (player == null || healthController == null)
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
                newHealRate = dadGamerPlugin.CODModeHealRate.Value;

                foreach (var limb in bodyPartsDict)
                {
                    if (healthController.BodyState.TryGetValue(limb, out var bodyPartState) && bodyPartState != null)
                    {
                        currentHealth = bodyPartState.Health;
                        if (currentHealth != null && !currentHealth.AtMaximum && !bodyPartState.IsDestroyed)
                        {
                            currentHealth.Current = Mathf.Min(currentHealth.Current + newHealRate, currentHealth.Maximum);
                        }
                    }
                }
            }
        }

        private void Disable()
        {
            if (player != null)
            {
                player.OnPlayerDeadOrUnspawn -= Player_OnPlayerDeadOrUnspawn;
                player.BeingHitAction -= Player_BeingHitAction;
            }

            if (healthController != null)
            {
                healthController.EffectAddedEvent -= HealthController_EffectAddedEvent;
            }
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