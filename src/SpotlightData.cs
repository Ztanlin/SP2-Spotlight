using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Xml.Linq;
using Assets.Scripts.Craft;
using Assets.Scripts.Craft.Parts;
using Assets.Scripts.Craft.Parts.Modifiers;
using Assets.Scripts.Craft.Performance;
using Assets.Scripts.Design.PartProperties.Attributes;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using UnityEngine;

namespace SP2Spotlight
{
    /// <summary>
    /// Per-part spotlight settings. Stored in the craft XML as
    /// &lt;SpotlightLamp range angle intensity color beam activationGroup input /&gt;.
    /// All designer-visible fields are private and carry [DesignerProperty*]
    /// attributes, so the stock part properties panel builds the widgets.
    /// </summary>
    public class SpotlightData : PartModifierData
    {
        [DesignerPropertySlider(5f, 500f, 100, Label = "Range (m)", Order = 0)]
        private float _range = 80f;

        [DesignerPropertySlider(5f, 120f, 46, Label = "Beam Angle (°)", Order = 1)]
        private float _angle = 35f;

        [DesignerPropertySlider(200f, 200000f, 100, Label = "Intensity (cd)", Order = 2)]
        private float _intensity = 20000f;

        [DesignerPropertyTextInput(Label = "Color (#RRGGBB)", Order = 3)]
        private string _color = "#FFFFFF";

        [DesignerPropertySlider(0f, 2f, 40, Label = "Falloff Compensation", Order = 7)]
    private float _falloffComp = 0.8f;

    [DesignerPropertySlider(0.05f, 1f, 19, Label = "Near Brightness", Order = 8)]
    private float _nearMul = 1f;

        [DesignerPropertyTextInput(Label = "Range Override (m, empty = use slider)", Order = 10)]
        private string _rangeOverride = "";

        [DesignerPropertyTextInput(Label = "Angle Override (°, empty = use slider)", Order = 11)]
        private string _angleOverride = "";

        [DesignerPropertyTextInput(Label = "Intensity Override (cd, empty = use slider)", Order = 12)]
        private string _intensityOverride = "";
    [DesignerPropertySlider(0.5f, 200f, 200, Label = "Ground Exposure Cap (lux)", Order = 9)]
    private float _luxCap = 4f;
    [DesignerPropertyToggleButton("On", "Off", Label = "Visible Beam", Order = 4)]
        private string _beam = "On";

        /// <summary>Mirrors the stock BeaconLight: "0" = All, "1".."8" = action groups.</summary>
        [DesignerPropertyDropdown("0", "1", "2", "3", "4", "5", "6", "7", "8", Label = "Activation Group", Order = 5, AllowFunkyInput = true)]
        private string _activationGroup = "0";

        /// <summary>Optional FunkyTrees expression; "None" means always on when the activation group is on.</summary>
        [DesignerPropertyTextInput(Label = "Input Expression (FunkyTree)", Order = 6)]
        private string _input = "None";

        private string _ovRangeCache;
        private string _ovAngleCache;
        private string _ovIntCache;

