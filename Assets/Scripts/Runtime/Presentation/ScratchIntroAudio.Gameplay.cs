using UnityEngine;

// Gameplay cues share the intro's persistent transport and the user's volume settings.
public sealed partial class ScratchIntroAudio
{
    private AudioClip cloth, powerOff, coin, foilB, foilLift, inspection, titanHit, blocked, finale;
    private AudioClip[] winMotifs;
    private AudioSource foilSource;
    private bool poweringOff, alternateFoil;
    private float nextFoilStroke, lastFoilMotion = -1f, foilGain;

    private static AudioClip GameClip(string name) => Resources.Load<AudioClip>("Audio/Gameplay/" + name);

    private void PrepareGameplayAudio()
    {
        foilSource = MakeSource(false);
        cloth = GameClip("Curtain"); powerOff = GameClip("CRT_Off"); coin = GameClip("Coin");
        foilB = GameClip("Foil_B"); foilLift = GameClip("Foil_Lift"); inspection = GameClip("Inspection");
        titanHit = GameClip("Titan"); blocked = GameClip("Blocked"); finale = GameClip("Finale");
        winMotifs = new[] { GameClip("Pair"), GameClip("Triple"), GameClip("Poker"), GameClip("Five") };
    }

    private void ApplyFoilGain() => foilSource.volume = foilGain * ScratchOptionsMenu.SfxGain;

    internal void ScratchGameFoil(float step, bool titan)
    {
        float now = Time.unscaledTime;
        lastFoilMotion = now;
        float motion = Mathf.Clamp01(step / 14f);
        foilGain = Mathf.Lerp(.36f,.69f,motion) * (titan ? 1.12f : 1f);
        ApplyFoilGain();
        if (now < nextFoilStroke) return;
        var clip = alternateFoil && foilB != null ? foilB : playFoil;
        if (clip == null) return;
        alternateFoil = !alternateFoil;
        foilSource.pitch = Mathf.Lerp(.92f,1.14f,motion) * (titan ? .8f : 1f);
        foilSource.clip = clip;
        foilSource.Play();
        nextFoilStroke = now + clip.length / foilSource.pitch;
    }

    internal static void EndFoilGesture()
    {
        if (instance == null) return;
        instance.lastFoilMotion = -1f;
        instance.nextFoilStroke = 0f;
    }

    private void TickFoilAudio()
    {
        if (!foilSource.isPlaying || Time.unscaledTime-lastFoilMotion <= .10f) return;
        foilGain = Mathf.MoveTowards(foilGain,0f,Time.unscaledDeltaTime*24f);
        ApplyFoilGain();
        if (foilGain <= 0f) foilSource.Stop();
    }

    internal void Curtain() => Play(cloth,.72f);
    internal void OptionStep() => Play(menuTap,.90f);
    internal void PreviewEffects() => Play(coin,.70f);
    internal void TicketMove() => Play(menuFlutter,.75f);
    internal void TicketSettle(ScratchGameManager.TicketKind kind) =>
        Play(ticket, kind == ScratchGameManager.TicketKind.Standard ? .60f : .83f);
    internal void PurchaseCoin() => Play(coin,.74f);
    internal void CoinArrived() => Play(coin,.37f);
    internal void FoilRevealed(bool last) => Play(foilLift,last ? .70f : .43f);
    internal void Inspect() => Play(inspection,.65f);
    internal void Titan() => Play(titanHit,.70f);
    internal void Jolly() => Play(winMotifs[0],.37f);
    internal void SkillBlocked() => Play(blocked,.62f);
    internal void Milestone() => Play(winMotifs[1],.54f);
    internal void Finale() => Play(finale,.82f);

    internal void Result(ScratchSymbolManager.MatchTier tier, int payout)
    {
        if (payout <= 0) return;
        int rank = (int)tier;
        if (rank == 0) { Play(coin,.55f); return; }
        if (rank <= winMotifs.Length) Play(winMotifs[rank-1],.85f);
    }

    internal void PowerOff()
    {
        poweringOff = true;
        Play(powerOff,.88f);
    }
}
