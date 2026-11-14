# Team artist desktop texture

`Resources/Textures/DesktopArtist.png` is the unmodified 1121 × 657 woodgrain artwork supplied by the team through the user on 2026-11-15. It is a color texture, imported in sRGB with mipmaps, clamp wrapping and anisotropic filtering.

The tabletop material samples the painting in world XZ coordinates across the entire 4.58 × 1.7325 m top. Individual planks receive their corresponding slice rather than repeating the entire artwork. The projection survives static mesh combining. Top faces use the artwork as albedo without multiplying it by the old wood color or procedural grain. Old desktop wear overlays are disabled for this material; other room materials retain their original shading. Physical gaps and edges are unchanged. Authored scenes and the fallback builder use the same mapping.

Updated on 2026-11-15 with the team artist’s new dark red woodgrain texture. The source is used unchanged. Its aspect ratio differs from the tabletop; the existing whole-table UV projection stretches it to cover the top without repeating at each plank. Real plank gaps remain visible.
