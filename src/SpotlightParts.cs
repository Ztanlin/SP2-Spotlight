using System;
using System.Collections.Generic;
using System.Xml.Linq;
using Assets.Scripts.Craft;
using Assets.Scripts.Craft.Parts;
using Assets.Scripts.Craft.Parts.Modifiers;
using Assets.Scripts.Design;
using HarmonyLib;
using UnityEngine;

namespace SP2Spotlight
{
    /// <summary>Registers the two spotlight part types and their designer entries.</summary>
    public static class SpotlightParts
    {
        public const string BeaconId = "SpotLight-Beacon";
        public const string FormationId = "SpotLight-Formation";

        private static readonly HashSet<string> OurIds = new HashSet<string> { BeaconId, FormationId };
        private static bool _registered;

        public static bool IsOurs(string partTypeId)
        {
            return !string.IsNullOrEmpty(partTypeId) && OurIds.Contains(partTypeId);
        }

        private const string BeaconXml = @"<PartType id=""SpotLight-Beacon"" name=""Spotlight (Beacon)"" prefabId=""LightCap"" mass=""5.0"" sharesRigidBody=""true"" ignoreSharesRigidBody=""true"" damageDisconnect=""false"" defaultMaterials=""14,0"" combineMeshes=""true"" performanceCost=""4.3"" cullScale=""10"">
  <Modifiers>
    <SpotlightLamp />
  </Modifiers>
  <AttachPoints>
    <AttachPoint position=""0,0.0,0"" normal=""0,-1,0"" seekType=""Normal,Wing"" allowRotation=""true"" adaptiveIgnore=""true"" ignoreGrid=""true"" />
    <AttachPoint position=""0,0.0,0"" normal=""0,-1,0"" seekType=""None"" receiveType=""None"" allowRotation=""true"" />
  </AttachPoints>
</PartType>";

        private const string FormationXml = @"<PartType id=""SpotLight-Formation"" name=""Spotlight (Formation)"" prefabId=""LightFormation"" mass=""5.0"" sharesRigidBody=""true"" ignoreSharesRigidBody=""true"" damageDisconnect=""false"" defaultMaterials=""14,0"" combineMeshes=""true"" performanceCost=""2.9"" cullScale=""10"">
  <Modifiers>
    <SpotlightLamp />
  </Modifiers>
  <AttachPoints>
    <AttachPoint position=""0,0.0,0"" normal=""0,-1,0"" seekType=""Normal,Wing"" allowRotation=""true"" adaptiveIgnore=""true"" ignoreGrid=""true"" />
    <AttachPoint position=""0,0.0,0"" normal=""0,-1,0"" seekType=""None"" receiveType=""None"" allowRotation=""true"" />
  </AttachPoints>
</PartType>";

        public static void Register()
        {
            if (_registered) return;
            PartTypeList list = Assets.Scripts.Game.Instance != null ? Assets.Scripts.Game.Instance.PartTypes : null;
            if (list == null)
            {
                Plugin.Diag("[SL] PartTypes not ready, register skipped");
                return;
            }
            _registered = true;
            int added = 0;
            added += TryRegister(list, BeaconXml);
            added += TryRegister(list, FormationXml);
            Plugin.Log.LogInfo("[SL] spotlight part types registered, new=" + added);
            RegisterPartProperties();
        }

        // The game only builds the stock panel for a hardcoded list of types; a mod type must
        // call NeedsPartPropertiesScript itself, otherwise the designer shows no controls
        // (range / angle / intensity / color / visible beam / activation group / input).
        public static void RegisterPartProperties()
        {
            try
            {
                bool need = Assets.Scripts.Design.UI.PartProperties.GenericPartPropertiesScript
                    .NeedsPartPropertiesScript(typeof(SpotlightData));
                Plugin.Log.LogInfo("[SL] spotlight part properties registered, needs=" + need);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[SL] part properties register failed: " + ex);
            }
        }

        private static int TryRegister(PartTypeList list, string xml)
        {
            try
            {
                XElement el = XElement.Parse(xml);
                string id = (string)el.Attribute("id");
                try
                {
                    if (list.GetPartType(id) != null) return 0;
                }
                catch (Exception) { }
                list.LoadModPart(el, null);
                return 1;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[SL] register part failed: " + ex.Message);
                return 0;
            }
        }

