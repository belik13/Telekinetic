#if UNITY_EDITOR
using System.IO;
using Telekinetic.Asteroids;
using Telekinetic.Audio;
using Telekinetic.Config;
using Telekinetic.Core;
using Telekinetic.Narrative;
using Telekinetic.Player;
using Telekinetic.Ship;
using Telekinetic.VFX;
using Telekinetic.World;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Telekinetic.EditorTools
{
    /// <summary>
    /// Editor-only helpers that generate the asteroid configs, prefabs and a default
    /// wave asset, and that wire up the pool / spawner / arena boundary inside the
    /// active scene. Replaces a long click-by-click setup in the Inspector.
    /// </summary>
    public static class AssetGenerator
    {
        private const string ConfigsDir  = "Assets/_Project/ScriptableObjects/Asteroids";
        private const string WavesDir    = "Assets/_Project/ScriptableObjects/Waves";
        private const string PrefabsDir  = "Assets/_Project/Prefabs/Asteroids";
        private const string GloveDir    = "Assets/_Project/ScriptableObjects/Glove";
        private const string NarrativeDir = "Assets/_Project/ScriptableObjects/Narrative";
        private const string VFXPrefabsDir = "Assets/_Project/Prefabs/VFX";
        private const string MaterialsDir  = "Assets/_Project/Materials";

        private const string GameScenePath = "Assets/_Project/Scenes/GameScene.unity";

        [MenuItem("Telekinetic/Build Full Scene (everything)")]
        public static void BuildFullScene()
        {
            // 1. Generate all data assets (configs, prefabs, waves, glove, narrative).
            GenerateAsteroidAssets();

            // 2. Open GameScene and assemble runtime objects there.
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            SceneBootstrap.BuildPlayerRig(forceReplace: true);
            SetupTelekineticGlove();
            BuildGameSceneSpawner();
            SetupDamageSystem();
            UIBuilder.BuildHud();
            SetupNarrative();
            GenerateVFXPrefabs();
            SetupVFXAndAudio();
            OptimizationBuilder.SetupOptimization();
            BonusAssetsBuilder.ApplyBonusAssets();

            EditorSceneManager.SaveScene(scene);

            // 3. Rebuild MainMenu (this switches the active scene).
            UIBuilder.BuildMainMenu();

            // 4. Re-open MainMenu so the user can press Play.
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);

            Debug.Log("[Telekinetic] Full scene build complete. MainMenu is now open. Press Play.");
        }

        [MenuItem("Telekinetic/Generate Asteroid Assets")]
        public static void GenerateAsteroidAssets()
        {
            EnsureDir(ConfigsDir);
            EnsureDir(WavesDir);
            EnsureDir(PrefabsDir);

            // 1. Configs (one per size).
            var large  = CreateConfig("AsteroidConfig_Large",  AsteroidSize.Large,  hp: 100f, mass: 30f, dmg: 30f, fragments: true);
            var medium = CreateConfig("AsteroidConfig_Medium", AsteroidSize.Medium, hp: 50f,  mass: 10f, dmg: 15f, fragments: true);
            var small  = CreateConfig("AsteroidConfig_Small",  AsteroidSize.Small,  hp: 20f,  mass: 3f,  dmg: 5f,  fragments: false);

            // 2. Prefabs (placeholders: Unity spheres at different scales).
            var largePrefab  = CreateAsteroidPrefab("Asteroid_Large",  large,  scale: 3f);
            var mediumPrefab = CreateAsteroidPrefab("Asteroid_Medium", medium, scale: 1.5f);
            var smallPrefab  = CreateAsteroidPrefab("Asteroid_Small",  small,  scale: 0.7f);

            // 3. Cross-link fragmentation chain: Large -> Medium, Medium -> Small.
            SetField(large,  "fragmentPrefab", largePrefab  == null ? null : mediumPrefab);
            SetField(medium, "fragmentPrefab", mediumPrefab == null ? null : smallPrefab);
            // small has fragmentsOnDestroy = false already.

            // 4. Five waves of escalating difficulty (tightened cadence — Phase 8 polish).
            CreateWave(1,  largeCount: 5,  mediumCount: 3, smallCount: 0, minSpeed: 6f,  maxSpeed: 13f, spawnInterval: 1.1f);
            CreateWave(2,  largeCount: 6,  mediumCount: 4, smallCount: 1, minSpeed: 7f,  maxSpeed: 15f, spawnInterval: 0.9f);
            CreateWave(3,  largeCount: 7,  mediumCount: 5, smallCount: 2, minSpeed: 8f,  maxSpeed: 17f, spawnInterval: 0.8f);
            CreateWave(4,  largeCount: 8,  mediumCount: 6, smallCount: 3, minSpeed: 9f,  maxSpeed: 19f, spawnInterval: 0.65f);
            CreateWave(5,  largeCount: 10, mediumCount: 8, smallCount: 5, minSpeed: 10f, maxSpeed: 22f, spawnInterval: 0.5f);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Telekinetic] Asteroid configs, prefabs and Wave1 generated.");
        }

        [MenuItem("Telekinetic/Build GameScene Asteroid Spawner")]
        public static void BuildGameSceneSpawner()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                Debug.LogError("[Telekinetic] No active scene.");
                return;
            }

            var player = GameObject.FindWithTag("Player");
            if (player == null)
            {
                Debug.LogError("[Telekinetic] No object tagged 'Player'. Run 'Build GameScene Player Rig' first.");
                return;
            }

            // Load prefabs + wave.
            var largePrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(Path.Combine(PrefabsDir, "Asteroid_Large.prefab"));
            var mediumPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path.Combine(PrefabsDir, "Asteroid_Medium.prefab"));
            var smallPrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(Path.Combine(PrefabsDir, "Asteroid_Small.prefab"));
            var waveAssets = new[]
            {
                AssetDatabase.LoadAssetAtPath<WaveConfig>(Path.Combine(WavesDir, "Wave1.asset")),
                AssetDatabase.LoadAssetAtPath<WaveConfig>(Path.Combine(WavesDir, "Wave2.asset")),
                AssetDatabase.LoadAssetAtPath<WaveConfig>(Path.Combine(WavesDir, "Wave3.asset")),
                AssetDatabase.LoadAssetAtPath<WaveConfig>(Path.Combine(WavesDir, "Wave4.asset")),
                AssetDatabase.LoadAssetAtPath<WaveConfig>(Path.Combine(WavesDir, "Wave5.asset")),
            };

            if (largePrefab == null || mediumPrefab == null || smallPrefab == null || waveAssets[0] == null)
            {
                Debug.LogError("[Telekinetic] Required assets missing. Run 'Generate Asteroid Assets' first.");
                return;
            }

            // Remove old pool / spawner / boundary if any.
            DestroyByName("AsteroidPool");
            DestroyByName("AsteroidSpawner");
            DestroyByName("ArenaBoundary");

            // Pool.
            var poolGo = new GameObject("AsteroidPool");
            var pool = poolGo.AddComponent<AsteroidPool>();
            var soPool = new SerializedObject(pool);
            var entries = soPool.FindProperty("entries");
            entries.ClearArray();
            AppendPoolEntry(entries, AsteroidSize.Large,  largePrefab,  defCap: 20, max: 50);
            AppendPoolEntry(entries, AsteroidSize.Medium, mediumPrefab, defCap: 50, max: 150);
            AppendPoolEntry(entries, AsteroidSize.Small,  smallPrefab,  defCap: 100,max: 300);
            soPool.ApplyModifiedPropertiesWithoutUndo();

            // Spawner.
            var spawnerGo = new GameObject("AsteroidSpawner");
            var spawner = spawnerGo.AddComponent<AsteroidSpawner>();
            var soSp = new SerializedObject(spawner);
            soSp.FindProperty("pool").objectReferenceValue = pool;
            soSp.FindProperty("target").objectReferenceValue = player.transform;
            var waves = soSp.FindProperty("waves");
            waves.arraySize = waveAssets.Length;
            for (int i = 0; i < waveAssets.Length; i++)
                waves.GetArrayElementAtIndex(i).objectReferenceValue = waveAssets[i];
            soSp.FindProperty("autoStart").boolValue = false; // GameManager drives start via OnGameStarted
            soSp.FindProperty("interWavePause").floatValue = 2.5f;
            soSp.ApplyModifiedPropertiesWithoutUndo();

            // Boundary.
            var boundaryGo = new GameObject("ArenaBoundary");
            boundaryGo.transform.position = player.transform.position;
            var sc = boundaryGo.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 80f;
            boundaryGo.AddComponent<ArenaBoundary>();

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Telekinetic] Asteroid pool, spawner and arena boundary placed. Save the scene (Ctrl+S).");
        }

        [MenuItem("Telekinetic/Setup Telekinetic Glove")]
        public static void SetupTelekineticGlove()
        {
            EnsureDir(GloveDir);

            int asteroidLayer = LayerMask.NameToLayer("Asteroid");
            if (asteroidLayer < 0)
            {
                Debug.LogError("[Telekinetic] Layer 'Asteroid' missing.");
                return;
            }

            // 1. GloveSettings asset.
            var settings = CreateOrUpdate<GloveSettings>(Path.Combine(GloveDir, "GloveSettings.asset"), s =>
            {
                s.maxGrabDistance = 50f;
                s.grabRadius = 1.5f;
                s.maxGrabMass = 50f;
                s.grabbableLayers = 1 << asteroidLayer;
                s.holdDistance = 4f;
                s.holdSmoothing = 12f;
                s.maxPullSpeed = 30f;
                s.angularDampingPerSec = 5f;
                s.throwForce = 80f;
                s.throwLockSeconds = 0.1f;
                s.energyMax = 100f;
                s.energyDrainPerSec = 5f;
                s.energyRegenPerSec = 15f;
                s.energyPerThrow = 20f;
            });

            // 2. Find Player.
            var player = GameObject.FindWithTag("Player");
            if (player == null)
            {
                Debug.LogError("[Telekinetic] No object tagged 'Player'. Run 'Build GameScene Player Rig' first.");
                return;
            }

            // 3. Find PlayerInput + CameraTarget.
            var playerInput = player.GetComponent<PlayerInput>();
            if (playerInput == null)
            {
                Debug.LogError("[Telekinetic] PlayerInput missing on Player.");
                return;
            }
            var cameraTarget = player.transform.Find("CameraTarget");
            if (cameraTarget == null)
            {
                Debug.LogError("[Telekinetic] CameraTarget missing under Player.");
                return;
            }

            // 4. Replace existing glove if any.
            var existing = player.GetComponent<TelekineticGlove>();
            if (existing != null) Object.DestroyImmediate(existing);

            var glove = player.AddComponent<TelekineticGlove>();
            var so = new SerializedObject(glove);
            so.FindProperty("playerInput").objectReferenceValue = playerInput;
            so.FindProperty("cameraTransform").objectReferenceValue = cameraTarget;
            so.FindProperty("settings").objectReferenceValue = settings;
            so.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(player.scene);
            Debug.Log("[Telekinetic] TelekineticGlove installed on Player. Save the scene (Ctrl+S).");
        }

        [MenuItem("Telekinetic/Setup Damage System")]
        public static void SetupDamageSystem()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                Debug.LogError("[Telekinetic] No active scene.");
                return;
            }

            var player = GameObject.FindWithTag("Player");
            if (player == null)
            {
                Debug.LogError("[Telekinetic] No object tagged 'Player'.");
                return;
            }

            // ShipHealth on Player root.
            var health = player.GetComponent<ShipHealth>();
            if (health == null) health = player.AddComponent<ShipHealth>();

            // ShipDamageReceiver is no longer used (Phase 6 → Phase 8): the asteroid now
            // applies damage + impulse + ship-hit event itself in Asteroid.OnCollisionEnter,
            // which is reliable regardless of the order in which Unity invokes collision
            // callbacks on the two colliders. Strip any leftover component from a previous
            // setup so it doesn't double-damage.
            var shipBody = player.transform.Find("ShipBody");
            if (shipBody == null)
            {
                Debug.LogError("[Telekinetic] No 'ShipBody' under Player. Run 'Build GameScene Player Rig' first.");
                return;
            }
            var oldReceiver = shipBody.GetComponent<ShipDamageReceiver>();
            if (oldReceiver != null) Object.DestroyImmediate(oldReceiver);

            // Standalone GameManager + ScoreSystem.
            DestroyByName("GameManager");
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gmGo.AddComponent<ScoreSystem>();

            var soGm = new SerializedObject(gm);
            soGm.FindProperty("playerInput").objectReferenceValue = player.GetComponent<PlayerInput>();
            soGm.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Telekinetic] ShipHealth + ShipDamageReceiver + GameManager + ScoreSystem installed. Save the scene (Ctrl+S).");
        }

        [MenuItem("Telekinetic/Setup Narrative")]
        public static void SetupNarrative()
        {
            EnsureDir(NarrativeDir);

            // 1. NarrativeMessage assets.
            var intro1 = CreateMessage("Intro_01", "Прыжковый двигатель повреждён. Мы застряли в астероидном поясе сектора Дельта-7.", 4.5f);
            var intro2 = CreateMessage("Intro_02", "Обнаруживаю плотный поток астероидов. Активирую гравитационную перчатку.", 4f);
            var intro3 = CreateMessage("Intro_03", "Захвати астероид — левая кнопка мыши. Удерживай и бросай в угрозы.", 5f);
            var wave1  = CreateMessage("Wave1",     "Первая волна на подходе. Удачи, пилот.", 3.5f);
            var wave3  = CreateMessage("Wave3",     "Сигнал бедствия передан. До прибытия помощи — продержись.", 4f);
            var wave5  = CreateMessage("Wave5",     "Это последняя волна перед окном для прыжка. Не подведи.", 4.5f);
            var grab   = CreateMessage("FirstGrab", "Отличный захват. Теперь — бросай его в другие астероиды.", 4f);
            var lowHp  = CreateMessage("LowHealth", "Корпус критически повреждён! Будь осторожен!", 3.5f);
            var over   = CreateMessage("GameOver",  "Сигнал... потерян...", 3.5f);
            var won    = CreateMessage("GameWon",   "Окно для прыжка открыто. Уходим домой, пилот.", 4f);

            // 2. Intro sequence.
            var intro = CreateOrUpdate<NarrativeSequence>(Path.Combine(NarrativeDir, "IntroSequence.asset"), s =>
            {
                s.messages.Clear();
                s.messages.Add(intro1);
                s.messages.Add(intro2);
                s.messages.Add(intro3);
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 3. Find NarrativePanel in HUD.
            var scene = EditorSceneManager.GetActiveScene();
            var panelGo = GameObject.Find("NarrativePanel");
            if (panelGo == null)
            {
                Debug.LogError("[Telekinetic] No 'NarrativePanel' under HUD. Run 'Build HUD' first.");
                return;
            }
            var panelGroup = panelGo.GetComponent<CanvasGroup>();
            var speakerLabel = panelGo.transform.Find("SpeakerLabel")?.GetComponent<TMP_Text>();
            var contentText  = panelGo.transform.Find("ContentText")?.GetComponent<TMP_Text>();
            if (panelGroup == null || speakerLabel == null || contentText == null)
            {
                Debug.LogError("[Telekinetic] NarrativePanel is missing CanvasGroup / SpeakerLabel / ContentText.");
                return;
            }

            // 4. NarrativeSystem GameObject with components + bindings.
            DestroyByName("NarrativeSystem");
            var nsGo = new GameObject("NarrativeSystem");
            var audio = nsGo.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.loop = false;

            var system = nsGo.AddComponent<NarrativeSystem>();
            var soSys = new SerializedObject(system);
            soSys.FindProperty("group").objectReferenceValue = panelGroup;
            soSys.FindProperty("speakerLabel").objectReferenceValue = speakerLabel;
            soSys.FindProperty("contentText").objectReferenceValue = contentText;
            soSys.FindProperty("voiceSource").objectReferenceValue = audio;
            soSys.ApplyModifiedPropertiesWithoutUndo();

            var triggers = nsGo.AddComponent<NarrativeTriggers>();
            var soTr = new SerializedObject(triggers);
            soTr.FindProperty("system").objectReferenceValue = system;
            soTr.FindProperty("introSequence").objectReferenceValue = intro;
            soTr.FindProperty("wave1Message").objectReferenceValue = wave1;
            soTr.FindProperty("wave3Message").objectReferenceValue = wave3;
            soTr.FindProperty("wave5Message").objectReferenceValue = wave5;
            soTr.FindProperty("firstGrabMessage").objectReferenceValue = grab;
            soTr.FindProperty("lowHealthMessage").objectReferenceValue = lowHp;
            soTr.FindProperty("gameOverMessage").objectReferenceValue = over;
            soTr.FindProperty("gameWonMessage").objectReferenceValue = won;
            soTr.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Telekinetic] Narrative assets, NarrativeSystem and triggers installed. Save the scene (Ctrl+S).");
        }

        private static NarrativeMessage CreateMessage(string fileName, string text, float duration)
        {
            return CreateOrUpdate<NarrativeMessage>(Path.Combine(NarrativeDir, fileName + ".asset"), m =>
            {
                m.speaker = "ARIA";
                m.text = text;
                m.displayDuration = duration;
            });
        }

        [MenuItem("Telekinetic/Generate VFX Prefabs")]
        public static void GenerateVFXPrefabs()
        {
            EnsureDir(VFXPrefabsDir);
            EnsureDir(MaterialsDir);

            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogError("[Telekinetic] No suitable particle shader found (tried URP Particles Unlit, Particles/Unlit, Sprites/Default).");
                return;
            }
            Debug.Log($"[Telekinetic] Using particle shader: {shader.name}");

            var grabMat      = CreateParticleMaterial("VFX_GrabMaterial.mat",      shader, new Color(0.45f, 0.95f, 1f, 1f), additive: true);
            var explosionMat = CreateParticleMaterial("VFX_ExplosionMaterial.mat", shader, new Color(1f, 0.6f, 0.15f, 1f), additive: true);
            var impactMat    = CreateParticleMaterial("VFX_ImpactMaterial.mat",    shader, new Color(1f, 0.85f, 0.3f, 1f), additive: true);

            CreateGrabFieldPrefab(grabMat);
            CreateExplosionPrefab(explosionMat);
            CreateShipImpactPrefab(impactMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Telekinetic] VFX prefabs and particle materials generated.");
        }

        [MenuItem("Telekinetic/Setup VFX and Audio")]
        public static void SetupVFXAndAudio()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                Debug.LogError("[Telekinetic] No active scene.");
                return;
            }

            var grab      = AssetDatabase.LoadAssetAtPath<GameObject>(Path.Combine(VFXPrefabsDir, "VFX_GrabField.prefab"));
            var explosion = AssetDatabase.LoadAssetAtPath<GameObject>(Path.Combine(VFXPrefabsDir, "VFX_AsteroidExplosion.prefab"));
            var impact    = AssetDatabase.LoadAssetAtPath<GameObject>(Path.Combine(VFXPrefabsDir, "VFX_ShipImpact.prefab"));
            if (grab == null || explosion == null || impact == null)
            {
                Debug.LogError("[Telekinetic] VFX prefabs missing. Run 'Generate VFX Prefabs' first.");
                return;
            }

            // VFXController.
            DestroyByName("VFXController");
            var vfxGo = new GameObject("VFXController");
            var vfx = vfxGo.AddComponent<VFXController>();
            var soVfx = new SerializedObject(vfx);
            soVfx.FindProperty("grabFieldPrefab").objectReferenceValue = grab;
            soVfx.FindProperty("asteroidExplosionPrefab").objectReferenceValue = explosion;
            soVfx.FindProperty("shipImpactPrefab").objectReferenceValue = impact;
            soVfx.ApplyModifiedPropertiesWithoutUndo();

            // AudioManager + 3 sources.
            DestroyByName("AudioManager");
            var amGo = new GameObject("AudioManager");
            var sfxSrc   = amGo.AddComponent<AudioSource>();
            var uiSrc    = amGo.AddComponent<AudioSource>();
            var musicSrc = amGo.AddComponent<AudioSource>();
            sfxSrc.playOnAwake = false; sfxSrc.spatialBlend = 0f;
            uiSrc.playOnAwake = false;  uiSrc.spatialBlend = 0f;
            musicSrc.playOnAwake = false; musicSrc.loop = true; musicSrc.spatialBlend = 0f;
            var am = amGo.AddComponent<AudioManager>();
            var soAm = new SerializedObject(am);
            soAm.FindProperty("sfxSource").objectReferenceValue = sfxSrc;
            soAm.FindProperty("uiSource").objectReferenceValue = uiSrc;
            soAm.FindProperty("musicSource").objectReferenceValue = musicSrc;
            soAm.ApplyModifiedPropertiesWithoutUndo();

            // CinemachineImpulseSource on ShipBody, wired into ShipDamageReceiver.
            var player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                var shipBody = player.transform.Find("ShipBody");
                if (shipBody != null)
                {
                    var src = shipBody.GetComponent<CinemachineImpulseSource>();
                    if (src == null) src = shipBody.gameObject.AddComponent<CinemachineImpulseSource>();

                    var receiver = shipBody.GetComponent<ShipDamageReceiver>();
                    if (receiver != null)
                    {
                        var soR = new SerializedObject(receiver);
                        soR.FindProperty("impulseSource").objectReferenceValue = src;
                        soR.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Telekinetic] VFXController + AudioManager + CinemachineImpulseSource installed.");
        }

        // ---------- VFX prefab builders ----------

        private static Material CreateParticleMaterial(string name, Shader shader, Color color, bool additive)
        {
            var path = Path.Combine(MaterialsDir, name);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", Texture2D.whiteTexture);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", Texture2D.whiteTexture);

            // Force URP unlit particles into a working transparent (additive or alpha) state.
            // Without these tweaks the default is Opaque and the particles render as solid /
            // invisible quads.
            mat.SetFloat("_Surface", 1f);                          // 1 = Transparent
            mat.SetFloat("_Blend", additive ? 2f : 0f);            // 0 Alpha, 2 Additive
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)(additive
                ? UnityEngine.Rendering.BlendMode.One
                : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_ALPHAMODULATE_ON");
            if (additive) mat.EnableKeyword("_ADDITIVE_BLEND");
            else          mat.DisableKeyword("_ADDITIVE_BLEND");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateGrabFieldPrefab(Material mat)
        {
            var go = new GameObject("VFX_GrabField");
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 5f;
            main.loop = true;
            main.startLifetime = 1.2f;
            main.startSpeed = 0.6f;
            main.startSize = 0.12f;
            main.maxParticles = 300;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var emission = ps.emission;
            emission.rateOverTime = 80f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1.4f;
            shape.radiusThickness = 0.3f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.orbitalY = new ParticleSystem.MinMaxCurve(2.5f);
            vel.radial = new ParticleSystem.MinMaxCurve(-0.4f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] {
                    new GradientColorKey(new Color(0.4f, 0.9f, 1f), 0f),
                    new GradientColorKey(new Color(0.7f, 1f, 1f), 1f),
                },
                new[] {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.9f, 0.3f),
                    new GradientAlphaKey(0f, 1f),
                });
            col.color = new ParticleSystem.MinMaxGradient(gradient);

            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;

            PrefabUtility.SaveAsPrefabAsset(go, Path.Combine(VFXPrefabsDir, "VFX_GrabField.prefab"));
            Object.DestroyImmediate(go);
        }

        private static void CreateExplosionPrefab(Material mat)
        {
            var go = new GameObject("VFX_AsteroidExplosion");
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.startLifetime = 1.4f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.5f);
            main.maxParticles = 250;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 90) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] {
                    new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f),
                    new GradientColorKey(new Color(0.9f, 0.4f, 0.15f), 0.4f),
                    new GradientColorKey(new Color(0.25f, 0.12f, 0.05f), 1f),
                },
                new[] {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.8f, 0.6f),
                    new GradientAlphaKey(0f, 1f),
                });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.4f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.5f)));

            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;

            PrefabUtility.SaveAsPrefabAsset(go, Path.Combine(VFXPrefabsDir, "VFX_AsteroidExplosion.prefab"));
            Object.DestroyImmediate(go);
        }

        private static void CreateShipImpactPrefab(Material mat)
        {
            var go = new GameObject("VFX_ShipImpact");
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.3f;
            main.loop = false;
            main.startLifetime = 0.7f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
            main.maxParticles = 100;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 35) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.1f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] {
                    new GradientColorKey(new Color(1f, 0.9f, 0.35f), 0f),
                    new GradientColorKey(new Color(0.6f, 0.25f, 0.1f), 1f),
                },
                new[] {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0f, 1f),
                });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;

            PrefabUtility.SaveAsPrefabAsset(go, Path.Combine(VFXPrefabsDir, "VFX_ShipImpact.prefab"));
            Object.DestroyImmediate(go);
        }

        // ---------- helpers ----------

        private static WaveConfig CreateWave(int waveNumber, int largeCount, int mediumCount, int smallCount, float minSpeed, float maxSpeed, float spawnInterval)
        {
            var path = Path.Combine(WavesDir, $"Wave{waveNumber}.asset");
            return CreateOrUpdate<WaveConfig>(path, w =>
            {
                w.waveNumber = waveNumber;
                w.duration = 30f;
                w.spawnInterval = spawnInterval;
                w.largeCount = largeCount;
                w.mediumCount = mediumCount;
                w.smallCount = smallCount;
                w.minSpeed = minSpeed;
                w.maxSpeed = maxSpeed;
                w.spawnRadius = 60f;
                w.aimJitterDegrees = 3f;
            });
        }

        private static AsteroidConfig CreateConfig(string name, AsteroidSize size, float hp, float mass, float dmg, bool fragments)
        {
            var path = Path.Combine(ConfigsDir, name + ".asset");
            return CreateOrUpdate<AsteroidConfig>(path, c =>
            {
                c.size = size;
                c.health = hp;
                c.mass = mass;
                c.damageToShip = dmg;
                c.impactForceThreshold = 10f;
                c.fragmentsOnDestroy = fragments;
                c.fragmentCount = 3;
            });
        }

        private static GameObject CreateAsteroidPrefab(string name, AsteroidConfig config, float scale)
        {
            int asteroidLayer = LayerMask.NameToLayer("Asteroid");
            if (asteroidLayer < 0)
            {
                Debug.LogError("[Telekinetic] Layer 'Asteroid' missing.");
                return null;
            }

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.layer = asteroidLayer;
            go.transform.localScale = Vector3.one * scale;

            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.linearDamping = 0f;
            rb.angularDamping = 0.05f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var asteroid = go.AddComponent<Asteroid>();
            var so = new SerializedObject(asteroid);
            so.FindProperty("config").objectReferenceValue = config;
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = Path.Combine(PrefabsDir, name + ".prefab");
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static T CreateOrUpdate<T>(string path, System.Action<T> configure) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            configure(asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void SetField(Object obj, string field, Object value)
        {
            var so = new SerializedObject(obj);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureDir(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace("\\", "/");
            var leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureDir(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static void AppendPoolEntry(SerializedProperty array, AsteroidSize size, GameObject prefab, int defCap, int max)
        {
            int idx = array.arraySize;
            array.arraySize = idx + 1;
            var element = array.GetArrayElementAtIndex(idx);
            element.FindPropertyRelative("size").enumValueIndex = (int)size;
            element.FindPropertyRelative("prefab").objectReferenceValue = prefab.GetComponent<Asteroid>();
            element.FindPropertyRelative("defaultCapacity").intValue = defCap;
            element.FindPropertyRelative("maxSize").intValue = max;
        }

        private static void DestroyByName(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }
    }
}
#endif
