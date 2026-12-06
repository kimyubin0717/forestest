# 손그림 텍스처의 명암(붓터치)만 남긴 무채색 버전을 만든다. 색은 Unity 재질 _BaseColor로 입힌다.
import sys
import numpy as np
from PIL import Image

SRC = 'C:/work/forest/Assets/Game/World/PaintedStyle/Textures/'
JOBS = [('PS_Plaster', 'PS_PlasterNeutral', 0.95), ('PS_RoofSlate', 'PS_RoofNeutral', 0.9), ('PS_Shutter', 'PS_ShutterNeutral', 0.92)]

for src, dst, target in JOBS:
    a = np.asarray(Image.open(SRC + src + '.png').convert('RGB')).astype(np.float32) / 255.0
    lum = a @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)
    g = np.clip(lum / lum.mean() * target, 0, 1)
    out = (np.repeat(g[..., None], 3, axis=2) * 255 + 0.5).astype(np.uint8)
    Image.fromarray(out, 'RGB').save(SRC + dst + '.png')
    print(dst, round(float(g.mean()), 3), round(float(g.min()), 3), round(float(g.max()), 3))
