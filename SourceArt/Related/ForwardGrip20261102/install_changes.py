from pathlib import Path
import hashlib, json, shutil
from datetime import datetime

root=Path(__file__).parent
project=Path('C:/work/forest')
hashes=json.loads((root/'source-hashes.json').read_text(encoding='utf-8'))
for relative,expected in hashes.items():
    target=project/relative
    actual=hashlib.sha256(target.read_bytes()).hexdigest() if target.exists() else None
    assert actual==expected,'User change detected; restage: '+relative
backup=root/('backup-'+datetime.now().strftime('%H%M%S'))
for relative in list(hashes)+['Assets/Game/Prefabs/ForestPlayer.prefab','Assets/Scenes/Gameplay/ForestPlayground.unity']:
    source=project/relative
    if source.exists():
        copy=backup/relative;copy.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(source,copy)
for relative in hashes:
    shutil.copy2(root/relative,project/relative)
print('Installed',len(hashes),'files; backup:',backup)
