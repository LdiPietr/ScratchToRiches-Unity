Scratchaholic intro audio. Edited excerpts; CC0 1.0 source recordings:
Carpet: Yuval, footsteps rug, https://freesound.org/people/Yuval/sounds/205731/
Switch and boot: LukaCafuka, Switching a CRT on (2), https://freesound.org/people/LukaCafuka/sounds/751517/
Channel: LukaCafuka, CRT channel tuning, https://freesound.org/people/LukaCafuka/sounds/799539/
Card: filmfan87, card placed on table.wav, https://freesound.org/people/filmfan87/sounds/108395/
Electronic Bed is the original synthesized intro ambience for Scratchaholic.
## Menu and first scratch
- Menu_Foil and Play_Foil: Henaway, *Scratching Paper* (actual scratch card), CC0: https://freesound.org/people/Henaway/sounds/127979/
- Menu_Tear and Menu_DeleteHold: RealSquink, *Paper Tear*, CC0: https://freesound.org/people/RealSquink/sounds/787409/. Hold uses a reversed, filtered edit and stops on release.
- Menu_Flutter derives from the filmfan87 card source listed above. Menu_Tap and Menu_Warning derive from the LukaCafuka CRT source. The channel transition reuses CRT_Channel.

## Gameplay, options and finale
- Curtain: OwlStorm, *Blanket Movement 5* (CC0), https://freesound.org/people/OwlStorm/sounds/320143/
- CRT_Off: LukaCafuka, *Switching a CRT off* (CC0), https://freesound.org/people/LukaCafuka/sounds/751516/
- Coin_Transfer, Titan and Finale: Tuerer, *Coin Drop.wav* (CC0), https://freesound.org/people/Tuerer/sounds/521954/. The finale motif arranges and tunes excerpts from the same coin recording.
- Result_NoWin and Result_Refund: two distinct paper edits derived from filmfan87’s CC0 card recording above.
- Result_ChoiceHover: trimmed filmfan87 paper brush; result choice confirmation reuses Menu_Tap.
- Skill_Purchased is an original synthesized two-note confirmation, distinct from the interface click and wallet coin.
- Titan_Ready is an original synthesized recharge cue; it plays only on gaining a charge.
- Jolly_Reveal mixes an original short descending wood-like motif with filmfan87’s CC0 paper flutter. Milestone_Unlock has a separate original ascending felt tone over a muted edit of the same CC0 card source.
- Extra foil, paper and feedback edits reuse the CC0 sources credited above.

## Dynamic scratch on the ticket
- Scratch_Bed1: Henaway, *Scratching Paper* (actual scratch card), CC0: https://freesound.org/people/Henaway/sounds/127979/
- Scratch_Bed2: payattention, *metallicscratching.wav* (coin on a rough edge), CC0: https://freesound.org/people/payattention/sounds/81193/
- Scratch_Bed3 and Scratch_Bed4: distinct takes from Colonnades, *Scratching a Coin on a Desk*, CC0: https://freesound.org/people/Colonnades/sounds/804992/
- Scratch_BedPaper: Joao_Janz, *Cardboard Surface Scratching 1_5*, CC0: https://freesound.org/people/Joao_Janz/sounds/477669/
- Scratch_Contact: derived from Tuerer's CC0 coin recording listed above.

Scratch_Bed1 through Scratch_Bed4 and Scratch_BedPaper are seamless edits of
the same CC0 scratch/cardboard recordings above. The game selects one texture
per gesture and blends foil and cardboard according to new material removed.

## Audio acceptance checks

- The hover is lighter than the click; a drag or disabled control plays neither.
- Main-menu and save-slot presses retain their immediate foil contact. A held
  deletion plays its hold layer and tear only when deletion succeeds.
- A purchased skill has a separate confirmation. A paid ticket does not repeat
  the click during the same action; its paper motion remains audible.
- A Jolly uses its own cue instead of the ordinary reveal. A purchased unlock
  sounds after the normal purchase confirmation, not on top of it.
- A zero payout uses the paper cue and no wallet sound.
  A refund or win uses one continuous wallet cue as the displayed balance
  increases, with no separate outcome stinger.
- Titan's ready cue plays only when a charge is actually regained, not at full
  capacity. Exit does not close the game before the CRT power-off effect.
- Verify with an isolated slot. Keep master, music and SFX controls independent;
  leave the approved Noir music and scratch friction untouched when checking UI.

## Windows demo packaging checkpoint (2026-12-10)

The detailed Windows build report lists 38 packed audio clips after removing
the 11 unused gameplay clips. This inventory does not imply commercial license
clearance. Confirm explicit per-file provenance for Blocked, Inspection, Foil_Lift
and CRT_Settle (the older credits only refer to generic feedback edits).

## Gameplay soundtrack

Scratchaholic! - Gameplay soundtrack
Classico: "I Knew a Guy" - Kevin MacLeod (incompetech.com)
https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100199
Fortunato: "Backbay Lounge" - Kevin MacLeod (incompetech.com)
https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1700068
Dorato: "Opportunity Walks" - Kevin MacLeod (incompetech.com)
https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100123
All three are licensed under Creative Commons Attribution 4.0 International.
https://creativecommons.org/licenses/by/4.0/
Edits: playback levels matched, short fades added, Fortunato and Dorato leading silence trimmed, files transcoded.