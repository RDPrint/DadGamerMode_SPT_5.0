using System;
using BepInEx.Logging;
using Comfort.Common;
using EFT;
using EFT.CameraControl;
using EFT.InventoryLogic;
using UnityEngine;

namespace RDPrint.DadGamerMode.Features
{
    internal enum PredatorVisionMode
    {
        Normal = 0,
        WhiteHot = 1,
        BlackHot = 2,
        Fusion = 3,
        Rainbow = 4,
        GreenNvg = 5,
        WhitePhosphorNvg = 6
    }

    internal class PredatorVisionComponent : MonoBehaviour
    {
        public PredatorVisionComponent(IntPtr pointer) : base(pointer)
        {
        }

        private const int ModeCount = 7;
        private const float FullScreenMaskSize = 100f;
        private const float ToastDurationSeconds = 2f;

        private string _toastText = string.Empty;
        private float _toastUntil;
        private GUIStyle _toastTextStyle;

        internal static PredatorVisionMode CurrentMode { get; private set; } = PredatorVisionMode.Normal;
        internal static bool IsCustomVisionActive => CurrentMode != PredatorVisionMode.Normal;

        private static ManualLogSource Logger => dadGamerPlugin.Logger;

        internal static void Enable(GameWorld gameWorld)
        {
            if (Singleton<IBotGame>.Instantiated && gameWorld != null && gameWorld.gameObject.GetComponent<PredatorVisionComponent>() == null)
            {
                gameWorld.gameObject.AddComponent<PredatorVisionComponent>();
                Logger?.LogDebug("DadGamerMode: PredatorVisionComponent enabled");
            }
        }

        private void Start()
        {
            CurrentMode = PredatorVisionMode.Normal;
            dadGamerPlugin.PredatorModeEnabled.SettingChanged += OnPredatorSettingChanged;
        }

        private void OnPredatorSettingChanged(object sender, EventArgs e)
        {
            if (!dadGamerPlugin.PredatorModeEnabled.Value && CurrentMode != PredatorVisionMode.Normal)
            {
                ApplyMode(PredatorVisionMode.Normal, showToast: false, restoreGearVision: true);
            }
        }

        private void Update()
        {
            if (!dadGamerPlugin.PredatorModeEnabled.Value)
            {
                if (CurrentMode != PredatorVisionMode.Normal)
                {
                    ApplyMode(PredatorVisionMode.Normal, showToast: false, restoreGearVision: true);
                }
                return;
            }

            if (PauseComponent.IsPaused || !Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance == null)
            {
                return;
            }

            // Avoid cycling vision while typing in F12 Configuration Manager search, tags, console, or chat
            if (Cursor.lockState != CursorLockMode.Locked || GUIUtility.keyboardControl != 0)
            {
                return;
            }

            if (dadGamerPlugin.PredatorModeHotkey.Value.IsDown())
            {
                PredatorVisionMode next = (PredatorVisionMode)(((int)CurrentMode + 1) % ModeCount);
                ApplyMode(next, showToast: true, restoreGearVision: next == PredatorVisionMode.Normal);
            }
        }

        private void ApplyMode(PredatorVisionMode mode, bool showToast, bool restoreGearVision)
        {
            IEffectsController effects = GetEffectsController();
            if (effects == null)
            {
                CurrentMode = PredatorVisionMode.Normal;
                return;
            }

            CurrentMode = mode;

            try
            {
                switch (mode)
                {
                    case PredatorVisionMode.Normal:
                        SetThermalEnabled(effects.ThermalVision, false);
                        SetNightVisionEnabled(effects.NightVision, false);
                        if (restoreGearVision)
                        {
                            RestoreEquippedHeadgearVision();
                        }
                        break;

                    case PredatorVisionMode.WhiteHot:
                        ApplyThermalPalette(effects, ThermalVisionComponent.SelectablePalette.WhiteHot);
                        break;

                    case PredatorVisionMode.BlackHot:
                        ApplyThermalPalette(effects, ThermalVisionComponent.SelectablePalette.BlackHot);
                        break;

                    case PredatorVisionMode.Fusion:
                        ApplyThermalPalette(effects, ThermalVisionComponent.SelectablePalette.Fusion);
                        break;

                    case PredatorVisionMode.Rainbow:
                        ApplyThermalPalette(effects, ThermalVisionComponent.SelectablePalette.Rainbow);
                        break;

                    case PredatorVisionMode.GreenNvg:
                        ApplyNightVisionPreset(effects, new Color32(99, 255, 86, 254), 2.4f);
                        break;

                    case PredatorVisionMode.WhitePhosphorNvg:
                        ApplyNightVisionPreset(effects, new Color32(190, 235, 255, 254), 2.35f);
                        break;
                }

                if (showToast && dadGamerPlugin.PredatorModeBanner.Value)
                {
                    _toastText = $"VISION: {GetDisplayName(mode)}";
                    _toastUntil = Time.realtimeSinceStartup + ToastDurationSeconds;
                }
            }
            catch (Exception e)
            {
                Logger?.LogError(e);
            }
        }

        private static IEffectsController GetEffectsController()
        {
            if (!CameraManager.Exist)
            {
                return null;
            }

            ICameraManager camMgr = CameraManager.Instance;
            if (camMgr == null)
            {
                return null;
            }

            IEffectsController effects = camMgr.EffectsController;
            if (effects == null || effects.TryCast<UnityEngine.Object>() == null)
            {
                return null;
            }

            return effects;
        }

