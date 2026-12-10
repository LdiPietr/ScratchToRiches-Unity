using UnityEngine;

// One listener and one music transport survive the CRT-to-game scene handoff.
[DisallowMultipleComponent]
public sealed partial class ScratchIntroAudio : MonoBehaviour
{
    private static ScratchIntroAudio instance;
    private static readonly float[] FootfallTimes = { .025f, .20f, .43f, .67f };
    private AudioSource sfx, ambience, music, deleteHold;
    private AudioClip menuFoil, playFoil, menuTear, menuFlutter, menuTap, menuWarning;
    private AudioClip[] steps;
    private AudioClip powerSwitch, boot, settle, channel, ticket;
    private float ambienceTarget, ambienceLevel, musicFade;
    private bool musicStarted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance() => instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize() => GetOrCreate();

    internal static ScratchIntroAudio GetOrCreate()
    {
        if (instance != null) return instance;

        // Play Mode script reload clears statics, not the persistent audio object.
        instance = FindAnyObjectByType<ScratchIntroAudio>();
        if (instance != null) return instance;
        return new GameObject("Scratchaholic Audio").AddComponent<ScratchIntroAudio>();
    }

    private static AudioClip Clip(string name) => Resources.Load<AudioClip>("Audio/Intro/" + name);

    private static AudioClip MenuClip(string name) => Resources.Load<AudioClip>("Audio/Menu/" + name);

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        gameObject.AddComponent<AudioListener>();
        sfx = MakeSource(false);
        ambience = MakeSource(true);
        music = MakeSource(true);
        deleteHold = MakeSource(false);
        deleteHold.clip = MenuClip("Menu_DeleteHold");
        menuFoil = MenuClip("Menu_Foil");
        playFoil = MenuClip("Play_Foil");
        menuTear = MenuClip("Menu_Tear");
        menuFlutter = MenuClip("Menu_Flutter");
        menuTap = MenuClip("Menu_Tap");
        menuWarning = MenuClip("Menu_Warning");
        ambience.clip = Clip("Electronic_Bed");
        music.clip = Clip("Tavolo_Noir");
        PrepareTicketMusic();
        steps = new[] { Clip("Carpet_Approach_01"), Clip("Carpet_Approach_02"),
            Clip("Carpet_Approach_03"), Clip("Carpet_Approach_04") };
        powerSwitch = Clip("CRT_Switch");
        boot = Clip("CRT_Boot");
        settle = Clip("CRT_Settle");
        channel = Clip("CRT_Channel");
        ticket = Clip("Ticket_Land");
        PrepareGameplayAudio();
        ApplyVolumes();
    }

    private void OnEnable()
    {
        if (instance == null) instance = this;
        if (instance == this) ScratchOptionsMenu.AudioSettingsChanged += ApplyVolumes;
    }

    private void OnDisable() => ScratchOptionsMenu.AudioSettingsChanged -= ApplyVolumes;

    private AudioSource MakeSource(bool loop)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        return source;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    internal void BeginIntro()
    {
        StopMusicLayers();
        musicStarted = false;
        poweringOff = false;
        musicFade = 0f;
        sfx.Stop();
        ambienceLevel = 0f;
        ambienceTarget = .82f;
        ApplyVolumes();
        if (ambience.clip != null && !ambience.isPlaying) ambience.Play();
    }

    internal void ApplyFootfalls(float travelProgress, ref int next)
    {
        // If a frame skips multiple cues, keep only the latest footfall.
        int crossed = -1;
        while (next < FootfallTimes.Length && travelProgress >= FootfallTimes[next])
            crossed = next++;
        if (crossed >= 0) Play(steps[crossed]);
    }

    internal void PressSwitch() => Play(powerSwitch);

    internal void PowerOn()
    {
        ambienceTarget = 1f;
        Play(boot);
    }

    internal void SettleTube() => Play(settle);
    internal void ChangeIntroChannel() => Play(channel);
    internal void LandTicket() => Play(ticket);
    internal void FlutterTicket() => Play(menuFlutter, .65f);
    internal void ScratchMenuFoil() => Play(menuFoil, .78f);
    internal void FoilContact() => Play(menuTap, .95f);
    internal void MenuChannel() => Play(channel, .62f);
    internal void SaveWarning() => Play(menuWarning, .72f);
    internal void TearDeletedSlot() => Play(menuTear, .78f);

    internal void StartDeleteHold()
    {
        if (deleteHold.clip != null) deleteHold.Play();
    }

    internal void StopDeleteHold() => deleteHold.Stop();

    internal void EnsureTableMusic()
    {
        ambienceTarget = 0f;
        if (musicStarted || music.clip == null) return;
        musicStarted = true;
        musicFade = 0f;
        ApplyVolumes();
        StartMusicLayers();
    }

    private void Play(AudioClip clip, float gain = 1f)
    {
        if (clip != null) sfx.PlayOneShot(clip, gain);
    }

    private void Update()
    {
        var previousAmbience = ambienceLevel;
        var previousFade = musicFade;
        float delta = Time.unscaledDeltaTime;
        ambienceLevel = Mathf.MoveTowards(ambienceLevel, ambienceTarget, delta * 2.8f);
        if (musicStarted) musicFade = Mathf.MoveTowards(musicFade, poweringOff ? 0f : 1f, delta * (poweringOff ? 3f : 10f));
        bool arrangementChanged = TickTicketMusic(delta);
        TickFoilAudio();
        if (ambienceLevel == 0f && ambienceTarget == 0f && ambience.isPlaying) ambience.Stop();
        if (ambienceLevel != previousAmbience || musicFade != previousFade || arrangementChanged) ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        sfx.volume = ScratchOptionsMenu.SfxGain;
        coinTransferSource.volume = .34f * ScratchOptionsMenu.SfxGain;
        deleteHold.volume = .60f * ScratchOptionsMenu.SfxGain;
        ApplyFoilGain();
        ambience.volume = ambienceLevel * ScratchOptionsMenu.SfxGain;
        music.volume = .65f * musicFade * ScratchOptionsMenu.MusicGain;
        ApplyTicketMusicVolumes(music.volume);
    }
}
