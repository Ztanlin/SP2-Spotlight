using System;
using UnityEngine;

namespace SP2Spotlight
{
    /// <summary>
    /// A runtime-generated lamp model (no AssetBundle / prefab needed).
    /// Structure: a body cylinder + a front lens disc + a rim, sized in metres.
    /// The origin sits at the lamp socket; +Z is the light direction, matching the Light's forward axis.
    /// </summary>
    public static class SpotlightLampMesh
    {
        public static Transform Attach(Transform parent, Color color, out Material lensMaterial)
        {
            lensMaterial = null;
            try
            {
                GameObject root = new GameObject("SpotlightModel");
                root.transform.SetParent(parent, false);

                Material body = MakeMaterial(new Color(0.16f, 0.16f, 0.17f, 1f), 0.35f, 0.55f);
                Material rim = MakeMaterial(new Color(0.55f, 0.55f, 0.58f, 1f), 0.75f, 0.35f);
                lensMaterial = MakeLens(color);

                Add(root.transform, "body", Cylinder(0.085f, 0.070f, 0.150f), body, Vector3.zero);
                Add(root.transform, "rim", Cylinder(0.098f, 0.092f, 0.022f), rim, new Vector3(0f, 0f, 0.080f));
                Add(root.transform, "lens", Disc(0.078f), lensMaterial, new Vector3(0f, 0f, 0.092f));
                return root.transform;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("[SL] custom lamp model failed: " + ex.Message);
                return null;
            }
        }

        private static void Add(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos)
        {
            if (mesh == null || mat == null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static Material MakeMaterial(Color c, float smooth, float metal)
        {
            Shader sh = FindShader("Universal Render Pipeline/Lit", "Standard", "Legacy Shaders/Diffuse");
            Material m = new Material(sh) { name = "SpotlightBody" };
            SetColor(m, "_BaseColor", c);
            SetColor(m, "_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            return m;
        }

        private static Material MakeLens(Color c)
        {
            Shader sh = FindShader("Universal Render Pipeline/Unlit", "Unlit/Color", "Sprites/Default");
            Material m = new Material(sh) { name = "SpotlightLens" };
            SetColor(m, "_BaseColor", c);
            SetColor(m, "_Color", c);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * 2f);
            m.EnableKeyword("_EMISSION");
            return m;
        }

        private static Shader FindShader(params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                Shader s = Shader.Find(names[i]);
                if (s != null) return s;
            }
            return Shader.Find("Sprites/Default");
        }

        private static void SetColor(Material m, string prop, Color c)
        {
            if (m.HasProperty(prop)) m.SetColor(prop, c);
        }

        /// <summary>A cylinder along +Z; p0 on the origin side, p1 on the +Z side.</summary>
        private static Mesh Cylinder(float radius0, float radius1, float length)
        {
            const int seg = 16;
            Vector3[] v = new Vector3[(seg + 1) * 2 + 2];
            Vector3[] n = new Vector3[v.Length];
            int[] tri = new int[seg * 6 + seg * 6];

            int vi = 0, ti = 0;
            for (int i = 0; i <= seg; i++)
            {
                float a = (float)i / seg * Mathf.PI * 2f;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                v[vi] = new Vector3(ca * radius0, sa * radius0, 0f);
                n[vi] = new Vector3(ca, sa, 0f).normalized;
                vi++;
            }
            for (int i = 0; i <= seg; i++)
            {
                float a = (float)i / seg * Mathf.PI * 2f;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                v[vi] = new Vector3(ca * radius1, sa * radius1, length);
                n[vi] = new Vector3(ca, sa, 0f).normalized;
                vi++;
            }
            for (int i = 0; i < seg; i++)
            {
                int a0 = i, a1 = i + 1, b0 = seg + 1 + i, b1 = seg + 2 + i;
                tri[ti++] = a0; tri[ti++] = b0; tri[ti++] = a1;
                tri[ti++] = a1; tri[ti++] = b0; tri[ti++] = b1;
            }

            // Cap both ends (fan) so nothing leaks through from any angle.
            int c0 = vi; v[vi] = new Vector3(0f, 0f, 0f); n[vi] = Vector3.back; vi++;
            int c1 = vi; v[vi] = new Vector3(0f, 0f, length); n[vi] = Vector3.forward; vi++;
            for (int i = 0; i < seg; i++)
            {
                int a0 = i, a1 = i + 1;
                tri[ti++] = c0; tri[ti++] = a1; tri[ti++] = a0;
                int b0 = seg + 1 + i, b1 = seg + 2 + i;
                tri[ti++] = c1; tri[ti++] = b0; tri[ti++] = b1;
            }

            Mesh m = new Mesh { name = "SpotlightCylinder" };
            m.vertices = v;
            m.normals = n;
            m.triangles = tri;
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A disc facing +Z.</summary>
        private static Mesh Disc(float radius)
        {
            const int seg = 20;
            Vector3[] v = new Vector3[seg + 1];
            int[] tri = new int[seg * 3];
            v[0] = Vector3.zero;
            for (int i = 0; i < seg; i++)
            {
                float a = (float)i / seg * Mathf.PI * 2f;
                v[i + 1] = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
                tri[i * 3] = 0;
                tri[i * 3 + 1] = i + 1;
                tri[i * 3 + 2] = i + 2 > seg ? 1 : i + 2;
            }
            Mesh m = new Mesh { name = "SpotlightLens" };
            m.vertices = v;
            m.triangles = tri;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
