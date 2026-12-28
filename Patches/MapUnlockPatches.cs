using System;
using System.Collections.Generic;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.UI.Matchmaker;
using HarmonyLib;
using JsonType;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class MapUnlockHelpers
    {
        internal static readonly string[] MapOptions = new string[]
        {
            "All Maps",
            "Customs",
            "Factory",
            "Woods",
            "Shoreline",
            "Reserve",
            "Lighthouse",
            "Streets of Tarkov",
            "The Lab",
            "Interchange",
            "Ground Zero"
        };

        private static readonly Dictionary<string, string[]> MapIdLookup = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "Customs", new[] { "bigmap" } },
            { "Factory", new[] { "factory4_day", "factory4_night" } },
            { "Woods", new[] { "Woods" } },
            { "Shoreline", new[] { "Shoreline" } },
            { "Reserve", new[] { "RezervBase" } },
            { "Lighthouse", new[] { "Lighthouse" } },
            { "Streets of Tarkov", new[] { "TarkovStreets" } },
            { "The Lab", new[] { "laboratory" } },
            { "Interchange", new[] { "Interchange" } },
            { "Ground Zero", new[] { "Sandbox", "Sandbox_high", "Sandbox_start" } }
        };

        internal static string LastStatusMessage { get; private set; } = string.Empty;
        internal static float LastStatusTime { get; private set; } = -10f;

        internal static void ApplySelection(string selection)
        {
            try
            {
                List<string> idsToUnlock = new List<string>();
                if (string.Equals(selection, "All Maps", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (string[] ids in MapIdLookup.Values)
                    {
                        idsToUnlock.AddRange(ids);
                    }
                }
                else if (!string.IsNullOrEmpty(selection) && MapIdLookup.TryGetValue(selection, out string[] mappedIds))
                {
                    idsToUnlock.AddRange(mappedIds);
                }

                if (idsToUnlock.Count == 0)
                {
                    SetStatus("Unknown map selection");
                    return;
                }

                PersistUnlockedIds(idsToUnlock);

                TarkovApplication app = Singleton<TarkovApplication>.Instantiated
                    ? Singleton<TarkovApplication>.Instance
                    : UnityEngine.Object.FindFirstObjectByType<TarkovApplication>();

                IEftSession session = app != null ? app.Session : null;
                if (session == null || session.Profile == null)
                {
                    SetStatus($"Saved ({selection}) - will apply on profile load");
                    return;
                }

                int added = UnlockIdsOnSession(session.Profile, session.LocationSettings, idsToUnlock);

                MatchMakerSelectionLocationScreen screen = UnityEngine.Object.FindFirstObjectByType<MatchMakerSelectionLocationScreen>();
                if (screen != null && screen.gameObject.activeInHierarchy)
                {
                    screen.UpdateLocationButtons();
                }

                SetStatus(added > 0 ? $"Unlocked: {selection}" : $"Already unlocked: {selection}");
            }
            catch (Exception e)
            {
                dadGamerPlugin.Logger?.LogError($"DadGamerMode: Map unlock failed: {e}");
                SetStatus("Failed (see log)");
            }
        }

        internal static void SyncPersistedUnlocks(Profile profile, LocationSettings locationSettings)
        {
            if (profile == null || dadGamerPlugin.UnlockedMapIds == null)
            {
                return;
            }

            string raw = dadGamerPlugin.UnlockedMapIds.Value;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return;
            }

            string[] ids = raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (ids.Length == 0)
            {
                return;
            }

            UnlockIdsOnSession(profile, locationSettings, ids);
        }

        private static int UnlockIdsOnSession(Profile profile, LocationSettings locationSettings, IEnumerable<string> ids)
        {
            int count = 0;
            var unlocked = profile.UnlockedLocations;
            if (unlocked != null)
            {
                foreach (string id in ids)
                {
                    if (!string.IsNullOrEmpty(id) && unlocked.Add(id))
                    {
                        count++;
                    }
                }
            }

            if (locationSettings != null && locationSettings.locations != null)
            {
                foreach (string id in ids)
                {
                    if (string.IsNullOrEmpty(id))
                    {
                        continue;
                    }

                    if (locationSettings.locations.TryGetValue(id, out LocationSettings.Location loc) && loc != null)
                    {
                        if (loc.LockedByQuest)
                        {
                            loc.LockedByQuest = false;
                            count++;
                        }
                        if (loc.Locked)
                        {
                            loc.Locked = false;
                            count++;
                        }
                    }
                }
            }

            return count;
        }

        private static void PersistUnlockedIds(IEnumerable<string> newIds)
        {
            if (dadGamerPlugin.UnlockedMapIds == null)
            {
                return;
            }

            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string existing = dadGamerPlugin.UnlockedMapIds.Value;
            if (!string.IsNullOrWhiteSpace(existing))
            {
                foreach (string part in existing.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    set.Add(part.Trim());
                }
            }

            foreach (string id in newIds)
            {
                if (!string.IsNullOrEmpty(id))
                {
                    set.Add(id);
                }
            }

            dadGamerPlugin.UnlockedMapIds.Value = string.Join(",", set);
        }

        private static void SetStatus(string message)
        {
            LastStatusMessage = message;
            LastStatusTime = Time.unscaledTime;
        }
    }

    internal class MapUnlockSetProfilePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.PropertySetter(typeof(ClientBackendSession), nameof(ClientBackendSession.Profile));
        }

        [PatchPostfix]
        private static void Postfix(ClientBackendSession __instance, Profile value)
        {
            try
            {
                if (__instance == null || value == null)
                {
                    return;
                }

                MapUnlockHelpers.SyncPersistedUnlocks(value, __instance.LocationSettings);
                PlayerSkillHelpers.SyncPersistedTraderUnlocks(value);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }

    internal class MapUnlockRebuildLocationViewsPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MatchMakerSelectionLocationScreen), nameof(MatchMakerSelectionLocationScreen.RebuildLocationViews));
        }

        [PatchPrefix]
        private static void Prefix(MatchMakerSelectionLocationScreen __instance, LocationSettings locations)
        {
            try
            {
                if (__instance == null || __instance._session == null || __instance._session.Profile == null)
                {
                    return;
                }

                MapUnlockHelpers.SyncPersistedUnlocks(__instance._session.Profile, locations);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }
    }
}