        private static void SetThermalEnabled(IThermalVision tv, bool enabled)
        {
            if (tv == null || tv.TryCast<UnityEngine.Object>() == null)
            {
                return;
            }

            tv.StartSwitch(enabled);
            tv.FastForwardSwitch();
        }

        private static void SetNightVisionEnabled(BSG.CameraEffects.INightVision nv, bool enabled)
        {
            if (nv == null || nv.TryCast<UnityEngine.Object>() == null)
            {
                return;
            }

            nv.StartSwitch(enabled);
            nv.FastForwardSwitch();
        }

        private static void ApplyThermalPalette(IEffectsController effects, ThermalVisionComponent.SelectablePalette palette)
        {
            SetNightVisionEnabled(effects.NightVision, false);

            IThermalVision tv = effects.ThermalVision;
            if (tv == null || tv.TryCast<UnityEngine.Object>() == null)
            {
                return;
            }

            var template = new ThermalVisionTemplate
            {
                RampPalette = palette,
                DepthFade = 0.03f,
                MainTexColorCoef = 0.2f,
                MinimumTemperatureValue = 0.25f,
                RampShift = -0.059f,
                HeatMin = 0.55f,
                ColdMax = 0.462f,
                IsNoisy = false,
                NoiseIntensity = 0f,
                IsFpsStuck = false,
                IsGlitch = false,
                IsMotionBlurred = false,
                IsPixelated = false,
                PixelationBlockCount = 0,
                Mask = NightVisionComponent.EMask.Thermal,
                MaskSize = FullScreenMaskSize
            };

            tv.ApplyTemplate(template.Cast<IThermalVisionComponentTemplate>());
            tv.StartSwitch(true);
            tv.FastForwardSwitch();
        }

        private static void ApplyNightVisionPreset(IEffectsController effects, Color32 color, float intensity)
        {
            SetThermalEnabled(effects.ThermalVision, false);

            BSG.CameraEffects.INightVision nv = effects.NightVision;
            if (nv == null || nv.TryCast<UnityEngine.Object>() == null)
            {
                return;
            }

            var template = new NightVisionTemplate
            {
                Intensity = intensity,
                DiffuseIntensity = 0.03f,
                NoiseIntensity = 0f,
                NoiseScale = 5f,
                Mask = NightVisionComponent.EMask.Anvis,
                MaskSize = FullScreenMaskSize,
                Color = color
            };

            nv.ApplyTemplate(template.Cast<INightVisionComponentTemplate>());
            nv.StartSwitch(true);
            nv.FastForwardSwitch();
        }

        private static void RestoreEquippedHeadgearVision()
        {
            try
            {
                PlayerCameraController pcc = UnityEngine.Object.FindFirstObjectByType<PlayerCameraController>();
                if (pcc != null && pcc.Player != null && pcc.Player.IsYourPlayer)
                {
                    pcc.OnThermalVisionChanged();
                    pcc.OnNightVisionChanged();
                }
            }
            catch (Exception e)
            {
                Logger?.LogError(e);
            }
        }

        private static string GetDisplayName(PredatorVisionMode mode)
        {
            switch (mode)
            {
                case PredatorVisionMode.WhiteHot:
                    return "WHITE HOT THERMAL";
                case PredatorVisionMode.BlackHot:
                    return "BLACK HOT THERMAL";
                case PredatorVisionMode.Fusion:
                    return "FUSION THERMAL";
                case PredatorVisionMode.Rainbow:
                    return "RAINBOW THERMAL";
                case PredatorVisionMode.GreenNvg:
                    return "GREEN NIGHT VISION";
                case PredatorVisionMode.WhitePhosphorNvg:
                    return "WHITE PHOSPHOR NVG";
                default:
                    return "NORMAL";
            }
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(_toastText) || Time.realtimeSinceStartup > _toastUntil || !dadGamerPlugin.PredatorModeBanner.Value)
            {
                return;
            }

            EnsureStyles();

            const float width = 280f;
            const float height = 34f;
            float x = (Screen.width - width) * 0.5f;
            float y = 26f;

            GUI.Box(new Rect(x, y, width, height), string.Empty, GUI.skin.box);
            GUI.Label(new Rect(x, y, width, height), _toastText, _toastTextStyle);
        }

        private void EnsureStyles()
        {
            if (_toastTextStyle == null)
            {
                _toastTextStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 15,
                    fontStyle = FontStyle.Bold
                };
                _toastTextStyle.normal.textColor = new Color(0.95f, 0.90f, 0.55f, 1f);
            }
        }

        private void OnDestroy()
        {
            dadGamerPlugin.PredatorModeEnabled.SettingChanged -= OnPredatorSettingChanged;
            try
            {
                if (CurrentMode != PredatorVisionMode.Normal && CameraManager.Exist)
                {
                    ApplyMode(PredatorVisionMode.Normal, showToast: false, restoreGearVision: false);
                }
            }
            catch
            {
                // Ignore teardown race when camera effects are already destroyed during raid exit.
            }
            CurrentMode = PredatorVisionMode.Normal;
        }
    }
}
