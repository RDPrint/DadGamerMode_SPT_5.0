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

        private Player player;
        private static ManualLogSource Logger => dadGamerPlugin.Logger;

        private void Start()
        {
            player = Singleton<GameWorld>.Instance.MainPlayer;
        }

        private void Update()
        {
            if (PauseComponent.IsPaused)
            {
                return;
            }

            if (player == null || player.Physical == null)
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