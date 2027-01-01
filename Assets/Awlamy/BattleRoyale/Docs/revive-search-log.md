# Search log: a licensed Unity downed/revive donor (31 Dec 2026)

## Where I searched
- **Mirror's own repo and samples**: full clone, 924 .cs files, grep for revive/downed/knock/bleed -> 3 hits,
  all engine internals (NetworkIdentity.cs, NetworkConnectionToClient.cs, one test). 0 revive systems.
  ~30 samples in Assets/Mirror/Examples: none is a battle royale or has a downed state.
- **GitHub search API** (11 queries): revive in:name / downed in:name / bleed out unity / knock down unity multiplayer /
  downed state unity license:mit / revive system license:mit / user:TangoAlphaDev / revive+player+multiplayer /
  unity+coop+multiplayer / unity+revive+license:mit / downed+revive+license:mit.
- **Web search** (4 queries) for Unity downed/revive implementations.
- **Repos opened by hand (14)**: Mirror, Armour/Multiplayer-FPS (184 .cs), OrkhanElchuev/Island-War (232),
  danielvaijk/unity-wave-survival (30), DarvizHD/Multiplayer-Roguelike (316), Wesley-Oliveira/Nightmare (320),
  Navuy1/Deadquarters (65 .cs / 9,737 lines), omeravcioglu/StayInRange (238), headclef/Repo-Medic (2),
  Shadow-RaphaelC/JankyFantasy (46), itsababseh/undead-siege-3d (0 .cs), PLandaA/VRZombies (136),
  GupeLegend/UltraRevive (0 .cs, Kotlin), unitystation/unitystation (3,866 .cs).
  Total inspected: ~5,400 .cs files.

## Candidates that do have a downed/revive system
| Repo | Licence | What it has | Verdict |
|---|---|---|---|
| unitystation/unitystation | **AGPL-3.0** | crit state, DefibrillatorPaddles.cs, ReviverImplant.cs, OverlayCrits.cs | rejected: AGPL forces the whole game to be AGPL; also 3,866 files, framework-locked (SS13 sim) |
| omeravcioglu/StayInRange | **All rights reserved** | ReviveStation.cs, RevivePuppetBuilder.cs, team spawn points | rejected: not MIT/Apache/GPL |
| Unity-Technologies/com.unity.multiplayer.samples.coop (Boss Room) | **Unity Companion License** | downed/revive in ServerCharacter.cs | rejected: licence not in the allowed list |
| TangoAlphaDev/DownedState | **no LICENSE file** | downed state C++ for Lyra (UE5, not Unity) | rejected: no licence + wrong engine |
| GupeLegend/UltraRevive | MIT | Kotlin Android mod, not Unity | rejected: wrong engine |

## Verdict
No licensed Unity donor exists for this system after a real search. Our module stays.
Behaviour of ours (measured by the 15 logic checks): 60 s bleed-out, 6 s revive, 1.5x with two revivers
(capped at two), 0.5x decay on release, 0.5 s bleed lost per damage point, 30% health on revive.
None of the candidates above publishes numbers we could compare against without running them, and none
is licensed for a commercial closed game.
