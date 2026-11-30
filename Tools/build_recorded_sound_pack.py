"""Replace physical sounds in place using licensed recordings; keep UI cues intact."""
import csv
import hashlib
import json
import subprocess
import sys
import wave
from pathlib import Path

import numpy as np
import generate_sound_pack as audio

ROOT = Path(__file__).resolve().parents[1]
CACHE = ROOT/'Tools'/'SoundSources'
OUT = ROOT/'Assets'/'Sound'
STAGE = ROOT/'Verification'/'SoundRealism20261124'/'Staging'
FFMPEG = Path('C:/work/media_edit_20261019/tools/ffmpeg-9.0.2-essentials_build/bin/ffmpeg.exe')
RATE = audio.RATE
sources = json.loads((CACHE/'sources.json').read_text(encoding='utf-8'))
decoded = {}
provenance = {}


def read(key):
    if key not in decoded:
        cmd = [str(FFMPEG),'-v','error','-threads','1','-i',str(ROOT/sources[key]['local']),
               '-t','70','-ar',str(RATE),'-ac','2','-f','f32le','-']
        data = subprocess.run(cmd,capture_output=True,check=True).stdout
        x = np.frombuffer(data,dtype='<f4').reshape(-1,2).astype(float)
        assert np.isfinite(x).all() and len(x)>RATE*.05,key
        decoded[key] = x
    return decoded[key].copy()


def excerpt(key,start,seconds,mono=True):
    x = read(key)
    start = min(max(0,start), max(0,len(x)/RATE-seconds))
    x = x[round(start*RATE):round((start+seconds)*RATE)]
    return x.mean(axis=1) if mono else x


