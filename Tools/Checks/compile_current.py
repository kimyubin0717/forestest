from pathlib import Path
import xml.etree.ElementTree as ET,subprocess
root=Path(__file__).resolve().parents[2];stage=root/'Verification/CompileChecks';stage.mkdir(parents=True,exist_ok=True);unity=Path('C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Data')
tree=ET.parse(root/'Assembly-CSharp.csproj');refs=[]
for item in tree.iter():
    if item.tag.endswith('HintPath') and item.text:
        p=Path(item.text);p=p if p.is_absolute() else root/p
        if p.exists() and not p.name.startswith('Assembly-CSharp'):refs.append(p)
args=['/nologo','/target:library','/nostdlib+','/langversion:latest','/unsafe+','/define:UNITY_EDITOR;UNITY_STANDALONE_WIN;UNITY_6000_3_OR_NEWER','/out:'+str(stage/'Current.Runtime.dll')]
args+=['/reference:'+str(p) for p in dict.fromkeys(refs)]
args+=[str(p) for p in (root/'Assets/Game/Scripts').rglob('*.cs')]
rsp=stage/'runtime-compile.rsp';rsp.write_text('\n'.join('"'+s+'"' for s in args),encoding='utf-8')
result=subprocess.run([str(unity/'NetCoreRuntime/dotnet.exe'),str(unity/'DotNetSdkRoslyn/csc.dll'),'@'+str(rsp)],cwd=root,capture_output=True,text=True,encoding='utf-8',errors='replace')
(stage/'runtime-compile.txt').write_text(result.stdout+result.stderr,encoding='utf-8');print(result.stdout+result.stderr);print('Runtime compiler exit:',result.returncode);raise SystemExit(result.returncode)
