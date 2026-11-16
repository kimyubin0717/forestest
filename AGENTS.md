# Unity project

This is the live Unity project at `C:/work/forest`, Unity 6000.3.11f1.

Use the `unity_mcp` MCP server for scene, GameObject, component, prefab, asset,
console, play-mode, build, and editor operations. It connects locally at
`http://127.0.0.1:8080/mcp`. Read project info and editor readiness first, and
confirm the target instance is `forest@88d9c3bf535d4dda` before making changes.
The installed MCP for Unity package is version 10.2.0. `execute_code` can run
C# against the live Unity Editor API when a dedicated tool is insufficient.

If the current chat has not refreshed its MCP tool catalog, use the same MCP
server through `C:/work/unity-tools/unity_client.py`, with the interpreter
`C:/work/unity-tools/server-env/Scripts/python.exe`. To avoid shell quoting
errors, save a JSON request file and invoke `unity_client.py --request <path>`.
Request shape: `{"tool":"manage_scene","arguments":{"action":"get_active"}}`,
or `{"resource":"mcpforunity://editor/state"}`.

Connection bootstrap: `Assets/Editor/ForestMcpConnection.cs`. Unity's
Auto-Start on Editor Load is enabled. Server source and uv binaries are in
`C:/work/unity-tools`; retain this directory for automatic startup.

Do not discard unsaved scenes or overwrite user changes to test the connection.
For tests, use a temporary additive scene and close only that scene afterward.
Unsaved scene names can change across play-mode domain reloads: locate a test
scene through its unique test object's scene rather than its old name.

Setup documentation and verification log: `C:/work/unity-tools/README.md`
and `C:/work/unity-tools/verification.json`.


## Codex Blender to Unity workflow

Blender 5.2 is connected through the `blender` MCP server on localhost:9876.
Use `execute_blender_code` for Blender Python and the existing Unity MCP for
Unity scene, prefab and asset operations. Newly configured MCP tools require
a Codex restart. The installed MCP package is mcp-for-blender 2.2.6.

Create generated models inside `CodexExport` in Blender. Create one child
collection per model; that child collection name becomes the FBX filename.
Use `import codex_unity_bridge as bridge; collection = bridge.ensure_collection('ModelName')`
and link only the intended objects to that collection. Do not delete unrelated
scene objects or export the entire user scene. Call `bridge.export_all()` when
an immediate export is needed. Changes to the export collections automatically
export after a short idle interval, in Object mode and outside animation playback.

FBX destination: `C:/work/forest/Assets/Generated/Blender/<ModelName>.fbx`.
Blender sources belong outside Assets, under `C:/Users/pkt10/Documents/Codex3D/Models/`.
Do not place .blend sources in Unity Assets; that invokes Unity's separate
Blender conversion path. Use meters, Blender Z up and FBX -Z forward / Y up.
Bone leaf generation and animation baking are disabled in the static-model
export preset; explicitly adjust the workflow when the user requests animation.
Keep collection names unique after filename sanitization.

Unity's `Assets/Editor/CodexBlenderAutoImport.cs` polls only the generated FBX
folder, waits for stable files and imports them while the editor is in Edit mode.
The scene is not populated automatically. If requested, instantiate the FBX or
create a prefab using Unity MCP after verifying import and console state.

Before MCP tools are refreshed, use the fallback client:
`C:/work/unity-tools/server-env/Scripts/python.exe C:/Users/pkt10/Documents/Codex3D/blender_client.py --script <python-file>`.
This runs the script inside the open Blender instance through its local bridge.

Configuration, recovery notes and verification: `C:/Users/pkt10/Documents/Codex3D/README.md`.
This setup uses Codex-generated Blender Python and does not require a separate
paid 3D-generation API. Do not enable paid Meshy/Tripo/Rodin services unless asked.


## Approved white player model — preserve geometry

The user approved WhiteBigWalkPlayer on 2026-11-02 and explicitly asked to keep
its modeling unchanged after rigging/animation integration. Read
`Assets/Game/WhiteBigWalk/MODEL_LOCK.md` before any player/viewmodel edit.
The canonical source is
`C:/Users/pkt10/Documents/Codex3D/Models/WhiteBigWalkPlayer/WhiteBigWalkPlayer.blend`;
the rigged derivative is `WhiteBigWalkPlayer_Rigged.blend` beside it.
Keep the round head/body, thin limbs, spherical fingerless hands, white materials
and black pupils. Do not redesign, recolor, remesh, regenerate or replace this
model, including via older setup menus, unless the user explicitly requests it.
For a first-person viewpoint request, adjust only the camera/FOV/clipping/view
offsets and bone pose while preserving the approved rest mesh and proportions.
Do not touch the character for unrelated tool, NPC, UI, world or gameplay work.
`MODEL_LOCK_HASHES.json` and `rig-report.json` beside the source record its baseline.
The model is used by ForestPlayer.prefab and ForestPlayground.unity through
Assets/Game/WhiteBigWalk and ForestWhitePlayerAnimation. Retain those connections.

## Work by requested part — user preference 2026-11-05

Read `PARTS.md` first. The canonical editable runtime source is under `Assets/Game/Scripts/<part>`; editor helpers/checks are under `Assets/Game/Editor/<part>`.
Edit the requested part and its direct dependencies only. Broaden the scope only when a shared-code change actually affects other callers.
Do not run all historical installers, re-create the whole scene, re-export every asset, or repeat the full test suite for a local request.
Use the smallest relevant verification: the edited visual/interaction, compilation for code, and the part's checks when needed. File organization needs GUID/reference/compile checks, not a new gameplay run.
`Editor/Archive/Installers` and external `Archive/CodeSnapshots` are history, not the source to reinstall for each edit.
Preserve approved player geometry, existing save IDs, asset GUIDs, and unrelated user changes.


## Fast part edits — user preference 2026-11-15

Start with NEXT_TASK.md and the relevant PARTS.md row. Read historical reports only when diagnosing a specific failure. Work one requested part at a time and report a completed part before combining more work.

Map rendering is ForestVillageOverlay; marker discovery is ForestNpcQuestMarkerSystem; each 3D marker is ForestNpcQuestMarker. Mining light creation belongs to ForestMiningLight.Ensure, called by ForestGameSession.ResetRun, not by UI.

Use ForestMapSetup.Apply for map-only authoring and ForestQuestMarkerSetup.Apply for marker-only authoring. ForestEveningSetup.Apply and ForestApprovedQa.Run are combined historical workflows, not the default for small edits. Do not generate an asset unless its source geometry/material/layout changed.

For ordinary edits, compile and run the relevant named checks in PARTS.md. Add a targeted visual check when the visual changed. Broaden only for demonstrated shared dependencies. Do not repeat whole test assemblies, world generation, exports, or project cloning by default.

Reusable local tools are in Tools/; compiler output is Verification/CompileChecks. C:/Users/pkt10/free-mining/Archive contains old patches/requests/source copies; never replay them over current Unity sources. Existing Unity asset paths, class names, GUIDs and save IDs remain protected.
