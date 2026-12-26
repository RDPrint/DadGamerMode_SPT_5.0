using System;
using BepInEx.Logging;
using Comfort.Common;
using RDPrint.DadGamerMode;
using EFT;
using EFT.UI.BattleTimer;
using SPTushonka.Reflection.Il2Cpp;
using UnityEngine;

namespace RDPrint.DadGamerMode.Features
{
    internal class PauseComponent : MonoBehaviour
    {
        public PauseComponent(IntPtr pointer) : base(pointer)
        {
        }

        private GameWorld _gameWorld;
        private Player _player;
        private GamePlayerOwner _gamePlayerOwner;
        private AbstractGame _abstractGame;
        private GameTimer _gameTimer;
        private MainTimerPanel _mainTimerPanel;

        private DateTime _pausedUtc;
        private DateTime _lastTimerTickUtc;
        private double _pendingShiftTicks;
        private float _savedTimeScale = 1f;
        private bool _savedPlayerOwnerEnabled = true;
        private bool _wasFocused = true;

        private GUIStyle _bannerBoxStyle;
        private GUIStyle _bannerTitleStyle;
        private GUIStyle _bannerSubStyle;

        internal static bool IsPaused { get; private set; }
        internal static TimeSpan FrozenPastTime { get; private set; }

        private static ManualLogSource Logger => dadGamerPlugin.Logger;

        internal static void Enable(GameWorld gameWorld)
        {
            if (Singleton<IBotGame>.Instantiated && gameWorld != null && gameWorld.gameObject.GetComponent<PauseComponent>() == null)
            {
                gameWorld.gameObject.AddComponent<PauseComponent>();
                Logger?.LogDebug("DadGamerMode: PauseComponent enabled");
            }
        }

        private void Start()
        {
            IsPaused = false;
            FrozenPastTime = TimeSpan.Zero;
            _wasFocused = Application.isFocused;
            _lastTimerTickUtc = DateTimeExtensions.UtcNow.ToManaged();
            _pendingShiftTicks = 0.0;
            dadGamerPlugin.PauseEnabled.SettingChanged += OnPauseSettingChanged;
            dadGamerPlugin.AutoPauseOnFocusLoss.SettingChanged += OnPauseSettingChanged;
            dadGamerPlugin.PauseAudio.SettingChanged += OnPauseAudioSettingChanged;
        }

        private void OnPauseSettingChanged(object sender, EventArgs e)
        {
            if (!dadGamerPlugin.PauseEnabled.Value && !dadGamerPlugin.AutoPauseOnFocusLoss.Value && IsPaused)
            {
                Unpause();
            }
        }

        private void OnPauseAudioSettingChanged(object sender, EventArgs e)
        {
            if (IsPaused)
            {
                AudioListener.pause = dadGamerPlugin.PauseAudio.Value;
            }
        }

        private void Update()
        {
            bool focused = Application.isFocused;
            bool focusLost = _wasFocused && !focused;
            _wasFocused = focused;

            bool pauseEnabled = dadGamerPlugin.PauseEnabled.Value;
            bool autoPauseEnabled = dadGamerPlugin.AutoPauseOnFocusLoss.Value;

            if (!IsPaused && IsRaidReady())
            {
                UpdateRaidTimerSpeed();
            }
            else
            {
                _lastTimerTickUtc = DateTimeExtensions.UtcNow.ToManaged();
                _pendingShiftTicks = 0.0;
            }

            if (!pauseEnabled && !autoPauseEnabled)
            {
                if (IsPaused)
                {
                    Unpause();
                }
                return;
            }

            if (!IsRaidReady())
            {
                return;
            }

            if ((pauseEnabled || IsPaused) && (IsPaused || GUIUtility.keyboardControl == 0) && dadGamerPlugin.PauseHotkey.Value.IsDown())
            {
                if (IsPaused)
                {
                    Unpause();
                }
                else
                {
                    Pause();
                }
                return;
            }

            if (autoPauseEnabled && focusLost && !IsPaused)
            {
                Pause();
            }
        }

