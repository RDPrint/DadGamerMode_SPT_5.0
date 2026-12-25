using System;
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
        internal const float SectionBreakSpace = 12f;

        [ThreadStatic]
        internal static bool IsDrawingOurPlugin;

        [ThreadStatic]
        internal static int CategoryIndex;

        private static FieldInfo _pluginInfoField;
        private static GUIStyle _boldHeaderStyle;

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
                if (_pluginInfoField == null)
                {
                    return;
                }

                if (AccessTools.Method(configMgrType, "DrawSinglePlugin") == null || AccessTools.Method(drawerType, "DrawCategoryHeader") == null)
                {
                    return;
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

        internal static GUIStyle GetBoldHeaderStyle()
        {
            if (_boldHeaderStyle == null)
            {
                _boldHeaderStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true,
                    stretchWidth = true,
                    fontSize = 17,
                    fontStyle = FontStyle.Bold
                };
            }

            return _boldHeaderStyle;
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
        private static void Prefix(object plugin)
        {
            ConfigMenuStyleHelpers.CategoryIndex = 0;
            ConfigMenuStyleHelpers.IsDrawingOurPlugin = ConfigMenuStyleHelpers.IsOurPluginData(plugin);
        }

        [PatchPostfix]
        private static void Postfix()
        {
            // Keep cleanup only—calling GUILayout.Space after DrawSinglePlugin's EndVertical
            // would make GUILayoutUtility.GetLastRect() measure the spacer instead of the whole plugin box!
            ConfigMenuStyleHelpers.IsDrawingOurPlugin = false;
            ConfigMenuStyleHelpers.CategoryIndex = 0;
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

            if (ConfigMenuStyleHelpers.CategoryIndex > 0)
            {
                GUILayout.Space(ConfigMenuStyleHelpers.SectionBreakSpace);
            }

            ConfigMenuStyleHelpers.CategoryIndex++;
            GUILayout.Label(text, ConfigMenuStyleHelpers.GetBoldHeaderStyle());
            Rect labelRect = GUILayoutUtility.GetLastRect();
            if (Event.current.type == EventType.Repaint && labelRect.width > 32f)
            {
                Color prevColor = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.45f);
                GUI.DrawTexture(new Rect(labelRect.x + 14f, labelRect.yMax + 1f, labelRect.width - 28f, 1f), Texture2D.whiteTexture);
                GUI.color = prevColor;
            }
            GUILayout.Space(4f);
            return false;
        }
    }
}
