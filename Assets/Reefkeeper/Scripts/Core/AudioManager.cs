using UnityEngine;

/// <summary>
/// SINGLETON. Plays the ambient underwater loop and all sound effects.
/// If no AudioClips are assigned, it generates simple sounds in code, so no audio files are needed.
/// The ambience drops in pitch when reef health is low (mood change).
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Optional clips (generated sounds are used when empty)")]
    public AudioClip ambientLoop;
    public AudioClip actionClip, warningClip, birthClip, deathClip, winClip, loseClip;

    [Range(0f, 1f)] public float musicVolume = 0.35f;
    [Range(0f, 1f)] public float sfxVolume = 0.6f;

    AudioSource music, sfx;
    float lastDeathSound, lastBirthSound;
    const int Rate = 22050;

    void Awake()
    {
        if (Instance != null && Instance != this && Instance.isActiveAndEnabled) { Destroy(this); return; }
        Instance = this;

        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;
        music.volume = musicVolume;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        if (!ambientLoop) ambientLoop = MakeAmbient();
        if (!actionClip) actionClip = MakeNotes("Action", new[] { 660f, 880f }, 0.06f, 0.5f);
        if (!warningClip) warningClip = MakeNotes("Warning", new[] { 523f, 392f, 523f, 392f }, 0.13f, 0.5f);
        if (!birthClip) birthClip = MakeNotes("Birth", new[] { 990f, 1320f }, 0.05f, 0.3f);
        if (!deathClip) deathClip = MakeNotes("Death", new[] { 220f, 165f }, 0.08f, 0.35f);
        if (!winClip) winClip = MakeNotes("Win", new[] { 523f, 659f, 784f, 1046f }, 0.16f, 0.5f);
        if (!loseClip) loseClip = MakeNotes("Lose", new[] { 392f, 330f, 262f, 196f }, 0.2f, 0.5f);

        music.clip = ambientLoop;
        music.Play();
    }

    void OnEnable()
    {
        EventBus.ActionPerformed += OnAction;
        EventBus.EventWarning += OnWarning;
        EventBus.EventTriggered += OnEventTriggered;
        EventBus.CreatureDied += OnDied;
        EventBus.CreatureBorn += OnBorn;
        EventBus.GameWon += OnWon;
        EventBus.GameLost += OnLost;
        EventBus.ReefHealthChanged += OnReefHealth;
    }

    void OnDisable()
    {
        EventBus.ActionPerformed -= OnAction;
        EventBus.EventWarning -= OnWarning;
        EventBus.EventTriggered -= OnEventTriggered;
        EventBus.CreatureDied -= OnDied;
        EventBus.CreatureBorn -= OnBorn;
        EventBus.GameWon -= OnWon;
        EventBus.GameLost -= OnLost;
        EventBus.ReefHealthChanged -= OnReefHealth;
        if (Instance == this) Instance = null;
    }

    public void Play(AudioClip clip, float volume = 1f)
    {
        if (clip && sfx) sfx.PlayOneShot(clip, sfxVolume * volume);
    }

    void OnAction(ReefAction a) => Play(actionClip);
    void OnWarning(string name, int day) => Play(warningClip);
    void OnEventTriggered(string name) => Play(warningClip, 0.8f);

    void OnDied(Creature c, DeathCause cause)
    {
        if (Time.unscaledTime - lastDeathSound < 0.25f) return;
        lastDeathSound = Time.unscaledTime;
        Play(deathClip, 0.5f);
    }

    void OnBorn(Creature c)
    {
        if (Time.unscaledTime - lastBirthSound < 0.25f) return;
        lastBirthSound = Time.unscaledTime;
        Play(birthClip, 0.5f);
    }

    void OnWon() { if (music) music.volume = musicVolume * 0.5f; Play(winClip); }
    void OnLost(string reason) { if (music) music.volume = musicVolume * 0.5f; Play(loseClip); }

    void OnReefHealth(float health)
    {
        if (!music) return;
        bool low = health < 30f;
        music.pitch = low ? 0.8f : 1f;
        music.volume = musicVolume * (low ? 0.8f : 1f);
    }

    // ---------------- generated sounds ----------------

    static AudioClip MakeNotes(string name, float[] freqs, float noteSeconds, float volume)
    {
        int perNote = Mathf.CeilToInt(noteSeconds * Rate);
        var data = new float[perNote * freqs.Length + Rate / 20];
        for (int n = 0; n < freqs.Length; n++)
        {
            for (int i = 0; i < perNote; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, t / 0.005f) * Mathf.Exp(-t * 18f);
                float s = Mathf.Sin(2f * Mathf.PI * freqs[n] * t) + 0.25f * Mathf.Sin(4f * Mathf.PI * freqs[n] * t);
                data[n * perNote + i] += s * env * volume * 0.6f;
            }
        }
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>An 8-second seamless underwater drone with a few soft bubble "pops".</summary>
    static AudioClip MakeAmbient()
    {
        const float seconds = 8f;
        int count = (int)(seconds * Rate);
        var data = new float[count];
        float twoPi = 2f * Mathf.PI;
        float[] pops = { 1.3f, 3.7f, 6.1f, 7.2f };

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            float s = 0.25f * Mathf.Sin(twoPi * 55f * t) * (0.6f + 0.4f * Mathf.Sin(twoPi * 0.25f * t));
            s += 0.15f * Mathf.Sin(twoPi * 82.5f * t) * (0.6f + 0.4f * Mathf.Sin(twoPi * 0.125f * t + 1f));
            s += 0.08f * Mathf.Sin(twoPi * 110f * t + 0.5f * Mathf.Sin(twoPi * 0.5f * t));

            foreach (float p in pops)
            {
                float dt = t - p;
                if (dt >= 0f && dt < 0.08f)
                    s += 0.12f * Mathf.Sin(twoPi * (600f + 2500f * dt) * dt) * Mathf.Exp(-dt * 50f);
            }
            data[i] = s * 0.6f;
        }
        var clip = AudioClip.Create("Ambient", count, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
