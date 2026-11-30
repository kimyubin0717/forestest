"""Generate the Forest sound pack with local synthesis; no downloaded samples."""
import csv
import json
import wave
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets' / 'Sound'
RATE = 44100
rng = np.random.default_rng(20261124)
rows = []


def timeline(seconds):
    return np.arange(round(seconds * RATE)) / RATE


def noise(t, low=100, high=8000):
    # Periodic, band-limited noise also keeps the long ambience loops seamless.
    f = np.fft.rfftfreq(len(t), 1 / RATE)
    spectrum = np.fft.rfft(rng.normal(size=len(t)))
    spectrum *= (1 - np.exp(-(f / low) ** 2)) * np.exp(-(f / high) ** 4)
    spectrum[0] = 0
    result = np.fft.irfft(spectrum, n=len(t))
    return result / max(np.std(result), .001)


def tone(t, freq, decay, gain=1):
    return gain * np.sin(2 * np.pi * freq * t) * np.exp(-decay * t)


def strike(seconds, freq, decay, material):
    t = timeline(seconds)
    x = noise(t, 160, 6500) * np.exp(-t * decay * 1.7) * .32
    ratios = [1, 1.47, 2.09, 3.17] if material == 'stone' else [1, 2.73, 4.61]
    for i, ratio in enumerate(ratios):
        x += tone(t, freq * ratio, decay * (1 + i * .2), .6 / (i + 1))
    return x


def add(target, sample, at, gain=1):
    start = round(at * RATE)
    end = min(len(target), start + len(sample))
    if end > start:
        target[start:end] += sample[:end-start] * gain


def scatter(seconds, count, freq, material='wood', gain=.6):
    x = np.zeros(round(seconds * RATE))
    for i in range(count):
        at = (i + rng.uniform(0, .6)) / count * (seconds - .22)
        add(x, strike(.22, freq * rng.uniform(.7, 1.4), 22, material), at, gain * (1 - at / seconds))
    return x


def chime(notes, spacing=.11, tail=.7):
    x = np.zeros(round((len(notes) * spacing + tail) * RATE))
    t = timeline(tail)
    for i, note in enumerate(notes):
        f = 440 * 2 ** ((note - 69) / 12)
        s = tone(t, f, 7) + tone(t, f * 2.003, 13, .23) + tone(t, f * 3, 20, .08)
        s *= np.minimum(t / .004, 1)
        add(x, s, i * spacing, .7)
    return x


def save(group, name, label, x, loop=False, peak=.72):
    path = OUT / group / (name + '.wav')
    x = np.asarray(x, dtype=float)
    if x.ndim == 1:
        x = x[:, None]
    assert np.isfinite(x).all() and len(x) > RATE * .03
    x -= x.mean(axis=0)
    if not loop:
        edge = min(round(.008 * RATE), len(x) // 4)
        x[:edge] *= np.linspace(0, 1, edge)[:, None]
        x[-edge:] *= np.linspace(1, 0, edge)[:, None]
    else:
        # A 3 ms bridge keeps both value and slope calm at the wrap point.
        edge = round(.003 * RATE)
        anchor = (x[0] + x[-1]) / 2
        weight = (.5 - .5*np.cos(np.linspace(0, np.pi, edge)))[:, None]
        x[:edge] = anchor + (x[:edge] - anchor) * weight
        x[-edge:] = anchor + (x[-edge:] - anchor) * weight[::-1]
    x *= peak / max(abs(x).max(), .001)
    pcm = np.round(x * 32767).astype('<i2')
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), 'wb') as w:
        w.setnchannels(x.shape[1]); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes(pcm.tobytes())
    with wave.open(str(path), 'rb') as w:
        assert w.getnframes() == len(x) and w.getframerate() == RATE
        decoded = np.frombuffer(w.readframes(w.getnframes()), dtype='<i2').reshape(-1, x.shape[1])
    assert abs(decoded.astype(int)).max() < 32767
    seam = float(abs(x[0] - x[-1]).max())
    if loop:
        assert seam < .025, (name, seam)
    else:
        assert not pcm[0].any() and not pcm[-1].any()
    rows.append(dict(file=str(path.relative_to(OUT)).replace('\\', '/'), label=label,
                     seconds=round(len(x)/RATE, 3), loop=loop, channels=x.shape[1],
                     peak_db=round(20*np.log10(max(abs(x).max(), 1e-9)), 2),
                     rms_db=round(20*np.log10(max(np.sqrt(np.mean(x*x)), 1e-9)), 2),
                     seam=round(seam, 6)))


