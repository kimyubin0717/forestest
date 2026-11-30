from pathlib import Path
import json, hashlib

root=Path(__file__).parent
project=Path('C:/work/forest')
updates={}
for name in ['ForestTwoHandGrip','ForestToolPresentation']:
    updates['Assets/Game/Scripts/'+name+'.cs']=(root/(name+'.cs')).read_text(encoding='utf-8')
updates['Assets/Game/Editor/ForestForwardGripSetup.cs']=(root/'ForestForwardGripSetup.cs').read_text(encoding='utf-8')
for relative in ['Assets/Game/Scripts/ForestFirstPersonTool.cs','Assets/Game/Scripts/ForestToolStroke.cs','Assets/Game/Editor/ForestResourceWorldSetup.cs','Assets/Game/Editor/ForestTradeWorldSetup.cs','Assets/Game/Editor/ForestTwoHandSetup.cs']:
    text=(project/relative).read_text(encoding='utf-8-sig')
    if relative.endswith('ForestFirstPersonTool.cs'):
        assert 'internal bool IsPickaxe =>' in text
        text=text.replace('    public float pickupDistance', '    internal bool IsOverheadTool => game != null && game.SelectedSlot >= 1 && game.SelectedSlot <= 4;\n    public float pickupDistance',1)
        text=text.replace('new Vector3(0f, -0.28f, 01.10f)','new Vector3(0f, -.29f, .68f)')
    elif relative.endswith('ForestToolStroke.cs'):
        assert text.count('tool.IsPickaxe')==2
        text=text.replace('tool.IsPickaxe','tool.IsOverheadTool')
        text=text.replace('곡괭이는 올리는 동작으로 준비하고','내리찍기 도구는 올리는 동작으로 준비하고')
    else:
        text=text.replace('new Vector3(0f, -.28f, 1.10f)','new Vector3(0f, -.29f, .68f)')
        text=text.replace('rig.upperGrip=-.12f;rig.lowerGrip=-.12f;', 'rig.upperGrip=0f;rig.lowerGrip=0f;')
        text=text.replace('rig.upperGrip = -.12f; rig.lowerGrip = -.12f;', 'rig.upperGrip = 0f; rig.lowerGrip = 0f;')
        text=text.replace('-.43f,.06f','-.53f,.15f').replace('-.43f, .06f','-.53f, .15f')
    updates[relative]=text
hashes={}
for relative,text in updates.items():
    target=project/relative
    hashes[relative]=hashlib.sha256(target.read_bytes()).hexdigest() if target.exists() else None
    staged=root/'Assets'/Path(relative).relative_to('Assets')
    staged.parent.mkdir(parents=True,exist_ok=True)
    staged.write_text(text,encoding='utf-8')
(root/'source-hashes.json').write_text(json.dumps(hashes,indent=2),encoding='utf-8')
assert len(updates)==8
print('Staged',len(updates),'files. Gameplay economy, inventory and damage thresholds unchanged.')
