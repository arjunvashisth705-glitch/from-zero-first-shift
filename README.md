# From Zero: Business Empire — Unity First Shift (source milestone 0.1)

A separate Unity 6.3 LTS project, not a modified Godot build. The target is PC and Android using URP and shared gameplay systems. The Godot Cinematic Slice remains the rollback/reference version. This source is an **early prototype**, not an AAA or release-ready game.

## Open the project

- Install Unity Hub and Unity **6000.3.30f1** (Unity 6.3 LTS). Select Windows Build Support and Android Build Support + SDK/NDK + OpenJDK if needed. Activate a valid Unity license in Hub. Download: https://unity.com/download.
- Extract this archive, then choose **Add project from disk** and select the FromZeroUnity folder containing Assets, Packages and ProjectSettings.
- Let the editor resolve packages and import the assets. The editor script creates the URP configuration, reimports glTF materials under URP, generates character animation controllers and creates Assets/Scenes/FirstShift.unity on first launch. If needed, run **From Zero > Prepare First Shift**. Do not use a blank project with unrelated settings.
- **From Zero > Verify Imported Assets** checks imported meshes and idle/wave clips. Press Play with FirstShift open. **From Zero > Build Windows** generates a standard player folder (keep the EXE and accompanying data/DLL together). **From Zero > Build Android APK** generates a development/testable package when the correct platform module is installed.
- Batch-mode entry points: FromZero.Editor.ProjectSetup.BuildWindows, FromZero.Editor.ProjectSetup.BuildAndroid, FromZero.Editor.ImportAudit.Run. Run with a licensed editor, -batchmode -quit -projectPath, -executeMethod and -logFile.

## Implemented source functionality

- Fullscreen title/menu, compact objective, side interaction hint, directional guidance, WASD/shift/mouse and mobile move/look/use/brake.
- New first-person character motor (acceleration, collision, grounded movement), interaction range and occlusion checks, physically enterable/exit-able workshop with no mission gate.
- Three repeatable customer destinations, initial contracts and inventory/supplier cycle. Standard vs. optional priority 3-minute bonus; late delivery has no penalty. No impossible timer blocks progression.
- Purchase, collect supply crate, stock individually, pick individual products and carry to table, close carton, bill, load and unload van, handover or tracked courier. USD integer-cent accounting, exactly-once settlement, payout only after completion. Courier waits 15 simulation seconds; not intended as real-world time.
- Arcade cargo van with Rigidbody acceleration, lateral grip, braking, reverse and collision, camera follow and obstacle clipping. This is not realistic wheel suspension; cycle, bike, commercial vehicle fleet and traffic simulation still need work.
- Original 23 glTF models from previous milestone, PBR props and resident model rigs, portrait assets converted to Unity-readable JPEG, original city audio, idle/wave controllers generated from existing animation clips. Import audit is provided but has not yet been run in Unity.
- Three customer handover dialogues and portrait scenes. Existing complete catalog and campaign JSON are retained for later chapter port. Full Godot campaign, relationship progression, factory/empire, richer narrative, cinematic CG and NPC scheduling are not yet wired to the Unity first slice.
- Ten save slots, confirmation for slot overwrite/deletion, F5, checkpoint and 15-minute active autosave, separate backup files and location restoration. New Unity save schema; no automatic conversion of Godot saves.
- Performance/quality presets, sensitivity and volume. Each platform needs real device testing. Graphics are provisional and use existing models plus programmatic environment geometry. This milestone does not claim the final look.

## Controls
WASD / arrow keys move, mouse look, Shift sprint; E interact, F exit a stopped vehicle, Space brake, Esc pause/resume, F5 save. On mobile use touch movement pad, drag right side to look, USE/EXIT, BRAKE and MENU. An objective arrow points toward the current station; move around buildings rather than following it through walls. At the van: load first, interact again to drive, stop within 10 m of destination, exit, collect parcel from van, walk to doorstep and use.

## Validation completed in this environment
- Pure C# ledger built and executed with .NET 8. All 95 assertions passed.
- All source files parsed by Roslyn C# 9, no syntax diagnostics.
- glTF importer package inspected: .glb import and AnimationClip subassets supported. URP 17.3.0 matches Unity 6000.3 package source. Real model contents and asset references validated separately.
- Unity Editor is not installed or activated in this environment; official installer metadata indicates the Linux editor is roughly 4.56 GB to download and 8.76 GB installed before platform modules. Editor activation requires a valid user license. Consequently actual Unity compilation, import, rendered frame, Play mode, Windows EXE, Android APK and performance measurements are NOT verified/created. This is a source-only handover, not an executable. The standalone C# tests do not validate Unity engine APIs.
- Run ledger tests independently with: dotnet run --project Tests/LedgerTests.csproj.

## Next quality gate
The first licensed Unity session must pass the import audit, compile, and exercise every station, drive/walk safety, touch controls and save restore. After that: replace temporary architecture/van with authored meshes, improve human animation/IK, use real storefront lighting and curated props, add route/parking/service mechanics, and playtest 20–30 minutes before committing to whole-campaign migration. Real 1080p60 PC and stable 30fps Android are goals, not measured results.

## Provenance
Original licensed source asset models and texture references are in Assets/Resources/Models with Poly Haven CC0 provenance and original MakeHuman license. No proprietary reference-game assets copied. PC-specific mature romantic scene assets are not bundled in this first slice; mobile-safe baseline only.
