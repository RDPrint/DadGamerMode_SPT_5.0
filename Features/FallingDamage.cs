using System;
using BepInEx.Logging;
using Comfort.Common;
using RDPrint.DadGamerMode;
using EFT;
using UnityEngine;

namespace RDPrint.DadGamerMode.Features
{
    internal class NoFallingDamageComponent : MonoBehaviour
    {
        public NoFallingDamageComponent(IntPtr pointer) : base(pointer)
        {
        }

        private GameWorld _gameWorld;
        private Player player;
        private static ManualLogSource Logger => dadGamerPlugin.Logger;

        private void Start()
        {
            ResolvePlayer();
            dadGamerPlugin.NoFallingDamage.SettingChanged += OnNoFallingDamageChanged;
            dadGamerPlugin.MoonJumpEnabled.SettingChanged += OnNoFallingDamageChanged;
            Logger?.LogDebug("DadGamerMode: Setting No Falling Damage");
        }

        private bool ResolvePlayer()
        {
            if (player != null)
            {
                return true;
            }

            if (_gameWorld == null)
            {
                _gameWorld = GetComponent<GameWorld>() ?? Singleton<GameWorld>.Instance;
            }

            if (_gameWorld != null)
            {
                player = _gameWorld.MainPlayer;
            }

            return player != null;
        }

        private void OnNoFallingDamageChanged(object sender, EventArgs e)
        {
            if (!dadGamerPlugin.NoFallingDamage.Value && !dadGamerPlugin.MoonJumpEnabled.Value && ResolvePlayer() && player.MovementContext != null)
            {
                player.MovementContext.WeightRelatedValuesUpdated();
            }
        }

        private void Update()
        {
            if (PauseComponent.IsPaused)
            {
                return;
            }

            if (!ResolvePlayer() || player.ActiveHealthController == null)
            {
                return;
            }

            if (dadGamerPlugin.NoFallingDamage.Value || dadGamerPlugin.MoonJumpEnabled.Value)
            {
                player.ActiveHealthController.FallSafeHeight = 999999f;
            }
        }

        private void OnDestroy()
        {
            dadGamerPlugin.NoFallingDamage.SettingChanged -= OnNoFallingDamageChanged;
            dadGamerPlugin.MoonJumpEnabled.SettingChanged -= OnNoFallingDamageChanged;
        }

        internal static void Enable(GameWorld gameWorld)
        {
            if (dadGamerPlugin.IsRaid(gameWorld) && gameWorld.gameObject.GetComponent<NoFallingDamageComponent>() == null)
            {
                gameWorld.gameObject.AddComponent<NoFallingDamageComponent>();
            }
        }
    }
}