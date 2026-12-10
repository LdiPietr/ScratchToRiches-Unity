using System;
using UnityEngine;

public sealed partial class ScratchIntroAudio
{
    // Tavolo Noir is eight 4/4 bars at 96 BPM. All layers share its 20 s loop.
    private const double BarSeconds = 2.5;
    private const double StartLead = .15;
    private AudioSource musicBass, musicPiano;
    private double musicOrigin, arrangementAt = double.PositiveInfinity;
    private int requestedArrangement, currentArrangement;
    private float bassBlend, pianoBlend;

    private void PrepareTicketMusic()
    {
        musicBass = MakeSource(true);
        musicPiano = MakeSource(true);
        musicBass.clip = AlignedMusicLayer("Tavolo_Noir_Fortunato");
        musicPiano.clip = AlignedMusicLayer("Tavolo_Noir_Dorato");
    }

    private AudioClip AlignedMusicLayer(string name)
    {
        var clip = Clip(name);
        return clip != null && music.clip != null && clip.samples == music.clip.samples &&
            clip.frequency == music.clip.frequency ? clip : null;
    }

    private void StartMusicLayers()
    {
        musicOrigin = AudioSettings.dspTime + StartLead;
        music.PlayScheduled(musicOrigin);
        if (musicBass.clip != null) musicBass.PlayScheduled(musicOrigin);
        if (musicPiano.clip != null) musicPiano.PlayScheduled(musicOrigin);
    }

    private void StopMusicLayers()
    {
        music.Stop();
        musicBass.Stop();
        musicPiano.Stop();
        requestedArrangement = currentArrangement = 0;
        arrangementAt = double.PositiveInfinity;
        bassBlend = pianoBlend = 0f;
    }

    private static int TicketArrangement(ScratchGameManager.TicketKind kind) =>
        kind == ScratchGameManager.TicketKind.Gold ? 2 :
        kind == ScratchGameManager.TicketKind.Fortunato ? 1 : 0;

    internal void OnTicketMusicStarted(ScratchGameManager.TicketKind kind)
    {
        int arrangement = TicketArrangement(kind);
        if (arrangement > requestedArrangement) RequestArrangement(arrangement);
    }

    // New slots start on Classico; old slots recover the highest tier actually played
    // using existing counters. A currently pending ticket reports through BeginTicket.
    internal void RestoreTicketMusic(bool playedGold, bool playedFortunato) =>
        RequestArrangement(playedGold ? 2 : playedFortunato ? 1 : 0);

    private void RequestArrangement(int arrangement)
    {
        if (arrangement == requestedArrangement) return;
        requestedArrangement = arrangement;
        if (!musicStarted)
        {
            currentArrangement = arrangement;
            bassBlend = arrangement >= 1 ? 1f : 0f;
            pianoBlend = arrangement >= 2 ? 1f : 0f;
            return;
        }
        double elapsed = AudioSettings.dspTime - musicOrigin;
        arrangementAt = musicOrigin + Math.Max(0, Math.Floor(elapsed / BarSeconds) + 1) * BarSeconds;
    }

    private bool TickTicketMusic(float delta)
    {
        if (!musicStarted) return false;
        if (AudioSettings.dspTime >= arrangementAt)
        {
            currentArrangement = requestedArrangement;
            arrangementAt = double.PositiveInfinity;
        }
        float previousBass = bassBlend, previousPiano = pianoBlend;
        bassBlend = Mathf.MoveTowards(bassBlend, currentArrangement >= 1 ? 1f : 0f, delta * 6f);
        pianoBlend = Mathf.MoveTowards(pianoBlend, currentArrangement >= 2 ? 1f : 0f, delta * 6f);
        return previousBass != bassBlend || previousPiano != pianoBlend;
    }

    private void ApplyTicketMusicVolumes(float gain)
    {
        musicBass.volume = gain * bassBlend;
        musicPiano.volume = gain * pianoBlend;
    }
}
