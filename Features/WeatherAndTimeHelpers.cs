using System;
using System.Collections.Generic;
using BepInEx.Logging;
using Comfort.Common;
using EFT;
using EFT.Weather;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace RDPrint.DadGamerMode.Features
{
    internal static class WeatherAndTimeHelpers
    {
        private struct WeatherPreset
        {
            public float Cloudness;
            public float Wind;
            public float Turbulence;
            public float Rain;
            public float RainRandomness;
            public float ScatteringFogDensity;
            public float GlobalFogDensity;
            public float LyingWater;
        }

        internal static readonly string[] WeatherOptions = new string[]
        {
            "Clear Day",
            "Clear & Windy",
            "Partly Cloudy",
            "Mostly Cloudy",
            "Overcast",
            "Cloudy & Windy",
            "Light Fog",
            "Cloudy & Foggy",
            "Heavy Fog",
            "Light Rain",
            "Rain",
            "Cloudy, Wind & Rain",
            "Thunderstorm"
        };

        internal static readonly string[] TimeOfDayOptions = new string[]
        {
            "00:00 (Midnight / Night)",
            "03:00 (Late Night)",
            "06:00 (Dawn)",
            "09:00 (Morning / Day)",
            "12:00 (Midday / Day)",
            "15:00 (Afternoon / Day)",
            "18:00 (Evening / Dusk)",
            "21:00 (Dusk / Night)"
        };

        private static readonly Dictionary<string, WeatherPreset> WeatherPresets = new Dictionary<string, WeatherPreset>(StringComparer.OrdinalIgnoreCase)
        {
            {
                "Clear Day",
                new WeatherPreset
                {
                    Cloudness = -0.85f,
                    Wind = 0.7f,
                    Turbulence = 0.1f,
                    Rain = 0f,
                    RainRandomness = 0f,
                    ScatteringFogDensity = 0.002f,
                    GlobalFogDensity = 0.001f,
                    LyingWater = 0f
                }
            },
            {
                "Clear & Windy",
                new WeatherPreset
                {
                    Cloudness = -0.75f,
                    Wind = 3.2f,
                    Turbulence = 0.65f,
                    Rain = 0f,
                    RainRandomness = 0f,
                    ScatteringFogDensity = 0.002f,
                    GlobalFogDensity = 0.001f,
                    LyingWater = 0f
                }
            },
            {
                "Partly Cloudy",
                new WeatherPreset
                {
                    Cloudness = -0.25f,
                    Wind = 1.2f,
                    Turbulence = 0.2f,
                    Rain = 0f,
                    RainRandomness = 0f,
                    ScatteringFogDensity = 0.003f,
                    GlobalFogDensity = 0.001f,
                    LyingWater = 0f
                }
            },
            {
                "Mostly Cloudy",
                new WeatherPreset
                {
                    Cloudness = 0.35f,
                    Wind = 1.5f,
                    Turbulence = 0.3f,
                    Rain = 0f,
                    RainRandomness = 0f,
                    ScatteringFogDensity = 0.005f,
                    GlobalFogDensity = 0.002f,
                    LyingWater = 0f
                }
            },
            {
                "Overcast",
                new WeatherPreset
                {
                    Cloudness = 0.85f,
                    Wind = 1.6f,
                    Turbulence = 0.35f,
                    Rain = 0f,
                    RainRandomness = 0f,
                    ScatteringFogDensity = 0.008f,
                    GlobalFogDensity = 0.003f,
                    LyingWater = 0f
                }
            },
            {
                "Cloudy & Windy",
                new WeatherPreset
                {
                    Cloudness = 0.75f,
                    Wind = 3.5f,
                    Turbulence = 0.75f,
                    Rain = 0f,
                    RainRandomness = 0f,
                    ScatteringFogDensity = 0.007f,
                    GlobalFogDensity = 0.003f,
                    LyingWater = 0f
                }
            },
            {
                "Light Fog",
                new WeatherPreset
                {
                    Cloudness = -0.45f,
                    Wind = 0.8f,
                    Turbulence = 0.1f,
                    Rain = 0f,
                    RainRandomness = 0f,
                    ScatteringFogDensity = 0.018f,
                    GlobalFogDensity = 0.006f,
                    LyingWater = 0f
                }
            },
            {
                "Cloudy & Foggy",
                new WeatherPreset
                {
                    Cloudness = 0.65f,
                    Wind = 1.1f,
                    Turbulence = 0.2f,
                    Rain = 0f,
                    RainRandomness = 0f,
                    ScatteringFogDensity = 0.028f,
                    GlobalFogDensity = 0.010f,
                    LyingWater = 0f
                }
            },
            {
                "Heavy Fog",
                new WeatherPreset
                {
                    Cloudness = 0.55f,
                    Wind = 0.7f,
                    Turbulence = 0.1f,
                    Rain = 0f,
                    RainRandomness = 0f,
                    ScatteringFogDensity = 0.065f,
                    GlobalFogDensity = 0.020f,
                    LyingWater = 0f
                }
            },
            {
                "Light Rain",
                new WeatherPreset
                {
                    Cloudness = 0.45f,
                    Wind = 1.4f,
                    Turbulence = 0.3f,
                    Rain = 0.30f,
                    RainRandomness = 0.35f,
                    ScatteringFogDensity = 0.010f,
                    GlobalFogDensity = 0.004f,
                    LyingWater = 0.25f
                }
            },
            {
                "Rain",
                new WeatherPreset
                {
                    Cloudness = 0.75f,
                    Wind = 2.0f,
                    Turbulence = 0.45f,
                    Rain = 0.70f,
                    RainRandomness = 0.65f,
                    ScatteringFogDensity = 0.015f,
                    GlobalFogDensity = 0.006f,
                    LyingWater = 0.65f
                }
            },
            {
                "Cloudy, Wind & Rain",
                new WeatherPreset
                {
                    Cloudness = 0.85f,
                    Wind = 3.5f,
                    Turbulence = 0.75f,
                    Rain = 0.85f,
                    RainRandomness = 0.75f,
                    ScatteringFogDensity = 0.018f,
                    GlobalFogDensity = 0.008f,
                    LyingWater = 0.80f
                }
            },
            {
                "Thunderstorm",
                new WeatherPreset
                {
                    Cloudness = 1.0f,
                    Wind = 4.0f,
                    Turbulence = 0.90f,
                    Rain = 1.0f,
                    RainRandomness = 1.0f,
                    ScatteringFogDensity = 0.022f,
                    GlobalFogDensity = 0.010f,
                    LyingWater = 1.0f
                }
            }
        };

        private static readonly Dictionary<string, int> TimeHourLookup = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "00:00 (Midnight / Night)", 0 },
            { "03:00 (Late Night)", 3 },
            { "06:00 (Dawn)", 6 },
            { "09:00 (Morning / Day)", 9 },
            { "12:00 (Midday / Day)", 12 },
            { "15:00 (Afternoon / Day)", 15 },
            { "18:00 (Evening / Dusk)", 18 },
            { "21:00 (Dusk / Night)", 21 }
        };

        internal static string WeatherStatus { get; private set; } = string.Empty;
        internal static float WeatherStatusTime { get; private set; } = -10f;
        internal static string TimeStatus { get; private set; } = string.Empty;
        internal static float TimeStatusTime { get; private set; } = -10f;

        private static ManualLogSource Logger => dadGamerPlugin.Logger;

        internal static void ApplyWeather(string selection)
        {
            try
            {
                GameWorld gameWorld = Singleton<GameWorld>.Instantiated ? Singleton<GameWorld>.Instance : null;
                IWeatherController weatherController = WeatherController.Instance;
                if (!dadGamerPlugin.IsRaid(gameWorld) || weatherController == null)
                {
                    SetWeatherStatus("Enter raid first");
                    return;
                }

                if (!WeatherPresets.TryGetValue(selection ?? string.Empty, out WeatherPreset preset))
                {
                    SetWeatherStatus("Unknown preset");
                    return;
                }

                if (weatherController.WeatherDebug != null && weatherController.WeatherDebug.Enabled)
                {
                    weatherController.WeatherDebug.Enabled = false;
                }

                long nowSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                WeatherNode nodeStart = CreateNode(preset, nowSec);
                WeatherNode nodeEnd = CreateNode(preset, nowSec + 86400L);
                var nodes = new Il2CppReferenceArray<WeatherNode>(new[] { nodeStart, nodeEnd });

                weatherController.SetWeatherNodes(nodes);
                weatherController.SetWeatherForce<WeatherCurve>(nodeStart);
                weatherController.UpdateComponents();

                SetWeatherStatus($"Applied: {selection}");
                Logger?.LogInfo($"DadGamerMode: Applied weather '{selection}'");
            }
            catch (Exception e)
            {
                Logger?.LogError(e);
                SetWeatherStatus("Failed (see log)");
            }
        }

        internal static void ApplyTimeOfDay(string selection)
        {
            try
            {
                GameWorld gameWorld = Singleton<GameWorld>.Instantiated ? Singleton<GameWorld>.Instance : null;
                if (!dadGamerPlugin.IsRaid(gameWorld) || gameWorld.GameDateTime == null)
                {
                    SetTimeStatus("Enter raid first");
                    return;
                }

                if (!TimeHourLookup.TryGetValue(selection ?? string.Empty, out int targetHour))
                {
                    SetTimeStatus("Unknown time");
                    return;
                }

                // Shift only GameDateTime + sky/lighting; leaves AbstractGame.GameTimer (raid countdown) untouched
                GameDateTime gdt = gameWorld.GameDateTime;
                Il2CppSystem.DateTime currentGameDt = gdt.Calculate();
                var targetGameDt = new Il2CppSystem.DateTime(currentGameDt.Year, currentGameDt.Month, currentGameDt.Day, targetHour, 0, 0);

                gdt.Unlock();
                gdt.ResetForce(targetGameDt);
                gdt.Reset(gdt.RealDateTime(), targetGameDt, gdt.TimeFactor, true);

                WeatherController.Instance?.UpdateDateTime(targetGameDt);

                var todSkies = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<TOD_Sky>(), true);
                if (todSkies != null)
                {
                    for (int i = 0; i < todSkies.Length; i++)
                    {
                        TOD_Sky sky = todSkies[i]?.TryCast<TOD_Sky>();
                        if (sky == null)
                        {
                            continue;
                        }

                        if (sky.Cycle != null)
                        {
                            sky.Cycle.Hour = targetHour;
                        }

                        sky.UpdateFog();
                        sky.UpdateAmbient();
                        sky.UpdateReflection();
                    }
                }

                var todSimples = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<TODSkySimple>(), true);
                if (todSimples != null)
                {
                    for (int i = 0; i < todSimples.Length; i++)
                    {
                        TODSkySimple simple = todSimples[i]?.TryCast<TODSkySimple>();
                        simple?.OnGameTimeUpdated();
                    }
                }

                SetTimeStatus($"Set to {targetHour:00}:00");
                Logger?.LogInfo($"DadGamerMode: Changed in-game time to {targetHour:00}:00");
            }
            catch (Exception e)
            {
                Logger?.LogError(e);
                SetTimeStatus("Failed (see log)");
            }
        }

        private static WeatherNode CreateNode(WeatherPreset preset, long timestampSeconds)
        {
            WeatherNode node = WeatherNode.CreateDefault();
            node.Time = timestampSeconds;
            node.Cloudness = preset.Cloudness;
            node.Wind = preset.Wind;
            node.WindDirection = (int)EWindDirection.East;
            node.Turbulence = preset.Turbulence;
            node.Rain = preset.Rain;
            node.RainRandomness = preset.RainRandomness;
            node.ScaterringFogDensity = preset.ScatteringFogDensity;
            node.GlobalFogDensity = preset.GlobalFogDensity;
            node.LyingWater = preset.LyingWater;
            node.MainWindDirection = new Vector2(1f, 0f);
            node.TopWindDirection = new Vector2(1f, 0f);
            return node;
        }

        private static void SetWeatherStatus(string message)
        {
            WeatherStatus = message;
            WeatherStatusTime = Time.unscaledTime;
        }

        private static void SetTimeStatus(string message)
        {
            TimeStatus = message;
            TimeStatusTime = Time.unscaledTime;
        }
    }
}
