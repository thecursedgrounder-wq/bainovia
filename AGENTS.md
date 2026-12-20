# Bainovia Hermes production team

Hermes project: **Bainovia**  
Kanban board: **bainovia-production**  
Primary workspace: repository root

## Project-wide rules

- Read `HERMES.md` first, then `HANDOFF.md`. Treat the handoff as the current project record and verify current files before relying on old claims.
- Keep work scoped to the requested task. Preserve unrelated user changes; do not commit or push unless the user asks.
- Before changing the project, state the intended files and completion check in the task notes. After each work step, append a dated entry to `HANDOFF.md` with files touched and what was actually checked.
- The Unity scene is generated. Change `bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs`, then use the documented full build. Never hand-edit the generated scene.
- Separate compile/build evidence from a running-game visual check. Report exactly which checks were run and their results.
- For code edits, inspect the callers and serialized scene/builder wiring. Preserve Unity `.meta` GUIDs and avoid regenerating assets without need.
- For art/3D changes, keep source concepts, generated/model inputs, Unity-ready exports, and import settings traceable. Do not overwrite source assets without a clear request.
- Do not add temporary diagnostics to `Assets` permanently. Remove temporary probes and matching `.meta` files before final verification.
- Do not install tools, plugins, packages, or change Hermes account/provider settings without a task that requires it.

## Role cards

Role instructions are in `.hermes/agents/`. Use the smallest useful role set; independent tasks can run in parallel, and a separate reviewer checks risky or cross-system work.

- `producer.md` — task breakdown, dependencies, handoff and scope.
- `game-design.md` — combat, progression, enemy and world rules.
- `gameplay-engineer.md` — Unity runtime systems and scene builder.
- `character-artist.md` — character/enemy concept and 3D asset pipeline.
- `animation-engineer.md` — rigs, clips, controllers and motion verification.
- `qa-reviewer.md` — independent build, runtime and visual evidence review.

Each role card is a task brief, not an enabled Hermes profile. The current Hermes install only has the `default` profile; Kanban tasks must be assigned to an available profile. Configure separate Hermes profiles and provider access only if/when true isolated specialist seats are needed.

## Kanban workflow

1. Write a concrete outcome and acceptance checks in each task.
2. Split work only when pieces are genuinely independent. Link dependencies when integration must wait for another task.
3. Assign each task to an available profile. Keep Unity edits serialized when tasks touch the scene builder, generated scene, or shared assets.
4. Move implementation to review when it is complete. The reviewer reports findings with file paths and evidence; do not self-certify as independent review.
5. Integrate, run the relevant checks, update `HANDOFF.md`, and report unchecked areas.

