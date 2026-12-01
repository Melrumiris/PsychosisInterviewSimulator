# Sound Effects – Sources

Every sound here is free and released under **CC0 (public domain)**, so it can be used commercially and credit isn't required. The authors are credited here anyway.

## How the files were prepared

- Freesound only lets logged-in users download originals, so the Freesound sounds come from the public high-quality previews (`https://cdn.freesound.org/previews/...-hq.mp3`).
- Recordings with several takes were split into single sounds. The start times below say where each cut came from.
- All game sounds were converted to mono OGG, trimmed of silence, and peak-normalised to -3 dB, so the variations in each set play at similar loudness. Volume is set in the scripts and the Inspector.
- Every component plays its clips in shuffled order and uses each one once before reshuffling, so no variation repeats until the rest have played. Pitch and volume also vary slightly each time.

---

## Footsteps on wooden floor (34)

Folder: `SFX/Footsteps/`. Used by `FootstepAudio` on the **Sound Effects** object.

It plays while the player walks around for real or moves with the thumbstick, and plays two steps on a teleport. It stays silent while seated and when teleporting onto a chair.

| Files | Source | Link |
|---|---|---|
| `footstep00.ogg` … `footstep09.ogg` | Kenney – RPG Audio (footstep00–09) | https://kenney.nl/assets/rpg-audio · mirror: https://opengameart.org/content/50-rpg-sound-effects |
| `Step_WoodShoe_01` | Joao_Janz – Wood Floor Classic Shoe Footstep 1_2 | https://freesound.org/people/Joao_Janz/sounds/504015/ |
| `Step_WoodShoe_02` | Joao_Janz – … Footstep 1_3 | https://freesound.org/people/Joao_Janz/sounds/504014/ |
| `Step_WoodShoe_03` | Joao_Janz – … Footstep 1_4 | https://freesound.org/people/Joao_Janz/sounds/504013/ |
| `Step_WoodShoe_04` | Joao_Janz – … Footstep 1_5 | https://freesound.org/people/Joao_Janz/sounds/504012/ |
| `Step_WoodShoe_05` | Joao_Janz – … Footstep 1_6 | https://freesound.org/people/Joao_Janz/sounds/504011/ |
| `Step_WoodShoe_06` | Joao_Janz – … Footstep 1_10 | https://freesound.org/people/Joao_Janz/sounds/504020/ |
| `Step_WoodShoe_07` | Joao_Janz – … Footstep 1_11 | https://freesound.org/people/Joao_Janz/sounds/504019/ |
| `Step_WoodShoe_08` | Joao_Janz – … Footstep 1_12 | https://freesound.org/people/Joao_Janz/sounds/504018/ |
| `Step_WoodShoe_09` | Joao_Janz – … Footstep 1_13 | https://freesound.org/people/Joao_Janz/sounds/504017/ |
| `Step_WoodShoe_10` | Joao_Janz – … Footstep 1_14 | https://freesound.org/people/Joao_Janz/sounds/504016/ |
| `Step_DressShoe_01` … `04` | monte32 – WoodType_1_Footstep_MensDressShoe (cut at 0.20 / 1.12 / 1.90 / 2.91 s) | https://freesound.org/people/monte32/sounds/405115/ |
| `Step_Boot_01` … `10` | Nox_Sound – Footsteps_Boots_Wood_Mono (cut at 0 / 0.98 / 2.13 / 3.19 / 4.47 / 6.77 / 7.69 / 8.56 / 9.52 / 10.49 s) | https://freesound.org/people/Nox_Sound/sounds/533044/ |

## Sitting on a chair (6)

Folder: `SFX/Chair/`. Used by `Seat` on both chairs. It plays once the player lands on the chair after a teleport, and no footsteps play with it.

| File | Source | Link |
|---|---|---|
| `Chair_Sit_01` | carroll27 – Sitting down in chair (faux leather) | https://freesound.org/people/carroll27/sounds/151892/ |
| `Chair_Sit_Leather` | 21100375 – Sitting On A Leather Couch (1.45–3.35 s) | https://freesound.org/people/21100375/sounds/593145/ |
| `Chair_Sit_Library` | justeluis – Chair.wav (0.85–3.75 s) | https://freesound.org/people/justeluis/sounds/185039/ |
| `Chair_Sit_Quick` | Bobblyboo – Sit down.wav | https://freesound.org/people/Bobblyboo/sounds/523698/ |
| `Chair_Sit_Office` | MWsfx – Office Chair - Sitting Down 2 (0.35–2.85 s) | https://freesound.org/people/MWsfx/sounds/573719/ |
| `Chair_Sit_Swivel` | acc71000 – Computer Chair Sit (first sit, 1.95–2.85 s) | https://freesound.org/people/acc71000/sounds/484148/ |