        public static void InjectDesignerParts(DesignerPartList list)
        {
            if (list == null || list.Parts == null) return;
            try
            {
                if (!_registered) Register();
                list.Parts.RemoveAll(p => p != null && (p.Name == "Spotlight (Beacon)" || p.Name == "Spotlight (Formation)"));
                list.Parts.Add(MakeDesignerPart("Spotlight (Beacon)", "BeaconLight-1", BeaconId,
                    "Beacon light body with an adjustable spotlight."));
                list.Parts.Add(MakeDesignerPart("Spotlight (Formation)", "FomationLight-1", FormationId,
                    "Formation light body with an adjustable spotlight."));
                Plugin.Diag("[SL] designer entries injected");
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[SL] designer inject failed: " + ex);
            }
        }

        private static DesignerPart MakeDesignerPart(string name, string icon, string partTypeId, string desc)
        {
            XElement assembly = new XElement("Assembly",
                new XElement("Parts",
                    new XElement("Part",
                        new XAttribute("id", "1"),
                        new XAttribute("partType", partTypeId),
                        new XAttribute("position", "0.0, 0.0, 0.0"),
                        new XAttribute("rotation", "0.0, 0.0, 0.0"))));
            return new DesignerPart
            {
                Name = name,
                Category = "Gizmos",
                Header = "Lights",
                Icon = icon,
                Description = desc,
                StudioScale = 1f,
                StudioOffset = Vector3.zero,
                StudioRotation = Vector3.zero,
                Mass = 5f,
                AssemblyElement = assembly
            };
        }

        public static SpotlightData Find(AircraftScript craft)
        {
            if (craft == null || craft.Parts == null) return null;
            for (int i = 0; i < craft.Parts.Count; i++)
            {
                PartData p = craft.Parts[i];
                if (p == null || p.PartType == null || !IsOurs(p.PartType.PartTypeId)) continue;
                SpotlightData d = p.GetModifier<SpotlightData>();
                if (d != null) return d;
            }
            return null;
        }
    }

    [HarmonyPatch(typeof(PartTypeList), "LoadXml")]
    public static class PatchPartTypeListLoad
    {
        private static void Postfix()
        {
            try { SpotlightParts.Register(); }
            catch (Exception ex) { Plugin.Log.LogError("[SL] LoadXml postfix: " + ex.Message); }
        }
    }

    [HarmonyPatch(typeof(PartType), "CreateModifiers")]
    public static class PatchCreateModifiers
    {
        private static void Postfix(PartData part, XElement partElement, int aircraftXmlVersion, List<PartModifierData> modifiers)
        {
            try
            {
                if (part == null || part.PartType == null || !SpotlightParts.IsOurs(part.PartType.PartTypeId)) return;
                if (modifiers == null) return;
                for (int i = 0; i < modifiers.Count; i++)
                    if (modifiers[i] is SpotlightData) return;

                XElement el = null;
                if (partElement != null)
                {
                    el = partElement.Element("SpotlightLamp");
                    if (el == null) el = partElement.Element("Modifiers")?.Element("SpotlightLamp");
                }
                SpotlightData data = new SpotlightData(el);
                if (Plugin.DefaultRange != null && el == null)
                {
                    data.Range = Plugin.DefaultRange.Value;
                    data.Angle = Plugin.DefaultAngle != null ? Plugin.DefaultAngle.Value : 35f;
                    data.Intensity = Plugin.DefaultIntensity != null ? Plugin.DefaultIntensity.Value : 8f;
                    data.ColorHex = Plugin.DefaultColor != null ? Plugin.DefaultColor.Value : "#FFFFFF";
                    data.Beam = true;
                }
                data.Part = part;
                // The game's own modifier switch does not know "SpotlightLamp" (it logs
                // "Unknown modifier" and skips), so it never calls RestoreFromState for us.
                // We must restore the saved per-part state ourselves, otherwise a craft
                // always loads with the defaults and the designer values are lost.
                XElement state = null;
                if (partElement != null)
                    state = partElement.Element(data.StateElementName);
                if (state != null)
                {
                    try
                    {
                        data.RestoreFromState(state, aircraftXmlVersion);
                    }
                    catch (Exception ex)
                    {
                        Plugin.Log.LogError("[SL] restore state: " + ex.Message);
                    }
                }
                modifiers.Add(data);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[SL] CreateModifiers postfix: " + ex.Message);
            }
        }
    }

    [HarmonyPatch(typeof(DesignerPartList), "Load")]
    public static class PatchDesignerPartListLoad
    {
        private static void Postfix(DesignerPartList __instance)
        {
            try { SpotlightParts.InjectDesignerParts(__instance); }
            catch (Exception ex) { Plugin.Log.LogError("[SL] DesignerPartList postfix: " + ex.Message); }
        }
    }
}
