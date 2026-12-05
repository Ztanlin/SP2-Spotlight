using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;
using Assets.Scripts.Settings;
using HarmonyLib;
using Jundroo.Common.Settings;

namespace SP2Spotlight
{
    /// <summary>
    /// A page in the game's own settings UI, registered through the game's
    /// SettingsCategory framework. It has no dependency on any third-party mod menu,
    /// so this mod can be published independently.
    /// </summary>
    public class SpotlightSettings : SettingsCategory<SpotlightSettings>
    {
        public BoolSetting Enable { get; private set; }
        public BoolSetting DesignerBeam { get; private set; }
        public NumericSetting<float> BeamAlpha { get; private set; }
        public NumericSetting<int> MaxLamps { get; private set; }

        public SpotlightSettings() : base("Spotlight")
        {
        }

        public override int Order => 900;

        protected override void InitializeSettings()
        {
            Enable = CreateBool("Enable Spotlight", "enabled")
                .SetDescription("When off, every spotlight part stops emitting light — both the light and the visible beam are disabled.")
                .SetDefault(true);

            DesignerBeam = CreateBool("Designer Beam", "designerBeam")
                .SetDescription("When on, selecting a spotlight part in the builder shows a cone beam to help with aiming."
                              + " The beam is not drawn in flight; only real lighting is used.")
                .SetDefault(true);

            BeamAlpha = CreateNumeric("Beam Opacity", 0f, 0.5f, 0.01f, "beamAlpha")
                .SetDisplayFormatter((float x) => (x * 100f).ToString("F0") + "%")
                .SetDescription("How visible the designer beam cone is; 0 means it is not drawn.")
                .SetDefault(0.09f);

            MaxLamps = CreateNumeric("Max Simultaneous Lamps", 1, 16, 1, "maxLamps")
                .SetDefault(8);
        }

        protected override void OnInitializationComplete()
        {
            base.OnInitializationComplete();
            PullFromPlugin();
            CommitChanges();
        }

        protected override void OnSettingCommitted(Setting setting, bool suppressCategoryChangedEvent)
        {
            base.OnSettingCommitted(setting, suppressCategoryChangedEvent);
            PushToPlugin();
        }

        /// <summary>Do not write the mod's settings into the game's own settings file.</summary>
        public override void SaveToXml(XElement settingsXml, bool preserveUnsavedChangesFlag = false)
        {
        }

        private void PullFromPlugin()
        {
            try
            {
                if (Plugin.Enabled != null) Enable.Value = Plugin.Enabled.Value;
                if (Plugin.BeamCone != null) DesignerBeam.Value = Plugin.BeamCone.Value;
                if (Plugin.BeamOpacity != null) BeamAlpha.Value = Plugin.BeamOpacity.Value;
                if (Plugin.MaxLights != null) MaxLamps.Value = Plugin.MaxLights.Value;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[SL] settings pull failed: " + e.Message);
            }
        }

        private void PushToPlugin()
        {
            try
            {
                if (Plugin.Enabled != null) Plugin.Enabled.Value = Enable.Value;
                if (Plugin.BeamCone != null) Plugin.BeamCone.Value = DesignerBeam.Value;
                if (Plugin.BeamOpacity != null) Plugin.BeamOpacity.Value = BeamAlpha.Value;
                if (Plugin.MaxLights != null) Plugin.MaxLights.Value = MaxLamps.Value;

                SpotlightBehaviour.RefreshAll();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[SL] settings apply failed: " + e);
            }
        }
    }

    internal static class SpotlightSettingsInstaller
    {
        private static bool _installed;

        public static bool Installed => _installed;

        public static void Install(GameSettings settings)
        {
            if (_installed || settings == null) return;

            try
            {
                SpotlightSettings category = new SpotlightSettings();

                // The game's own settings file path, used to restore this page's defaults/saved values.
                string path = null;
                var pathField = AccessTools.Field(typeof(GameSettings), "_filePath");
                if (pathField != null) path = pathField.GetValue(settings) as string;

                XElement root = null;
                try
                {
                    if (!string.IsNullOrEmpty(path) && File.Exists(path))
                        root = XDocument.Load(path).Root;
                }
                catch (Exception)
                {
                    root = null;
                }

                SettingsCategory.InitializeCategoryProperties(
                    new List<SettingsCategory> { category }, root);

                var list = new List<SettingsCategory>(settings.Categories);
                list.Add(category);

                var prop = AccessTools.Property(typeof(GameSettings), "Categories");
                if (prop != null) prop.SetValue(settings, list.AsReadOnly());

                _installed = true;
                Plugin.Log.LogInfo("[SL] native settings tab installed, categories=" + list.Count);
                Plugin.Log.LogInfo("[SL] settings page ready: name=" + category.CategoryName
                    + " state=" + category.State + " rows=" + (category.Settings != null ? category.Settings.Count : 0));
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[SL] native settings tab failed: " + e);
            }
        }
    }

    [HarmonyPatch(typeof(GameSettings), "Initialize")]
    internal static class PatchGameSettingsInit
    {
        private static void Postfix(GameSettings __instance)
        {
            SpotlightSettingsInstaller.Install(__instance);
        }
    }
}
