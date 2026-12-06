# HDRP canyon — experimental Unity vertical slice

A separate Unity exploration prototype inspired by the supplied canyon reference. It does **not** replace or port the current Raylib game: combat, characters, arenas, multiplayer, UI, and save systems are not yet wired to Unity. The existing C# gameplay uses .NET 8/C# 12 features which Unity 2022 does not support directly; a later port needs an explicit compatibility layer or a rewrite. Do not distribute this slice as the finished Mellstroynost game.

## Open and run

1. Install **Unity 2022.3.62f1** through Unity Hub with the desired build platform. Open the `UnityHDRP` folder as a project. Unity Package Manager must be able to download HDRP 14.0.11 and its dependencies.
2. Wait for package import and compilation. Select **Mellstroynost → Create HDRP canyon scene**. This creates a pipeline asset and a scene under `Assets/PathlessInspired/Generated`, sets the project's graphics/quality pipeline, and adds the scene to Build Settings. It will replace the current open scene (after the usual save prompt) and the project's pipeline settings; use it in this separate project only.
3. If Unity opens the HDRP Wizard, apply the HDRP configuration fixes and restart the editor if requested. In particular, confirm the HDRP global settings and default resources exist and that the active quality level uses the created HDRP asset. If the sky is black or materials are pink, check the console and HDRP Wizard first.
4. Press Play. **WASD** moves relative to the camera, **mouse** looks, **left Shift** sprints and produces the energy ribbon, **Esc** releases the mouse, click to recapture. There is deliberately no HUD.
5. To build, use File → Build Settings; the generated canyon scene is already in the scene list. The shader references are serialized on the scene bootstrap so they are included in a player build.

## What is implemented

- Deterministic procedural sandstone canyon meshes, valley floor and distant mountains, broad warm/cool hand-tuned vertex colors, painted diffuse response and a fixed sun direction in a custom HDRP forward shader. These are generated **once** at startup, not re-created every frame. There are no texture maps or imported sculpted assets.
- A gradient HDRP sky, simple cloud forms, a single small cabin, foliage and one perched eagle. The eagle and explorer are temporary geometric silhouettes, not rigged or animated assets.
- HDRP global volume with fixed exposure, ACES tonemapping and bloom. Distance color separation is built into the painted shader. No grain or chromatic aberration is enabled.
- Two moving emissive trail meshes (Unity TrailRenderer), a GPU-rendered spark particle system, and collision-aware third-person camera. These respond to sprint rather than depicting a separate authored flight sequence. No separate fullscreen motion-streak post effect is included.

## Current limitations

This is a **prototype**, not an exact reproduction of the supplied screenshot or The Pathless. Procedural geometry, limited shading and placeholder figures are substantially less detailed than hand-sculpted assets. The painted shader uses an artist-defined directional lighting approximation and distance haze; it does not receive HDRP shadows, GI, decals, or HDRP material lighting. It is not a Lumen/Nanite pipeline. There are no independently authored rock corridors or gameplay mechanics from the original arena yet.

The editor, shader compilation, player build, actual appearance and performance have **not** been verified in Unity in this environment. 60 FPS is a target, not a measurement; profile on the intended GPU at target resolution. HDRP platform/graphics API support and package restore depend on the user's Unity installation. To approach the reference further, replace procedural blocks with authored meshes and materials, add rigged eagle/hero animation, integrate lighting/shadows and real albedo textures, and benchmark before tuning post effects.