## Opening a door (7)

Folder: `SFX/Door/`. Used by `HingedDoor` on **Door**. It plays when the door is pulled out of the frame, at volume 0.8, audible at full level within 2 m.

| File | Source | Link |
|---|---|---|
| `doorOpen_1`, `doorOpen_2` | Kenney – RPG Audio | https://kenney.nl/assets/rpg-audio |
| `Door_Open_Swoosh_01` … `03` | peridactyloptrix – Door open and close interior x3 (opens at 1.15 / 7.40 / 13.65 s) | https://freesound.org/people/peridactyloptrix/sounds/195849/ |
| `Door_Open_Unlatch` | SignatureSoundsOrg – Door_Unlatch_1 | https://freesound.org/people/SignatureSoundsOrg/sounds/872999/ |
| `Door_Open_Sticky` | kyles – door wood open sticky with little latch | https://freesound.org/people/kyles/sounds/455759/ |

## Closing a door (12)

Folder: `SFX/Door/`. Used by `HingedDoor`. It plays when the door latches shut, louder the faster it swings in.

| File | Source | Link |
|---|---|---|
| `doorClose_1` … `doorClose_4` | Kenney – RPG Audio | https://kenney.nl/assets/rpg-audio |
| `Door_Close_Clunk_01` … `03` | peridactyloptrix – Door open and close interior x3 (closes at 4.08 / 10.30 / 16.50 s) | https://freesound.org/people/peridactyloptrix/sounds/195849/ |
| `Door_Close_Lock_01` | SignatureSoundsOrg – Door_Close_01 | https://freesound.org/people/SignatureSoundsOrg/sounds/872998/ |
| `Door_Close_Lock_02` | SignatureSoundsOrg – Door_Close_2 | https://freesound.org/people/SignatureSoundsOrg/sounds/873019/ |
| `Door_Close_Lock_03` | SignatureSoundsOrg – Door_Close_3 | https://freesound.org/people/SignatureSoundsOrg/sounds/873020/ |
| `Door_Close_Lock_04` | SignatureSoundsOrg – Door_Close_4 | https://freesound.org/people/SignatureSoundsOrg/sounds/873021/ |
| `Door_Close_Bedroom` | swiftoid – Bedroom Door Close | https://freesound.org/people/swiftoid/sounds/184307/ |

## Door creaking while it swings (16)

Folder: `SFX/Door/Creak/`. Used by `HingedDoor`. These are mild creaks, back to back with short random pauses, while the door swings away from the frame. They get softer and lower when it moves slowly, and are silent near the frame, where the open and close sounds play.

| File | Source | Link |
|---|---|---|
| `Creak_Kenney_01` … `03` | Kenney – RPG Audio (creak1–3) | https://kenney.nl/assets/rpg-audio |
| `Creak_Squeak_01`, `02` | rubberduck – 100 CC0 metal and wood SFX (wood_squeak_01/02) | https://opengameart.org/content/100-cc0-metal-and-wood-sfx |
| `Creak_Hinge_Slow` | CastIronCarousel – Slow gentle close of squeaky wooden door (creak only, 0.70–2.48 s) | https://freesound.org/people/CastIronCarousel/sounds/216877/ |
| `Creak_Wood_01` | Rudmer_Rotteveel – Wood Creak Single V1 | https://freesound.org/people/Rudmer_Rotteveel/sounds/502505/ |
| `Creak_Wood_02` | Rudmer_Rotteveel – Wood Creak Single V2 | https://freesound.org/people/Rudmer_Rotteveel/sounds/502504/ |
| `Creak_Wood_03` | Rudmer_Rotteveel – Wood Creak Single V3 | https://freesound.org/people/Rudmer_Rotteveel/sounds/502511/ |
| `Creak_Wood_04` | Rudmer_Rotteveel – Wood Creak Single V4 | https://freesound.org/people/Rudmer_Rotteveel/sounds/506659/ |
| `Creak_Wood_05` | Rudmer_Rotteveel – Wood Creak Single V5 | https://freesound.org/people/Rudmer_Rotteveel/sounds/506660/ |
| `Creak_Wood_06` | Rudmer_Rotteveel – Wood Creak Single V6 | https://freesound.org/people/Rudmer_Rotteveel/sounds/506661/ |
| `Creak_Wood_07` | Rudmer_Rotteveel – Wood Creak Single V7 | https://freesound.org/people/Rudmer_Rotteveel/sounds/506662/ |
| `Creak_Wood_08` | Rudmer_Rotteveel – Wood Creak Single V8 | https://freesound.org/people/Rudmer_Rotteveel/sounds/506663/ |
| `Creak_Wood_09` | Rudmer_Rotteveel – Wood Creak Single V9 | https://freesound.org/people/Rudmer_Rotteveel/sounds/506664/ |
| `Creak_Wood_10` | Rudmer_Rotteveel – Wood Creak Single V10 | https://freesound.org/people/Rudmer_Rotteveel/sounds/506665/ |

