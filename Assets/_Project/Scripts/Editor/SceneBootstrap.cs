#if UNITY_EDITOR
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Telekinetic.EditorTools
{
    /// <summary>
    /// One-shot scene assemblers exposed via the "Telekinetic" menu so the Player
    /// rig (camera + Cinemachine vcam + input) does not have to be wired by hand.
    /// </summary>
    public static class SceneBootstrap
    {
        private const string InputActionsPath = "Assets/_Project/Settings/InputActions.inputactions";
        private const string MaterialsDir = "Assets/_Project/Materials";

        [MenuItem("Telekinetic/Build GameScene Player Rig")]
        public static void BuildPlayerRigMenu() => BuildPlayerRig(forceReplace: false);

        public static void BuildPlayerRig(bool forceReplace = false)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                Debug.LogError("[Telekinetic] No active scene to modify.");
                return;
            }

            // If a Player already exists, ask before replacing — unless the caller
            // explicitly forced a rebuild (e.g. the meta "Build Full Scene" pipeline).
            var existingPlayer = GameObject.Find("Player");
            if (existingPlayer != null)
            {
                if (!forceReplace)
                {
                    if (!EditorUtility.DisplayDialog(
                        "Telekinetic",
                        "An object named 'Player' already exists in this scene. Replace it?",
                        "Replace", "Cancel"))
                    {
                        return;
                    }
                }
                Object.DestroyImmediate(existingPlayer);
            }

            // Strip any loose cameras from the template scene.
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude))
            {
                if (PrefabUtility.GetPrefabAssetType(cam.gameObject) == PrefabAssetType.NotAPrefab)
                    Object.DestroyImmediate(cam.gameObject);
            }

            int shipLayer = LayerMask.NameToLayer("Ship");
            if (shipLayer < 0)
            {
                Debug.LogError("[Telekinetic] Layer 'Ship' is not configured. Re-check Tags & Layers.");
                return;
            }

            // Root.
            var player = new GameObject("Player");
            player.tag = "Player";
            player.layer = shipLayer;

            // ShipBody: empty hull whose BoxCollider matches the fuselage. Additional
            // wing / tail colliders are kept on their visual children so an asteroid
            // hitting a wing also counts as a hit (Asteroid.HitShip uses
            // GetComponentInParent<ShipHealth> which walks up the hierarchy).
            var shipBody = new GameObject("ShipBody");
            shipBody.transform.SetParent(player.transform, false);
            shipBody.layer = shipLayer;
            var hullCollider = shipBody.AddComponent<BoxCollider>();
            hullCollider.size   = new Vector3(1.8f, 1.0f, 6.5f);
            hullCollider.center = new Vector3(0f, 0.2f, 0.3f);

            BuildCockpitVisuals(shipBody.transform, shipLayer);

            // Pitch target for the camera — third-person chase view: above and behind
            // the tail, looking forward over the fuselage. From here the player sees
            // their wings, fuselage, glowing thrusters and nose at the bottom of the
            // screen, with the Milky Way and incoming asteroids ahead.
            var cameraTarget = new GameObject("CameraTarget");
            cameraTarget.transform.SetParent(player.transform, false);
            cameraTarget.transform.localPosition = new Vector3(0f, 2.8f, -3.5f);

            // Real Unity camera + Cinemachine brain.
            var mainCamGo = new GameObject("MainCamera");
            mainCamGo.tag = "MainCamera";
            mainCamGo.transform.SetParent(player.transform, false);
            mainCamGo.AddComponent<Camera>();
            mainCamGo.AddComponent<AudioListener>();
            mainCamGo.AddComponent<CinemachineBrain>();

            // Force post-processing ON — Unity creates the URP camera data with
            // renderPostProcessing = false by default, so Volume Profiles would not
            // apply otherwise.
            var camData = mainCamGo.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = mainCamGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            // Virtual camera that hard-locks to the camera target.
            var cmGo = new GameObject("CM_PlayerCam");
            cmGo.transform.SetParent(player.transform, false);
            var vcam = cmGo.AddComponent<CinemachineCamera>();
            var target = vcam.Target;
            target.TrackingTarget = cameraTarget.transform;
            vcam.Target = target;
            cmGo.AddComponent<CinemachineHardLockToTarget>();
            cmGo.AddComponent<CinemachineRotateWithFollowTarget>();
            cmGo.AddComponent<CinemachineImpulseListener>();

            // PlayerInput component (our wrapper, not the built-in one).
            var playerInput = player.AddComponent<Telekinetic.Player.PlayerInput>();
            var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (inputAsset == null)
            {
                Debug.LogError($"[Telekinetic] InputActionAsset not found at {InputActionsPath}");
            }
            else
            {
                var so = new SerializedObject(playerInput);
                so.FindProperty("inputActions").objectReferenceValue = inputAsset;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // PlayerLook component, wired to PlayerInput / yaw root / pitch target.
            var playerLook = player.AddComponent<Telekinetic.Player.PlayerLook>();
            var soLook = new SerializedObject(playerLook);
            soLook.FindProperty("playerInput").objectReferenceValue = playerInput;
            soLook.FindProperty("yawRoot").objectReferenceValue = player.transform;
            soLook.FindProperty("pitchTarget").objectReferenceValue = cameraTarget.transform;
            soLook.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = player;
            Debug.Log("[Telekinetic] Player rig built. Save the scene (Ctrl+S).");
        }

        // ---------- cockpit assembly ----------

        private static void BuildCockpitVisuals(Transform parent, int shipLayer)
        {
            EnsureDir(MaterialsDir);

            var hullMat   = CreateLitMaterial("Hull_Material.mat",
                new Color(0.16f, 0.18f, 0.22f), smoothness: 0.55f, metallic: 0.7f);
            var accentMat = CreateLitMaterial("HullAccent_Material.mat",
                new Color(0.42f, 0.46f, 0.5f), smoothness: 0.6f, metallic: 0.85f);
            var thrusterMat = CreateEmissiveMaterial("Thruster_Material.mat",
                albedo: new Color(0.05f, 0.07f, 0.1f),
                emission: new Color(0.3f, 0.85f, 1f) * 1.4f);

            // Long flat fuselage — primary silhouette element.
            MakeCube("Fuselage", parent, shipLayer, hullMat,
                position: new Vector3(0f, 0f, 0f),
                scale:    new Vector3(1.6f, 0.7f, 6f));

            // Tapered nose section.
            MakeCube("Nose", parent, shipLayer, accentMat,
                position: new Vector3(0f, -0.05f, 3.6f),
                scale:    new Vector3(0.9f, 0.4f, 1.6f));

            // Cockpit bump — small accent block on top of fuselage near the front.
            MakeCube("CockpitBlock", parent, shipLayer, accentMat,
                position: new Vector3(0f, 0.45f, 1.2f),
                scale:    new Vector3(1f, 0.35f, 1.8f));

            // Swept wings (rotated) — keep their colliders so asteroids hitting a
            // wing also register as a ship hit.
            var wingLeft = MakeCube("WingLeft", parent, shipLayer, hullMat,
                position: new Vector3(-2.3f, -0.05f, -0.4f),
                scale:    new Vector3(3.2f, 0.18f, 2.6f),
                keepCollider: true);
            wingLeft.transform.localRotation = Quaternion.Euler(0f, -12f, 8f);

            var wingRight = MakeCube("WingRight", parent, shipLayer, hullMat,
                position: new Vector3(2.3f, -0.05f, -0.4f),
                scale:    new Vector3(3.2f, 0.18f, 2.6f),
                keepCollider: true);
            wingRight.transform.localRotation = Quaternion.Euler(0f, 12f, -8f);

            // Wing tip lights — small bright dots at the wing tips.
            MakeSphere("WingLight_L", parent, shipLayer, thrusterMat,
                position: new Vector3(-3.8f, 0.0f, -1.4f),
                scale:    new Vector3(0.25f, 0.25f, 0.25f));
            MakeSphere("WingLight_R", parent, shipLayer, thrusterMat,
                position: new Vector3( 3.8f, 0.0f, -1.4f),
                scale:    new Vector3(0.25f, 0.25f, 0.25f));

            // Tail vertical stabiliser — collider on so the rear is hit-detectable.
            MakeCube("TailFin", parent, shipLayer, accentMat,
                position: new Vector3(0f, 0.55f, -2.7f),
                scale:    new Vector3(0.18f, 1.3f, 1.4f),
                keepCollider: true);

            // Twin thruster exhausts at the back — main source of cyan glow.
            MakeSphere("ThrusterLeft", parent, shipLayer, thrusterMat,
                position: new Vector3(-0.55f, -0.05f, -3.05f),
                scale:    new Vector3(0.6f, 0.6f, 0.4f));
            MakeSphere("ThrusterRight", parent, shipLayer, thrusterMat,
                position: new Vector3( 0.55f, -0.05f, -3.05f),
                scale:    new Vector3(0.6f, 0.6f, 0.4f));
        }

        private static GameObject MakeCube(string name, Transform parent, int layer, Material mat,
            Vector3 position, Vector3 scale, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.layer = layer;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject MakeSphere(string name, Transform parent, int layer, Material mat,
            Vector3 position, Vector3 scale, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.layer = layer;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static Material CreateLitMaterial(string fileName, Color color, float smoothness, float metallic)
        {
            return CreateOrLoadLitMaterial(fileName, mat =>
            {
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                mat.color = color;
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
                if (mat.HasProperty("_Metallic"))   mat.SetFloat("_Metallic", metallic);
            });
        }

        private static Material CreateCanopyMaterial(string fileName, Color color)
        {
            return CreateOrLoadLitMaterial(fileName, mat =>
            {
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                mat.color = color;
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.9f);
                if (mat.HasProperty("_Metallic"))   mat.SetFloat("_Metallic", 0.1f);

                // Force transparent surface.
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            });
        }

        private static Material CreateEmissiveMaterial(string fileName, Color albedo, Color emission)
        {
            return CreateOrLoadLitMaterial(fileName, mat =>
            {
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", albedo);
                mat.color = albedo;
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.3f);
                if (mat.HasProperty("_Metallic"))   mat.SetFloat("_Metallic", 0f);
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            });
        }

        private static Material CreateOrLoadLitMaterial(string fileName, System.Action<Material> configure)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            string path = Path.Combine(MaterialsDir, fileName);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            configure(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureDir(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace("\\", "/");
            var leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureDir(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
#endif
