from pathlib import Path
import xml.etree.ElementTree as ET,subprocess
root=Path(__file__).resolve().parents[2];stage=root/'Verification/CompileChecks';stage.mkdir(parents=True,exist_ok=True);unity=Path('C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Data')
def compile_set(project,out,sources,extra):
    tree=ET.parse(root/project);refs=[]
    for item in tree.iter():
        if item.tag.endswith('HintPath') and item.text:
            p=Path(item.text);p=p if p.is_absolute() else root/p
            if p.exists() and not p.name.startswith(('Assembly-CSharp','ForestQA.')):refs.append(p)
    refs+=extra
    args=['/nologo','/target:library','/nostdlib+','/langversion:latest','/unsafe+','/define:UNITY_EDITOR;UNITY_EDITOR_WIN;UNITY_STANDALONE_WIN;UNITY_6000_3_OR_NEWER','/out:'+str(stage/out)]
    args+=['/reference:'+str(p) for p in dict.fromkeys(refs)];args+=[str(p) for p in sources]
    rsp=stage/(out+'.rsp');rsp.write_text('\n'.join('"'+s+'"' for s in args),encoding='utf-8')
    result=subprocess.run([str(unity/'NetCoreRuntime/dotnet.exe'),str(unity/'DotNetSdkRoslyn/csc.dll'),'@'+str(rsp)],cwd=root,capture_output=True,text=True,encoding='utf-8',errors='replace')
    (stage/(out+'.compile.txt')).write_text(result.stdout+result.stderr,encoding='utf-8');print(result.stdout+result.stderr);print(out,'compiler exit:',result.returncode);return result.returncode
runtime=stage/'Current.Runtime.dll'
code=compile_set('Assembly-CSharp-Editor.csproj','Current.Editor.dll',list((root/'Assets/Game/Editor').rglob('*.cs')),[runtime])
if code:raise SystemExit(code)
code=compile_set('ForestQA.EditMode.csproj','Current.EditModeTests.dll',list((root/'Assets/Game/Tests/QA/Editor').glob('*.cs')),[runtime,stage/'Current.Editor.dll'])
raise SystemExit(code)