        /// <summary>
        /// Text overrides exist because the designer sliders stop at the stock ranges
        /// (500 m / 120 deg / 200000 cd). Typing here lets a part go past them without
        /// touching the craft XML by hand.
        /// </summary>
        private void ApplyOverrides()
        {
            bool dirty = false;
            if (_rangeOverride != _ovRangeCache) { _ovRangeCache = _rangeOverride; dirty = true; }
            if (_angleOverride != _ovAngleCache) { _ovAngleCache = _angleOverride; dirty = true; }
            if (_intensityOverride != _ovIntCache) { _ovIntCache = _intensityOverride; dirty = true; }
            if (!dirty) return;

            float v;
            if (float.TryParse(_rangeOverride, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v > 0f) _range = v;
            if (float.TryParse(_angleOverride, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v > 0f) _angle = v;
            if (float.TryParse(_intensityOverride, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v > 0f) _intensity = v;
            Clamp();
        }
        public SpotlightData(XElement element) : base(element)
        {
            // Id must be set manually: our data is injected in a postfix, the framework never
            // parsed <SpotlightLamp />, and without it base.StateElementName becomes ".State",
            // which throws XmlException on save and fails to match on load.
            Id = "SpotlightLamp";
            if (element == null) return;
            _range = ReadFloat(element, "range", 80f);
            _angle = ReadFloat(element, "angle", 35f);
            _intensity = ReadFloat(element, "intensity", 20000f); if (_intensity > 0f && _intensity < 100f) _intensity *= 1000f;
            _color = element.GetStringAttribute("color", "#FFFFFF");
            _beam = element.GetBoolAttribute("beam", true) ? "On" : "Off";
            _activationGroup = element.GetStringAttribute("activationGroup", "0");
            _input = element.GetStringAttribute("input", "None");
            Clamp();
        }

        public float Range { get { return _range; } set { _range = value; Clamp(); } }
        public float Angle { get { return _angle; } set { _angle = value; Clamp(); } }
        public float Intensity { get { return _intensity; } set { _intensity = value; Clamp(); } }
        public float FalloffComp { get { return _falloffComp; } set { _falloffComp = Mathf.Clamp(value, 0f, 2f); } }
        public float NearMul { get { return _nearMul; } set { _nearMul = Mathf.Clamp(value, 0.05f, 1f); } }
        public float LuxCap { get { return _luxCap; } set { _luxCap = Mathf.Clamp(value, 0.1f, 500f); } }
        public string ColorHex { get { return _color; } set { _color = value; Clamp(); } }
        public bool BeamOn { get { return _beam == "On"; } }
        public bool Beam { get { return BeamOn; } set { _beam = value ? "On" : "Off"; } }
        public string ActivationGroup { get { return string.IsNullOrEmpty(_activationGroup) ? "0" : _activationGroup; } }
        public string Input { get { return _input; } }

        public void Clamp()
        {
            _range = Mathf.Clamp(_range, 1f, 20000f);
            _angle = Mathf.Clamp(_angle, 1f, 179f);
            _intensity = Mathf.Clamp(_intensity, 0f, 5000000f);
            if (string.IsNullOrEmpty(_color)) _color = "#FFFFFF";
            if (string.IsNullOrEmpty(_beam)) _beam = "On";
            if (string.IsNullOrEmpty(_activationGroup)) _activationGroup = "0";
            if (string.IsNullOrEmpty(_input)) _input = "None";
        }

        private static float ReadFloat(XElement e, string name, float fallback)
        {
            string s = e.GetStringAttribute(name, null);
            float v;
            if (!string.IsNullOrEmpty(s) && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                return v;
            return fallback;
        }

        public override XElement GenerateStateXml()
        {
            XElement e;
            try
            {
                e = base.GenerateStateXml();
            }
            catch (Exception)
            {
                // Fallback: never let saving blow up even if Id is unset or the naming rule changed.
                e = new XElement("SpotlightLamp.State");
            }
            e.SetAttributeValue("range", _range.ToString("0.##", CultureInfo.InvariantCulture));
            e.SetAttributeValue("angle", _angle.ToString("0.##", CultureInfo.InvariantCulture));
            e.SetAttributeValue("intensity", _intensity.ToString("0.##", CultureInfo.InvariantCulture));
            e.SetAttributeValue("color", _color);
            e.SetAttributeValue("falloff", _falloffComp.ToString("0.###", CultureInfo.InvariantCulture));
            e.SetAttributeValue("nearMul", _nearMul.ToString("0.###", CultureInfo.InvariantCulture));
            e.SetAttributeValue("luxCap", _luxCap.ToString("0.##", CultureInfo.InvariantCulture));
            if (_beam != "On") e.SetAttributeValue("beam", "false");
            if (ActivationGroup != "0") e.SetAttributeValue("activationGroup", ActivationGroup);
            if (!string.IsNullOrEmpty(_input) && _input != "None") e.SetAttributeValue("input", _input);
            return e;
        }

        public override void RestoreFromState(XElement stateElement, int craftXmlVersion)
        {
            base.RestoreFromState(stateElement, craftXmlVersion);
            if (stateElement == null) return;
            _range = ReadFloat(stateElement, "range", _range);
            _angle = ReadFloat(stateElement, "angle", _angle);
            _intensity = ReadFloat(stateElement, "intensity", _intensity); if (_intensity > 0f && _intensity < 100f) _intensity *= 1000f;
            _color = stateElement.GetStringAttribute("color", _color);
            _falloffComp = Mathf.Clamp(ReadFloat(stateElement, "falloff", _falloffComp), 0f, 2f);
            _nearMul = Mathf.Clamp(ReadFloat(stateElement, "nearMul", _nearMul), 0.05f, 1f);
            _luxCap = Mathf.Clamp(ReadFloat(stateElement, "luxCap", _luxCap), 0.1f, 200f);
            _beam = stateElement.GetBoolAttribute("beam", BeamOn) ? "On" : "Off";
            _activationGroup = stateElement.GetStringAttribute("activationGroup", _activationGroup);
            _input = stateElement.GetStringAttribute("input", _input);
            Clamp();
        }

        public override PartModifierScript Initialize(GameObject parentGameObject, PartData.PartCreationInfo partCreationInfo, AircraftScript aircraftScript)
        {
            try
            {
                if (parentGameObject == null) return null;
                SpotlightBehaviour.Create(parentGameObject, this, aircraftScript);
                SpotlightScript script = parentGameObject.AddComponent<SpotlightScript>();
                script.Data = this;
                return script;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[SL] create spotlight failed: " + ex);
                return null;
            }
        }

        public Color GetColor()
        {
            Color c;
            return ColorUtility.TryParseHtmlString(_color, out c) ? c : Color.white;
        }

        // Stock-style labels in the designer panel.
        public override string GetGenericDesignerPropertyDropdownValueLabel(string propertyName, string value)
        {
            if (propertyName == "_activationGroup" && value == "0") return "All";
            return base.GetGenericDesignerPropertyDropdownValueLabel(propertyName, value);
        }

        public override string GetGenericDesignerPropertySliderValueLabel(string propertyName, float sliderValue)
        {
            if (propertyName == "_range") return sliderValue.ToString("0", CultureInfo.InvariantCulture) + " m";
            if (propertyName == "_angle") return sliderValue.ToString("0.#", CultureInfo.InvariantCulture) + "°";
            if (propertyName == "_intensity") return sliderValue.ToString("0.#", CultureInfo.InvariantCulture);
            return base.GetGenericDesignerPropertySliderValueLabel(propertyName, sliderValue);
        }

        public override PerformanceCostVector GetPerformanceCost(PerformanceCostContext context)
        {
            return context.Input(ActivationGroup, isActivator: true, ExpressionRate.PerFrame)
                 + context.Input(Input, isActivator: false, ExpressionRate.PerFrame);
        }
    }

    /// <summary>
    /// Drives the light from the stock activation group / FunkyTrees input, the same way
    /// BeaconLightScript does. Created by SpotlightData.Initialize.
    /// </summary>
    public class SpotlightScript : PartModifierScript
    {
        public SpotlightData Data;

        private Func<bool> _activationGroupGetter;
        private Func<bool> _inputGetter;
        private SpotlightBehaviour _behaviour;
        private bool _lastOn = true;

        public override void BuildPreStartInitializationPlan(PreStartInitializationPlan plan)
        {
            base.BuildPreStartInitializationPlan(plan);
            plan.Register(this, OnPreStart);
        }

        private UniTask OnPreStart(AircraftScript craftScript, CraftLoadContext loadContext, bool async)
        {
            try
            {
                if (loadContext == CraftLoadContext.Flight && Data != null)
                {
                    _activationGroupGetter = Controls.GetActivatorGetter(Data.ActivationGroup, PartScript, valueIfZero: true);
                    if (!string.IsNullOrEmpty(Data.Input) && Data.Input != "None")
                        _inputGetter = PartScript.Aircraft.Controls.GetBoolGetter(Data.Input, PartScript);
                    else
                        _inputGetter = null;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("[SL] activation setup failed: " + ex.Message);
            }
            return UniTask.CompletedTask;
        }

        protected override void RegisterUpdateMethods(in PartModifierUpdateRegistrar registrar)
        {
            registrar.RegisterLateUpdate(OnLateUpdate, CraftUpdateFlags.FlightDefault);
        }

        private void OnLateUpdate(in CraftUpdateFrameData frame)
        {
            bool on = true;
            if (_activationGroupGetter != null)
            {
                try { on = _activationGroupGetter(); }
                catch { on = true; }
            }
            if (on && _inputGetter != null)
            {
                try { on = _inputGetter(); }
                catch { on = false; }
            }
            if (on == _lastOn) return;
            _lastOn = on;

            if (_behaviour == null) _behaviour = GetComponent<SpotlightBehaviour>();
            if (_behaviour != null) _behaviour.SetActivation(on);
        }
    }

    /// <summary>Runtime component: builds the spot light and the visible beam cone.</summary>
    public class SpotlightBehaviour : MonoBehaviour
    {
        public static readonly List<SpotlightBehaviour> All = new List<SpotlightBehaviour>();

        private static int _activeLights;

        public SpotlightData Data;
        public Light Lamp;
        public bool LightOn = true;
        public bool ActivationOn = true;

        private GameObject _beamGo;
        private MeshRenderer _beamRenderer;
        private Mesh _beamMesh;
        private Material _beamMaterial;
        private bool _beamAdditive;
        private AircraftScript _craft;
        // The stock beacon lamp toggles two child objects (LitMesh/UnlitMesh) to switch the
        // lens on/off; after removing BeaconLight we drive this ourselves so the lens glows
        // with the intensity.
        private GameObject _litMesh;
        private GameObject _unlitMesh;
        private Material _litMaterial;
        private float _appliedRange = -1f;
        private float _appliedAngle = -1f;

        public static SpotlightBehaviour Create(GameObject partGo, SpotlightData data, AircraftScript craft)
        {
            SpotlightBehaviour b = partGo.GetComponent<SpotlightBehaviour>();
            if (b == null) b = partGo.AddComponent<SpotlightBehaviour>();
            b.Data = data;
            b._craft = craft;
            b.Build();
            return b;
        }

        public void SetActivation(bool on)
        {
            ActivationOn = on;
            Apply();
        }

        private void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        // The stock part-properties panel writes private fields on the data object directly
        // and never notifies us; compare every frame and re-apply when a value changed
        // (works in both the designer and flight).
        private float _lastRange = -1f;
        private float _lastAngle = -1f;
        private float _lastIntensity = -1f;
        private float _lastFalloff = -1f;
        private float _lastNearMul = -1f;
        private float _lastLightTick = -1f;
        private float _lastProbeLog = -1f;
        private int _craftLayer = -1;
        private float _appliedBeamOpacity = -1f;

        private string _lastColor = null;
        private bool _lastBeam;

        public static int RaycastCount;
        public static double FrameMsTotal;
        private Transform _customModel;
        private Material _lensMaterial;
        private static bool UseCustomModel
        {
            get { return Plugin.UseCustomLampModel == null || Plugin.UseCustomLampModel.Value; }
        }
        public static int FrameSamples;
        public static int LampCount;
        public static double ProbeMsTotal;
        public static int ProbeSamples;
        public static double TickMsTotal;
        public static int TickSamples;
        public static double ApplyMsTotal;
        public static int ApplySamples;

        private void Update()
        {
            if (Data == null) return;
            float __t0 = Time.realtimeSinceStartup;

            // Camera-relative intensity must keep tracking every frame (the falloff and
            // lux compensation depend on where the viewer is), but ray-probing is not free,
            // so only refresh it a few times per second.
            TickSamples++;
            if (Lamp != null && Lamp.enabled && Time.unscaledTime - _lastLightTick > 0.05f)
            {
                _lastLightTick = Time.unscaledTime;
                Lamp.intensity = ComputeIntensity();
            }
            // Fade the beam opacity by camera distance each frame: almost transparent when the
            // camera is right on it (first-person is not blocked), full strength past ~25 m
            // (visible in third-person).
            UpdateBeamOpacity();
            TickMsTotal += (Time.realtimeSinceStartup - __t0) * 1000.0;
            float __a0 = Time.realtimeSinceStartup;
            if (Mathf.Approximately(_lastRange, Data.Range)
                    && Mathf.Approximately(_lastAngle, Data.Angle)
                    && Mathf.Approximately(_lastIntensity, Data.Intensity)
                    && Mathf.Approximately(_lastFalloff, Data.FalloffComp)
                    && Mathf.Approximately(_lastNearMul, Data.NearMul)
                && _lastColor == Data.ColorHex
                && _lastBeam == Data.BeamOn)
            {
                FrameMsTotal += (Time.realtimeSinceStartup - __t0) * 1000.0;
                FrameSamples++;
                return;
            }

            _lastRange = Data.Range;
            _lastAngle = Data.Angle;
            _lastIntensity = Data.Intensity;
            _lastFalloff = Data.FalloffComp;
            _lastNearMul = Data.NearMul;
            _lastColor = Data.ColorHex;
            _lastBeam = Data.BeamOn;
            Plugin.Log.LogInfo("[SL] apply r=" + Data.Range.ToString("0.#") + " a=" + Data.Angle.ToString("0.#")
                + " i=" + Data.Intensity.ToString("0") + " lamp=" + (Lamp == null ? "null" : (Lamp.enabled ? "on/" + Lamp.intensity.ToString("0") : "off")));
            ResolveGlowMeshes();
            EnsureBeam();
            Apply();
            ApplyMsTotal += (Time.realtimeSinceStartup - __a0) * 1000.0;
            ApplySamples++;
            FrameMsTotal += (Time.realtimeSinceStartup - __t0) * 1000.0;
            FrameSamples++;
        }


        private static Type _designerType;
        private static PropertyInfo _designerInstProp;
        private static PropertyInfo _designerSelProp;
        private static bool _designerProbed;
        private static object _designerInstance;
        private static float _designerNextAt;

        private static void ProbeDesigner()
        {
            if (_designerProbed && Time.unscaledTime < _designerNextAt) return;
            _designerNextAt = Time.unscaledTime + 0.5f;
            _designerProbed = true;
            try
            {
                if (_designerType == null)
                {
                    _designerType = AccessTools.TypeByName("Assets.Scripts.Design.Designer");
                    if (_designerType != null)
                    {
                        _designerInstProp = _designerType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                        _designerSelProp = _designerType.GetProperty("SelectedPart");
                    }
                }
                _designerInstance = _designerInstProp != null ? _designerInstProp.GetValue(null) : null;
            }
            catch { _designerInstance = null; }
        }

        private static bool InDesignerMode()
        {
            ProbeDesigner();
            return _designerInstance != null;
        }

        private bool SelectedInDesigner()
        {
            if (Data == null || Data.Part == null) return false;
            ProbeDesigner();
            if (_designerInstance == null || _designerSelProp == null) return false;
            try
            {
                object sel = _designerSelProp.GetValue(_designerInstance);
                PartScript ps = Data.Part.PartScript;
                return sel != null && ps != null && ReferenceEquals(sel, ps);
            }
            catch { return false; }
        }
        private void ResolveGlowMeshes()
        {
            if (_litMesh != null) return;
            Transform t = transform;
            _litMesh = FindChild(t, "LitMesh");
            _unlitMesh = FindChild(t, "UnlitMesh");
            if (_litMesh != null)
            {
                MeshRenderer r = _litMesh.GetComponent<MeshRenderer>();
                if (r != null && r.sharedMaterial != null)
                {
                    _litMaterial = new Material(r.sharedMaterial) { name = "SpotlightLitMat" };
                    r.sharedMaterial = _litMaterial;
                }
                if (UseCustomModel) r.enabled = false;
            }
            if (_unlitMesh != null && UseCustomModel)
            {
                MeshRenderer ur = _unlitMesh.GetComponent<MeshRenderer>();
                if (ur != null) ur.enabled = false;
            }
        }

        private static GameObject FindChild(Transform root, string name)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform c = root.GetChild(i);
                if (c.name == name) return c.gameObject;
                GameObject deep = FindChild(c, name);
                if (deep != null) return deep;
            }
            return null;
        }

        private void SyncGlow(bool on, Color c)
        {
            if (UseCustomModel)
            {
                if (_lensMaterial != null)
                {
                    float kl = Mathf.Clamp(Data.Intensity / 5000f, 0.15f, 1.2f);
                    Color le = new Color(c.r * kl, c.g * kl, c.b * kl, 1f);
                    if (_lensMaterial.HasProperty("_BaseColor")) _lensMaterial.SetColor("_BaseColor", le);
                    if (_lensMaterial.HasProperty("_Color")) _lensMaterial.SetColor("_Color", le);
                }
                return;
            }
            if (_litMesh != null && _litMesh.activeSelf != on) _litMesh.SetActive(on);
            if (_unlitMesh != null && _unlitMesh.activeSelf == on) _unlitMesh.SetActive(!on);
            if (_litMaterial == null) return;
            float k = Mathf.Clamp(Data.Intensity / 5000f, 0.15f, 1.2f);
            Color e = new Color(c.r * k, c.g * k, c.b * k, 1f);
            if (_litMaterial.HasProperty("_Emission")) _litMaterial.SetColor("_Emission", e);
            if (_litMaterial.HasProperty("_MainColor")) _litMaterial.SetColor("_MainColor", c);
            if (_litMaterial.HasProperty("_EmissionColor")) _litMaterial.SetColor("_EmissionColor", e);
        }
        private void EnsureBeam()
        {
            if (Data == null || Lamp == null) return;
            if (!Data.BeamOn || (Plugin.BeamCone != null && !Plugin.BeamCone.Value)) return;
            if (_beamGo != null) return;

            _beamGo = new GameObject("SpotlightBeam");
            _beamGo.transform.SetParent(Lamp.transform, false);
            _beamMesh = new Mesh { name = "SpotlightBeamMesh" };
            _beamMesh.MarkDynamic();
            _beamGo.AddComponent<MeshFilter>().sharedMesh = _beamMesh;
            _beamRenderer = _beamGo.AddComponent<MeshRenderer>();
            _beamRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _beamRenderer.receiveShadows = false;
            _beamMaterial = CreateBeamMaterial();
            if (_beamMaterial != null) _beamRenderer.sharedMaterial = _beamMaterial;
            else _beamGo.SetActive(false);
        }

        private void OnDisable()
        {
            All.Remove(this);
            if (Lamp != null && Lamp.enabled)
            {
                Lamp.enabled = false;
                _activeLights = Mathf.Max(0, _activeLights - 1);
            }
        }

        private void Build()
        {
            if (Lamp == null)
            {
                Transform t = transform;
                GameObject lampGo = new GameObject("SpotlightLamp");
                lampGo.transform.SetParent(t, false);
                // Point the light along the part's local forward (+Z).
                lampGo.transform.localPosition = Vector3.zero;
                lampGo.transform.localRotation = Quaternion.identity;

                Lamp = lampGo.AddComponent<Light>();
                Lamp.type = LightType.Spot;
                Lamp.shadows = Plugin.CastShadows != null && Plugin.CastShadows.Value ? LightShadows.Soft : LightShadows.None;
                Lamp.renderMode = LightRenderMode.ForcePixel;

                if (UseCustomModel)
                    _customModel = SpotlightLampMesh.Attach(lampGo.transform, Data.GetColor(), out _lensMaterial);

            // The lamp sits inside/against the fuselage, so its own 1/d^2 would blow the
            // aircraft out to pure white. The stock lamp mesh lives on the same layer as the
            // craft; excluding that layer keeps the beam on the world and off the plane.
            try
            {
                int craftLayer = lampGo.transform.root.gameObject.layer;
                _craftLayer = craftLayer;
                string layerName = LayerMask.LayerToName(craftLayer);
                Plugin.Log.LogInfo("[SL] lamp root=" + lampGo.transform.root.name + " layer=" + craftLayer + " (" + (layerName ?? "<none>") + ")");
                // Parts do not always share the root's layer, so collect every layer used by
                // the craft's renderers and exclude all of them; otherwise the beam lights the
                // aircraft it is mounted on and the plane turns pure white.
                int exclude = 0;
                Renderer[] renderers = lampGo.transform.root.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    int l = renderers[i].gameObject.layer;
                    string n = LayerMask.LayerToName(l);
                    if (l != 0 && (string.IsNullOrEmpty(n) || n.IndexOf("Aircraft", StringComparison.OrdinalIgnoreCase) >= 0
                        || n.IndexOf("Part", StringComparison.OrdinalIgnoreCase) >= 0
                        || n.IndexOf("Craft", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        exclude |= 1 << l;
                        Plugin.Log.LogInfo("[SL] culling exclude layer=" + l + " (" + n + ") from " + renderers[i].gameObject.name);
                    }
                }
                if (exclude != 0) Lamp.cullingMask = ~exclude;
            }
            catch (Exception) { }
                Lamp.enabled = false;
            }

            ResolveGlowMeshes();
            EnsureBeam();

            Apply();
        }

        /// <summary>
        /// Effective candela, derived from where the beam actually lands, not from the camera.
        /// Illuminance at the hit point is `intensity / d^2`, so solving for a target lux
        /// gives a spot that looks equally bright near and far and never blows a surface out
        /// when the beam lands two metres in front of the lamp. Third-person camera distance
        /// has no effect at all.
        /// </summary>
        private float ComputeIntensity()
        {
            float __p0 = Time.realtimeSinceStartup;
            float d;
            if (!TryProbeHitDistance(out d))
                d = Mathf.Min(Data.Range * 0.6f, 50f); // sky fallback: keep it conservative
            ProbeMsTotal += (Time.realtimeSinceStartup - __p0) * 1000.0;
            ProbeSamples++;

            // "Intensity" is the master multiplier (20000 cd = 1x); LuxCap is the illuminance we
            // aim for at the hit point. FalloffComp bends the exponent around the physical 2.
            float scale = Mathf.Clamp(Data.Intensity / 20000f, 0.01f, 250f);
            float exponent = Mathf.Clamp(1f + Data.FalloffComp, 1f, 3f);
            float intensity = Data.LuxCap * Mathf.Pow(d, exponent) * scale;

            if (Plugin.Diagnostics != null && Plugin.Diagnostics.Value && Time.unscaledTime - _lastProbeLog > 2f)
            {
                _lastProbeLog = Time.unscaledTime;
                Plugin.Log.LogInfo("[SL] probe d=" + d.ToString("0.0") + "m exp=" + exponent.ToString("0.00")
                    + " lux=" + Data.LuxCap.ToString("0.0") + " -> " + intensity.ToString("0"));
            }

            if (Data.NearMul < 0.999f)
            {
                float near = Mathf.Clamp01((d - 10f) / 40f);
                intensity *= Mathf.Lerp(Data.NearMul, 1f, near);
            }

            return Mathf.Clamp(intensity, 0.5f, 50000000f);
        }

        private bool TryProbeHitDistance(out float hitDist)
        {
            hitDist = 0f;
            int mask = ~0;
            if (_craftLayer >= 0) mask &= ~(1 << _craftLayer);
            // Start just outside the lamp mesh; the previous version also threw away hits
            // closer than 0.5 m, which made a beam aimed at the ground right below the
            // aircraft fall through to the "sky" fallback and explode the whole scene white.
            // Use the lamp transform, not the behaviour transform: the spot actually shines
            // along the Light's forward axis, and the two can differ by the part's rotation.
            Transform src = Lamp != null ? Lamp.transform : transform;
            Vector3 origin = src.position + src.forward * 0.2f;
            RaycastHit hit;
            if (!Physics.Raycast(origin, src.forward, out hit, Mathf.Max(Data.Range, 1f), mask, QueryTriggerInteraction.Ignore))
                return false;
            hitDist = Mathf.Max(hit.distance, 1.5f);
            RaycastCount++;
            return true;
        }

        public void Apply()
        {
            if (Data == null || Lamp == null) return;
            Data.Clamp();

            Color c = Data.GetColor();
            int maxLights = Mathf.Max(1, Plugin.MaxLights == null ? 8 : Plugin.MaxLights.Value);
            bool allow = Plugin.ModActive && (Lamp.enabled || _activeLights < maxLights);
            bool want = allow && LightOn && ActivationOn && Data.Intensity > 0.01f;
            LampCount = All.Count;
            bool designMode = InDesignerMode();
            bool designSelected = designMode && SelectedInDesigner();

            Lamp.range = Data.Range * 3f;
            Lamp.spotAngle = Data.Angle;

            Lamp.intensity = ComputeIntensity();
            Lamp.color = c;
            Lamp.shadows = Plugin.CastShadows != null && Plugin.CastShadows.Value ? LightShadows.Soft : LightShadows.None;

            if (want && !Lamp.enabled) { Lamp.enabled = true; _activeLights++; }
            else if (!want && Lamp.enabled) { Lamp.enabled = false; _activeLights = Mathf.Max(0, _activeLights - 1); }

            SyncGlow(want, c);
            // The beam is shown in the designer only while this part is selected (more visible
            // there); in flight it stays on whenever the light is on. Its opacity is faded by
            // UpdateBeamOpacity based on camera distance, so third-person can see it and
            // first-person is not blocked.
            bool beamOn = want && Data.BeamOn && (Plugin.BeamCone == null || Plugin.BeamCone.Value) && _beamRenderer != null
                          && (designMode ? designSelected : true);
            if (_beamGo != null) _beamGo.SetActive(beamOn);

            if (beamOn && (Mathf.Abs(_appliedRange - Data.Range) > 0.5f || Mathf.Abs(_appliedAngle - Data.Angle) > 0.5f))
            {
                _appliedRange = Data.Range;
                _appliedAngle = Data.Angle;
                RebuildBeam(c, beamOn);
            }
            else if (beamOn && _beamMaterial != null)
            {
                float a = Plugin.BeamOpacity == null ? 0.09f : Plugin.BeamOpacity.Value;
                Color mc = _beamAdditive ? Color.white : new Color(c.r, c.g, c.b, a);
                _beamMaterial.color = mc;
            }
        }

        /// <summary>
        /// Fade the beam opacity by camera distance each frame: almost transparent when the camera
        /// is right on it, full strength past 20 m. Only the material tint/colour is changed; the
        /// mesh is not rebuilt.
        /// </summary>
        private void UpdateBeamOpacity()
        {
            if (_beamGo == null || !_beamGo.activeSelf || _beamMaterial == null || Lamp == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            float camDist = Vector3.Distance(cam.transform.position, Lamp.transform.position);
            float fade = Mathf.Clamp01((camDist - 2f) / 20f); // 0 within 2 m, 1 past 22 m
            float baseA = Plugin.BeamOpacity == null ? 0.09f : Plugin.BeamOpacity.Value;
            float a = baseA * fade;
            if (_beamAdditive)
            {
                // Additive shader: brightness = vertex colour × _TintColor; use _TintColor for the overall fade.
                float g = Mathf.Clamp01(a * 0.7f);
                if (_beamMaterial.HasProperty("_TintColor")) _beamMaterial.SetColor("_TintColor", new Color(g, g, g, 1f));
                _beamMaterial.color = new Color(g, g, g, 1f);
            }
            else
            {
                Color c = Data != null ? Data.GetColor() : Color.white;
                _beamMaterial.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(a));
            }
        }

        private void RebuildBeam(Color color, bool on)
        {
            if (_beamMesh == null) return;
            int seg = 28;
            float half = Data.Angle * 0.5f * Mathf.Deg2Rad;
            float radius = Mathf.Tan(half) * Data.Range;
            float end = Data.Range;

            Vector3[] verts = new Vector3[seg + 2];
            Color[] cols = new Color[seg + 2];
            Vector2[] uvs = new Vector2[seg + 2];
            int[] tris = new int[seg * 6];

            float opacity = Plugin.BeamOpacity == null ? 0.09f : Plugin.BeamOpacity.Value;
            verts[0] = Vector3.zero;
            if (_beamAdditive)
            {
                float g = Mathf.Clamp01(opacity * 0.7f);
                cols[0] = new Color(color.r * g, color.g * g, color.b * g, 0f);
            }
            else
            {
                cols[0] = new Color(color.r, color.g, color.b, Mathf.Clamp01(opacity * 1.35f));
            }
            uvs[0] = new Vector2(0.5f, 0f);

            for (int i = 0; i <= seg; i++)
            {
                float a = (i % seg) / (float)seg * Mathf.PI * 2f;
                verts[i + 1] = new Vector3(Mathf.Sin(a) * radius, Mathf.Cos(a) * radius, end);
                cols[i + 1] = _beamAdditive ? new Color(0f, 0f, 0f, 1f) : new Color(color.r, color.g, color.b, 0f);
                uvs[i + 1] = new Vector2(i / (float)seg, 1f);
            }
            int t = 0;
            for (int i = 0; i < seg; i++)
            {
                tris[t++] = 0; tris[t++] = i + 1; tris[t++] = i + 2;
            }

            _beamMesh.Clear();
            _beamMesh.vertices = verts;
            _beamMesh.colors = cols;
            _beamMesh.uv = uvs;
            _beamMesh.triangles = tris;
            _beamMesh.RecalculateBounds();

            if (_beamMaterial != null)
            {
                Color mc = _beamAdditive ? Color.white : new Color(color.r, color.g, color.b, opacity);
                _beamMaterial.color = mc;
                _beamRenderer.sharedMaterial = _beamMaterial;
            }
        }

        private Material CreateBeamMaterial()
        {
            string[] candidates = new string[]
            {
                "Legacy Shaders/Particles/Additive",
                "Particles/Standard Unlit",
                "Sprites/Default",
                "Universal Render Pipeline/Unlit",
                "Unlit/Color"
            };
            foreach (string name in candidates)
            {
                Shader sh = Shader.Find(name);
                if (sh == null) continue;
                Material m = new Material(sh) { name = "SpotlightBeamMat" };
                if (name == "Universal Render Pipeline/Unlit")
                {
                    m.SetFloat("_Surface", 1f);
                    m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                    m.SetFloat("_ZWrite", 0f);
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.renderQueue = 3000;
                }
                else if (name == "Particles/Standard Unlit")
                {
                    m.SetFloat("_Mode", 1f);
                    m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                    m.SetFloat("_ZWrite", 0f);
                    m.EnableKeyword("_ALPHABLEND_ON");
                    m.renderQueue = 3000;
                }
                m.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Back);
                _beamAdditive = name.IndexOf("Additive", StringComparison.OrdinalIgnoreCase) >= 0 || name == "Particles/Standard Unlit";
                Plugin.Diag("[SL] beam shader = " + name);
                return m;
            }
            Plugin.Log.LogWarning("[SL] no usable shader for beam cone; light only");
            return null;
        }

        public static void RefreshAll()
        {
            for (int i = 0; i < All.Count; i++)
            {
                SpotlightBehaviour b = All[i];
                if (b == null) continue;
                b.Refresh();
            }
        }

        public void Refresh()
        {
            if (Data == null) return;
            Data.Clamp();
            ResolveGlowMeshes();
            EnsureBeam();
            Apply();
        }

        public static void SetAll(bool on)
        {
            for (int i = 0; i < All.Count; i++)
            {
                SpotlightBehaviour b = All[i];
                if (b == null) continue;
                b.LightOn = on;
                b.Apply();
            }
        }

        private void OnDestroy()
        {
            All.Remove(this);
            if (_beamMesh != null) Destroy(_beamMesh);
            if (_beamMaterial != null) Destroy(_beamMaterial);
        }
    }
}
