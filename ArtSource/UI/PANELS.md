# UI panel artwork

Generated 2026-12-17 with built-in imagegen (transparent_background: true). Original art matching TTT cartoon buttons.

## Assets and usage

- `Assets/Textures/TTT_Panel_Settings.png` → `Panel_Settings`
- `Assets/Textures/TTT_Panel_Win.png` → `Panel_Win`
- `Assets/Textures/TTT_Panel_Lose.png` → `Panel_Lose`
- `Assets/Textures/TTT_Panel_Base.png` → `Panel_Base`

Settings: blue. Win: green/gold. Lose: coral/plum. Base: plain blue reusable panel.

- Settings/Win/Lose: Image Type Simple, Preserve Aspect; titles, text and controls are separate child UI objects. Do not stretch nonuniformly because the header is baked into the art.
- Base: Image Type Sliced, Fill Center enabled. Borders are 190 source pixels on each side; large resizing preserves corners, while center shading can stretch. Put an independent title plate on top if needed.
- Imported at maximum 1024 px, no mipmaps, bilinear, clamp, uncompressed, Full Rect mesh, 100 PPU; source PNG pixels/alpha preserved. Sprite rectangles remove exterior padding in metadata.
- Exterior is transparent; generated interior may have slight translucency. Add a solid-color UI backing under the panel if complete opacity is required.
- No prefabs/scenes changed. Compose popup backdrop as a separate full-screen dark translucent Image.

## Generation prompts

Shared initial prompt:

Use case: stylized-concept. Asset type: production mobile casual puzzle UI panel sprite for Tiny Traffic Tangle, original artwork. One single front-facing orthographic rounded rectangular modal panel, portrait width-to-height ratio 4:5, centered with 10 percent transparent padding, fully visible. Glossy candy cartoon, thick dark navy outlines, smooth crisp cel-shaded beveled edges, white top-left highlights, chunky clean frame, matching colorful mobile game buttons. Large flat pale ivory opaque content area, completely EMPTY and uninterrupted across at least central 75 percent width and 70 percent height. Rounded rectangular header plate integrated at top, completely blank. Real transparent background OUTSIDE panel, opaque interior. No text, letters, numbers, buttons, icons inside content, watermark, scene, checkerboard, confetti or detached decoration. Minimal clean shapes legible on phone. 

### Settings

Azure-blue thick frame with deep teal bottom extrusion and a blank sky-blue rounded header plate. Calm cheerful settings popup shell, no gear icon. Plain cream content.

### Win

Emerald-green thick frame, golden-yellow thin inner rim, deep teal bottom extrusion, blank glossy golden header plate at top. Celebratory warm victory popup shell, no stars or trophy icons. Plain cream content.

### Lose

Soft coral-red thick frame with dark plum bottom extrusion, blank muted purple rounded header plate. Friendly retry popup shell, gentle and welcoming, no skulls, broken hearts or sad faces. Plain cream content.

### Base

Reusable neutral panel background for Unity 9-slice. Simple regular rounded rectangle ONLY, no header plate, no tabs, no protrusions, no icons. Thick azure-blue uniform frame and dark navy outer contour, narrow smooth light blue highlight at top, cream interior flat uniform color. Symmetric simple corners, straight constant-thickness edges suitable for stretching. No decorative edge details.

Base/Lose initial additional constraint: panel center solid opaque painted pale sky-blue, alpha 255; transparent pixels only outside silhouette.

Settings/Lose targeted repair prompt:

Use case: precise-object-edit. Repair only the interior of this existing mobile game panel sprite. The center currently has an accidental transparent hole and a dark smudgy feathered ring. Replace the ENTIRE interior content rectangle with a completely uniform solid pastel color, opaque alpha 255, from the inner frame on the left to the inner frame on the right and top to bottom. Every pixel inside the frame is opaque, like solid painted plastic. Absolutely no hole, no vignette, no smudge, no fade, no grain. Keep original outer frame, blank header plate, outlines, proportions, highlights and position. Keep transparency only OUTSIDE the outer silhouette of the panel. No text or buttons. Interior fill color: warm light ivory #FFF0CB.

Final Settings edit used Base as edit target:

Use case: precise-object-edit. Use this blue panel as EDIT TARGET. Preserve its solid blue painted interior, thick blue rounded frame, glossy cartoon style, proportions and transparent exterior. Add one wide chunky sky-blue rounded rectangular blank title tab overlapping the top edge, centered horizontally, like a mobile game's Settings dialog title banner. The interior remains a solid opaque medium sky-blue plastic surface, same color as original, unbroken with no holes. Change no other features. No cream or white interior, no transparency within the panel, no letters, no text, no controls. Only transparent background OUTSIDE silhouette. One panel only.

Final Lose edit used the finished Settings panel as edit target:

Use case: precise-object-edit. Recolor ONLY the outer frame and the blank header tab of this mobile UI panel. Outer frame becomes glossy coral-red with dark plum bottom shadow; header tab becomes glossy purple. Keep the original sky-blue interior completely unchanged including all its pixels, opacity, shading and full filled-in solid surface. Keep exact silhouette, dimensions, alignment, thick navy outlines and highlights. This is a friendly Lose/retry panel variant. No text, buttons, icons or new objects. Preserve transparent exterior only. No hole inside panel.

Settings initial/first repair and Lose initial/first repair were rejected because the center was cut out. Final files contain the selected generations only. Discarded generations remain outside the repository. No scripted image pixel edits.

