using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace RDPrint.DadGamerMode.Patches
{
    internal static class ConfigMenuStyleHelpers
    {
        private const string OurPluginGuid = "com.rdprint.DadGamerMode";
        internal const float ExpandedBreakSpace = 10f;
        internal const float CollapsedBreakSpace = 2f;

        private sealed class SavedGroupSettings
        {
            public object Group;
            public object OriginalSettings;
        }

        private static readonly HashSet<string> _expandedCategories = new HashSet<string>(StringComparer.Ordinal);

        [ThreadStatic]
        internal static bool IsDrawingOurPlugin;

        [ThreadStatic]
        internal static bool IsSearching;

        [ThreadStatic]
        internal static int CategoryIndex;

        [ThreadStatic]
        internal static bool PrevCategoryExpanded;

        [ThreadStatic]
        private static string _pendingToggleCategory;

        [ThreadStatic]
        private static List<SavedGroupSettings> _savedGroups;

        private static FieldInfo _pluginInfoField;
        private static FieldInfo _pluginHeightField;
        private static FieldInfo _categoriesField;
        private static FieldInfo _groupNameField;
        private static FieldInfo _groupSettingsField;
        private static PropertyInfo _searchStringProp;
        private static object _emptySettingsList;
        private static bool _supportsCollapse;
        private static bool _heightDirty;
        private static bool _lastWasSearching;

        private static GUIStyle _collapsedHeaderStyle;
        private static GUIStyle _expandedHeaderStyle;
        private static GUIStyle _disableAllButtonStyle;
        private static float _lastDisableAllTime = -10f;

        internal static void TryEnable()
        {
            try
            {
                Type configMgrType = AccessTools.TypeByName("ConfigurationManager.ConfigurationManager");
                Type drawerType = AccessTools.TypeByName("ConfigurationManager.SettingFieldDrawer");
                if (configMgrType == null || drawerType == null)
                {
                    return;
                }

                Type pluginDataType = configMgrType.GetNestedType("PluginSettingsData", BindingFlags.Public | BindingFlags.NonPublic);
                _pluginInfoField = pluginDataType != null ? AccessTools.Field(pluginDataType, "Info") : null;
                _pluginHeightField = pluginDataType != null ? AccessTools.Field(pluginDataType, "Height") : null;
                if (_pluginInfoField == null)
                {
                    return;
                }

                if (AccessTools.Method(configMgrType, "DrawSinglePlugin") == null || AccessTools.Method(drawerType, "DrawCategoryHeader") == null)
                {
                    return;
                }

                _categoriesField = AccessTools.Field(pluginDataType, "Categories");
                _searchStringProp = AccessTools.Property(configMgrType, "SearchString");
                Type groupDataType = _categoriesField != null && _categoriesField.FieldType.IsGenericType
                    ? _categoriesField.FieldType.GetGenericArguments()[0]
                    : pluginDataType.GetNestedType("PluginSettingsGroupData", BindingFlags.Public | BindingFlags.NonPublic);
                _groupNameField = groupDataType != null ? AccessTools.Field(groupDataType, "Name") : null;
                _groupSettingsField = groupDataType != null ? AccessTools.Field(groupDataType, "Settings") : null;

                if (_categoriesField != null
                    && _groupNameField != null
                    && _groupSettingsField != null
                    && !_groupSettingsField.FieldType.IsAbstract
                    && !_groupSettingsField.FieldType.IsInterface)
                {
                    _emptySettingsList = Activator.CreateInstance(_groupSettingsField.FieldType);
                    _supportsCollapse = _emptySettingsList != null;
                }

                if (!_supportsCollapse)
                {
                    dadGamerPlugin.Logger?.LogWarning("DadGamerMode: Collapsible ConfigurationManager section hooks unavailable; using expanded sections.");
                }

                new DrawSinglePluginStylePatch().Enable();
                new DrawCategoryHeaderStylePatch().Enable();
            }
            catch (Exception e)
            {
                dadGamerPlugin.Logger?.LogWarning($"DadGamerMode: Skipping ConfigurationManager layout styling ({e.Message})");
            }
        }

        internal static bool IsOurPluginData(object plugin)
        {
            if (plugin == null || _pluginInfoField == null)
            {
                return false;
            }

            return _pluginInfoField.GetValue(plugin) is BepInPlugin info
                && string.Equals(info.GUID, OurPluginGuid, StringComparison.Ordinal);
        }

        internal static bool IsCategoryExpanded(string categoryName)
        {
            if (!_supportsCollapse || IsSearching)
            {
                return true;
            }

            return !string.IsNullOrEmpty(categoryName) && _expandedCategories.Contains(categoryName);
        }

        internal static void QueueToggleCategory(string categoryName)
        {
            if (_supportsCollapse && !IsSearching && !string.IsNullOrEmpty(categoryName))
            {
                _pendingToggleCategory = categoryName;
            }
        }

        internal static void BeginPluginDraw(object configManagerInstance, object plugin)
        {
            RestoreSavedGroups();
            CategoryIndex = 0;
            PrevCategoryExpanded = false;
            _pendingToggleCategory = null;
            IsSearching = false;
            IsDrawingOurPlugin = IsOurPluginData(plugin);

            if (!IsDrawingOurPlugin || !_supportsCollapse)
            {
                return;
            }

            try
            {
                if (configManagerInstance != null && _searchStringProp != null)
                {
                    string search = _searchStringProp.GetValue(configManagerInstance, null) as string;
                    IsSearching = !string.IsNullOrEmpty(search);
                }

                if (IsSearching != _lastWasSearching)
                {
                    _lastWasSearching = IsSearching;
                    _heightDirty = true;
                }

                if (_heightDirty && _pluginHeightField != null && plugin != null)
                {
                    _pluginHeightField.SetValue(plugin, 0);
                    if (Event.current.type == EventType.Repaint)
                    {
                        _heightDirty = false;
                    }
                }

                if (IsSearching)
                {
                    return;
                }

                if (_categoriesField.GetValue(plugin) is IList categories)
                {
                    if (_savedGroups == null)
                    {
                        _savedGroups = new List<SavedGroupSettings>();
                    }

                    for (int i = 0; i < categories.Count; i++)
                    {
                        object group = categories[i];
                        if (group == null)
                        {
                            continue;
                        }

                        string name = _groupNameField.GetValue(group) as string;
                        if (string.IsNullOrEmpty(name) || _expandedCategories.Contains(name))
                        {
                            continue;
                        }

                        object original = _groupSettingsField.GetValue(group);
                        if (original != null && !ReferenceEquals(original, _emptySettingsList))
                        {
                            _savedGroups.Add(new SavedGroupSettings
                            {
                                Group = group,
                                OriginalSettings = original
                            });
                            _groupSettingsField.SetValue(group, _emptySettingsList);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                RestoreSavedGroups();
                dadGamerPlugin.Logger?.LogError($"ConfigMenuStyleHelpers.BeginPluginDraw error: {e}");
            }
        }

        internal static void EndPluginDraw()
        {
            RestoreSavedGroups();

            if (!string.IsNullOrEmpty(_pendingToggleCategory))
            {
                string toggle = _pendingToggleCategory;
                _pendingToggleCategory = null;
                if (!_expandedCategories.Remove(toggle))
                {
                    _expandedCategories.Add(toggle);
                }
                _heightDirty = true;
            }

            // Keep cleanup only—calling GUILayout.Space after DrawSinglePlugin's EndVertical
            // would make GUILayoutUtility.GetLastRect() measure the spacer instead of the whole plugin box!
            IsDrawingOurPlugin = false;
            IsSearching = false;
            CategoryIndex = 0;
            PrevCategoryExpanded = false;
        }

        private static void RestoreSavedGroups()
        {
            if (_savedGroups == null || _savedGroups.Count == 0 || _groupSettingsField == null)
            {
                return;
            }

            for (int i = 0; i < _savedGroups.Count; i++)
            {
                SavedGroupSettings item = _savedGroups[i];
                if (item != null && item.Group != null && item.OriginalSettings != null)
                {
                    _groupSettingsField.SetValue(item.Group, item.OriginalSettings);
                }
            }

            _savedGroups.Clear();
        }

        internal static GUIStyle GetHeaderStyle(bool expanded)
        {
            if (expanded)
            {
                if (_expandedHeaderStyle == null)
                {
                    _expandedHeaderStyle = CreateHeaderStyle(
                        new Color(1f, 0.93f, 0.70f, 1f),
                        new Color(1f, 0.85f, 0.40f, 1f));
                }

                return _expandedHeaderStyle;
            }

            if (_collapsedHeaderStyle == null)
            {
                _collapsedHeaderStyle = CreateHeaderStyle(
                    new Color(0.92f, 0.94f, 0.98f, 1f),
                    new Color(1f, 0.85f, 0.40f, 1f));
            }

            return _collapsedHeaderStyle;
        }

        private static GUIStyle CreateHeaderStyle(Color normalColor, Color hoverColor)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                stretchWidth = true,
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(6, 6, 3, 3)
            };
            style.normal.textColor = normalColor;
            style.hover.textColor = hoverColor;
            style.active.textColor = hoverColor;
            return style;
        }

        internal static void DrawDisableAllButton()
        {
            if (_disableAllButtonStyle == null)
            {
                _disableAllButtonStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    padding = new RectOffset(10, 10, 5, 5)
                };
                _disableAllButtonStyle.normal.textColor = new Color(1f, 0.72f, 0.72f, 1f);
                _disableAllButtonStyle.hover.textColor = Color.white;
                _disableAllButtonStyle.active.textColor = Color.white;
            }

            bool recentlyDisabled = Time.unscaledTime - _lastDisableAllTime < 2.5f;
            string label = recentlyDisabled
                ? "Disable All Dad Gamer Mode Mods  (Done!)"
                : "Disable All Dad Gamer Mode Mods";

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(label, _disableAllButtonStyle, GUILayout.MinWidth(260f)))
            {
                dadGamerPlugin.DisableAllMods();
                _lastDisableAllTime = Time.unscaledTime;
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);
        }
    }

    internal class DrawSinglePluginStylePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            Type configMgrType = AccessTools.TypeByName("ConfigurationManager.ConfigurationManager");
            return AccessTools.Method(configMgrType, "DrawSinglePlugin");
        }

        [PatchPrefix]
        private static void Prefix(object __instance, object plugin)
        {
            ConfigMenuStyleHelpers.BeginPluginDraw(__instance, plugin);
        }

        [PatchFinalizer]
        private static void Finalizer()
        {
            ConfigMenuStyleHelpers.EndPluginDraw();
        }
    }

    internal class DrawCategoryHeaderStylePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            Type drawerType = AccessTools.TypeByName("ConfigurationManager.SettingFieldDrawer");
            return AccessTools.Method(drawerType, "DrawCategoryHeader");
        }

        [PatchPrefix]
        private static bool Prefix(string text)
        {
            if (!ConfigMenuStyleHelpers.IsDrawingOurPlugin)
            {
                return true;
            }

            if (ConfigMenuStyleHelpers.CategoryIndex == 0)
            {
                ConfigMenuStyleHelpers.DrawDisableAllButton();
            }

            if (ConfigMenuStyleHelpers.CategoryIndex > 0)
            {
                GUILayout.Space(ConfigMenuStyleHelpers.PrevCategoryExpanded
                    ? ConfigMenuStyleHelpers.ExpandedBreakSpace
                    : ConfigMenuStyleHelpers.CollapsedBreakSpace);
            }

            bool isExpanded = ConfigMenuStyleHelpers.IsCategoryExpanded(text);
            string displayLabel = ConfigMenuStyleHelpers.IsSearching
                ? text
                : (isExpanded ? "[-]  " : "[+]  ") + text;

            if (GUILayout.Button(displayLabel, ConfigMenuStyleHelpers.GetHeaderStyle(isExpanded), GUILayout.ExpandWidth(true)))
            {
                ConfigMenuStyleHelpers.QueueToggleCategory(text);
            }

            Rect headerRect = GUILayoutUtility.GetLastRect();
            if (Event.current.type == EventType.Repaint && headerRect.width > 32f)
            {
                Color prevColor = GUI.color;
                GUI.color = isExpanded
                    ? new Color(1f, 0.90f, 0.55f, 0.55f)
                    : new Color(1f, 1f, 1f, 0.25f);
                GUI.DrawTexture(new Rect(headerRect.x + 14f, headerRect.yMax, headerRect.width - 28f, 1f), Texture2D.whiteTexture);
                GUI.color = prevColor;
            }

            if (isExpanded)
            {
                GUILayout.Space(4f);
            }

            ConfigMenuStyleHelpers.CategoryIndex++;
            ConfigMenuStyleHelpers.PrevCategoryExpanded = isExpanded;
            return false;
        }
    }
}