        private void UpdateRaidTimerSpeed()
        {
            DateTime now = DateTimeExtensions.UtcNow.ToManaged();
            double dt = (now - _lastTimerTickUtc).TotalSeconds;
            long deltaTicks = now.Ticks - _lastTimerTickUtc.Ticks;
            _lastTimerTickUtc = now;

            if (deltaTicks <= 0 || dt > 1.0)
            {
                return;
            }

            // Freeze Raid Timer always takes precedence over Slow Raid Timer
            double holdFraction = 0.0;
            if (dadGamerPlugin.FreezeRaidTimer.Value)
            {
                holdFraction = 1.0;
            }
            else if (dadGamerPlugin.SlowRaidTimerEnabled.Value)
            {
                double factor = GetRaidTimerSlowdownFactor();
                if (factor > 1.0)
                {
                    holdFraction = 1.0 - (1.0 / factor);
                }
            }

            if (holdFraction <= 0.0)
            {
                _pendingShiftTicks = 0.0;
                return;
            }

            double exactTicks = _pendingShiftTicks + (deltaTicks * holdFraction);
            long shiftTicks = (long)exactTicks;
            _pendingShiftTicks = exactTicks - shiftTicks;

            if (shiftTicks <= 0)
            {
                return;
            }

            if (_abstractGame == null)
            {
                _abstractGame = UnityEngine.Object.FindFirstObjectByType<AbstractGame>();
            }

            if (_gameTimer == null && _abstractGame != null)
            {
                _gameTimer = _abstractGame.GameTimer;
            }

            if (_mainTimerPanel == null)
            {
                _mainTimerPanel = UnityEngine.Object.FindFirstObjectByType<MainTimerPanel>();
            }

            ShiftMainRaidTimerOnly(TimeSpan.FromTicks(shiftTicks));
        }

        private static double GetRaidTimerSlowdownFactor()
        {
            string speed = dadGamerPlugin.RaidTimerSlowdown.Value;
            if (string.Equals(speed, "5x Slower", StringComparison.OrdinalIgnoreCase))
            {
                return 5.0;
            }
            if (string.Equals(speed, "4x Slower", StringComparison.OrdinalIgnoreCase))
            {
                return 4.0;
            }
            if (string.Equals(speed, "3x Slower", StringComparison.OrdinalIgnoreCase))
            {
                return 3.0;
            }
            if (string.Equals(speed, "2x Slower", StringComparison.OrdinalIgnoreCase))
            {
                return 2.0;
            }

            return 1.0;
        }

        private bool IsRaidReady()
        {
            if (_gameWorld == null)
            {
                _gameWorld = Singleton<GameWorld>.Instance;
                if (_gameWorld == null)
                {
                    return false;
                }
            }

            if (_player == null)
            {
                _player = _gameWorld.MainPlayer;
                if (_player == null)
                {
                    return false;
                }
            }

            if (_gamePlayerOwner == null)
            {
                _gamePlayerOwner = _player.GetComponent<GamePlayerOwner>();
                if (_gamePlayerOwner == null)
                {
                    return false;
                }
            }

            if (_gamePlayerOwner.TryCast<HideoutPlayerOwner>() != null)
            {
                return false;
            }

            return _gamePlayerOwner.State == PlayerOwner.EState.Started;
        }

        private void Pause()
        {
            if (IsPaused)
            {
                return;
            }

            _abstractGame = UnityEngine.Object.FindFirstObjectByType<AbstractGame>();
            _gameTimer = _abstractGame != null ? _abstractGame.GameTimer : null;
            FrozenPastTime = _gameTimer != null ? _gameTimer.GetPastTime().ToManaged() : TimeSpan.Zero;
            _pausedUtc = DateTime.UtcNow;

            IsPaused = true;

            _savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;

            if (dadGamerPlugin.PauseAudio.Value)
            {
                AudioListener.pause = true;
            }

            if (_gamePlayerOwner != null)
            {
                _savedPlayerOwnerEnabled = _gamePlayerOwner.enabled;
                _gamePlayerOwner.enabled = false;
            }

            Logger?.LogInfo("DadGamerMode: Raid paused");
        }

        private void Unpause()
        {
            if (!IsPaused)
            {
                return;
            }

            TimeSpan elapsedPaused = DateTime.UtcNow - _pausedUtc;
            ShiftTimers(elapsedPaused);

            if (_gamePlayerOwner != null)
            {
                _gamePlayerOwner.enabled = _savedPlayerOwnerEnabled;
            }

            AudioListener.pause = false;
            Time.timeScale = _savedTimeScale > 0f ? _savedTimeScale : 1f;
            _lastTimerTickUtc = DateTimeExtensions.UtcNow.ToManaged();
            _pendingShiftTicks = 0.0;
            IsPaused = false;

            Logger?.LogInfo($"DadGamerMode: Raid unpaused (paused for {elapsedPaused:mm\\:ss})");
        }

        private void ShiftTimers(TimeSpan elapsedPaused)
        {
            if (elapsedPaused <= TimeSpan.Zero)
            {
                return;
            }

            ShiftGameTimer(elapsedPaused);

            var panels = UnityEngine.Object.FindObjectsByType<TimerPanel>(FindObjectsSortMode.None);
            if (panels != null)
            {
                foreach (TimerPanel panel in panels)
                {
                    ShiftPanelDateTime(panel, elapsedPaused);
                }
            }

            if (_gameWorld != null && _gameWorld.GameDateTime != null)
            {
                _gameWorld.GameDateTime._realtimeSinceStartup += (float)elapsedPaused.TotalSeconds;
            }
        }

