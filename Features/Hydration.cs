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

        private GameWorld _gameWorld;
        private Player player;
        private ActiveHealthController _subscribedController;
        private Action<float, IHealthEffect> _hydrationChangedHandler;
        private static ManualLogSource Logger => dadGamerPlugin.Logger;

        private void Start()
        {
            TrySubscribe();
        }

        private void Update()
        {
            if (_subscribedController == null)
            {
                TrySubscribe();
            }
        }

        private void TrySubscribe()
        {
            if (_subscribedController != null)
            {
                return;
            }

            if (_gameWorld == null)
            {
                _gameWorld = GetComponent<GameWorld>() ?? Singleton<GameWorld>.Instance;
            }

            if (player == null && _gameWorld != null)
            {
                player = _gameWorld.MainPlayer;
            }

            if (player != null && player.ActiveHealthController != null)
            {
                _subscribedController = player.ActiveHealthController;
                _hydrationChangedHandler ??= ActiveHealthController_HydrationChangedEvent;
                _subscribedController.HydrationChangedEvent += _hydrationChangedHandler;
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
            if (_subscribedController != null && _hydrationChangedHandler != null)
            {
                _subscribedController.HydrationChangedEvent -= _hydrationChangedHandler;
            }

            _subscribedController = null;
            player = null;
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