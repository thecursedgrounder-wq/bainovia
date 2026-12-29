using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central audio manager. Plays placeholder SFX by id through a small voice
/// pool with per-clip rate limits and random pitch. Runs three buses:
///   Master   -> AudioListener.volume (scales everything)
///   SFX      -> one-shot voices (UI sounds + combat/enemy sounds)
///   Ambience -> looping wind bed, ducked while a menu / pause screen is open
/// Volumes follow the journal Settings tab sliders (GameMenuUI calls SetVolumes).
/// Gameplay sounds stop cleanly when a menu or pause/defeat/ending screen opens;
/// UI sounds and the ambience bed keep playing.
/// </summary>
public class AudioManager : MonoBehaviour
{
    [System.Serializable]
    public class ClipDef
    {
        public string id;
        public AudioClip clip;
        public float volume = 1f;
        public float pitchMin = 1f;
        public float pitchMax = 1f;
        public float minInterval = 0f;   // seconds between repeats of the same id (0 = no limit)
    }

    [Header("Clip table (wired by the scene builder)")]
    public ClipDef[] clips;

    [Header("Ambience")]
    public string ambienceId = "wind_loop";
    public float ambienceVolume = 0.7f;
    public float menuAmbienceDuck = 0.4f;

    static AudioManager instance;
    static readonly HashSet<string> playedIds = new HashSet<string>();
    public static IReadOnlyCollection<string> PlayedIds => playedIds;

    // Bus levels live in statics so values set before this component wakes up
    // (GameMenuUI.Start) are applied as soon as the manager is ready.
    static float volMaster = 0.8f;
    static float volSfx = 1f;
    static float volAmbience = 0.7f;

    const int VoiceCount = 10;
    readonly Dictionary<string, ClipDef> byId = new Dictionary<string, ClipDef>();
    readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
    readonly HashSet<string> warnedMissing = new HashSet<string>();
    AudioSource[] voices;
    float[] voiceBaseVolume;
    bool[] voiceIsUi;
    int nextVoice;
    AudioSource ambienceSource;
    bool blockedLast;
    static bool muted;
    static float savedMaster = 0.8f;
    public static bool IsMuted => muted;