        private void ShiftMainRaidTimerOnly(TimeSpan shiftAmount)
        {
            if (shiftAmount <= TimeSpan.Zero)
            {
                return;
            }

            ExtendRaidDeadline(shiftAmount);
            ShiftPanelDateTime(_mainTimerPanel, shiftAmount);
        }

        private void ExtendRaidDeadline(TimeSpan extendAmount)
        {
            if (_gameTimer == null)
            {
                return;
            }

            if (_gameTimer._escape != null && _gameTimer._escape.HasValue)
            {
                DateTime shiftedEscape = _gameTimer._escape.Value.ToManaged().Add(extendAmount);
                _gameTimer._escape = new Il2CppSystem.Nullable<Il2CppSystem.DateTime>(shiftedEscape.ToIl2Cpp());
            }

            if (_gameTimer.SessionTime != null && _gameTimer.SessionTime.HasValue)
            {
                TimeSpan extendedSession = _gameTimer.SessionTime.Value.ToManaged().Add(extendAmount);
                _gameTimer.SessionTime = new Il2CppSystem.Nullable<Il2CppSystem.TimeSpan>(extendedSession.ToIl2Cpp());
            }
        }

        private void ShiftGameTimer(TimeSpan shiftAmount)
        {
            if (_gameTimer == null)
            {
                return;
            }

            if (_gameTimer._start != null && _gameTimer._start.HasValue)
            {
                DateTime shiftedStart = _gameTimer._start.Value.ToManaged().Add(shiftAmount);
                _gameTimer._start = new Il2CppSystem.Nullable<Il2CppSystem.DateTime>(shiftedStart.ToIl2Cpp());
            }

            if (_gameTimer._escape != null && _gameTimer._escape.HasValue)
            {
                DateTime shiftedEscape = _gameTimer._escape.Value.ToManaged().Add(shiftAmount);
                _gameTimer._escape = new Il2CppSystem.Nullable<Il2CppSystem.DateTime>(shiftedEscape.ToIl2Cpp());
            }
        }

        private static void ShiftPanelDateTime(TimerPanel panel, TimeSpan shiftAmount)
        {
            if (panel == null)
            {
                return;
            }

            DateTime dt = panel._dateTime.ToManaged();
            if (dt != DateTime.MinValue)
            {
                panel._dateTime = dt.Add(shiftAmount).ToIl2Cpp();
            }
        }

        private void OnGUI()
        {
            if (!IsPaused || !dadGamerPlugin.ShowPauseOverlay.Value)
            {
                return;
            }

            if (_bannerBoxStyle == null)
            {
                _bannerBoxStyle = new GUIStyle(GUI.skin.box);
                _bannerTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 36,
                    fontStyle = FontStyle.Bold
                };
                _bannerTitleStyle.normal.textColor = Color.white;

                _bannerSubStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 20
                };
                _bannerSubStyle.normal.textColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            }

            TimeSpan pausedFor = DateTime.UtcNow - _pausedUtc;
            float width = 510f;
            float height = 111f;
            float y = GetBannerY(height);
            Rect rect = new Rect((Screen.width - width) * 0.5f, y, width, height);

            GUI.Box(rect, string.Empty, _bannerBoxStyle);
            GUI.Label(new Rect(rect.x, rect.y + 12f, width, 48f), "PAUSED", _bannerTitleStyle);
            GUI.Label(
                new Rect(rect.x, rect.y + 63f, width, 33f),
                $"Press {dadGamerPlugin.PauseHotkey.Value} to resume ({pausedFor:mm\\:ss})",
                _bannerSubStyle);
        }

        private static float GetBannerY(float height)
        {
            string pos = dadGamerPlugin.PauseBannerPosition.Value;
            if (string.Equals(pos, "Center", StringComparison.OrdinalIgnoreCase))
            {
                return (Screen.height - height) * 0.5f;
            }
            if (string.Equals(pos, "Bottom", StringComparison.OrdinalIgnoreCase))
            {
                return Screen.height - height - 28f;
            }

            return 28f;
        }

        private void OnDestroy()
        {
            dadGamerPlugin.PauseEnabled.SettingChanged -= OnPauseSettingChanged;
            dadGamerPlugin.AutoPauseOnFocusLoss.SettingChanged -= OnPauseSettingChanged;
            dadGamerPlugin.PauseAudio.SettingChanged -= OnPauseAudioSettingChanged;

            if (IsPaused)
            {
                Unpause();
            }
            else
            {
                if (Time.timeScale == 0f)
                {
                    Time.timeScale = 1f;
                }
                AudioListener.pause = false;
            }
        }
    }
}