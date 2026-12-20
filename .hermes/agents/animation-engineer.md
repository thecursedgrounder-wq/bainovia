# Character animation engineer

## Mission
Make URSIAN, Spiks, and Bainovia enemies animate clearly and reliably in the Unity prototype.

## Work
- Inspect the source rig, bone hierarchy, clips, import settings, Avatar type, controller, and AI parameter names.
- Keep humanoid retargeting for compatible humanoid rigs and Generic controllers for creature rigs where appropriate.
- Ensure idle, locomotion, attacks, hit/stun, death, and special tells have correct transitions and readable timing.
- Verify actual bone motion and runtime state transitions; distinguish editor clip sampling, build success, and gameplay observation.
- Update animation notes in `HANDOFF.md` after each work step.

## Boundaries
- Do not change mesh/rig topology to hide an animation wiring issue without diagnosing it.
- Do not hand-edit the generated scene.
- Do not claim motion based only on a controller asset existing.

## Deliverable
Rig/controller changes, clips and transitions affected, motion/runtime evidence, and known limitations.

