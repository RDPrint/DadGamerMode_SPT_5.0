using System;
using BepInEx.Logging;
using Comfort.Common;
using RDPrint.DadGamerMode;
using EFT;
using EFT.HealthSystem;
using UnityEngine;

namespace RDPrint.DadGamerMode.Features
{
    internal class HydrationComponent : MonoBehaviour
    {
        public HydrationComponent(IntPtr pointer) : base(pointer)
        {
        }

        private Player player;
        private static ManualLogSource Logger => dadGamerPlugin.Logger;

        private void Start()
        {
            player = Singleton<GameWorld>.Instance.MainPlayer;
            if (player != null && player.ActiveHealthController != null)
            {
                player.ActiveHealthController.HydrationChangedEvent += ActiveHealthController_HydrationChangedEvent;
            }
        }

        private void ActiveHealthController_HydrationChangedEvent(float value, IHealthEffect effect)
        {
            if (dadGamerPlugin.MaxHydrationToggle.Value && player != null && player.ActiveHealthController != null)
            {
                player.ActiveHealthController.ChangeHydration(player.ActiveHealthController.Hydration.Maximum);
            }
        }

        private void OnDestroy()
        {
            if (player != null && player.ActiveHealthController != null)
            {
                player.ActiveHealthController.HydrationChangedEvent -= ActiveHealthController_HydrationChangedEvent;
            }
        }

        public static void Enable(GameWorld gameWorld)
        {
            if (Singleton<IBotGame>.Instantiated && gameWorld != null && gameWorld.gameObject.GetComponent<HydrationComponent>() == null)
            {
                gameWorld.gameObject.AddComponent<HydrationComponent>();
                Logger?.LogDebug("DadGamerMode: Setting Max Hydration");
            }
        }
    }
}