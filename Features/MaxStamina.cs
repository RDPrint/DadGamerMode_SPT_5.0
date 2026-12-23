using System;
using BepInEx.Logging;
using Comfort.Common;
using RDPrint.DadGamerMode;
using EFT;
using UnityEngine;

namespace RDPrint.DadGamerMode.Features
{
    internal class MaxStaminaComponent : MonoBehaviour
    {
        public MaxStaminaComponent(IntPtr pointer) : base(pointer)
        {
        }

        private GameWorld _gameWorld;
        private Player player;
        private static ManualLogSource Logger => dadGamerPlugin.Logger;

        private void Start()
        {
            ResolvePlayer();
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

        private void Update()
        {
            if (PauseComponent.IsPaused)
            {
                return;
            }

            if (!ResolvePlayer() || player.Physical == null)
            {
                return;
            }

            if (dadGamerPlugin.MaxStaminaToggle.Value)
            {
                player.Physical.Stamina.Current = player.Physical.Stamina.TotalCapacity.Value;
                player.Physical.HandsStamina.Current = player.Physical.HandsStamina.TotalCapacity.Value;
                player.Physical.Oxygen.Current = player.Physical.Oxygen.TotalCapacity.Value;
            }
        }

        public static void Enable(GameWorld gameWorld)
        {
            if (Singleton<IBotGame>.Instantiated && gameWorld != null && gameWorld.gameObject.GetComponent<MaxStaminaComponent>() == null)
            {
                gameWorld.gameObject.AddComponent<MaxStaminaComponent>();
                Logger?.LogDebug("DadGamerMode: Setting Max Stamina");
            }
        }
    }
}