    void Awake()
    {
        instance = this;
        byId.Clear();
        if (clips != null)
            foreach (var c in clips)
                if (c != null && !string.IsNullOrEmpty(c.id)) byId[c.id] = c;

        voices = new AudioSource[VoiceCount];
        voiceBaseVolume = new float[VoiceCount];
        voiceIsUi = new bool[VoiceCount];
        for (int i = 0; i < VoiceCount; i++)
        {
            var go = new GameObject("SfxVoice" + i);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = false;
            src.volume = 0f;
            voices[i] = src;
        }

        var amb = new GameObject("AmbienceVoice");
        amb.transform.SetParent(transform, false);
        ambienceSource = amb.AddComponent<AudioSource>();
        ambienceSource.playOnAwake = false;
        ambienceSource.spatialBlend = 0f;
        ambienceSource.loop = true;
        ambienceSource.volume = 0f;

        if (byId.TryGetValue(ambienceId, out var ambDef) && ambDef.clip != null)
        {
            ambienceSource.clip = ambDef.clip;
            ambienceSource.Play();
        }
        else
        {
            Debug.LogWarning("AudioManager: ambience clip missing for id '" + ambienceId + "'.");
        }

        ApplyNow();
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // ---------------------------------------------------------------- public API

    /// <summary>Play a sound by id. volumeScale multiplies the clip's base volume.</summary>
    public static void Play(string id, float volumeScale = 1f)
    {
        if (instance != null) instance.PlayInternal(id, volumeScale);
    }

    /// <summary>Set the Master / SFX / Ambience bus levels (0..1).</summary>
    public static void SetVolumes(float master, float sfx, float ambience)
    {
        volMaster = Mathf.Clamp01(master);
        volSfx = Mathf.Clamp01(sfx);
        volAmbience = Mathf.Clamp01(ambience);
        if (instance != null) instance.ApplyNow();
    }

    public static bool IsPlaying(string id)
    {
        if (instance == null) return false;
        var v = instance.voices;
        if (v == null) return false;
        foreach (var src in v)
            if (src != null && src.isPlaying && src.clip != null && src.clip.name == id) return true;
        return false;
    }

    public static float MasterVolume => volMaster;

    public static void StopAmbience()
    {
        if (instance != null && instance.ambienceSource != null)
            instance.ambienceSource.Stop();
    }
    public static float SfxVolume => volSfx;
    public static float AmbienceVolume => volAmbience;

    // ---------------------------------------------------------------- internals

    static bool IsBlocked => GameMenuUI.IsOpen || GameScreensUI.IsBlocking;

    static bool AllowsWhileBlocked(string id)
    {
        return id.StartsWith("ui_") || id == "hero_death";
    }

    void PlayInternal(string id, float volumeScale)
    {
        if (string.IsNullOrEmpty(id)) return;
        // UI sounds and the death sting / ambience bed stay active while a screen
        // is up; all other gameplay sounds are blocked and cut off.
        bool isUi = AllowsWhileBlocked(id);
        if (!isUi && IsBlocked) return;           // gameplay sounds never play while a menu/pause/screen is open
        if (!byId.TryGetValue(id, out var def) || def.clip == null)
        {
            if (warnedMissing.Add(id))
                Debug.LogWarning("AudioManager: missing clip for id '" + id + "'.");
            return;
        }

        float now = Time.unscaledTime;
        if (def.minInterval > 0f && lastPlayed.TryGetValue(id, out float last) && now - last < def.minInterval)
            return;
        lastPlayed[id] = now;
        playedIds.Add(id);

        int slot = PickVoice();
        var src = voices[slot];
        src.Stop();
        src.clip = def.clip;
        float baseVol = Mathf.Clamp01(def.volume * volumeScale);
        voiceBaseVolume[slot] = baseVol;
        voiceIsUi[slot] = isUi;
        src.volume = baseVol * volSfx;
        float pMin = def.pitchMin > 0f ? def.pitchMin : 1f;
        float pMax = def.pitchMax > 0f ? def.pitchMax : 1f;
        src.pitch = pMax > pMin ? Random.Range(pMin, pMax) : pMin;
        src.Play();
    }

    int PickVoice()
    {
        for (int i = 0; i < voices.Length; i++)
        {
            int idx = (nextVoice + i) % voices.Length;
            if (!voices[idx].isPlaying) { nextVoice = (idx + 1) % voices.Length; return idx; }
        }
        int slot = nextVoice;
        nextVoice = (nextVoice + 1) % voices.Length;
        return slot;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            if (muted)
            {
                muted = false;
                volMaster = savedMaster;
            }
            else
            {
                muted = true;
                savedMaster = volMaster;
                volMaster = 0f;
            }
            ApplyNow();
            Debug.Log("Audio muted=" + muted);
        }
        bool blocked = IsBlocked;
        if (blocked != blockedLast)
        {
            if (blocked)
            {
                // Cut off gameplay sounds cleanly when a menu / pause / screen opens.
                for (int i = 0; i < voices.Length; i++)
                    if (voices[i] != null && voices[i].isPlaying && !voiceIsUi[i]) voices[i].Stop();
                lastPlayed.Clear();
            }
            blockedLast = blocked;
            ApplyNow();   // snap the ambience bus to its ducked / full level right away
            return;
        }
        blockedLast = blocked;

        float ambTarget = volAmbience * ambienceVolume * (blocked ? menuAmbienceDuck : 1f);
        if (ambienceSource != null)
            ambienceSource.volume = Mathf.MoveTowards(ambienceSource.volume, ambTarget, Time.unscaledDeltaTime * 1.5f);
    }

    void ApplyNow()
    {
        AudioListener.volume = volMaster;
        if (ambienceSource != null)
            ambienceSource.volume = volAmbience * ambienceVolume * (IsBlocked ? menuAmbienceDuck : 1f);
        if (voices != null)
            for (int i = 0; i < voices.Length; i++)
                if (voices[i] != null) voices[i].volume = voiceBaseVolume[i] * volSfx;
    }
}
