#if UNITY_EDITOR
using System.IO;
using Telekinetic.Audio;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Telekinetic.EditorTools
{
    /// <summary>
    /// Wires the imported bonus assets (rocks model + Milky Way panorama + audio
    /// clips) into the existing materials, asteroid prefabs and AudioManager.
    /// The asset files themselves have already been placed under
    /// Assets/ThirdParty/VRGameAssets/ and Assets/_Project/Audio/.
    /// </summary>
    public static class BonusAssetsBuilder
    {
        private const string VRGameDir   = "Assets/ThirdParty/VRGameAssets";
        private const string AudioDir    = "Assets/_Project/Audio";
        private const string MaterialsDir = "Assets/_Project/Materials";
        private const string AsteroidPrefabsDir = "Assets/_Project/Prefabs/Asteroids";

        [MenuItem("Telekinetic/Apply Bonus Assets")]
        public static void ApplyBonusAssets()
        {
            AssetDatabase.Refresh();

            ApplyAsteroidLook();
            ApplyMilkyWaySkybox();
            ApplyAudioClips();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[Telekinetic] Bonus assets applied (rocks mesh + Milky Way skybox + audio clips).");
        }

        // ----------------------------------------------------------------------

        private static void ApplyAsteroidLook()
        {
            var diffuse = LoadAt<Texture>($"{VRGameDir}/Textures/Rock_Diffuse.png");
            var normal  = LoadAt<Texture>($"{VRGameDir}/Textures/Rock_Normal.png");
            var rocksFbx = LoadAt<GameObject>($"{VRGameDir}/Models/rocks_v3.fbx");

            // Resolve material.
            var litShader = Shader.Find("Universal Render Pipeline/Lit");
            var matPath = Path.Combine(MaterialsDir, "Asteroid_Material.mat");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(litShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = litShader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            mat.color = Color.white;
            if (diffuse != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", diffuse);
            if (normal  != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.28f);
            if (mat.HasProperty("_Metallic"))   mat.SetFloat("_Metallic", 0.05f);
            if (mat.HasProperty("_BumpScale"))  mat.SetFloat("_BumpScale", 1.2f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);

            // Collect all meshes inside the rocks FBX — the asset usually has several
            // sub-rocks; we want to map a different mesh to each asteroid size so the
            // three prefabs look distinct.
            var rockMeshes = new System.Collections.Generic.List<Mesh>();
            if (rocksFbx != null)
            {
                foreach (var mf in rocksFbx.GetComponentsInChildren<MeshFilter>(includeInactive: true))
                    if (mf.sharedMesh != null) rockMeshes.Add(mf.sharedMesh);
            }
            if (rockMeshes.Count == 0)
            {
                Debug.LogWarning("[Telekinetic] No meshes in rocks_v3.fbx — asteroids keep their sphere mesh.");
            }

            string[] prefabs = { "Asteroid_Large.prefab", "Asteroid_Medium.prefab", "Asteroid_Small.prefab" };
            for (int i = 0; i < prefabs.Length; i++)
            {
                string path = Path.Combine(AsteroidPrefabsDir, prefabs[i]);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                if (rockMeshes.Count > 0)
                {
                    var pickedMesh = rockMeshes[i % rockMeshes.Count];
                    var mf = instance.GetComponent<MeshFilter>();
                    if (mf != null) mf.sharedMesh = pickedMesh;
                }
                var mr = instance.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = mat;
                PrefabUtility.SaveAsPrefabAsset(instance, path);
                Object.DestroyImmediate(instance);
            }
        }

        private static void ApplyMilkyWaySkybox()
        {
            var tex = LoadAt<Texture>($"{VRGameDir}/Textures/360_Milky_Way_Panorama.tif");
            if (tex == null)
            {
                Debug.LogWarning("[Telekinetic] Milky Way panorama not found.");
                return;
            }

            var shader = Shader.Find("Skybox/Panoramic");
            if (shader == null)
            {
                Debug.LogWarning("[Telekinetic] Skybox/Panoramic shader missing.");
                return;
            }

            string matPath = Path.Combine(MaterialsDir, "SpaceSkybox.mat");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = shader;
            if (mat.HasProperty("_MainTex"))  mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Tex"))      mat.SetTexture("_Tex", tex);
            if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", 1.0f);
            if (mat.HasProperty("_Rotation")) mat.SetFloat("_Rotation", 0f);
            if (mat.HasProperty("_Mapping"))  mat.SetFloat("_Mapping", 1f);  // Latitude/Longitude
            if (mat.HasProperty("_ImageType"))mat.SetFloat("_ImageType", 0f); // 360 panorama
            if (mat.HasProperty("_Layout"))   mat.SetFloat("_Layout", 0f);
            EditorUtility.SetDirty(mat);

            RenderSettings.skybox = mat;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            DynamicGI.UpdateEnvironment();
        }

        private static void ApplyAudioClips()
        {
            var grab     = LoadAt<AudioClip>($"{AudioDir}/Grab Start.wav");
            var thrw     = LoadAt<AudioClip>($"{AudioDir}/Space Ship Gun.ogg");
            var music    = LoadAt<AudioClip>($"{AudioDir}/Space Ship Background.ogg");
            var uiClick  = LoadAt<AudioClip>($"{AudioDir}/Door Open.mp3");

            var amGo = GameObject.Find("AudioManager");
            if (amGo == null)
            {
                Debug.LogWarning("[Telekinetic] No AudioManager in scene.");
                return;
            }
            var am = amGo.GetComponent<AudioManager>();
            if (am == null) return;

            var so = new SerializedObject(am);
            if (grab    != null) so.FindProperty("grabClip").objectReferenceValue       = grab;
            if (thrw    != null) so.FindProperty("throwClip").objectReferenceValue      = thrw;
            if (thrw    != null) so.FindProperty("explosionClip").objectReferenceValue  = thrw;
            if (uiClick != null) so.FindProperty("impactClip").objectReferenceValue     = uiClick;
            if (uiClick != null) so.FindProperty("uiClickClip").objectReferenceValue    = uiClick;
            if (music   != null) so.FindProperty("ambientMusic").objectReferenceValue   = music;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T LoadAt<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path);
    }
}
#endif
