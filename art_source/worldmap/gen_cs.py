# 依 layers.json 產生 WorldMapLayout.cs（座標表）與圖片的 .meta
import json,re,os,hashlib,glob
H=os.path.dirname(os.path.abspath(__file__));R=H+'/../../Assets/_Project/'
d=json.load(open(H+'/layers.json'));r=d['rects']
FOCUS=[(0,570,900,370),(850,440,700,500),(1530,320,730,620),(930,10,1150,325),(785,975,1245,450)]
HIT=[(0,700,840,235),(860,512,620,420),(1540,336,350,596),(940,20,1130,310),(790,985,1000,435)]
LABEL=[(60,590),(1130,470),(1890,610),(1230,218),(1660,1000)]
f=lambda v:f'{v:g}f'
rc=lambda t:'new Rect('+', '.join(f(v) for v in t)+')'
def pts(p):
    x=y=0;o=[]
    for c,a in re.findall(r'([MHVL])([-\d ]+)',p):
        n=[int(v) for v in a.split()]
        if c in'ML':x,y=n[0],n[1]
        elif c=='H':x=n[0]
        else:y=n[0]
        o.append((x,y))
        for i in range(2,len(n),2):x,y=n[i],n[i+1];o.append((x,y))
    return o
v2=lambda q:'new Vector2('+f(q[0])+', '+f(q[1])+')'
sites=[]
for i,l in enumerate(d['levels']):
    sites.append(f'''            new WorldMapSite
            {{
                Color = "{l['c'].upper()}FF",
                Focus = {rc(FOCUS[i])},
                Hit = {rc(HIT[i])},
                Label = {v2(LABEL[i])},
                Lock = {v2(l['lock'])},
                Entry = {v2(l['z'][0])},
                Path = new[] {{ {', '.join(v2(q) for q in pts(l['p']))} }}
            }}''')
rects=',\n'.join(f'            {{ "{k}", {rc(v)} }}' for k,v in r.items())
cs=f'''using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{{
    /// <summary>世界地圖上的一關：代表色、放大範圍、可點範圍、名牌、鎖頭、入口與路線。座標是 2560×1440 的地圖座標，左上角為原點，y 往下。</summary>
    public sealed class WorldMapSite
    {{
        public string Color;
        public Rect Focus;
        public Rect Hit;
        public Vector2 Label;
        public Vector2 Lock;
        public Vector2 Entry;
        public Vector2[] Path;
    }}

    /// <summary>
    /// 世界地圖的座標表與純計算（EditMode 測試 WorldMapTests）。
    /// 座標表由 art_source/worldmap/gen_cs.py 產生；改圖後要重新產生，不要手改。
    /// </summary>
    public static class WorldMapLayout
    {{
        public const float Width = 2560f;
        public const float Height = 1440f;

        /// <summary>依關卡編號排列，第 1 關在索引 0。</summary>
        public static readonly WorldMapSite[] Sites =
        {{
{(","+chr(10)).join(sites)}
        }};

        /// <summary>每張圖（Resources/WorldMap）在地圖上的位置與大小。</summary>
        public static readonly Dictionary<string, Rect> Layers = new Dictionary<string, Rect>
        {{
{rects}
        }};

        /// <summary>讓 focus 剛好放進畫面上的 region（以畫面中央為原點、y 往上），求地圖的縮放與位置。</summary>
        public static void Frame(Rect focus, Vector2 regionCenter, Vector2 regionSize, float maxScale, out float scale, out Vector2 position)
        {{
            scale = Mathf.Min(maxScale, Mathf.Min(regionSize.x / focus.width, regionSize.y / focus.height));
            position = regionCenter - scale * ToLocal(focus.center);
        }}

        /// <summary>地圖座標換成以地圖中央為原點、y 往上的座標。</summary>
        public static Vector2 ToLocal(Vector2 point)
        {{
            return new Vector2(point.x - Width * 0.5f, Height * 0.5f - point.y);
        }}

        public static float Length(Vector2[] path)
        {{
            float total = 0f;
            for (int i = 1; i < path.Length; i++)
            {{
                total += Vector2.Distance(path[i - 1], path[i]);
            }}

            return total;
        }}

        /// <summary>沿路線走 distance 後的位置；超過終點就停在終點。</summary>
        public static Vector2 PointAt(Vector2[] path, float distance)
        {{
            for (int i = 1; i < path.Length; i++)
            {{
                float step = Vector2.Distance(path[i - 1], path[i]);
                if (distance <= step)
                {{
                    return step > 0f ? Vector2.Lerp(path[i - 1], path[i], distance / step) : path[i];
                }}

                distance -= step;
            }}

            return path[path.Length - 1];
        }}
    }}
}}
'''
open(R+'Scripts/UI/WorldMapLayout.cs','w').write(cs)
for p in glob.glob(R+'Resources/WorldMap/*.png'):
    n=os.path.basename(p)[:-4];g=hashlib.md5(('CyberInvasion/WorldMap/'+n).encode()).hexdigest()
    plat=lambda t:f'''  - serializedVersion: 4
    buildTarget: {t}
    maxTextureSize: 4096
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 2
    compressionQuality: 100
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
'''
    open(p+'.meta','w').write(f'''fileFormatVersion: 2
guid: {g}
TextureImporter:
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 1
  isReadable: 0
  maxTextureSize: 4096
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 8
  textureShape: 1
  platformSettings:
{plat("DefaultTexturePlatform")}  userData: 
  assetBundleName: 
  assetBundleVariant: 
''')
