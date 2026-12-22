using UnityEngine;

public sealed partial class ScratchIntroAudio
{
    private const float FadeOutSeconds = .45f;
    private const float FadeInSeconds = .22f;
    private AudioClip[] ticketTracks;
    private int requestedArrangement, currentArrangement;
    private float arrangementFade = 1f;

    private void PrepareTicketMusic()
    {
        ticketTracks = new[] { Clip("Noir_Classico"), Clip("Noir_Fortunato"), Clip("Noir_Dorato") };
        music.clip = ticketTracks[0];
    }

    private static bool IsUnavailable(AudioClip clip) => clip == null || clip.loadState == AudioDataLoadState.Failed;
    private static bool IsReady(AudioClip clip) => clip != null && clip.loadState == AudioDataLoadState.Loaded;

    private void TryStartTicketMusic()
    {
        AudioClip requested = ticketTracks[requestedArrangement];
        if (IsUnavailable(requested))
        {
            Debug.LogWarning($"Scratchaholic: soundtrack for tier {requestedArrangement} is unavailable.", this);
            requestedArrangement = 0;
            requested = ticketTracks[0];
            if (IsUnavailable(requested))
            {
                musicRequested = false;
                return;
            }
        }
        // The browser decodes asynchronously; keep the intro silent until the track is ready.
        if (!IsReady(requested)) return;
        currentArrangement = requestedArrangement;
        musicStarted = true;
        musicFade = 0f;
        arrangementFade = 1f;
        PlayTicketTrack(requested);
    }

    private void PlayTicketTrack(AudioClip clip)
    {
        // One source: never play two unrelated tunes together, even during transitions.
        music.Stop();
        music.volume = 0f;
        music.clip = clip;
        music.Play();
    }

    private void StopTicketMusic()
    {
        music.Stop();
        requestedArrangement = currentArrangement = 0;
        arrangementFade = 1f;
    }

    private static int TicketArrangement(ScratchGameManager.TicketKind kind) =>
        kind == ScratchGameManager.TicketKind.Gold ? 2 :
        kind == ScratchGameManager.TicketKind.Fortunato ? 1 : 0;

    internal void OnTicketMusicStarted(ScratchGameManager.TicketKind kind)
    {
        int arrangement = TicketArrangement(kind);
        if (arrangement > requestedArrangement) requestedArrangement = arrangement;
    }

    // Keep the highest tier played in this run; a new slot starts on Classico.
    internal void RestoreTicketMusic(bool playedGold, bool playedFortunato) =>
        requestedArrangement = playedGold ? 2 : playedFortunato ? 1 : 0;

    private bool TickTicketMusic(float delta)
    {
        if (!musicStarted) return false;
        float previousFade = arrangementFade;
        if (currentArrangement != requestedArrangement)
        {
            AudioClip next = ticketTracks[requestedArrangement];
            if (IsUnavailable(next))
            {
                Debug.LogWarning($"Scratchaholic: soundtrack for tier {requestedArrangement} is unavailable.", this);
                requestedArrangement = currentArrangement;
            }
            else if (IsReady(next))
            {
                arrangementFade = Mathf.MoveTowards(arrangementFade, 0f, delta / FadeOutSeconds);
                if (arrangementFade == 0f)
                {
                    currentArrangement = requestedArrangement;
                    PlayTicketTrack(next);
                    return true;
                }
                return previousFade != arrangementFade;
            }
        }
        arrangementFade = Mathf.MoveTowards(arrangementFade, 1f, delta / FadeInSeconds);
        return previousFade != arrangementFade;
    }

    private void ApplyTicketMusicVolume(float gain) =>
        music.volume = .65f * gain * Mathf.SmoothStep(0f, 1f, arrangementFade);
}