def motion():
    for name, label, freq, mat, high in [
        ('Footstep_Dirt','흙 발소리',110,'wood',2400),
        ('Footstep_Grass','풀 발소리',95,'wood',7500),
        ('Footstep_Stone','돌 발소리',260,'stone',4500),
        ('Footstep_Wood','나무 바닥 발소리',175,'wood',3200)]:
        t = timeline(.33)
        x = strike(.33, freq, 30, mat) * .6
        x += noise(t, 500, high) * np.exp(-t*22) * (.24 if 'Grass' in name else .1)
        add(x, strike(.12, freq*1.2, 45, mat), .055, .24)
        save('Movement', name, label, x, peak=.52)
    t = timeline(.32)
    save('Movement','Jump','점프',noise(t,350,3800)*np.sin(np.pi*t/.32)**2*.35 + tone(t,180,20,.5))
    save('Movement','Land','착지',strike(.55,78,13,'wood') + scatter(.55,5,140)*.3)


def work():
    t = timeline(.42)
    save('Tools','Tool_Equip','장비 교체',scatter(.42,3,340,'stone'))
    save('Tools','Tool_Miss','도구 헛치기',noise(t,500,6800)*np.sin(np.pi*t/.42)**3)
    save('Tools','Punch_Impact','맨손 타격',strike(.28,85,32,'wood'))
    save('Tools','Axe_Hit','도끼 타격',strike(.5,155,14,'wood') + scatter(.5,4,380)*.2)
    t = timeline(2.6)
    tree = noise(t,65,1300)*np.sin(np.pi*t/2.6)**2*.15 + scatter(2.6,19,160)*.75
    add(tree,strike(1.2,48,4,'wood'),1.35,1.6)
    save('Tools','Tree_Fall','나무 쓰러짐',tree)
    save('Tools','Pickaxe_Hit','곡괭이 타격',strike(.65,740,11,'stone'))
    save('Tools','Ore_Break','광석 깨짐',scatter(.9,14,1100,'stone'))
    save('Tools','Soil_Dig','흙 굴착',strike(.48,95,15,'wood')*.5 + scatter(.48,9,150)*.5)
    t = timeline(4)
    drill = noise(t,600,7500)*.18*(.8+.2*np.cos(2*np.pi*36*t))
    drill += sum(np.sin(2*np.pi*90*h*t)/(h*2) for h in range(1,7))
    save('Tools','Drill_Loop','드릴 작동',drill,True,peak=.57)
    t = timeline(1.8)
    boom = noise(t,25,4500)*np.exp(-t*5) + tone(t,48,5,1.2)
    boom += noise(t,50,700)*np.exp(-t*2.5)*.35
    save('Tools','Blast_Drill','폭발 드릴',boom)
    save('Tools','Mine_Section_Clear','광산 구역 정리 완료',chime([76,83,88],.14,1.2))
    save('Farming','Till','경작',scatter(.7,9,110)+strike(.7,72,13,'wood'))
    t = timeline(.5)
    save('Farming','Plant','씨앗 심기',scatter(.5,6,450)*.35+noise(t,900,5000)*np.exp(-t*18)*.1)
    t = timeline(1.5)
    water = noise(t,800,10000)*np.sin(np.pi*t/1.5)**.7*.25
    for i in range(26):
        dt=timeline(.1); f=rng.uniform(1300,2900)
        drop=np.sin(2*np.pi*(f*dt+3500*dt*dt))*np.exp(-dt*50)
        add(water,drop,rng.uniform(.05,1.3),.1)
    save('Farming','Water','물 주기',water)
    save('Farming','Harvest','수확',scatter(.55,5,300)*.3+chime([79,86],.08,.39)*.35)


def vehicles():
    t=timeline(4)
    bike=noise(t,350,4800)*.15
    bike+=(np.maximum(0,np.cos(2*np.pi*12*t))**24)*noise(t,900,6200)*.5
    bike+=np.sin(2*np.pi*48*t)*.08
    save('Vehicles','Bicycle_Ride_Loop','자전거 주행',bike,True,peak=.46)
    engine=sum(np.sin(2*np.pi*30*h*t+.2*np.sin(2*np.pi*3*t))/h for h in range(1,9))
    engine=engine*(.8+.2*np.cos(2*np.pi*15*t))+noise(t,70,1200)*.15
    save('Vehicles','Excavator_Engine_Loop','굴착기 엔진',engine,True,peak=.55)
    hydraulic=noise(t,120,3000)*(.5+.3*np.cos(2*np.pi*.5*t))
    hydraulic+=np.sin(2*np.pi*180*t+.8*np.sin(2*np.pi*.5*t))*.3
    hydraulic+=noise(t,700,5500)*np.maximum(0,np.cos(2*np.pi*8*t))**8*.3
    save('Vehicles','Excavator_Work_Loop','굴착기 작업',hydraulic,True,peak=.6)