## Object being dropped (21)

Folder: `SFX/Drop/`. Used by `DropSounds` on the **Sound Effects** object. It applies automatically to every grabbable object with a Rigidbody, and the volume follows impact speed.

| File | Source | Link |
|---|---|---|
| `WoodenThud` | Breviceps – Wooden Thud (Mono) | https://freesound.org/people/Breviceps/sounds/449955/ |
| `Drop_SoftHit_01` … `04` | SirBagel – Generic Soft Wood/Floor Hits (cut at 0.12 / 0.92 / 1.77 / 2.62 s) | https://freesound.org/people/SirBagel/sounds/732813/ |
| `Drop_Book_01`, `02` | buzbe20 – book hits floor (cut at 0.42 / 2.53 s) | https://freesound.org/people/buzbe20/sounds/389757/ |
| `Drop_Book_03` … `06` | eZZin – Book drop on floor, laminate (cut at 0.05 / 3.55 / 7.37 / 12.30 s) | https://freesound.org/people/eZZin/sounds/641758/ |
| `Drop_Books` | ryanharding95 – Dropping Books (from 0.52 s) | https://freesound.org/people/ryanharding95/sounds/272441/ |
| `Drop_Notebook` | an_na_ba_na_na – dropping notebook (from 1.30 s) | https://freesound.org/people/an_na_ba_na_na/sounds/486377/ |
| `Drop_Paper` | birdOfTheNorth – soft-paper-drop (from 0.15 s) | https://freesound.org/people/birdOfTheNorth/sounds/613296/ |
| `Drop_Pen_01` | shark510 – Pen drop on floor, plastic pen on wooden floor (from 0.25 s) | https://freesound.org/people/shark510/sounds/346386/ |
| `Drop_Pen_02` | dslrguide – Dropping a Pen on Wood | https://freesound.org/people/dslrguide/sounds/321487/ |
| `Drop_Pen_03` | Pixel_Stick – Dropping a ballpoint pen (from 0.27 s) | https://freesound.org/people/Pixel_Stick/sounds/827049/ |
| `Drop_BookPlace_01` … `03` | Kenney – RPG Audio (bookPlace1–3) | https://kenney.nl/assets/rpg-audio |
| `Drop_Leather` | Kenney – RPG Audio (dropLeather) | https://kenney.nl/assets/rpg-audio |

## Pen clicking (9)

Folder: `SFX/Pen/`. Used by `PenInteraction` on **Pen**. It plays when the player pulls the trigger (XRI's Activate input) of the hand holding the pen.

| File | Source | Link |
|---|---|---|
| `PenClick_LexzachGames` | LexzachGames – Pen Click | https://freesound.org/people/LexzachGames/sounds/431492/ |
| `PenClick_Jaime1989` | Jaime1989 – Pen Click1.wav | https://freesound.org/people/Jaime1989/sounds/439264/ |
| `PenClick_Reitanna_1` | Reitanna – pen click.wav | https://freesound.org/people/Reitanna/sounds/323747/ |
| `PenClick_Reitanna_2` | Reitanna – pen click2.wav | https://freesound.org/people/Reitanna/sounds/323746/ |
| `PenClick_Reitanna_3` | Reitanna – pen click3.wav | https://freesound.org/people/Reitanna/sounds/323745/ |
| `PenClick_Reitanna_4` | Reitanna – pen click4.wav | https://freesound.org/people/Reitanna/sounds/323744/ |
| `PenClick_Reitanna_5` | Reitanna – pen click5.wav | https://freesound.org/people/Reitanna/sounds/323750/ |
| `PenClick_Reitanna_6` | Reitanna – pen click6.wav | https://freesound.org/people/Reitanna/sounds/323749/ |
| `PenClick_Reitanna_7` | Reitanna – pen click7.wav | https://freesound.org/people/Reitanna/sounds/323748/ |
