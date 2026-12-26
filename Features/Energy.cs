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

        private GameWorld _gameWorld;
        private Player player;
        private ActiveHealthController _subscribedController;
        private Action<float, IHealthEffect> _energyChangedHandler;
        private bool _isRestoring;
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
                _energyChangedHandler ??= ActiveHealthController_EnergyChangedEvent;
                _subscribedController.EnergyChangedEvent += _energyChangedHandler;
            }
        }

        private void ActiveHealthController_EnergyChangedEvent(float value, IHealthEffect effect)
        {
            if (_isRestoring || !dadGamerPlugin.MaxEnergyToggle.Value || player == null)
            {
                return;
            }

            ActiveHealthController hc = player.ActiveHealthController;
            if (hc == null || hc.Energy.Current >= hc.Energy.Maximum)
            {
                return;
            }

            try
            {
                _isRestoring = true;
                hc.ChangeEnergy(hc.Energy.Maximum);
            }
            finally
            {
                _isRestoring = false;
            }
        }

        private void OnDestroy()
        {
            if (_subscribedController != null && _energyChangedHandler != null)
            {
                _subscribedController.EnergyChangedEvent -= _energyChangedHandler;
            }

            _subscribedController = null;
            player = null;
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