using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SP2Spotlight
{
    [BepInPlugin(Guid, "SP2 Spotlight", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "local.sp2.spotlight";
        public const string Version = "1.0.0";

        public static ManualLogSource Log;
        public static Plugin Instance;

        public static ConfigEntry<bool> Enabled;
        public static ConfigEntry<float> DefaultRange;
        public static ConfigEntry<float> DefaultAngle;
        public static ConfigEntry<float> DefaultIntensity;
        public static ConfigEntry<string> DefaultColor;
        public static ConfigEntry<bool> BeamCone;
        public static ConfigEntry<float> BeamOpacity;
        public static ConfigEntry<bool> CastShadows;
        public static ConfigEntry<bool> UseCustomLampModel;
        public static ConfigEntry<int> MaxLights;
        public static ConfigEntry<string> KeyToggle;
        public static ConfigEntry<bool> Diagnostics;

        public static bool ModActive => Enabled == null || Enabled.Value;
        public static bool DiagOn => Diagnostics != null && Diagnostics.Value;

        private Harmony _harmony;

        public static ConfigDescription Cd(string description, string label)
        {
            return new ConfigDescription(description, null, new object[] { "gravy:label=" + label });
        }

        private void Awake()
        {
            Instance = this;
            Log = Logger;

            Enabled = Config.Bind("1 General", "Enabled", true,
                Cd("Master switch. When off, the spotlight parts stop emitting light (the parts themselves can still be placed).", "Enable spotlight"));
            Diagnostics = Config.Bind("1 General", "Diagnostics", true,
                Cd("Print [SL] lines to the log, for debugging.", "Diagnostics"));
            KeyToggle = Config.Bind("1 General", "KeyToggle", "L",
                Cd("One-key toggle for all spotlights in flight (a UnityEngine.KeyCode name such as L, F, PageUp).", "Toggle key"));

            DefaultRange = Config.Bind("2 Spotlight", "DefaultRange", 80f,
                new ConfigDescription("Default beam range (metres) for a newly placed spotlight.",
                    new AcceptableValueRange<float>(10f, 500f), new object[] { "gravy:label=Default range (m)" }));
            DefaultAngle = Config.Bind("2 Spotlight", "DefaultAngle", 35f,
                new ConfigDescription("Default beam cone angle (degrees) for a newly placed spotlight.",
                    new AcceptableValueRange<float>(5f, 120f), new object[] { "gravy:label=Default angle (°)" }));
            DefaultIntensity = Config.Bind("2 Spotlight", "DefaultIntensity", 20000f,
                new ConfigDescription("Default brightness for a newly placed spotlight.",
                    new AcceptableValueRange<float>(0f, 50f), new object[] { "gravy:label=Default intensity" }));
            DefaultColor = Config.Bind("2 Spotlight", "DefaultColor", "#FFFFFF",
                Cd("Default colour for a newly placed spotlight, #RRGGBB or #RRGGBBAA.", "Default colour"));
            BeamCone = Config.Bind("2 Spotlight", "BeamCone", true,
                Cd("On = draw the visible beam cone; off = lighting only, no visible beam.", "Visible beam"));
            BeamOpacity = Config.Bind("2 Spotlight", "BeamOpacity", 0.09f,
                new ConfigDescription("Opacity of the visible beam cone.",
                    new AcceptableValueRange<float>(0.02f, 0.9f), new object[] { "gravy:label=Beam opacity" }));
            CastShadows = Config.Bind("2 Spotlight", "CastShadows", false,
                Cd("On = the spotlight casts shadows (expensive, not recommended).", "Cast shadows"));
            MaxLights = Config.Bind("2 Spotlight", "MaxLights", 8,
                new ConfigDescription("Maximum number of spotlights active at once; beyond that, no real-time light is created (to protect performance).",
                    new AcceptableValueRange<int>(1, 32), new object[] { "gravy:label=Max spotlights" }));
            UseCustomLampModel = Config.Bind("2 Spotlight", "UseCustomLampModel", false,
                Cd("On = use the mod's own lamp mesh (no prefab dependency); off = keep the stock beacon/formation lamp body.", "Custom lamp model"));

            _harmony = new Harmony(Guid);
            try
            {
                _harmony.PatchAll(typeof(PatchPartTypeListLoad));
                _harmony.PatchAll(typeof(PatchCreateModifiers));
                _harmony.PatchAll(typeof(PatchDesignerPartListLoad));
                _harmony.PatchAll(typeof(PatchGameSettingsInit));
                Diag("[SL] harmony patches applied");
            }
            catch (Exception ex)
            {
                Log.LogError("[SL] harmony patch failed: " + ex);
            }

            gameObject.AddComponent<SpotlightHost>();
            Log.LogInfo("[SL] SP2 Spotlight " + Version + " loaded");
        }

        public static void Diag(string msg)
        {
            if (DiagOn && Log != null) Log.LogInfo(msg);
        }

        public static ConfigEntry<T> Bind<T>(string section, string key, T value, ConfigDescription desc)
        {
            return Instance.Config.Bind(section, key, value, desc);
        }
    }

    /// <summary>Turns all spot lights on/off with one key, and keeps the runtime list alive.</summary>
    public class SpotlightHost : MonoBehaviour
    {
        private float _nextKeyPoll;
        private float _perfAt;
        private int _framesSincePerf;

        private void Update()
        {
            _framesSincePerf++;
            if (Time.unscaledTime - _perfAt > 5f)
            {
                float fps = _framesSincePerf / Mathf.Max(0.0001f, Time.unscaledTime - _perfAt);
                _framesSincePerf = 0;
                _perfAt = Time.unscaledTime;
                if (Plugin.Diagnostics != null && Plugin.Diagnostics.Value)
                    Plugin.Log.LogInfo("[SL] perf fps=" + fps.ToString("0")
                        + " lamps=" + SpotlightBehaviour.LampCount
                        + " update=" + (SpotlightBehaviour.FrameSamples > 0
                            ? (SpotlightBehaviour.FrameMsTotal / SpotlightBehaviour.FrameSamples).ToString("0.000")
                            : "0") + "ms/frame"
                        + " raycasts=" + SpotlightBehaviour.RaycastCount
                        + " probe=" + (SpotlightBehaviour.ProbeSamples > 0 ? (SpotlightBehaviour.ProbeMsTotal / SpotlightBehaviour.ProbeSamples).ToString("0.000") : "0") + "ms"
                        + " tick=" + (SpotlightBehaviour.TickSamples > 0 ? (SpotlightBehaviour.TickMsTotal / SpotlightBehaviour.TickSamples).ToString("0.000") : "0") + "ms"
                        + " apply=" + (SpotlightBehaviour.ApplySamples > 0 ? (SpotlightBehaviour.ApplyMsTotal / SpotlightBehaviour.ApplySamples).ToString("0.000") : "0") + "ms/" + SpotlightBehaviour.ApplySamples
                        + " scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
                SpotlightBehaviour.RaycastCount = 0;
                SpotlightBehaviour.FrameMsTotal = 0;
                SpotlightBehaviour.FrameSamples = 0; SpotlightBehaviour.ProbeMsTotal = 0; SpotlightBehaviour.ProbeSamples = 0; SpotlightBehaviour.TickMsTotal = 0; SpotlightBehaviour.TickSamples = 0; SpotlightBehaviour.ApplyMsTotal = 0; SpotlightBehaviour.ApplySamples = 0;
            }

            if (Time.unscaledTime < _nextKeyPoll) return;
            _nextKeyPoll = Time.unscaledTime + 0.15f;
            if (Plugin.KeyToggle == null || string.IsNullOrEmpty(Plugin.KeyToggle.Value)) return;
            KeyCode key;
            if (!Enum.TryParse(Plugin.KeyToggle.Value.Trim(), true, out key)) return;
            if (!Input.GetKeyDown(key)) return;
            bool anyOn = SpotlightBehaviour.All.Any(b => b != null && b.LightOn);
            SpotlightBehaviour.SetAll(!anyOn);
            Plugin.Diag("[SL] toggled all spotlights -> " + (!anyOn));
        }
    }
}
