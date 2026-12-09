using System.Collections;
using UnityEngine;

// Gameplay cues share the intro's persistent transport and the user's volume settings.
public sealed partial class ScratchIntroAudio
{
    private AudioClip cloth, powerOff, coinTransfer, foilLift, inspection, titanHit, blocked, finale;
    private AudioClip resultNoWin, resultRefund, resultChoiceHover, skillPurchased, titanReady, jollyReveal, milestoneUnlock;
    private float lastChoiceHover = float.NegativeInfinity;
    private AudioClip[] winMotifs;
    private AudioSource foilSource, paperSource, coinTransferSource, resultSource;
    private float resultMusicGain = 1f;
    private bool poweringOff, foilGestureActive;
    private AudioClip coinContact, dryFoil;
    private AudioClip[] coatedFoil;
    private readonly System.Random foilRandom = new System.Random();
    private readonly int[] foilBag = { 0,1,2,3 };
    private int foilBagPosition = 4;
    private int lastCoatedFoil = -1;

    private int NextCoatedFoil()
    {
        if (foilBagPosition >= foilBag.Length)
        {
            for (int i=foilBag.Length-1;i>0;i--)
            {
                int j=foilRandom.Next(i+1);
                (foilBag[i],foilBag[j])=(foilBag[j],foilBag[i]);
            }
            if (foilBag[0] == lastCoatedFoil)
            {
                int j=foilRandom.Next(1,foilBag.Length);
                (foilBag[0],foilBag[j])=(foilBag[j],foilBag[0]);
            }
            foilBagPosition=0;
        }
        lastCoatedFoil=foilBag[foilBagPosition++];
        return lastCoatedFoil;
    }
    private float lastFoilMotion = -1f, foilGain, paperGain, foilTarget, paperTarget, pitchTarget=1f;

    private static AudioClip GameClip(string name) => Resources.Load<AudioClip>("Audio/Gameplay/" + name);

    private void PrepareGameplayAudio()
    {
        foilSource = MakeSource(true);
        paperSource = MakeSource(true);
        coinTransferSource = MakeSource(false);
        resultSource = MakeSource(false);
        resultSource.priority = 24;
        cloth = GameClip("Curtain"); powerOff = GameClip("CRT_Off"); coinTransfer = GameClip("Coin_Transfer");
        foilLift = GameClip("Foil_Lift"); inspection = GameClip("Inspection");
        coinContact = GameClip("Scratch_Contact"); dryFoil = GameClip("Scratch_BedPaper");
        coatedFoil = new[] { GameClip("Scratch_Bed1"), GameClip("Scratch_Bed2"), GameClip("Scratch_Bed3"), GameClip("Scratch_Bed4") };
        titanHit = GameClip("Titan"); blocked = GameClip("Blocked"); finale = GameClip("Finale");
        resultNoWin = GameClip("Result_NoWin"); resultRefund = GameClip("Result_Refund");
        resultChoiceHover = GameClip("Result_ChoiceHover");
        skillPurchased = GameClip("Skill_Purchased");
        titanReady = GameClip("Titan_Ready");
        jollyReveal = GameClip("Jolly_Reveal");
        milestoneUnlock = GameClip("Milestone_Unlock");
        winMotifs = new[] { GameClip("Pair"), GameClip("Triple"), GameClip("Poker"), GameClip("Five") };
    }

    private void ApplyFoilGain()
    {
        float gain = ScratchOptionsMenu.SfxGain * 1.413f; // +3 dB on scratch friction only.
        foilSource.volume = foilGain * gain;
        paperSource.volume = paperGain * gain;
    }

    internal void ScratchGameFoil(float step, float coverage, bool titan)
    {
        if (!foilGestureActive)
        {
            foilGestureActive = true;
            Play(coinContact,.60f);
            foilSource.Stop();
            paperSource.Stop();
            foilSource.clip = coatedFoil[NextCoatedFoil()] ?? playFoil;
            paperSource.clip = dryFoil;
            foilGain = paperGain = 0f;
            ApplyFoilGain();
        }
        // Touch without travel only has the coin attack, not a pre-recorded stroke.
        if (step < 1f) return;
        lastFoilMotion = Time.unscaledTime;
        float dt = Mathf.Clamp(Time.unscaledDeltaTime,1f/120f,1f/25f);
        float speed = Mathf.Clamp01(step / (620f * dt));
        float mix = Mathf.SmoothStep(0f,1f,Mathf.Clamp01(coverage / .48f));
        float velocity = Mathf.Lerp(.12f,.62f,speed);
        foilTarget = velocity * mix * (titan ? 1.08f : 1f);
        paperTarget = velocity * (1f-mix) * .32f;
        pitchTarget = Mathf.Lerp(.94f,1.10f,speed) * (titan ? .86f : 1f);
        if (!foilSource.isPlaying && foilSource.clip != null) foilSource.Play();
        if (!paperSource.isPlaying && paperSource.clip != null) paperSource.Play();
        // Bring the rasp up on the very frame that actually removes material.
        foilGain = Mathf.Lerp(foilGain,foilTarget,.58f);
        paperGain = Mathf.Lerp(paperGain,paperTarget,.58f);
        ApplyFoilGain();
    }

