"""Compile real Unity assemblies in a temporary directory without modifying the project."""
from pathlib import Path
from xml.etree import ElementTree as ET
import subprocess,sys
stage,root=map(Path,sys.argv[1:]);managed=next(stage.glob('**/Data/Managed'))
ugui=next(stage.glob('**/BuiltInPackages/com.unity.ugui'));output=stage/'compile';output.mkdir()
refs={p.stem:p for p in sorted(managed.rglob('Unity*.dll')) if p.parent.name in ('Managed','UnityEngine','UnityEditor') and '.resources' not in p.stem}
assert 'UnityEngine.CoreModule' in refs and 'UnityEditor' in refs,(managed,list(refs))
defines='UNITY_EDITOR;UNITY_EDITOR_LINUX;UNITY_STANDALONE;UNITY_STANDALONE_LINUX;UNITY_2022;UNITY_2022_3;UNITY_2022_3_OR_NEWER;UNITY_2022_2_OR_NEWER;UNITY_2022_1_OR_NEWER;UNITY_2021_3_OR_NEWER;UNITY_2021_2_OR_NEWER;UNITY_2021_1_OR_NEWER;UNITY_2020_3_OR_NEWER;UNITY_2020_2_OR_NEWER;UNITY_2020_1_OR_NEWER;UNITY_2019_4_OR_NEWER;UNITY_2019_3_OR_NEWER;UNITY_2019_1_OR_NEWER;PACKAGE_PHYSICS;PACKAGE_ANIMATION;ENABLE_LEGACY_INPUT_MANAGER'
def project(label,files,editor=False,dependency=None):
    path=output/label;path.mkdir();doc=ET.Element('Project',Sdk='Microsoft.NET.Sdk');props=ET.SubElement(doc,'PropertyGroup')
    for k,v in dict(TargetFramework='netstandard2.1',AssemblyName=label,LangVersion='9.0',AllowUnsafeBlocks='true',EnableDefaultCompileItems='false',DefineConstants=defines,GenerateAssemblyInfo='false').items():ET.SubElement(props,k).text=v
    group=ET.SubElement(doc,'ItemGroup')
    for p in files:ET.SubElement(group,'Compile',Include=str(p))
    for name,p in refs.items():
        if name=='UnityEngine.UI' or name=='UnityEditor.UI':continue
        el=ET.SubElement(group,'Reference',Include=name);ET.SubElement(el,'HintPath').text=str(p);ET.SubElement(el,'Private').text='false'
    if dependency:ET.SubElement(group,'ProjectReference',Include=str(dependency))
    target=path/(label+'.csproj');ET.ElementTree(doc).write(target);return target
ui=project('UnityEngine.UI',sorted((ugui/'Runtime').rglob('*.cs')))
game=project('SpeedEmpire.Verification',sorted((root/'Assets').rglob('*.cs')),True,ui)
subprocess.run(['dotnet','build',str(game),'-c','Release','--nologo','-v','quiet'],check=True)
