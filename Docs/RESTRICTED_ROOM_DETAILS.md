# Restricted records and wall details

Three static inspection props are installed by `RestrictedRoomDetails` when the room initializes, without recreating the authored scenes:

- A closed archive folder resting on the desktop: TOP SECRET, Zone K-17, observation records, copy 02. Its single 0.8 mm card shell folds around a shallow paper stack. The archive tab, clip, grey strips and corner mark were removed at the team’s request.
- The former empty right-wall chart becomes a pinned internal-review notice. Three inspections repeat 02:14; a skewed correction slip reads “New clock. Same time.” This is an environmental hint, not an explanation of the unknown voice or a new investigation branch.
- A framed control-perimeter survey on the left wall, with terrain contours, an irregular outer boundary, a hatched exclusion area, three labelled checkpoints, service passages, north arrow and a manually crossed-out access point. It is not expedition GPS data or a new route map.

All three can be clicked for a close view, including during quiet pause. Initial cutscene/modal interaction guards remain shared with the other room props. New focus IDs are accepted by saved-game validation. All document text and hover labels have Russian/English localization. Printed text uses bounded layout regions; a higher font raster size does not enlarge the physical text. The same region constraints apply when switching language.

Geometry is assembled once and grouped by material; no Update loop or new textures. Existing door/cabinet handles receive backplates and stems connecting them to door faces. The entry handle previously had a gap between its rear and the door surface.

`WorldTextDepth` replaces ordinary TextMesh font materials with shared `Signal/WorldText` materials using ZTest LEqual and ordinary scene lighting. Opaque desk boards, drawers and walls therefore occlude labels. CRT text keeps its separate power-aware shader. Font atlas rebuilds are handled by an event, without per-frame polling or editing the font asset material.

Verification: `WorldTextDepthChecks` renders actual world-font text behind an opaque blocker and without the blocker; the hidden image must contain no bright glyph pixels, while the unobstructed image must retain visible glyphs. The player smoke test also checks each new prop exists, is raycast-accessible from its inspection pose, opens the correct focus, localizes and preserves quiet pause. Screenshots: restricted-folder[/-en], incident-board[/-en], zone-plan[/-en] in the authoring workspace's room-details-check folder.

## Follow-up visual corrections

Unlit document ink initially appeared luminous against dim paper. World text now receives scene lighting, has an explicit white material tint and resets the inherited font render queue. The folder uses a lighter manila cover and a restrained bold heading. Its placement replaces the old loose paper stack; the old forms are inactive in both authored scenes.

The segmented mug handle was replaced in both authored room scenes by one smoothly shaded continuous tube, with a thicker 14 mm middle and broader end connections embedded into the mug body. The original cylinders are inactive before build-time mesh combining. Mesh asset: `Art/Generated/SmoothMugHandle.asset`. `RoomDetailTools.UpdateAuthoredDetails` updates it without rebuilding room foundations.

Verification of the final layout revision: room-layout-check/result.txt PASS (actual player); room-layout-playmode.log PASS (Editor Play Mode); C# and asset/translation validation PASS. Visually inspected Russian and English folder/notice/perimeter-plan screenshots, drawer view from below, oblique cabinet view and smooth mug handle. Text stays within document margins without overlapping rows; opaque-surface font test retains unobstructed glyphs and hides blocked glyphs. Linux and Windows preview plus main Linux build refreshed; Windows runtime not tested.

## Folder form, survey detail and pedestal floor

`FolderCoverMesh` builds one closed thin shell across the lower cover, rounded left fold and upper cover. Paper leaf edges lie inside the fold; there are no thick disconnected cover slabs. The mug handle loop is about 16% wider and 10% taller, with its ends still embedded in the mug body.

Both pedestal bases previously ended at y=0.04, exactly the floor-board top plane. Their lower faces now rest at y=0.04 and upper faces at y=0.065. Shell side/back lower edges are also y=0.04. This removes the coincident visible floor/base planes. Changes are applied to both authored scenes and mirrored in the drawer fallback builder.

Final form revision verified in actual player: room-form-final-check/result.txt PASS; room-form-final-playmode.log PASS. Inspected folder-side-profile.png (thin folded cover with internal leaves), zone-plan.png / zone-plan-en.png (expanded schematic), mug-smooth-handle.png and pedestal-floor-clearance.png. The player also checks the pedestal base is above the floor plane. All three builds refreshed. 

## Three-section window

The central upright and horizontal crossbar are inactive in both authored scenes. Two full-height dividers at x=-1.5 and x=1.5 create a 3 m wide central section with narrow side sections inside the original 4.8 m opening. The outer frame and scenery remain. Fallback room geometry uses the same four vertical positions; no crossbar. This is real frame geometry, not an edit to the panorama.
Window follow-up: all three builds succeeded (window-three-build.log); actual player frame window-three-view.png inspected; Editor Play Mode window-three-playmode.log PASS. No crossbar or center upright appears in the current player. Source/asset/translation validation passed. Windows executable built, not run on Windows.

Window joint correction: dividers now derive their height from the actual inner rail bounds, with 12 mm embedded at each end, and use rail depth minus 2 mm rather than the old recessed 150 mm post depth. This hides the end caps within the rail volumes and avoids a parallax gap or coplanar front surfaces. Fallback dividers use the matching 1.464 m height / 0.298 m depth. All three builds refreshed (window-joints-build.log).

## Final continuous-frame construction

Supersedes the separate-rail joint revision: `WindowFrameMesh` now builds the outer frame and both dividers as one solid mesh around three openings. Interior bar junctions have no end faces, diagonal bevel caps or intersecting surfaces. The entire frame uses the same painted-steel material and a common front/back depth. Both scenes reference `Art/Generated/ContinuousWindowFrame.asset`; old rails/posts/dividers are inactive before build-time combining. The fallback builder uses the same mesh generator. Linux and Windows previews and Linux development player were rebuilt (window-solid-build.log).
Final frame profile is 100 mm deep (z=3.375–3.475), mounted into the wall opening; the former 300 mm exposed depth is removed. The survey's hand cross is moved inward, clear of the outer boundary. Survey contour segments are geometrically clipped around it to leave an unmarked paper area, with no overlay patch. Cross strokes are slightly thicker. All three builds refreshed (plan-cross-final-build.log).

Final perimeter joins: terrain contours are clipped to the irregular outer boundary as well as the clearance around the cross. The western service passage ends at the exact intersection with the boundary (-0.4723077, -0.08), without a projecting end or gap. Verified the latest rendered plan in Editor Play Mode (plan-joined-review.log PASS); all three players rebuilt (plan-joined-build.log). The optional `-signal-art-review` editor smoke-test flag captures the plan and window with an offscreen camera for visual review.
