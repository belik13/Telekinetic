using Telekinetic.Asteroids;
using Telekinetic.Core;
using UnityEngine;

namespace Telekinetic.Audio
{
    /// <summary>
    /// Simple AudioSource-based SFX/music manager. Subscribes to <see cref="GameEvents"/>
    /// and plays the configured clip for each beat. Master / SFX / Music volumes are
    /// persisted to PlayerPrefs.
    /// </summary>
    [DisallowMultipleComponent]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Sources")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource uiSource;
        [SerializeField] private AudioSource musicSource;

        [Header("Default clips (assign in inspector when audio assets are imported)")]
        [SerializeField] private AudioClip grabClip;
        [SerializeField] private AudioClip throwClip;
        [SerializeField] private AudioClip impactClip;
        [SerializeField] private AudioClip explosionClip;
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField] private AudioClip ambientMusic;

        private const string MasterPref = "tk_volume_master";
        private const string SfxPref    = "tk_volume_sfx";
        private const string MusicPref  = "tk_volume_music";

        public float MasterVolume { get; private set; } = 1f;
        public float SfxVolume    { get; private set; } = 1f;
        public float MusicVolume  { get; private set; } = 0.5f;

        private void Awake()
        {
            Instance = this;
            MasterVolume = PlayerPrefs.GetFloat(MasterPref, 1f);
            SfxVolume    = PlayerPrefs.GetFloat(SfxPref,    1f);
            MusicVolume  = PlayerPrefs.GetFloat(MusicPref,  0.5f);
            ApplyVolumes();
        }

        private void OnEnable()
        {
            GameEvents.OnAsteroidGrabbed   += HandleGrabbed;
            GameEvents.OnAsteroidThrown    += HandleThrown;
            GameEvents.OnAsteroidShattered += HandleShattered;
            GameEvents.OnShipHit           += HandleShipHit;
        }

        private void OnDisable()
        {
            GameEvents.OnAsteroidGrabbed   -= HandleGrabbed;
            GameEvents.OnAsteroidThrown    -= HandleThrown;
            GameEvents.OnAsteroidShattered -= HandleShattered;
            GameEvents.OnShipHit           -= HandleShipHit;
        }

        private void Start()
        {
            if (ambientMusic != null) PlayMusic(ambientMusic);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---------- public API ----------

        public void PlaySFX(AudioClip clip, Vector3 position)
        {
            if (clip == null || sfxSource == null) return;
            // PlayClipAtPoint creates a temporary AudioSource at world position — gives
            // free spatialisation without a pool.
            AudioSource.PlayClipAtPoint(clip, position, SfxVolume * MasterVolume);
        }

        public void PlayUI(AudioClip clip)
        {
            if (clip == null || uiSource == null) return;
            uiSource.PlayOneShot(clip, SfxVolume * MasterVolume);
        }

        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (clip == null || musicSource == null) return;
            musicSource.clip = clip;
            musicSource.loop = loop;
            musicSource.volume = MusicVolume * MasterVolume;
            musicSource.Play();
        }

        public void SetMasterVolume(float v) { MasterVolume = Mathf.Clamp01(v); PlayerPrefs.SetFloat(MasterPref, MasterVolume); ApplyVolumes(); }
        public void SetSfxVolume(float v)    { SfxVolume    = Mathf.Clamp01(v); PlayerPrefs.SetFloat(SfxPref,    SfxVolume);    ApplyVolumes(); }
        public void SetMusicVolume(float v)  { MusicVolume  = Mathf.Clamp01(v); PlayerPrefs.SetFloat(MusicPref,  MusicVolume);  ApplyVolumes(); }

        // ---------- handlers ----------

        private void HandleGrabbed(Asteroid a)   => PlaySFX(grabClip,      a.transform.position);
        private void HandleThrown(Asteroid a)    => PlaySFX(throwClip,     a.transform.position);
        private void HandleShattered(Asteroid a) => PlaySFX(explosionClip, a.transform.position);
        private void HandleShipHit(Vector3 pos)  => PlaySFX(impactClip,    pos);

        private void ApplyVolumes()
        {
            if (musicSource != null) musicSource.volume = MusicVolume * MasterVolume;
        }
    }
}
