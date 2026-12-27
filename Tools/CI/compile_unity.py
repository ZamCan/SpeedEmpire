"""Compile against the pinned installation, using a consistent set of Unity reference assemblies."""
from pathlib import Path
from xml.etree import ElementTree as ET
import subprocess,sys
stage,root=map(Path,sys.argv[1:]);managed=next(stage.glob('**/Data/Managed'))
ugui=next(stage.glob('**/BuiltInPackages/com.unity.ugui'));output=stage/'compile';output.mkdir()
defines='UNITY_STANDALONE;UNITY_STANDALONE_LINUX;UNITY_2022;UNITY_2022_3;UNITY_2022_3_OR_NEWER;UNITY_2022_2_OR_NEWER;UNITY_2022_1_OR_NEWER;UNITY_2021_3_OR_NEWER;UNITY_2021_2_OR_NEWER;UNITY_2021_1_OR_NEWER;UNITY_2020_3_OR_NEWER;UNITY_2020_2_OR_NEWER;UNITY_2020_1_OR_NEWER;UNITY_2019_4_OR_NEWER;UNITY_2019_3_OR_NEWER;UNITY_2019_1_OR_NEWER;PACKAGE_PHYSICS;PACKAGE_ANIMATION;ENABLE_LEGACY_INPUT_MANAGER'
def project(build_dir,label,files,refs,editor=False,dependency=None):
    path=build_dir/label;path.mkdir(parents=True);doc=ET.Element('Project',Sdk='Microsoft.NET.Sdk');props=ET.SubElement(doc,'PropertyGroup')
    constants=defines+(';UNITY_EDITOR;UNITY_EDITOR_LINUX' if editor else '')
    for k,v in dict(TargetFramework='netstandard2.1',AssemblyName=label,LangVersion='9.0',AllowUnsafeBlocks='true',EnableDefaultCompileItems='false',DefineConstants=constants,GenerateAssemblyInfo='false').items():ET.SubElement(props,k).text=v
    group=ET.SubElement(doc,'ItemGroup')
    for p in files:ET.SubElement(group,'Compile',Include=str(p))
    for name,p in refs.items():
        if name in ('UnityEngine.UI','UnityEditor.UI'):continue
        el=ET.SubElement(group,'Reference',Include=name);ET.SubElement(el,'HintPath').text=str(p);ET.SubElement(el,'Private').text='false'
    if dependency:ET.SubElement(group,'ProjectReference',Include=str(dependency))
    target=path/(label+'.csproj');ET.ElementTree(doc).write(target);return target
def compile_with(mode,refs):
    folder=output/mode
    ui=project(folder,'UnityEngine.UI',sorted((ugui/'Runtime').rglob('*.cs')),refs)
    game=project(folder,'SpeedEmpire.Verification',sorted((root/'Assets').rglob('*.cs')),refs,True,ui)
    result=subprocess.run(['dotnet','build',str(game),'-c','Release','--nologo','-v','quiet'],capture_output=True,text=True)
    if result.returncode==0:
        print(result.stdout);print('Compiled all project scripts and editor tooling using Unity 2022.3.62f1 '+mode+' assemblies.');return True
    errors=list(dict.fromkeys(line for line in result.stdout.splitlines() if ': error ' in line))
    print(mode+' diagnostics:');print('\n'.join(errors[:20]) if errors else result.stdout[-6000:]);return False
# Unity ships both a combined reference assembly and a modular distribution. Never mix
# their definitions of UnityEngine.Object. A facade in the modular folder belongs to that set.
roots={p.stem:p for p in managed.glob('Unity*.dll')}
modules={p.stem:p for directory in ('UnityEngine','UnityEditor') for p in (managed/directory).glob('Unity*.dll')}
assert 'UnityEngine.CoreModule' in modules and 'UnityEditor' in roots
modular={k:v for k,v in roots.items() if k not in ('UnityEngine','UnityEditor')}
modular.update(modules)
if not any(k.startswith('UnityEditor.') and k.endswith('Module') for k in modules):modular['UnityEditor']=roots['UnityEditor']
if not compile_with('modular',modular) and not compile_with('aggregate',roots):sys.exit(1)
