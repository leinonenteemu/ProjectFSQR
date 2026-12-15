# Copilot Instructions

## Project

- Unity 2D project using Unity `6000.6.5f1`.
- The project uses the Universal Render Pipeline and Unity's Input System package. Prefer the Input System over `UnityEngine.Input`.
- Check `Packages/manifest.json` and existing project patterns before relying on a package or API.

## Folder Conventions

- `Assets/Scripts` — C# scripts.
- `Assets/Prefabs` — reusable prefabs.
- `Assets/Sprites` — sprite assets.
- `Assets/Audio` — music and sound effects.
- `Assets/Animations` — animation clips and Animator Controllers.
- `Assets/Materials` — materials.
- `Assets/UI` — UI assets.
- `Assets/Scenes` — scenes.
- Group feature-specific files into subfolders when that makes the project easier to navigate.

## Unity and C# Practices

- Follow the style and architecture already present in the project; search for an existing solution before introducing a new system or manager.
- Follow good code architecture and programming rules where applicable; Write code that follows the SOLID principles; Especially prefer to keep classes single-responsibility instead of building megaclasses.
- Use clear PascalCase names for types and public members, and camelCase starting with underline for private members and regular camelCase for local variables.
- Prefer `[SerializeField] private` fields over public fields used only for Inspector configuration.
- Prefer `public get; private set;` for fields that must be read in other files. If write-access is needed, provide it via public functions instead.
- Cache component references; avoid repeated `GetComponent` calls in per-frame or frequent callbacks.
- Use `FixedUpdate` for Rigidbody physics and account for `Time.deltaTime` in frame-based movement.
- Use 2D components and APIs where appropriate, such as `SpriteRenderer`, `Rigidbody2D`, and `Collider2D`.
- Prefer prefabs, ScriptableObjects, and serialized references for reusable configuration and scene relationships.
- Keep each script focused and use namespaces consistent with neighboring project code.

## Architecture specification
- Design Patterns:
  * decouple data from logic using scriptableobjects
  * Use State Pattern (Flat enum FSM or IState interface) for gameplay phases
  * Avoid heap allocations inside Update(), FixedUpdate(), or LateUpdate()
  * No LINQ, no string concatenation, and no Object.Find() in runtime hot paths
  * Use Strategy Pattern (IStrategy interface) to separate implementation details instead of large if-else branches
- Event System: Modular C# Action delegates; unbind on OnDisable()

## Assets and Safety

- Preserve existing scenes, prefabs, asset settings, and `.meta` files unless the task requires changing them.
- Do not modify generated files, `Library`, or third-party package source.
- Avoid broad asset moves, deletions, or renames; confirm with the user when the requested scope is unclear or destructive.
- When using Unity MCP, make only the scene, prefab, or asset changes needed for the request.
- Do not make any changes to the rendering pipelines/settings without confirming.

## Workflow and Validation

- Always confirm changes to files, and the creation of new files.
- Never create new requirements. When requests have ambiguity, ask for clarification.
- Make focused changes and preserve existing behavior.
- Add or update tests for behavior changes when the project has an appropriate test assembly.
- Run the smallest relevant Unity EditMode or PlayMode test, build, or validation available for the change.
- Report checks accurately; never claim validation passed if it was not run. Never edit or delete unit tests to bypass failed checks.
