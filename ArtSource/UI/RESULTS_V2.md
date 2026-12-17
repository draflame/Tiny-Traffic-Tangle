# Results UI artwork V2

Created 2026-12-18 with the built-in imagegen tool, one transparent generation per asset. Original artwork; existing Home/Restart buttons are reused.

## Outputs

- Replaced Assets/Textures/TTT_Panel_Win.png, TTT_Panel_Lose.png, TTT_Panel_Base.png and TTT_Panel_Settings.png with hollow frame artwork. Existing asset GUIDs and sprite identities preserved. The middle 40 percent square of every frame was checked to contain only alpha <= 8 (center alpha 0).
- Added Assets/Textures/Results/TTT_Button_Next.png.
- Added TTT_Ribbon_Win.png, TTT_Ribbon_Lose.png, TTT_Illustration_Win.png and TTT_Illustration_Lose.png in the same Results folder.
- All source PNG pixels are unedited imagegen outputs; import metadata trims sprite bounds and adds 9-slice borders to frames. Real alpha preserved. UI fills supply clean opaque panel/ribbon surfaces underneath.
- Title artwork is authored natively as TMP prefabs ResultTitle_WIN.prefab and ResultTitle_LOSE.prefab under Assets/Prefabs/UI/Results using Assets/Fonts/ICIELCADENA SDF.asset. No generated imitation font is used.
- The same folder contains ResultButton_Home, ResultButton_Replay and ResultButton_Next prefabs without text.

## Prompt set

Shared prompt:

Use case: stylized-concept. Production original mobile casual traffic puzzle UI sprite, glossy candy cartoon style, thick very dark navy outlines, clean cel shaded bevel, broad white top-left highlights, crisp uncluttered silhouette, orthographic front view, centered fully visible with transparent padding. Real alpha outside silhouette. No text, letters, numbers, watermark, checkerboard, noisy texture, dust, smudges, distressed paint, vignette or cloudy haze. 

### Frame_Win

ONE EMPTY rounded rectangular FRAME ONLY, portrait 4:5 aspect ratio. Thick emerald-green glossy outer rim with a thin golden inner trim. Uniform smooth edges and symmetric round corners. The entire HUGE central opening (at least 78 percent width and 80 percent height) is PURE TRANSPARENT alpha zero: NO interior fill, NO shading inside, NO surface, no header tab, no ribbons, no icons. Frame as a hollow plastic ring with a rounded rectangle opening. Keep every middle pixel empty.

### Frame_Lose

ONE EMPTY rounded rectangular FRAME ONLY, portrait 4:5 aspect ratio. Thick coral-red glossy outer rim with a thin dark purple inner trim. Uniform smooth edges and symmetric round corners. The entire HUGE central opening (at least 78 percent width and 80 percent height) is PURE TRANSPARENT alpha zero: NO interior fill, NO shading inside, NO surface, no header tab, no ribbons, no icons. Frame as a hollow plastic ring with a rounded rectangle opening. Keep every middle pixel empty.

### Frame_Blue

ONE EMPTY rounded rectangular FRAME ONLY, portrait 4:5 aspect ratio. Thick azure-blue glossy outer rim with a thin cyan inner trim. Uniform smooth edges and symmetric round corners. The entire HUGE central opening (at least 78 percent width and 80 percent height) is PURE TRANSPARENT alpha zero: NO interior fill, NO shading inside, NO surface, no header tab, no ribbons, no icons. Frame as a hollow plastic ring with a rounded rectangle opening. Keep every middle pixel empty.

### Button_Next

ONE rounded SQUARE bright emerald green button with thick navy layered frame and darker lower extrusion. One bold pearl-white right-pointing play triangle followed by a short white vertical bar, an instantly readable NEXT LEVEL / skip-forward icon, centered large. Exactly one triangle and one vertical bar, no arrows elsewhere. Square button fills 80 percent of a square canvas. Transparent padding on all sides.

### Ribbon_Win

ONE blank wide horizontal golden-yellow winner RIBBON banner, 3:1 width-to-height ratio. Glossy rounded central plate, simple folded golden ribbon tails visible at both ends, orange lower bevel and thick navy outline. Large uninterrupted flat yellow central space ready for a separate WIN text overlay. No text at all, no stars or medal, one ribbon only.

### Ribbon_Lose

ONE blank wide horizontal purple RIBBON banner, 3:1 width-to-height ratio. Glossy rounded central plate, simple folded plum ribbon tails visible at both ends, deeper purple lower bevel and thick navy outline. Large uninterrupted flat purple central space ready for a separate LOSE text overlay. No text at all, no stars or medal, one ribbon only.

### Illustration_Win

ONE cheerful victory illustration for a car puzzle result dialog, not a button. One adorable cyan-blue toy car in front three-quarter view next to a chunky gold trophy, three bright golden stars arching above the trophy and car. Happy celebratory composition; compact readable big shapes, dark navy outlines and glossy highlights. Car has normal windshield and headlights, no face, no eyes, no words. No ground, no scene, no backdrop, no confetti speckles. Balanced roughly square composition with generous transparent padding.

### Illustration_Lose

ONE friendly traffic-jam illustration for a car puzzle retry dialog, not a button. Two small glossy red and blue toy cars waiting close together behind one orange-and-white striped road barrier, with one small orange traffic cone. A tiny soft white exhaust puff shows the cars are stuck waiting. Cute and encouraging, no damage, no faces, no eyes, no skulls, no words. Big clean readable shapes, dark navy outlines and glossy highlights. No ground, no scene, no backdrop. Balanced roughly square composition with generous transparent padding.

UI integration, import settings and runtime behavior are documented in Docs/RESULT_UI.md. Discarded older panel images are backed up in Temp/restore/ResultPresentationV2, outside imported game assets.

