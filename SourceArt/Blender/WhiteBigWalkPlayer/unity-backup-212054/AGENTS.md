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
