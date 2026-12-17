# TTT cartoon UI kit

Generated with the built-in imagegen tool on 2026-12-17. The user supplied a Coin Scout mood/style reference;
the final imagery uses original traffic-themed coin art and no reference logos or skull characters.

## Deliverable

`Assets/Art/UI/Cartoon/TTT_UI_Atlas.png` — 1122 × 1402 RGBA, 20 named Unity sprite subassets.
The original generated alpha channel is preserved. No source pixels were edited by scripts.
Unity import metadata contains the individual sprite rectangles and 9-slice borders.

- Boosters: Undo, Super Undo, Shuffle, Magnet.
- Controls: Settings, Play, Resume, Sound On/Off, Music On/Off, Close, Back.
- Blank buttons: Green, Blue, Red, Purple.
- Economy: blank round quantity badge, car coin, blank coin container.

Expand the texture in the Unity Project window and assign a sub-sprite to a UI Image.
Use Image Type **Sliced** for `Button_Blank*` and `Container_Coin`.
Use Preserve Aspect for icons and coin. Overlay TMP for button labels, inventory and currency counts.
For disabled/pressed states use Button Color Tint; separate painted state sprites are not included.
The generated sprites are approximately 200–270 pixels each; they are intended for compact mobile HUDs.
The existing gameplay UI has not been replaced automatically.

## Prompt set / generation record

Base direction: production-ready cheerful cartoon car-match UI; thick dark navy outlines,
saturated candy colors, glossy upper-left highlights, chunky beveled depth, crisp cel shading;
original designs, no skull motifs, logos, labels, text or numbers; transparent background.

Final layout prompt:

> Preserve its exact appealing glossy cartoon art, colors and twenty icon designs. Change LAYOUT ONLY:
> strict 4 columns by 5 rows of equal rectangular cells, every cell exactly the same size, every sprite centered,
> at least 12 percent fully transparent padding on ALL FOUR sides of every cell. All twenty complete sprites
> visible, none cropped, no touching, no overlap, no stray paint or colored pixels between sprites, no text,
> no labels or numbers. Actual transparent background. Order row1 Undo, Super Undo, Shuffle, Magnet;
> row2 Settings, Play, Resume, Volume On; row3 Volume Off, Music On, Music Off, Blank Green wide button;
> row4 Blank Blue wide button, Blank Red wide button, Blank Purple square button, Blank Red circular quantity badge;
> row5 Gold car coin, Blank navy gold-rimmed coin container with left socket, Close red X, Back blue chevron.
> Wide buttons and coin container appear about 2.2 times as wide as tall and MUST be shrunk to fit WITHIN their one cell.
> Square buttons identical visual size. Badge and coin slightly smaller.

Final cleanup prompt:

> Clean up this sprite atlas for shipping in a game. Keep the exact twenty button/icon designs and exact
> 4-column, 5-row positions. REMOVE ALL the colored blue/red/yellow speckled debris, gray grid/separator lines,
> thin cell borders, and stray pixels outside the actual solid button silhouettes. Every gutter and empty part
> of each cell must be COMPLETELY TRANSPARENT alpha zero with NO texture, NO checkerboard, NO cell borders,
> NO glow, NO shadow haze. Preserve only the clean glossy button surfaces, dark outlines, coin and badge.
> Smooth antialiased clean closed edges on each separate sprite. Ensure no part touches the canvas edge.
> This is precise background extraction cleanup, do not introduce anything or rearrange anything. No text.

Generation used the built-in imagegen tool with `transparent_background: true`, followed by two imagegen layout/cleanup edits.
The abandoned drafts remain outside the repository in the tool's generated-images directory.
