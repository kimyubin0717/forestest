from pathlib import Path
import shutil
import json

source = Path(__file__).resolve().parent
project = Path('C:/work/forest')
assert (project/'Assets/Generated/Blender').is_dir()
pack = json.loads((source/'manifest.json').read_text(encoding='utf8'))
assert len(pack['models']) == 50
target = project/'Assets/Game/Art/ForestEssentials50'
target.mkdir(parents=True, exist_ok=True)
editor = project/'Assets/Game/Editor'
editor.mkdir(parents=True, exist_ok=True)
shutil.copy2(source/'ForestEssentials50Builder.cs', editor/'ForestEssentials50Builder.cs')
shutil.copy2(source/'manifest.json', target/'manifest.json')
lines = ['# Forest Essentials 50', '', 'Blender에서 제작한 숲·농장·상점용 로우폴리 소품 50종입니다.', '',
    '- 프리팹: Prefabs/ — Unity 씬으로 드래그하여 사용합니다.',
    '- 전체 견본: Scenes/ForestEssentials50.unity',
    '- FBX: Assets/Generated/Blender/FEP_*.fbx',
    '- Blender 원본: C:/Users/pkt10/Documents/Codex3D/Models/ForestEssentials50/',
    '- Blender 전체 파일: ForestEssentials50_Gallery.blend를 열어 확인합니다. 각 FEP_*.blend는 Collection 라이브러리이므로 File > Append > Collection으로 가져옵니다.',
    '- 단위 1m, 바닥 원점, UV0 및 라이트맵 UV, URP Lit 공유 재질.',
    '- 원본 FBX의 축 보정은 프리팹 내부에 적용되어 있습니다. 프리팹 루트는 배율 1입니다.',
    '- 상자와 문은 Lid_Hinge_X / GateLeaf_Hinge_Y 피벗을 회전할 수 있습니다.',
    '- 충돌체는 고정 배경용입니다. 오목 MeshCollider 소품에 Rigidbody를 바로 추가하지 마세요.',
    '- 장식용 고사리와 버섯에는 충돌체가 없습니다.',
    '- 정적 소품입니다. 채집, 거래, 인벤토리 등록, 불빛/불꽃 효과, 상호작용 및 애니메이션은 연결하지 않았습니다.',
    '- 기존 플레이 씬과 빌드 씬 목록은 변경하지 않습니다. 견본의 레이어 31은 전시 카메라 격리용이며 프리팹 자체는 기본 레이어입니다.',
    '- 외부 다운로드, 유료 생성 서비스, 텍스처 없이 제작했습니다.', '',
    '| ID | 모델 | 분류 | 삼각형 | 충돌 |', '|---|---|---|---:|---|']
for m in pack['models']:
    lines.append(f"| {m['id']:02} | {m['label']} ({m['name']}) | {m['category']} | {m['triangles']:,} | {m['collision']} |")
lines.extend(['', f"전체 50종 합계: {pack['triangles']:,} triangles. 같은 소품을 다수 배치할 경우 실제 기기에서 성능을 확인하세요.", '',
    '재생성: Tools > Forest Essentials 50 > Build and verify pack. 생성된 재질/프리팹/견본을 다시 쓰므로 수동 편집본은 별도 복사본으로 보관하세요.'])
(target/'README.md').write_text('\n'.join(lines)+'\n',encoding='utf8')
(source/'README.md').write_text('\n'.join(lines)+'\n',encoding='utf8')
print(f'Installed builder and catalogue: {len(pack["models"])} models, {pack["triangles"]} triangles')
