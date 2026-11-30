from pathlib import Path
from datetime import datetime
import shutil

root=Path(__file__).parent
project=Path('C:/work/forest')
files={
    'Assets/Game/Scripts/ForestWhitePlayerAnimation.cs':'ForestWhitePlayerAnimation.cs',
    'Assets/Game/Editor/ForestWhitePlayerSetup.cs':'ForestWhitePlayerSetup.cs',
    'Assets/Game/WhiteBigWalk/MODEL_LOCK.md':'MODEL_LOCK.md',
}
for relative in files:
    assert not (project/relative).exists(),'Existing asset must be reviewed before overwrite: '+relative
backup=root/('unity-backup-'+datetime.now().strftime('%H%M%S'))
for relative in ['AGENTS.md','Assets/Game/Prefabs/ForestPlayer.prefab','Assets/Scenes/Gameplay/ForestPlayground.unity']:
    target=backup/relative;target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(project/relative,target)
for relative,source in files.items():
    target=project/relative;target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(root/source,target)
agents=project/'AGENTS.md'
text=agents.read_text(encoding='utf-8-sig')
section='''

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
'''
assert '## Approved white player model' not in text
agents.write_text(text+section,encoding='utf-8')
print('Installed white player animation/setup and model-lock documentation. Backup:',backup)
