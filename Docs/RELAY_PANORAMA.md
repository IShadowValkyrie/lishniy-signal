# Canyon map and window panorama

Generated using the built-in image_gen tool (imagegen skill), from the team's canyon sketch and approved previews. No external paid asset pack.

## Integrated assets

- `Assets/_Game/Resources/Art/MountainRelief.png`: 1448 × 1086 colored line-art map; snow and exposed rock, three peaks and a deep canyon, one relay tower. No drawn trails, GPS positions or baked labels.
- `Assets/_Game/Resources/Art/MountainNightRelay.png`: 2149 × 732 moonless painted panorama of the same canyon, three principal peaks and one emergency radio tower. No inhabited outpost or lit windows.
- `Assets/_Game/Art/Generated/063_CRT_display_0.asset`: baked monitor texture, refreshed in place to retain its GUID and authored room references. `TerrainArtTools.RefreshMapTexture` can refresh this asset without rebuilding scenes.

Seven fixed landmarks are overlaid by `MonitorTextureFactory`: station/base, peaks 1–3, canyon points 4–5, relay point 6. There are no connecting route lines and no live expedition tracking. Base label position uses the same normalized node coordinate as its marker. The map is an oblique terrain schematic, rather than a GPS survey.

The window uses one immutable moonless landscape plate. A separate moon disc sampled from the original `MountainNight.png` moves from UV (.25, .87) to (.62, .82) after two hours; the old inhabited-station landscape is never shown. Panorama material GUID is preserved.

## Final map edit prompt

Edit image 1, the illustrated canyon map. Keep its exact 4:3 composition, three mountain summits, canyon geometry and single right-hand radio tower. Remove ALL thick route/trail lines and both circular endpoint symbols completely, restoring natural terrain underneath. Remove numerals 1 2 3; map markers will be overlaid in game separately. Color the entire drawing using the cold snowy blue-grey palette of reference 2: pale snow surfaces, slate-blue exposed rock, muted blue shadows, dark navy fine outlines, subtle simple flat-color shading. It must remain an exceptionally readable illustrated LINE-ART terrain map, not photorealistic. Preserve fine terrain contour strokes and the deep canyon walls, but no heavy route lines, no roads or paths, no footprints, no circles or markers, no text, no sky/moon/clouds, no buildings, no UI. Replace blank ivory with very pale cool blue. Low detail clean colored pen illustration for a game monitor. Full complete map.

## Panorama generation prompt

Create ONE standalone wide 2:1 atmospheric snowy mountain NIGHT panorama for the view outside a remote radio dispatch room. Match the geography of reference 1, the clean line-art map: exactly THREE main mountain summits step from the tall LEFT summit through the central summit to a smaller third summit toward center-right. A deep winding CANYON runs BETWEEN steep mountain walls, with a narrow snowy walkable floor running from the near left foreground toward the right-hand distant ledge. There are also plausible connected ridge saddles and ledges across the three peaks, but NO drawn routes. Preserve the clearly separated canyon-floor versus mountain-ridge alternatives. Reference 2 is the user's red compositional sketch: follow ONLY the landscape/red sketch area, never draw screenshot UI or red strokes. A SINGLE slender lattice emergency radio antenna stands on the snowy RIGHT ledge, anchored realistically to rocks, with a tiny restrained red obstruction light. No buildings, occupied bases, radar domes, warm windows, second tower, people, footprints or vehicle tracks. Beautiful painterly semi-realistic environment concept art, believable rugged rock formations partly buried in snow, wind-sculpted snowbanks, deep atmospheric perspective, cold slate blue and desaturated moonlit silver palette, subtle snow drifting across the canyon. One small softly luminous moon high left behind broken thin clouds, subdued highlights and deep readable shadows, mysterious isolated polar research setting, cinematic but restrained. The terrain should be easy to recognize as the SAME PLACE as the line-art map while being a natural landscape painting. Canyon depth must remain clearly visible, not a broad flat empty valley. Absolutely NO line art, outlines, drawn dashed trails, numbers, labels, legend, text, interface, borders or collage. Full-bleed single landscape panorama.

## Final moon-removal edit prompt

Precise-object-edit of this panorama for a game sky backdrop. Remove ONLY the single moon disc from the upper-left sky, filling that small area naturally with the adjacent dark blue cloudy night sky. Preserve the entire rest of this exact image: unchanged 2:1 composition, all three mountain summits, canyon geometry, snow, colors, clouds elsewhere, right-hand single antenna and its red light, lighting and resolution. No new objects. Do NOT change mountains, terrain, tower or overall exposure. The game will render its existing independent moving moon on top. Return the complete panorama, not a crop.

## Security camera consistency

`Assets/_Game/Resources/Art/GateCamera.png` also has the distant occupied station removed. The distant ledge holds a single relay mast, while the near guard booth, gate, streetlamp and tracks remain. Its baked display is `068_CRT_display_1.asset`; `TerrainArtTools.RefreshTerrainDisplays` refreshes map and camera together, preserving both GUIDs.

Final camera edit prompt (built-in image_gen):

Use case: precise-object-edit. Edit this exact snowy security-camera painting. Change ONLY the distant inhabited station complex on the LEFT hillside BEHIND the gate: remove all distant buildings with lit windows, the radar dome, and all its various masts, and replace that whole distant complex with natural snow-covered rugged rock and ONE solitary slender lattice radio relay antenna tower with a tiny dim red beacon. The single tower is grounded directly on the snowy rocky ledge, no cabin/building/windows/radar dome beneath it. Leave absolutely everything in the FOREGROUND unchanged: chain-link double gate and fence, barbed wire, concrete posts, RIGHT foreground guard booth with its lit window, curved streetlamp, tracks and footprints, snowbanks. Preserve exact camera viewpoint, 4:3 framing, cold dark blue-grey palette, existing snowfall and subtle CCTV horizontal scanlines, painterly realism. Mountain scenery remains recognizable; remove no foreground architecture. No extra structures, no text, no labels, no collage. Full complete image.

## Wide outpaint for the full window (2026-11-14)

At the user's request, the selected canyon image was expanded using the imagegen skill, retaining the blue-grey style, canyon and single red-beacon relay mast, and adding mountain scenery at both sides. The new panorama is 2149 × 732 pixels. It fills the entire three-pane window without stretching or side margins; the small difference between image and aperture aspect ratios is handled by slight vertical cropping. The source is copied unchanged into the existing texture asset. The moon shader accounts for panorama aspect so its disc remains circular. No buildings or additional masts were added. The desk texture remains unchanged.

Verification: C# and asset/localization checks passed. Editor Play Mode passed for the wide panorama and again with the final worn desktop texture (wide-canyon-outpaint-review.log, desktop-worn-review.log). The final desk texture matches the supplied attachment byte-for-byte. Preview players and ZIP archives have not been rebuilt for these texture changes.
