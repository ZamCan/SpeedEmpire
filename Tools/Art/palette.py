"""Shared material palette for Unity and the independent asset-render inspection."""
from meshkit import ROOT
import uuid
from pathlib import Path
def guid(name):return uuid.uuid5(uuid.NAMESPACE_URL,'https://github.com/ZamCan/SpeedEmpire/'+name).hex
def col(s):return [int(s[i:i+2],16)/255 for i in (0,2,4)]
# Hex swatch, metal fraction, smoothness, illumination and scanned surface contribution.
slots={
'Haze':('899D9E',0,.19,0,.13),'CarPaint':('AD4935',.62,.90,0,0),'Carbon':('222A2C',.45,.60,0,.12),'Graphite':('323A3B',.64,.45,0,0),'CarGlass':('253E48',.68,.96,0,0),'Glass':('45666C',.45,.78,0,0),'Alloy':('BCC6C8',.82,.73,0,0),'Rubber':('202223',.02,.22,0,.16),'TailLens':('D82C20',.18,.7,.65,0),'AmberLens':('F59C35',.2,.7,.48,0),'Lamp':('F8EBBE',.08,.7,.65,0),
'Marine':('3E6974',.32,.49,0,.16),'Sage':('929D83',.24,.42,0,.15),'Oxide':('A85538',.29,.43,0,.16),'Ochre':('D3A454',.3,.43,0,.16),'Steel':('46535A',.59,.4,0,.1),'Galvanized':('949EA0',.63,.5,0,.12),'Cable':('393C3A',.35,.32,0,0),'Bone':('DBD8C9',.1,.39,0,.08),'Siding':('B4B4A4',.26,.42,0,.14),'Roof':('69797A',.34,.38,0,.2),'Concrete':('A8A499',.0,.24,0,.43),'Asphalt':('777674',.01,.28,0,1),'Marking':('E2DAB6',.01,.3,0,.2),'Ink':('29353B',.12,.35,0,0),'Bark':('867561',0,.18,0,.37),'Palm':('586C45',0,.24,0,0),'LeafLight':('8B985B',0,.26,0,0),'Pine':('425C50',0,.18,0,0),'Water':('408A8D',.32,.82,0,0),'Earth':('A49879',0,.16,0,.39),'Sand':('BC986C',0,.18,0,.37),'Moss':('7B8269',0,.19,0,.42),'Stripe':('D4A34E',.0,.3,0,.17)}
def colorline(rgb):return '{r: %.5f, g: %.5f, b: %.5f, a: 1}'%tuple(rgb)
if __name__=='__main__':
 for name,(hexcol,metal,gloss,emission,grain) in slots.items():
  rgb=col(hexcol);p=ROOT/'Assets/Resources/Coastal/Materials'/(name+'.mat')
  p.write_text('''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: NAME
  m_Shader: {fileID: 4800000, guid: SHADER, type: 3}
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 1
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: -1
  stringTagMap: {}
  disabledShaderPasses: []
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
    - _MainTex:
        m_Texture: TEXTURE
        m_Scale: {x: 1, y: 1}
        m_Offset: {x: 0, y: 0}
    m_Ints: []
    m_Floats:
    - _Metallic: METAL
    - _Glossiness: GLOSS
    - _Grain: GRAIN
    m_Colors:
    - _Color: COLOR
    - _EmissionColor: EMISSION
  m_BuildTextureStacks: []
'''.replace('NAME',name).replace('SHADER',guid('CoastalSurface')).replace('TEXTURE','{fileID: 2800000, guid: 4e55f90b04364de78caf9ba38b9f1fb4, type: 3}' if grain else '{fileID: 0}').replace('METAL',str(metal)).replace('GLOSS',str(gloss)).replace('GRAIN',str(grain)).replace('COLOR',colorline(rgb)).replace('EMISSION',colorline([x*emission for x in rgb])))
