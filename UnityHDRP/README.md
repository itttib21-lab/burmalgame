# Mellstroynost — Unity HDRP local battle preview

This is an **incomplete Unity port**, not the finished game. The shared combat, five characters, 20 authored arena definitions, hazards, bot logic and local match are connected to the HDRP scene. Multiplayer, lobby/chat, rematch across a network, full settings, original audio and the full in-game presentation are **not ported**. It is not compatible with the Raylib game's network sessions yet.

## Run

1. Install Unity **2022.3.62f1** through Unity Hub, extract this archive to a new folder, and open its `UnityHDRP` folder as a project. Package Manager needs internet access for HDRP 14.0.11 and its dependencies.
2. Wait for import and compilation. Select **Mellstroynost → Create HDRP canyon scene**. This replaces the open scene after the usual save prompt and configures this separate project's pipeline and Build Settings. If prompted, apply HDRP Wizard fixes and restart if requested.
3. Press Play. In the lobby select a character on the bottom row, choose the **АРЕНЫ** tab for a map, adjust the bot count and click **ИГРАТЬ**. WASD moves relative to the camera; mouse aims; left click attacks; right click, E and Q use abilities; T taunts; Esc returns to the menu. The round ends when the player dies or the last opponent is defeated. Click «Реванш» for a new local round.
4. For a Unity Player build, use File → Build Settings after generating the scene. The project uses Unity's legacy Input Manager. It is not an executable until built in Unity.

## What is implemented

- The gameplay core under `Assets/Mellstroynost/Core` is generated from `MellstroynostGame/Game` by `python3 tools/sync-unity-core.py`. It targets Unity's C# 9 / .NET Standard 2.1 surface. Do not edit generated files by hand. Core combat and map tests are run against this copy in CI.
- Local authoritative fixed-step simulation handles movement, attacks, cooldowns, status effects, map walls, hazard effects and bots; Unity displays the same positions. The layouts use each original map's authored walls and hazards. Hazard discs are simplified visual markers, not fully themed maps.
- HDRP painted canyon cliffs, gradient sky, bloom and improved but still procedural placeholder fighters. A lobby inspired by the supplied screenshot has a central 3D character, tabs, character cards and a play button. Generated sound effects can be toggled in the lobby. Camera-relative A/D and mouse axes are adapted for Unity's handedness and tested in the pure control checks. Fighters have procedural joint movement, running, attack, hit reaction and death poses; they are not rigged characters or motion-captured animation.

## Known limitations

The Unity editor, actual rendering, UI and frame rate have not been tested in this environment. The adapter is type-checked against limited test stubs, which cannot guarantee Unity API or shader behavior. No 60 FPS claim is made. The rendered world remains a 3D presentation of a ground-plane combat simulation: no jumping or vertical combat. Scenery is decorative; only authored arena walls participate in simulation collision. The shader uses an artist-defined lighting approximation rather than HDRP GI or real-time shadows. The characters are still procedural shapes, not production-quality sculpted/rigged models; the sound effects are synthesized placeholders. Models, map art, sound, animation and multiplayer need substantial further work.
