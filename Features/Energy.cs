using System;
using BepInEx.Logging;
using Comfort.Common;
using RDPrint.DadGamerMode;
using EFT;
using EFT.HealthSystem;
using UnityEngine;

namespace RDPrint.DadGamerMode.Features
{
    internal class EnergyComponent : MonoBehaviour
    {
        public EnergyComponent(IntPtr pointer) : base(pointer)
        {
        }

        private Player player;
        private static ManualLogSource Logger => dadGamerPlugin.Logger;

        private void Start()
        {
            player = Singleton<GameWorld>.Instance.MainPlayer;
            if (player != null && player.ActiveHealthController != null)
            {
                player.ActiveHealthController.EnergyChangedEvent += ActiveHealthController_EnergyChangedEvent;
            }
        }

        private void ActiveHealthController_EnergyChangedEvent(float value, IHealthEffect effect)
        {
            if (dadGamerPlugin.MaxEnergyToggle.Value && player != null && player.ActiveHealthController != null)
            {
                player.ActiveHealthController.ChangeEnergy(player.ActiveHealthController.Energy.Maximum);
            }
        }

        private void OnDestroy()
        {
            if (player != null && player.ActiveHealthController != null)
            {
                player.ActiveHealthController.EnergyChangedEvent -= ActiveHealthController_EnergyChangedEvent;
            }
        }

        public static void Enable(GameWorld gameWorld)
        {
            if (Singleton<IBotGame>.Instantiated && gameWorld != null && gameWorld.gameObject.GetComponent<EnergyComponent>() == null)
            {
                gameWorld.gameObject.AddComponent<EnergyComponent>();
                Logger?.LogDebug("DadGamerMode: Setting Energy Component");
            }
        }
    }
}