    internal static void EndFoilGesture()
    {
        if (instance == null) return;
        instance.foilGestureActive = false;
        instance.lastFoilMotion = -1f;
        instance.foilTarget = instance.paperTarget = 0f;
    }

    private void TickFoilAudio()
    {
        bool moving = foilGestureActive && !ScratchOptionsMenu.IsOpen &&
            Time.unscaledTime-lastFoilMotion <= .045f;
        float dt = Mathf.Min(.05f,Time.unscaledDeltaTime);
        foilGain = Mathf.MoveTowards(foilGain,moving ? foilTarget : 0f,dt*(moving ? 21f : 42f));
        paperGain = Mathf.MoveTowards(paperGain,moving ? paperTarget : 0f,dt*(moving ? 21f : 42f));
        foilSource.pitch = Mathf.MoveTowards(foilSource.pitch,pitchTarget,dt*4f);
        paperSource.pitch = foilSource.pitch;
        ApplyFoilGain();
        if (!moving && foilGain <= 0f && paperGain <= 0f)
        {
            if (foilSource.isPlaying) foilSource.Stop();
            if (paperSource.isPlaying) paperSource.Stop();
        }
    }


    internal void Curtain() => Play(cloth,.72f);
    internal void PreviewEffects() => Play(menuTap,.90f);
    internal void TicketMove() => Play(menuFlutter,.75f);
    internal void TicketSettle(ScratchGameManager.TicketKind kind) =>
        Play(ticket, kind == ScratchGameManager.TicketKind.Standard ? .60f : .83f);
    internal void PlayCoinTransfer(float duration)
    {
        if (coinTransfer == null || duration <= 0f || float.IsInfinity(duration) || float.IsNaN(duration))
            return;
        coinTransferSource.Stop();
        coinTransferSource.clip = coinTransfer;
        coinTransferSource.pitch = coinTransfer.length / duration;
        coinTransferSource.volume = .34f * ScratchOptionsMenu.SfxGain;
        coinTransferSource.Play();
    }
    internal void FoilRevealed(bool last) => Play(foilLift,last ? .70f : .43f);
    internal void Inspect() => Play(inspection,.65f);
    internal void Titan() => Play(titanHit,.70f);
    internal void TitanReady() => Play(titanReady,.64f);
    internal void Jolly() => Play(jollyReveal,.76f);
    internal void SkillBlocked() => Play(blocked,.62f);
    internal void Milestone(bool afterPurchase = false)
    {
        if (poweringOff) return;
        if (afterPurchase) StartCoroutine(PlayMilestoneAfterPurchase());
        else Play(milestoneUnlock, .78f);
    }

    private IEnumerator PlayMilestoneAfterPurchase()
    {
        // Leave the short purchase confirmation its own space in the mix.
        yield return new WaitForSecondsRealtime(.29f);
        if (!poweringOff) Play(milestoneUnlock, .78f);
    }
    internal void Finale() => Play(finale,.82f);

    private AudioClip ResultCue(ScratchSymbolManager.MatchTier tier, int payout)
    {
        if (payout <= 0) return resultNoWin;
        int rank = (int)tier;
        if (rank == 0) return resultRefund;
        return rank > 0 && rank <= winMotifs.Length ? winMotifs[rank - 1] : null;
    }

    internal float Result(ScratchSymbolManager.MatchTier tier, int payout)
    {
        float gain = payout <= 0 ? .35f : tier == ScratchSymbolManager.MatchTier.None ? .36f :
            Mathf.Min(1f, .86f + .035f * (int)tier);
        AudioClip cue = ResultCue(tier, payout);
        if (cue == null) return 0f;
        bool win = payout > 0 && tier != ScratchSymbolManager.MatchTier.None;
        if (!win) { Play(cue, gain); return 0f; }
        resultSource.Stop();
        resultSource.clip = cue;
        resultMusicGain = .38f;
        ApplyVolumes();
        resultSource.Play();
        return cue.length;
    }

    internal void ChoiceHover()
    {
        float now = Time.unscaledTime;
        if (now - lastChoiceHover < .055f) return;
        lastChoiceHover = now;
        Play(resultChoiceHover, .74f);
    }

    internal void ChoiceClick() => Play(menuTap, .85f);
    internal void SkillPurchased() => Play(skillPurchased, .68f);

    internal void PowerOff()
    {
        poweringOff = true;
        Play(powerOff,.88f);
    }
}
