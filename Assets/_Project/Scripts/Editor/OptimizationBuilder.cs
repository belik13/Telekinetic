#if UNITY_EDITOR
using System.IO;
using Telekinetic.Asteroids;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Telekinetic.EditorTools
{
    /// <summary>
    /// Phase 7 polish: lighting setup (Mixed sun, statics, Reflection Probe, Light
    /// Probes), space-themed skybox, asteroid material with GPU Instancing, LOD
    /// groups, and the custom Telekinetic glow shader applied via a sphere wrap on
    /// the grab field. Bake steps are split into their own menu items because they
    /// run for several seconds and the user benefits from explicit control.
    /// </summary>
    public static class OptimizationBuilder
    {
        private const string MaterialsDir = "Assets/_Project/Materials";
        private const string VFXPrefabsDir = "Assets/_Project/Prefabs/VFX";
        private const string AsteroidPrefabsDir = "Assets/_Project/Prefabs/Asteroids";
        private const string GlowShaderName = "Telekinetic/GrabFieldGlow";

        [MenuItem("Telekinetic/Setup Optimization")]
        public static void SetupOptimization()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                Debug.LogError("[Telekinetic] No active scene.");
                return;
            }

            EnsureDir(MaterialsDir);

            ConfigureSkybox();
            ConfigureLighting();
            ConfigureShipStatics();
            CreateReflectionProbe();
            CreateLightProbes();
            ConfigureAsteroidMaterialAndLOD();
            ConfigureGrabFieldGlow();
            ConfigurePostProcessing();

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Telekinetic] Optimization setup complete. Now run 'Bake Lighting' and 'Bake Occlusion Culling'.");
        }

        [MenuItem("Telekinetic/Bake Lighting")]
        public static void BakeLighting()
        {
            Debug.Log("[Telekinetic] Starting lightmap bake (async)...");
            Lightmapping.BakeAsync();
        }

        [MenuItem("Telekinetic/Bake Occlusion Culling")]
        public static void BakeOcclusionCulling()
        {
            Debug.Log("[Telekinetic] Computing occlusion culling (blocking)...");
            StaticOcclusionCulling.Compute();
            Debug.Log("[Telekinetic] Occlusion culling baked.");
        }

        // ----------------------------------------------------------------------

        private static void ConfigureSkybox()
        {
            var matPath = Path.Combine(MaterialsDir, "SpaceSkybox.mat");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = Shader.Find("Skybox/Procedural");
            mat.SetFloat("_SunSize", 0f);
            mat.SetFloat("_SunSizeConvergence", 1f);
            mat.SetFloat("_AtmosphereThickness", 0.05f);
            mat.SetColor("_SkyTint", new Color(0.04f, 0.06f, 0.12f, 1f));
            mat.SetColor("_GroundColor", new Color(0.01f, 0.01f, 0.03f, 1f));
            mat.SetFloat("_Exposure", 0.25f);
            EditorUtility.SetDirty(mat);

            RenderSettings.skybox = mat;
            // Ambient from the sky for proper exposure of floating asteroids.
            RenderSettings.ambientMode = AmbientMode.Skybox;
            DynamicGI.UpdateEnvironment();
        }

        private static void ConfigureLighting()
        {
            var sun = Object.FindAnyObjectByType<Light>();
            if (sun != null && sun.type == LightType.Directional)
            {
                sun.lightmapBakeType = LightmapBakeType.Mixed;
                sun.intensity = 1.6f;
                sun.color = new Color(1f, 0.96f, 0.85f, 1f);
                sun.shadows = LightShadows.Soft;
            }

            // Balanced ambient — the Milky Way panorama is bright, so we don't need
            // an extra boost from the skybox-based ambient.
            RenderSettings.ambientIntensity = 0.85f;
            RenderSettings.reflectionIntensity = 1.0f;
        }

        private static void ConfigureShipStatics()
        {
            var shipBody = GameObject.Find("ShipBody");
            if (shipBody == null) return;

            // Everything except batching (URP handles batching via GPU Resident Drawer)
            // and navigation (no NavMesh here).
            var flags = StaticEditorFlags.ContributeGI
                      | StaticEditorFlags.OccluderStatic
                      | StaticEditorFlags.OccludeeStatic
                      | StaticEditorFlags.ReflectionProbeStatic
                      | StaticEditorFlags.BatchingStatic;
            GameObjectUtility.SetStaticEditorFlags(shipBody, flags);

            var mr = shipBody.GetComponent<MeshRenderer>();
            if (mr != null) mr.receiveGI = ReceiveGI.Lightmaps;
        }

        private static void CreateReflectionProbe()
        {
            DestroyByName("ReflectionProbe_Cockpit");
            var go = new GameObject("ReflectionProbe_Cockpit");
            var player = GameObject.FindWithTag("Player");
            if (player != null) go.transform.position = player.transform.position + new Vector3(0, 1f, 0);

            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.size = new Vector3(20f, 10f, 20f);
            probe.boxProjection = true;
            probe.intensity = 1f;
            probe.resolution = 256;
        }

        private static void CreateLightProbes()
        {
            DestroyByName("LightProbeGroup");
            var go = new GameObject("LightProbeGroup");
            var player = GameObject.FindWithTag("Player");
            var origin = player != null ? player.transform.position : Vector3.zero;

            var lpg = go.AddComponent<LightProbeGroup>();

            // 8 corner probes of a 6x4x6 box + 6 midpoints + centre = 15 probes
            var probes = new System.Collections.Generic.List<Vector3>();
            float hx = 3f, hy = 2f, hz = 3f;
            for (int xs = -1; xs <= 1; xs += 2)
                for (int ys = -1; ys <= 1; ys += 2)
                    for (int zs = -1; zs <= 1; zs += 2)
                        probes.Add(new Vector3(xs * hx, ys * hy, zs * hz));

            probes.Add(new Vector3(0, 0,  hz));
            probes.Add(new Vector3(0, 0, -hz));
            probes.Add(new Vector3( hx, 0, 0));
            probes.Add(new Vector3(-hx, 0, 0));
            probes.Add(new Vector3(0,  hy, 0));
            probes.Add(new Vector3(0, -hy, 0));
            probes.Add(Vector3.zero);

            go.transform.position = origin;
            lpg.probePositions = probes.ToArray();
        }

        private static void ConfigureAsteroidMaterialAndLOD()
        {
            // 1. One shared material for all three sizes — enables GPU instancing.
            var litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");
            var matPath = Path.Combine(MaterialsDir, "Asteroid_Material.mat");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(litShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = litShader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.7f, 0.65f, 0.6f, 1f));
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);

            // 2. Apply the material + a LODGroup with a cull threshold to each asteroid prefab.
            string[] names = { "Asteroid_Large.prefab", "Asteroid_Medium.prefab", "Asteroid_Small.prefab" };
            foreach (var n in names) ApplyAsteroidOptimizations(Path.Combine(AsteroidPrefabsDir, n), mat);
        }

        private static void ApplyAsteroidOptimizations(string path, Material material)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var renderer = instance.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sharedMaterial = material;

            // LODGroup with a single LOD that culls at 1% screen height.
            var lodGroup = instance.GetComponent<LODGroup>();
            if (lodGroup == null) lodGroup = instance.AddComponent<LODGroup>();
            var lods = new LOD[1];
            // Only cull when the asteroid is truly tiny on screen (~0.1% of vertical
            // height) — otherwise asteroids near the arena boundary disappear from view.
            lods[0] = new LOD(0.001f, new[] { renderer });
            lodGroup.SetLODs(lods);
            lodGroup.RecalculateBounds();

            // Per-instance variation — colour, scale, rotation so they don't all look identical.
            if (instance.GetComponent<AsteroidVisuals>() == null)
                instance.AddComponent<AsteroidVisuals>();

            PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
        }

        private static void ConfigureGrabFieldGlow()
        {
            var glowShader = Shader.Find(GlowShaderName);
            if (glowShader == null)
            {
                Debug.LogWarning($"[Telekinetic] Shader '{GlowShaderName}' not found. Make sure GrabFieldGlow.shader compiled.");
                return;
            }

            // Material for the glow sphere.
            var matPath = Path.Combine(MaterialsDir, "VFX_GrabFieldGlow.mat");
            var glowMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (glowMat == null)
            {
                glowMat = new Material(glowShader);
                AssetDatabase.CreateAsset(glowMat, matPath);
            }
            glowMat.shader = glowShader;
            glowMat.SetColor("_Color", new Color(0.45f, 0.95f, 1f, 1f));
            glowMat.SetFloat("_FresnelPower", 2.5f);
            glowMat.SetFloat("_Intensity", 2.0f);
            glowMat.SetFloat("_RefractionStrength", 0.05f);
            EditorUtility.SetDirty(glowMat);

            // Inject (or refresh) a glow sphere child inside the VFX_GrabField prefab.
            var grabPath = Path.Combine(VFXPrefabsDir, "VFX_GrabField.prefab");
            var grabPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(grabPath);
            if (grabPrefab == null)
            {
                Debug.LogWarning("[Telekinetic] VFX_GrabField.prefab not found. Run 'Generate VFX Prefabs' first.");
                return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(grabPrefab);
            var oldGlow = instance.transform.Find("GlowSphere");
            if (oldGlow != null) Object.DestroyImmediate(oldGlow.gameObject);

            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "GlowSphere";
            // Remove the SphereCollider auto-added by CreatePrimitive — we don't want physics here.
            var col = sphere.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            sphere.transform.SetParent(instance.transform, false);
            sphere.transform.localScale = Vector3.one * 1.7f;
            sphere.GetComponent<MeshRenderer>().sharedMaterial = glowMat;

            PrefabUtility.SaveAsPrefabAsset(instance, grabPath);
            Object.DestroyImmediate(instance);
        }

        private static void ConfigurePostProcessing()
        {
            EnsureDir(MaterialsDir);
            string profilePath = Path.Combine(MaterialsDir, "PostProcessing_Profile.asset");

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            // Strip existing components so the profile reflects current config.
            foreach (var c in profile.components.ToArray())
                Object.DestroyImmediate(c, allowDestroyingAssets: true);
            profile.components.Clear();

            var bloom = profile.Add<Bloom>(overrides: true);
            bloom.intensity.Override(0.45f);
            bloom.threshold.Override(1.15f);
            bloom.scatter.Override(0.7f);
            bloom.tint.Override(new Color(0.85f, 0.95f, 1f, 1f));

            var vignette = profile.Add<Vignette>(overrides: true);
            vignette.intensity.Override(0.28f);
            vignette.smoothness.Override(0.4f);
            vignette.color.Override(new Color(0.02f, 0.02f, 0.04f, 1f));

            var tonemap = profile.Add<Tonemapping>(overrides: true);
            tonemap.mode.Override(TonemappingMode.Neutral);

            var colorAdj = profile.Add<ColorAdjustments>(overrides: true);
            colorAdj.contrast.Override(6f);
            colorAdj.saturation.Override(4f);
            colorAdj.postExposure.Override(0f);

            EditorUtility.SetDirty(profile);

            // Bind to existing Global Volume (created by the URP template scene).
            var volumeGo = GameObject.Find("Global Volume");
            if (volumeGo != null)
            {
                var vol = volumeGo.GetComponent<Volume>();
                if (vol != null) vol.sharedProfile = profile;
                else Debug.LogWarning("[Telekinetic] 'Global Volume' has no Volume component.");
            }
            else
            {
                Debug.LogWarning("[Telekinetic] 'Global Volume' not found in scene — post-processing not bound.");
            }
        }

        private static void EnsureDir(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace("\\", "/");
            var leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureDir(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static void DestroyByName(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }
    }
}
#endif