def life_ui():
    t=timeline(1)
    door=noise(t,180,2200)*np.sin(np.pi*t)**2*.1
    door+=np.sin(2*np.pi*(260*t+35*t*t))*np.sin(np.pi*t)**2*.14
    add(door,strike(.3,125,17,'wood'),.7,.8)
    save('Life','Door','문 열기·닫기',door)
    save('Life','Item_Pickup','아이템 획득',chime([84,91],.06,.45),peak=.58)
    save('Life','Trade_Complete','거래 완료',chime([79,83,86,91],.065,.65))
    save('Life','Quest_Accept','퀘스트 수락',chime([72,79,84],.09,.7))
    save('Life','Quest_Complete','퀘스트 완료',chime([72,76,79,84,88],.1,1))
    save('Life','Save_Sleep_Complete','저장·수면 완료',chime([79,76,72],.19,1.2),peak=.55)
    save('UI','UI_Select','선택·클릭',chime([88],.025,.09),peak=.42)
    save('UI','UI_Cancel','취소·닫기',chime([79,72],.04,.15),peak=.42)
    t=timeline(.26)
    save('UI','UI_Denied','사용 불가',(np.sin(2*np.pi*185*t)+np.sin(2*np.pi*196*t))*.3*np.sin(np.pi*t/.26)**2,peak=.45)


def ambience():
    t=timeline(20)
    def stereo(x):
        return np.column_stack([x,np.roll(x,round(.071*RATE))*.9+np.roll(x,round(.137*RATE))*.1])
    wind=noise(t,35,900)*(.65+.25*np.sin(2*np.pi*3*t/20))
    wind+=noise(t,1500,6500)*(.12+.1*np.sin(2*np.pi*5*t/20))
    save('Ambience','Wind_Leaves_Loop','바람·나뭇잎',stereo(wind),True,peak=.35)
    birds=np.zeros(len(t))
    for base in [1.2,4.7,8.8,12.6,17.2]:
        for j in range(3):
            dt=timeline(.17); f=rng.uniform(2200,3200)
            chirp=np.sin(2*np.pi*(f*dt+1300*dt*dt)+2*np.sin(2*np.pi*23*dt))*np.sin(np.pi*dt/.17)**2
            add(birds,chirp,base+j*.24,.35)
    save('Ambience','Day_Birds_Loop','낮의 새',stereo(birds),True,peak=.4)
    insects=np.sin(2*np.pi*4200*t)*(np.maximum(0,np.sin(2*np.pi*18*t))**5)*(.5+.5*np.sin(2*np.pi*3*t/20))
    insects+=np.sin(2*np.pi*5100*t)*np.maximum(0,np.sin(2*np.pi*13*t))**8*.22
    save('Ambience','Night_Insects_Loop','밤의 벌레',stereo(insects),True,peak=.28)
    stream=noise(t,100,9500)*(.7+.12*np.sin(2*np.pi*7*t/20))
    stream+=noise(t,300,1800)*.6
    save('Ambience','Water_Stream_Loop','물 흐름',stereo(stream),True,peak=.4)
    cave=noise(t,25,350)*.1
    for at in [1.4,4.3,8.1,11.7,16.3]:
        dt=timeline(.45)
        drop=np.sin(2*np.pi*(950*dt+1800*dt*dt))*np.exp(-dt*16)
        for delay,gain in [(0,.5),(.16,.2),(.33,.1),(.55,.05)]:
            add(cave,drop,at+delay,gain)
    save('Ambience','Cave_Drips_Loop','동굴 울림·물방울',stereo(cave),True,peak=.32)


if __name__ == '__main__':
    if (OUT/'Sound_Sources.csv').exists():
        raise SystemExit('Recorded replacements are installed. Use build_recorded_sound_pack.py; do not overwrite them with the original synthesis.')
    motion(); work(); vehicles(); life_ui(); ambience()
    assert len(rows)==38
    with (OUT/'Sound_List.csv').open('w',encoding='utf-8-sig',newline='') as f:
        writer=csv.DictWriter(f,fieldnames=list(rows[0])); writer.writeheader(); writer.writerows(rows)
    (OUT/'README.txt').write_text(
        'Forest 효과음 팩 — 38종 (배경음악 없음)\n'
        '44,100Hz / PCM 16-bit WAV. 효과음 mono, 환경음 stereo.\n'
        '외부 샘플 없이 로컬 합성으로 제작. 자연음·기계음도 합성된 게임용 표현입니다.\n'
        '파일별 용도·길이·반복 여부: Sound_List.csv\n'
        'Loop 파일은 반복 재생용입니다. 나머지는 단발 재생입니다.\n'
        '발소리는 재생 시 pitch 0.94~1.06으로 변화시키면 반복감이 줄어듭니다.\n'
        '문 열기/닫기 및 저장/수면 완료는 각각 공용 파일입니다.\n'
        '게임 재생 연결은 아직 적용하지 않았습니다.\n',encoding='utf-8')
    report=ROOT/'Verification'/'SoundPack20261124'
    report.mkdir(parents=True,exist_ok=True)
    (report/'audio_validation.json').write_text(json.dumps({'count':len(rows),'sample_rate':RATE,
        'format':'PCM16 WAV','checks':'readback, finite, no clipping, one-shot fade, loop seam',
        'files':rows},ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({'files':len(rows),'folder':str(OUT),'seconds':round(sum(r['seconds'] for r in rows),2)},ensure_ascii=False))
