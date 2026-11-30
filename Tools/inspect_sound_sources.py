import re
import sys
import urllib.request

for url in sys.argv[1:]:
    print('PAGE', url, flush=True)
    req = urllib.request.Request(url, headers={'User-Agent':'Mozilla/5.0'})
    html = urllib.request.urlopen(req, timeout=20).read().decode()
    print('\n'.join(sorted(set(re.findall(r'https[^\s"<>]+?(?:\.mp3|\.ogg|\.wav|\.zip|\.7z)', html)))))
    print('\n'.join(line[:600] for line in html.splitlines() if 'data-mp3' in line or 'creativecommons.org/publicdomain' in line))
