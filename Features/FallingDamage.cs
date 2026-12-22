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

        private Player player;
        private static ManualLogSource Logger => dadGamerPlugin.Logger;

        private void Start()
        {
            player = Singleton<GameWorld>.Instance.MainPlayer;
            dadGamerPlugin.NoFallingDamage.SettingChanged += OnNoFallingDamageChanged;
            Logger?.LogDebug("DadGamerMode: Setting No Falling Damage");
        }

        private void OnNoFallingDamageChanged(object sender, EventArgs e)
        {
            if (!dadGamerPlugin.NoFallingDamage.Value && player != null && player.MovementContext != null)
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

            if (player == null || player.ActiveHealthController == null)
            {
                return;
            }

            if (dadGamerPlugin.NoFallingDamage.Value)
            {
                player.ActiveHealthController.FallSafeHeight = 999999f;
            }
        }

        private void OnDestroy()
        {
            dadGamerPlugin.NoFallingDamage.SettingChanged -= OnNoFallingDamageChanged;
        }

        internal static void Enable(GameWorld gameWorld)
        {
            if (Singleton<IBotGame>.Instantiated && gameWorld != null && gameWorld.gameObject.GetComponent<NoFallingDamageComponent>() == null)
            {
                gameWorld.gameObject.AddComponent<NoFallingDamageComponent>();
            }
        }
    }
}