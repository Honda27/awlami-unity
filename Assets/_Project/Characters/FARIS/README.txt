FARIS — lobby character, Unity export (build 2026-01-01, tag tex20)
==============================================================
Project: Honda27/awlami-unity · Unity 2022.3.62f3 · scene UserNameScreen
Format: FBX 7.4 binary (Blender 4.2.5 exporter), axis -Z forward / Y up, 1 unit = 1 metre
Files: FARIS_tex20.fbx + 10 PNG textures in the same folder (keep them together)

MEASURED NUMBERS (read from the exported FBX, not estimated)
  triangles ........ 33,999
  vertices ......... 22,735
  bones ............ 66  (single armature, root "Human.rig")
  meshes ........... 12
  materials ........ 12
  animations ....... 0  (rig only, no clips yet)
  height ........... 1.768 m   (feet at z = -0.011, top of head z = 1.757)
  bounding box ..... X 1.138 m  ·  Y 0.546 m  ·  Z 1.768 m  (X is the A-pose arm span)

MESHES -> MATERIALS
  Human ................................. Human.body
  Human.toigo_suit_with_dinner_jacket ... M_toigo_suit_with_dinner_jacket + M_Metal
  Human.toigo_basic_tucked_t-shirt ...... M_toigo_basic_tucked_t-shirt
  Human.cortu_cargo_pants ............... M_cortu_cargo_pants
  Human.culturalibre_male_boots ......... M_culturalibre_male_boots
  Human.culturalibre_hero-heroine_gloves_1  M_culturalibre_hero-heroine_gloves_1
  Human.culturalibre_hair_02 ............ M_culturalibre_hair_02
  eye.L_ball / eye.R_ball ............... Eye
  Human.mindfront_eyebrows_01 ........... Human.mindfront_eyebrows_01  (no texture, black)
  Human.mindfront_eyelashes_03 .......... Human.mindfront_eyelashes_03 (no texture, black)
  awlamy_badge .......................... M_AwlamyBadge  (has alpha)

MATERIAL -> TEXTURE FILE
  Human.body ....................... harvey_midtoned_female_diffuse.png   2048
  M_toigo_suit_with_dinner_jacket .. suit_dark_pad.png  2048 + SuitDinnerJacket-norm.png 1024 (normal)
  M_toigo_basic_tucked_t-shirt ..... T-shirt_basic.png  1024
  M_cortu_cargo_pants .............. cargo_pants_diff.png 1024
  M_culturalibre_male_boots ........ boot.png 1024
  M_culturalibre_hero-heroine_gloves_1  black.png 1024
  M_culturalibre_hair_02 ........... hair_dark.png 1024
  Eye .............................. iris.png 512x256
  M_AwlamyBadge .................... awlamy_badge.png 512 (RGBA)
  M_Metal .......................... no texture, base colour 0.85 / 0.68 / 0.28

UNITY NOTES
  1. Badge only: the source material is alphaMode BLEND. In Unity set that material's rendering mode
     to Transparent (or Cutout) and enable Alpha Clipping; everything else must stay Opaque.
  2. Two materials (eyebrows, eyelashes) carry no texture on purpose: flat black base colour.
  3. Textures are already edge-padded: the empty atlas background was filled with the nearest garment
     colour so UV seams don't pick up the atlas padding.
  4. Keep the texture files next to the FBX; Unity links them by file name.

WHAT CHANGED IN THIS BUILD (tex20) — fixes the blotches in the earlier tex13 file
  * 1,182 jacket faces whose UVs landed on the olive/dark trim zones of the clothing atlas were
    re-mapped onto a uniform coat-colour patch (uniform-scale planar projection, 0.09 m tile).
    The lapel, pocket welt and bow tie keep their original atlas regions.
  * Inner layers pushed inside the coat wherever they were poking through it (BVH nearest-surface
    test, moves capped at 50 mm so nothing teleports):
      cargo pants 47 verts (mean 15.98 mm, max 36.54 mm; 40 verts skipped as too far to be a
      poke-through), t-shirt 197 verts (mean 6.26 / max 14.32), body 64 verts (mean 5.89 / max 18.31),
      gloves 96 verts (max 19.93).
  * Result at 1200x540: the olive blotches on the skirt sides and both upper arms are gone.

STILL OPEN (small, not blocking)
  * A thin dark sliver at the outer edge of the right sleeve, near the elbow.
  * Light streaks on the boot shafts. Not yet confirmed whether they are a texture seam or a
    specular highlight; they are being checked.
