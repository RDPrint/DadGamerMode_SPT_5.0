using System;
using Comfort.Common;
using RDPrint.DadGamerMode;
using EFT;
using UnityEngine;

namespace RDPrint.DadGamerMode.Features
{
    internal class MagReloadSpeed : MonoBehaviour
    {
        public MagReloadSpeed(IntPtr pointer) : base(pointer)
        {
        }

        private float defaultBaseLoadTime = 0.85f;
        private float defaultBaseUnloadTime = 0.3f;

        private void Start()
        {
            if (Singleton<GlobalConfiguration>.Instantiated)
            {
                defaultBaseLoadTime = Singleton<GlobalConfiguration>.Instance.BaseLoadTime;
                defaultBaseUnloadTime = Singleton<GlobalConfiguration>.Instance.BaseUnloadTime;
            }

            dadGamerPlugin.ReloadSpeed.SettingChanged += OnReloadSpeedChanged;
            dadGamerPlugin.UnloadSpeed.SettingChanged += OnUnloadSpeedChanged;
            dadGamerPlugin.ToggleReloadUnloadSpeed.SettingChanged += OnToggleReloadUnloadSpeedChanged;

            if (dadGamerPlugin.ToggleReloadUnloadSpeed.Value && Singleton<GlobalConfiguration>.Instantiated)
            {
                Singleton<GlobalConfiguration>.Instance.BaseLoadTime = dadGamerPlugin.ReloadSpeed.Value;
                Singleton<GlobalConfiguration>.Instance.BaseUnloadTime = dadGamerPlugin.UnloadSpeed.Value;
            }
        }

        private void OnReloadSpeedChanged(object sender, EventArgs e)
        {
            if (dadGamerPlugin.ToggleReloadUnloadSpeed.Value && Singleton<GlobalConfiguration>.Instantiated)
            {
                Singleton<GlobalConfiguration>.Instance.BaseLoadTime = dadGamerPlugin.ReloadSpeed.Value;
            }
        }

        private void OnUnloadSpeedChanged(object sender, EventArgs e)
        {
            if (dadGamerPlugin.ToggleReloadUnloadSpeed.Value && Singleton<GlobalConfiguration>.Instantiated)
            {
                Singleton<GlobalConfiguration>.Instance.BaseUnloadTime = dadGamerPlugin.UnloadSpeed.Value;
            }
        }

        private void OnToggleReloadUnloadSpeedChanged(object sender, EventArgs e)
        {
            if (!Singleton<GlobalConfiguration>.Instantiated)
            {
                return;
            }

            if (dadGamerPlugin.ToggleReloadUnloadSpeed.Value)
            {
                Singleton<GlobalConfiguration>.Instance.BaseLoadTime = dadGamerPlugin.ReloadSpeed.Value;
                Singleton<GlobalConfiguration>.Instance.BaseUnloadTime = dadGamerPlugin.UnloadSpeed.Value;
            }
            else
            {
                Singleton<GlobalConfiguration>.Instance.BaseLoadTime = defaultBaseLoadTime;
                Singleton<GlobalConfiguration>.Instance.BaseUnloadTime = defaultBaseUnloadTime;
            }
        }

        public static void Enable(GameWorld gameWorld)
        {
            if (Singleton<IBotGame>.Instantiated && gameWorld != null && gameWorld.gameObject.GetComponent<MagReloadSpeed>() == null)
            {
                gameWorld.gameObject.AddComponent<MagReloadSpeed>();
            }
        }

        private void OnDestroy()
        {
            if (Singleton<GlobalConfiguration>.Instantiated)
            {
                Singleton<GlobalConfiguration>.Instance.BaseLoadTime = defaultBaseLoadTime;
                Singleton<GlobalConfiguration>.Instance.BaseUnloadTime = defaultBaseUnloadTime;
            }

            dadGamerPlugin.ReloadSpeed.SettingChanged -= OnReloadSpeedChanged;
            dadGamerPlugin.UnloadSpeed.SettingChanged -= OnUnloadSpeedChanged;
            dadGamerPlugin.ToggleReloadUnloadSpeed.SettingChanged -= OnToggleReloadUnloadSpeedChanged;
        }
    }
}