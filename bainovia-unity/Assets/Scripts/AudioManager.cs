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
    AudioSource matchBedSource;
    bool blockedLast;
    static bool matchBedPlaying;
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

        BuildProceduralClips();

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

        var bed = new GameObject("MatchBedVoice");
        bed.transform.SetParent(transform, false);
        matchBedSource = bed.AddComponent<AudioSource>();
        matchBedSource.playOnAwake = false;
        matchBedSource.spatialBlend = 0f;
        matchBedSource.loop = true;
        matchBedSource.volume = 0f;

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
    public static void StartMatchBed()
    {
        if (instance != null && instance.matchBedSource != null && instance.matchBedSource.clip != null)
        {
            if (!instance.matchBedSource.isPlaying) instance.matchBedSource.Play();
            matchBedPlaying = true;
        }
    }
    public static void StopMatchBed()
    {
        if (instance != null && instance.matchBedSource != null)
            instance.matchBedSource.Stop();
        matchBedPlaying = false;
    }
    public static bool IsMatchBedPlaying => matchBedPlaying;
    public static float GetClipLength(string id)
    {
        if (instance != null && instance.byId.TryGetValue(id, out var def) && def.clip != null)
            return def.clip.length;
        return 0f;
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
                // Stop match bed on end screen / pause.
                if (matchBedSource != null && matchBedSource.isPlaying) matchBedSource.Stop();
                matchBedPlaying = false;
            }
            else
            {
                // Restart match bed when unblocked.
                if (matchBedSource != null && matchBedSource.clip != null && !matchBedSource.isPlaying)
                {
                    matchBedSource.Play();
                    matchBedPlaying = true;
                }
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

    // ---------------------------------------------------------------- procedural clips (no audio files)

    void BuildProceduralClips()
    {
        // tower_fall: descending tone
        RegisterProcedural("tower_fall", MakeTone(0.6f, 440f, 220f, 0.8f));
        // inhibitor_fall: low rumble
        RegisterProcedural("inhibitor_fall", MakeNoise(0.8f, 0.6f));
        // hero_kill: bright ping
        RegisterProcedural("hero_kill", MakeTone(0.3f, 880f, 880f, 0.9f));
        // own_death: sad descending
        RegisterProcedural("own_death", MakeTone(0.8f, 330f, 110f, 0.9f));
        // ability_refused: short buzz
        RegisterProcedural("ability_refused", MakeBuzz(0.15f, 200f));
        // victory: ascending arpeggio
        RegisterProcedural("victory", MakeArpeggio(new float[] { 523f, 659f, 784f, 1047f }, 0.15f));
        // defeat: sad chord
        RegisterProcedural("defeat", MakeChord(new float[] { 220f, 262f, 330f }, 0.9f));
        // level_up: ascending (reuse arpeggio)
        RegisterProcedural("level_up", MakeArpeggio(new float[] { 392f, 523f, 659f, 784f }, 0.12f));
        // match bed: looping low ambient
        var bedClip = MakeBedLoop(4f);
        RegisterProcedural("match_bed", bedClip);
        if (matchBedSource != null)
        {
            matchBedSource.clip = bedClip;
            matchBedSource.volume = 0.15f * volAmbience;
            matchBedSource.Play();
            matchBedPlaying = true;
        }
    }

    void RegisterProcedural(string id, AudioClip clip)
    {
        if (clip == null) return;
        clip.name = id;
        var def = new ClipDef { id = id, clip = clip, volume = 0.8f, pitchMin = 1f, pitchMax = 1f, minInterval = 0.1f };
        byId[id] = def;
    }

    static AudioClip MakeTone(float dur, float f0, float f1, float amp)
    {
        int sr = 44100;
        int n = Mathf.CeilToInt(dur * sr);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float f = Mathf.Lerp(f0, f1, t / dur);
            float env = 1f - (t / dur);
            env = env * env;
            d[i] = Mathf.Sin(2f * Mathf.PI * f * t) * amp * env;
        }
        var c = AudioClip.Create("tone", n, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    static AudioClip MakeNoise(float dur, float amp)
    {
        int sr = 44100;
        int n = Mathf.CeilToInt(dur * sr);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float env = 1f - (t / dur);
            d[i] = (Random.value * 2f - 1f) * amp * env * env;
        }
        var c = AudioClip.Create("noise", n, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    static AudioClip MakeBuzz(float dur, float freq)
    {
        int sr = 44100;
        int n = Mathf.CeilToInt(dur * sr);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float env = 1f - (t / dur);
            d[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) > 0 ? 1f : -1f) * 0.5f * env;
        }
        var c = AudioClip.Create("buzz", n, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    static AudioClip MakeArpeggio(float[] freqs, float noteDur)
    {
        int sr = 44100;
        int noteN = Mathf.CeilToInt(noteDur * sr);
        int total = noteN * freqs.Length;
        float[] d = new float[total];
        for (int fi = 0; fi < freqs.Length; fi++)
        {
            for (int i = 0; i < noteN; i++)
            {
                float t = i / (float)sr;
                float env = 1f - (i / (float)noteN);
                env = env * env;
                d[fi * noteN + i] = Mathf.Sin(2f * Mathf.PI * freqs[fi] * t) * 0.7f * env;
            }
        }
        var c = AudioClip.Create("arp", total, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    static AudioClip MakeChord(float[] freqs, float dur)
    {
        int sr = 44100;
        int n = Mathf.CeilToInt(dur * sr);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float env = 1f - (t / dur);
            env = env * env;
            float sum = 0f;
            foreach (float f in freqs) sum += Mathf.Sin(2f * Mathf.PI * f * t);
            d[i] = (sum / freqs.Length) * 0.7f * env;
        }
        var c = AudioClip.Create("chord", n, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    static AudioClip MakeBedLoop(float dur)
    {
        int sr = 44100;
        int n = Mathf.CeilToInt(dur * sr);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            // Blue/red alternating pulse: low drone + slow sine
            float drone = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.3f;
            float pulse = Mathf.Sin(2f * Mathf.PI * 0.25f * t) * 0.5f + 0.5f;
            float high = Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.1f * pulse;
            d[i] = (drone + high) * 0.4f;
        }
        var c = AudioClip.Create("bed", n, 1, sr, false);
        c.SetData(d, 0);
        return c;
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
