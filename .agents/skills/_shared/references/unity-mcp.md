# Unity MCP Quick Reference

## Service

- URL: http://127.0.0.1:8080/mcp
- Local server version: MCP for Unity 10.3.0.
- Server package is installed under .ai-tools/python-packages and runs with the existing Conda Python.
- Manage with scripts/ai/mcp-server.ps1 start, status, stop, or restart.
- Client diagnostic: scripts/ai/unity_mcp_client.py with the Conda Python and PYTHONPATH set to .ai-tools/python-packages.

## Resources

- mcpforunity://editor/state: readiness and project state.
- mcpforunity://scene/gameobject-api: GameObject schema.
- mcpforunity://prefab-api: prefab schema.
- mcpforunity://tests: test catalog.
- mcpforunity://instances: connected Unity instances.
- mcpforunity://rendering/stats: rendering metrics when available.

Always list resources before assuming a URI exists.

## Common Tools

- manage_editor: play, pause, stop, undo, redo, tag/layer operations.
- manage_scene: active scene, hierarchy, create, load, save, close, validate.
- manage_gameobject: create, modify, delete, duplicate, move.
- manage_components: add, remove, set properties.
- manage_prefabs: create and edit prefabs.
- manage_asset: import, create, move, modify, delete, search.
- read_console: get or clear Console entries.
- refresh_unity: refresh assets and compilation.
- manage_build: build and build-settings operations.
- manage_camera: list cameras and take Game View or Scene View screenshots.
- validate_script: syntax and standard C# validation.
- find_gameobjects and find_in_file: bounded discovery.

Read a tool input schema before calling it. Tool names and actions change between releases.

## Safe Loop

1. Read Editor state and Console.
2. Make the smallest scoped UI or asset operation.
3. Verify hierarchy or asset state.
4. Run tests or enter Play Mode.
5. Capture evidence.
6. Stop Play Mode.
7. Remove temporary scenes, objects, and screenshots that are not approved evidence.

## Notes

- A successful HTTP handshake does not prove Unity is connected. Check mcpforunity://instances and Editor state.
- MCP failures must be reported with the exact action and error.
- Do not use MCP to bypass OpenSpec approval or user change preservation.
