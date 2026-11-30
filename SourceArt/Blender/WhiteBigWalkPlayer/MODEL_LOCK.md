# White Big Walk player — approved model lock

User instruction (2026-11-02): 리깅과 애니메이션을 Unity에 적용한 뒤 모델링은 그대로 유지하고, 이후 시점 수정이 필요할 때만 조정한다.

The approved design is the white character with a round head, side oval eyes, short bill, large round body, small chest, thin curved limbs and spherical fingerless hands. Preserve its geometry, proportions, white materials and black pupils. Do not redesign, recolor, remesh, regenerate, replace the hands with human hands, add fingers, add clothes, or restore the earlier character/mitten models without an explicit new user request.

Source of truth: `WhiteBigWalkPlayer.blend`. Its SHA-256 is recorded in `rig-report.json`. Authored geometry and transforms are recorded in `MODEL_LOCK_HASHES.json`. The source file is unchanged by rigging.

Rigged derivative: `WhiteBigWalkPlayer_Rigged.blend`. Curve meshes are evaluated copies of the approved source, with skeletons and skin weights added. Animation and bone posing may deform the model at runtime; they do not authorize redesigning the saved rest geometry.

Unity integration:

- `Assets/Generated/Blender/WhiteBigWalkBody.fbx`
- `Assets/Generated/Blender/WhiteBigWalkFirstPerson.fbx`
- `Assets/Game/WhiteBigWalk/WhiteBigWalkCharacter.prefab`
- `Assets/Game/WhiteBigWalk/WhiteBigWalkFirstPerson.prefab`
- `Assets/Game/Prefabs/ForestPlayer.prefab`
- `Assets/Scenes/Gameplay/ForestPlayground.unity`
- `ForestWhitePlayerAnimation` drives movement clips and the collision-resolved held-tool grip.

Future first-person view requests may adjust the camera, FOV, clipping, view offsets and arm/hand bone pose. Keep the approved mesh, hand sphere shape, material colors and body proportions unchanged. Do not modify the character merely while working on tools, scenery, NPCs, UI or unrelated gameplay.

Body clips: Idle, Walk, Run, Jump, Wave. First-person clips: Idle, Walk, Run, Hold. Held-tool swing remains driven by the existing manual mouse gesture and contact limiter, with the white rig following the same accepted handle pose.

Blender automatic export remains off. Re-export only an explicitly requested model/rig change; keep `.blend` sources outside Unity Assets.
