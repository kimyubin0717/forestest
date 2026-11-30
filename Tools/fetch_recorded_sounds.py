"""Cache licensed source media outside Unity Assets. No retries or parallel workers."""
import html
import json
import re
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CACHE = ROOT / 'Tools' / 'SoundSources'
CACHE.mkdir(exist_ok=True)
SOURCES = [
    ('axe','xkeril',753925), ('soil','dr19',353907),
    ('bike','Rudmer_Rotteveel',719482), ('drill','deleted_user_7146007',383446),
    ('watering_can','Nox_Sound',711528), ('dirt_step','lzmraul',389454),
    ('grass_step','Adielees9',331167), ('stone_step','Frigus_XIII',456428),
    ('pickaxe','abstraktgeneriert',233629), ('wind','kyles',454359),
    ('crickets','Sclolex',210540), ('stream','guidofm',509174),
    ('cave','editor_adp',162116), ('rocks','adamgryu',336023),
    ('excavator','tilllt',474442),
    ('whoosh','qubodup',60026), ('punch','sound_and_fury',652659),
    ('door','musicandsoundyay',452754), ('blast','Rudmer_Rotteveel',336009),
]


def get(url, limit=None):
    headers={'User-Agent':'Mozilla/5.0'}
    if limit: headers['Range']=f'bytes=0-{limit-1}'
    request = urllib.request.Request(url, headers=headers)
    with urllib.request.urlopen(request, timeout=25) as response:
        data = response.read(limit or 32 * 1024 * 1024)
        assert len(data) < 32 * 1024 * 1024, 'Source exceeds size limit'
        return data


if __name__ == '__main__':
    manifest = {}
    for key, author, sound_id in SOURCES:
        page = f'https://freesound.org/people/{author}/sounds/{sound_id}/'
        evidence = CACHE / (key + '.html')
        if not evidence.exists():
            evidence.write_bytes(get(page))
        text = evidence.read_text(encoding='utf-8')
        licenses = re.findall(r'href="(https?://creativecommons.org/(?:publicdomain|licenses)/[^\"]+)"',text)
        assert licenses, (key,'No license found')
        license_url = licenses[-1]
        assert '/zero/' in license_url or '/by/4.0/' in license_url, (key,license_url)
        media = re.search(r'https://cdn\.freesound\.org/previews/[^\s"<>]+-hq\.mp3',text).group()
        title = html.unescape(re.sub('<[^>]+>','',re.search(r'<h1[^>]*>(.*?)</h1>',text,re.S).group(1))).strip()
        dest = CACHE / (key + '.mp3')
        if not dest.exists():
            dest.write_bytes(get(media,2*1024*1024 if key=='excavator' else None))
        manifest[key] = dict(author=author,title=title,source=page,download=media,
                             license=license_url,local=str(dest.relative_to(ROOT)))
        (CACHE/'sources.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
        print(key,round(dest.stat().st_size/1024),'KB',license_url,flush=True)
    for key, author, page, media in [
        ('wood_step','mikeask','https://opengameart.org/content/steps-in-wood-floor',
         'https://opengameart.org/sites/default/files/steps%20in%20wood%20floor.wav'),
        ('birds','isaiah658','https://opengameart.org/content/ambient-bird-sounds',
         'https://opengameart.org/sites/default/files/birds-isaiah658_0.ogg'),
        ('tree','kheetor','https://opengameart.org/content/tree-chop-fall-thud',
         'https://opengameart.org/sites/default/files/chop-tree-fall.ogg'),
    ]:
        evidence = CACHE/(key+'.html')
        if not evidence.exists(): evidence.write_bytes(get(page))
        text=evidence.read_text(encoding='utf-8')
        assert 'CC0' in text
        dest=CACHE/(key+Path(media).suffix)
        if not dest.exists(): dest.write_bytes(get(media))
        manifest[key]=dict(author=author,title=key,source=page,download=media,
                           license='https://creativecommons.org/publicdomain/zero/1.0/',local=str(dest.relative_to(ROOT)))
        (CACHE/'sources.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
        print(key,round(dest.stat().st_size/1024),'KB',flush=True)