def event(key,seconds=.5,earliest=.15):
    x=read(key).mean(axis=1)
    block=441
    env=np.sqrt(np.mean(x[:len(x)//block*block].reshape(-1,block)**2,axis=1))
    env[:round(earliest*100)]=0
    peak=int(np.argmax(env))
    onset=peak
    while onset>0 and env[onset-1]>env[peak]*.09 and peak-onset<20:
        onset-=1
    start=max(0,onset/100-.012)
    return excerpt(key,start,seconds),start


def loop_excerpt(key,start,seconds):
    # Crossfade a head/tail overlap, then rotate the splice inside the clip.
    x=excerpt(key,start,seconds,mono=False)
    edge=min(round(.2*RATE),len(x)//8)
    a=np.linspace(0,1,edge)[:,None]
    bridge=x[-edge:]*(1-a)+x[:edge]*a
    return np.concatenate([x[edge:-edge],bridge])


def put(path,keys,x,changes,loop=False,peak=.72):
    group,name=path.split('/')
    row=old[path+'.wav']
    audio.save(group,name,row['label'],x,loop=loop,peak=peak)
    provenance[path+'.wav']={'keys':keys,'changes':changes}


if __name__=='__main__':
    if '--inspect' in sys.argv:
        for key in sources:
            x=read(key)
            _,start=event(key)
            print(key,'seconds',round(len(x)/RATE,3),'event',round(start,3),flush=True)
        sys.exit()
    old={r['file']:r for r in csv.DictReader((OUT/'Sound_List.csv').open(encoding='utf-8-sig'))}
    previous=STAGE.parent/'validation.json'
    before=(json.loads(previous.read_text(encoding='utf-8'))['before_sha256'] if previous.exists() else
            {p.relative_to(OUT).as_posix():hashlib.sha256(p.read_bytes()).hexdigest() for p in OUT.rglob('*.wav')})
    audio.OUT=STAGE
    for name,key in [('Dirt','dirt_step'),('Grass','grass_step'),('Stone','stone_step'),('Wood','wood_step')]:
        x,start=event(key,.42)
        put('Movement/Footstep_'+name,[key],x,f'녹음 중 한 걸음 발췌({start:.3f}s부터), 모노, 가장자리 페이드',peak=.57)
    x,start=event('dirt_step',.32)
    put('Movement/Jump',['dirt_step'],x,'흙 바닥을 차고 나가는 짧은 발 마찰음으로 편집; 전자음 제거',peak=.48)
    x,start=event('dirt_step',.5)
    y,_=event('grass_step',.35)
    audio.add(x,y,.035,.4)
    put('Movement/Land',['dirt_step','grass_step'],x,'실제 발 착지와 잔디 마찰을 겹침',peak=.68)
    x,start=event('bike',.45)
    put('Tools/Tool_Equip',['bike'],x,'자전거 기계 접촉 녹음의 짧은 딸깍거림으로 장비 취급 표현',peak=.5)
    x,_=event('whoosh',.49,0)
    put('Tools/Tool_Miss',['whoosh'],x,'대나무 막대 휘두르기 녹음, 모노, 전자음 없음',peak=.56)
    x,_=event('punch',.55,0)
    put('Tools/Punch_Impact',['punch'],x,'펀치 폴리 녹음에서 충격 한 번 발췌',peak=.66)
    x,start=event('axe',.75)
    put('Tools/Axe_Hit',['axe'],x,f'실제 작은 도끼로 마른 가지를 찍는 타격 한 번({start:.3f}s부터); 합성 톤을 섞지 않음',peak=.8)
    x=read('tree').mean(axis=1)
    put('Tools/Tree_Fall',['tree'],x,'나무 갈라짐·쓰러짐 효과음, 원본 흐름 유지, 모노')
    x=read('pickaxe').mean(axis=1)
    put('Tools/Pickaxe_Hit',['pickaxe'],x,'곡괭이 타격 원본 전체, 모노')
    x,start=event('rocks',1.25)
    put('Tools/Ore_Break',['rocks'],x,'돌 부딪힘과 부스러기 녹음 발췌, 모노')
    x,start=event('soil',.85)
    put('Tools/Soil_Dig',['soil'],x,'작은 삽으로 흙과 풀뿌리를 파는 실제 녹음, 한 번 발췌')
    put('Tools/Drill_Loop',['drill'],loop_excerpt('drill',8,6).mean(axis=1),'실제 충전 드릴의 연속 작동 구간(8~14초), 반복 접합',True,.6)
    x,_=event('blast',2.7)
    put('Tools/Blast_Drill',['blast'],x,'실제 폭죽 폭발 녹음, 자연 잔향 유지; 굴착 폭발 용도로 사용',peak=.76)
    x,start=event('soil',1.1)
    put('Farming/Till',['soil'],x,'삽으로 흙·뿌리를 긁고 뒤집는 녹음 발췌')
    x=excerpt('soil',start+.1,.55)*np.linspace(1,.2,round(.55*RATE))
    put('Farming/Plant',['soil'],x,'흙을 헤치고 덮는 마찰 구간을 짧고 부드럽게 편집',peak=.48)
    x=excerpt('stream',3,1.8)
    can=excerpt('watering_can',19.3,1.8)
    x=x+.12*can
    envelope=np.minimum(np.arange(len(x))/(RATE*.12),1)*np.minimum(np.arange(len(x))[::-1]/(RATE*.25),1)
    put('Farming/Water',['stream','watering_can'],x*envelope,'실제 흐르는 물과 금속 물뿌리개 물 움직임을 짧은 물 붓기 형태로 편집',peak=.58)
    x,_=event('grass_step',.7)
    put('Farming/Harvest',['grass_step'],x,'실제 풀 마찰·짓눌림 소리를 수확 폴리로 편집; 음계 제거',peak=.5)
    put('Vehicles/Bicycle_Ride_Loop',['bike'],loop_excerpt('bike',4,7).mean(axis=1),'실제 페달·체인·바퀴 녹음에서 주행 구간, 반복 접합',True,.5)
    put('Vehicles/Excavator_Engine_Loop',['excavator'],loop_excerpt('excavator',2,8).mean(axis=1),'미니 굴착기 현장 녹음에서 엔진 구간, 반복 접합',True,.57)
    put('Vehicles/Excavator_Work_Loop',['excavator'],loop_excerpt('excavator',12,9).mean(axis=1),'미니 굴착기 현장 녹음의 별도 작업 구간, 반복 접합',True,.63)
    x=read('door').mean(axis=1)
    put('Life/Door',['door'],x,'실제 나무 문 여닫기 녹음, 모노, 원본 순서 유지',peak=.62)
    for name,key,start,duration,peak in [
        ('Wind_Leaves_Loop','wind',5,24,.35),('Day_Birds_Loop','birds',2,25,.4),
        ('Night_Insects_Loop','crickets',3,28,.32),('Water_Stream_Loop','stream',1,22,.4),
        ('Cave_Drips_Loop','cave',4,28,.36)]:
        put('Ambience/'+name,[key],loop_excerpt(key,start,duration),'녹음 기반 환경음 발췌, 스테레오 유지, 반복 접합',True,peak)
    assert len(provenance)==29
    # Validate every staged replacement before overwriting the corresponding old WAV.
    assert len(list(STAGE.rglob('*.wav')))==29
    for row in audio.rows:
        destination=(OUT/row['file']).resolve()
        assert destination.is_relative_to(OUT.resolve()) and row['file'] in before
        destination.write_bytes((STAGE/row['file']).read_bytes())
        old[row['file']]=row
    after={p.relative_to(OUT).as_posix():hashlib.sha256(p.read_bytes()).hexdigest() for p in OUT.rglob('*.wav')}
    assert set(after)==set(before) and len(after)==38
    assert all(after[k]!=before[k] for k in provenance)
    assert all(after[k]==before[k] for k in before if k not in provenance)
    with (OUT/'Sound_List.csv').open('w',encoding='utf-8-sig',newline='') as f:
        writer=csv.DictWriter(f,fieldnames=list(next(iter(old.values()))));writer.writeheader();writer.writerows(old.values())
    credits=[]
    for path in old:
        if path in provenance:
            item=provenance[path]
            for key in item['keys']:
                src=sources[key]
                credits.append(dict(file=path,kind='녹음·폴리 기반 편집',author=src['author'],title=src['title'],
                    source_url=src['source'],license='CC0 1.0' if '/zero/' in src['license'] else 'CC BY 4.0',
                    license_url=src['license'],download_url=src['download'],changes=item['changes'],accessed='2026-11-24'))
        else:
            credits.append(dict(file=path,kind='직접 코드 합성',author='이 프로젝트에서 Codex로 합성',title=old[path]['label'],
                source_url='',license='외부 음원 사용 없음',license_url='',download_url='',
                changes='기존 알림·UI 음원 유지',accessed='2026-11-24'))
    with (OUT/'Sound_Sources.csv').open('w',encoding='utf-8-sig',newline='') as f:
        writer=csv.DictWriter(f,fieldnames=list(credits[0]));writer.writeheader();writer.writerows(credits)
    lines=['효과음 출처 및 편집 기록 / 2026-11-24','',
        '38개 파일 중 실제 소리·폴리 기반 29개, 직접 코드 합성 알림/UI 9개.',
        'Freesound는 공개 HQ MP3 미리듣기를 사용하여 PCM WAV로 변환했습니다. 원본 무손실 WAV는 아닙니다.',
        'CC0 파일: 원본 페이지와 라이선스 링크를 아래에 기록했습니다.',
        '굴착기 2개 파일은 CC BY 4.0입니다. 배포 시 아래 크레딧을 포함하세요:',
        '"190611_MiniExcavator" by tilllt — https://freesound.org/people/tilllt/sounds/474442/ — CC BY 4.0',
        'https://creativecommons.org/licenses/by/4.0/ — Excerpted, converted to mono, level adjusted and crossfaded for looping.',
        'CC BY 4.0 원본의 권리는 원작자에게 있습니다. 변경본이라는 표시와 저작자·원본·라이선스 링크를 유지하세요.',
        '이 목록은 프로젝트 38개 WAV 전부를 포함합니다. 한 파일에 여러 소스를 쓴 경우 여러 행입니다.','']
    for c in credits:
        lines.extend([c['file'],f"  구분: {c['kind']} | 원작자: {c['author']} | 제목: {c['title']}",
            f"  원본: {c['source_url'] or '외부 음원 없음'}",f"  라이선스: {c['license']} {c['license_url']}",
            f"  편집: {c['changes']}",''])
    (OUT/'CREDITS.txt').write_text('\n'.join(lines),encoding='utf-8')
    (OUT/'README.txt').write_text('효과음 38종 / 44,100 Hz PCM 16-bit WAV\n'
        '실제 소리·폴리 녹음 기반 29개, 알림·UI 합성음 9개. 배경음악 없음.\n'
        '교체 전 WAV는 동일 경로에서 덮어써 제거했습니다. old/new 등 중복 파일 없음.\n'
        '파일 목록: Sound_List.csv / 파일별 출처: Sound_Sources.csv / 배포용 크레딧: CREDITS.txt\n'
        '굴착기 2개 파일은 CC BY 4.0 출처 표기가 필요합니다. CREDITS.txt를 배포물에 포함하세요.\n'
        '실제 흙·풀·물 녹음을 파종·수확·물 주기 등 폴리로 편집한 파일도 있습니다.\n'
        'Loop 파일만 반복 재생용입니다. 게임 내 재생 연결은 아직 적용하지 않았습니다.\n',encoding='utf-8')
    report=STAGE.parent
    (report/'validation.json').write_text(json.dumps(dict(replaced=29,unchanged=9,total=38,
        checks='WAV readback, no clipping, edge fades, loop seam, 38 paths unchanged, 29 hashes changed, 9 unchanged',
        before_sha256=before,after_sha256=after,files=audio.rows),ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps(dict(replaced=29,unchanged=9,total=38,credits_rows=len(credits)),ensure_ascii=False))
