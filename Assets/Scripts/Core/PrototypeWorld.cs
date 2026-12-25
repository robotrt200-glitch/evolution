using UnityEngine;
using System.Collections.Generic;
using static Evolution.Core.Sculpt;

namespace Evolution.Core
{
    internal sealed class PrototypeWorld
    {
        const int Tile=20;
        public static readonly string[] Names={"Первобытные джунгли","Кислотные болота","Грибной лес","Костяные пустоши","Вулканические земли","Лазурные отмели","Янтарная саванна","Подземные своды","Ледяная кромка"};
        static readonly int[] Soil={0x235245,0x596830,0x463b63,0x826550,0x452833,0x195d70,0x896432,0x28213e,0x668192};
        static readonly int[] Bloom={0x65efaa,0xe2ff58,0xff83e5,0xffdfaa,0xff6327,0x58dbf3,0xffbb33,0xa890fa,0xccf7ff};
        readonly Dictionary<Vector2Int,Transform> tiles=new Dictionary<Vector2Int,Transform>();
        readonly List<Vector2Int> expired=new List<Vector2Int>();
        readonly Dictionary<Vector2Int,List<Vector3>> stones=new Dictionary<Vector2Int,List<Vector3>>();
        readonly Transform rain;
        readonly Camera cam;
        public bool wet, night;
        float change;
        public float clock;
        Vector2Int center=new Vector2Int(999,999);
        public static int Zone(Vector3 p)
        {
            int band=Mathf.FloorToInt((p.x+.65f*p.z+24+8*Mathf.Sin(p.z*.11f))/48);
            return (band%9+9)%9;
        }
        public static float Height(Vector3 p) =>
            .62f*Mathf.PerlinNoise(150+p.x*.09f,140+p.z*.09f)+.22f*Mathf.Sin(.27f*p.z+.19f*p.x);
        static Vector2Int Cell(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/Tile),Mathf.FloorToInt(p.z/Tile));
        public PrototypeWorld(Transform target)
        {
            var tex=new Texture2D(128,128,TextureFormat.RGBA32,true,true);
            var noise=new System.Random(481);
            for(int y=0;y<128;y++)
                for(int x=0;x<128;x++)
                {
                    float t=(float)noise.NextDouble()*.48f+.52f*Mathf.PerlinNoise(x*.11f,y*.11f);
                    tex.SetPixel(x,y,new Color(t,t,t));
                }
            tex.Apply(true,true);
            paint.SetTexture("_Grain",tex);
            cam=Camera.main;
            if(!cam) cam=new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag="MainCamera";
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=Ink(0x102034);
            cam.orthographic=true;
            cam.orthographicSize=Mathf.Min(8,19f/cam.aspect);
            cam.allowHDR=false;
            cam.transform.position=target.position+new Vector3(0,10,-8);
            cam.gameObject.AddComponent<CameraFollow>().target=target;
            var drops=new Sculpt();
            var rand=new System.Random(77);
            for(int i=0;i<320;i++)
            {
                var p=new Vector3(rand.Next(-20,21),(float)rand.NextDouble()*12,rand.Next(-14,15));
                drops.Horn(p,p+new Vector3(.14f,.78f,0),.018f,Ink(0x85b2cd,.5f));
            }
            rain=drops.Make(null,"Ливень");
            Tick(target.position);
        }
        public void Tick(Vector3 pos)
        {
            var next=Cell(pos);
            if(next!=center)
            {
                center=next;
                expired.Clear();
                foreach(var k in tiles.Keys)
                    if(Mathf.Abs(k.x-next.x)>2||Mathf.Abs(k.y-next.y)>2) expired.Add(k);
                foreach(var k in expired)
                {
                    Release(tiles[k]); tiles.Remove(k); stones.Remove(k);
                }
            }
            // Stream the closest missing terrain first.
            int budget=tiles.Count==0?9:1;
            for(int r=0;r<=2 && budget>0;r++)
                for(int i=-r;i<=r && budget>0;i++)
                    for(int j=-r;j<=r && budget>0;j++)
                    {
                        var k=next+new Vector2Int(i,j);
                        if(tiles.ContainsKey(k)) continue;
                        Generate(k);
                        budget--;
                    }
            if(Time.time>=change)
            {
                wet=!wet && Time.time>5;
                change=Time.time+Random.Range(23,49);
                rain.gameObject.SetActive(wet);
            }
            rain.position=pos+Vector3.up*(1.5f-Mathf.Repeat(Time.time*11,5));
            float t=clock*.0314f;
            float sun=.5f+.5f*Mathf.Cos(t);
            night=sun<.31f;
            paint.SetVector("_Star",new Vector4(.6f*Mathf.Sin(t),.78f,-.5f,(.18f+.82f*sun)*(wet?.69f:1)));
        }
        public Vector3 Walk(Vector3 p)
        {
            var cell=Cell(p);
            if(stones.TryGetValue(cell,out var list))
                foreach(var rock in list)
                {
                    Vector3 d=p-rock; d.y=0;
                    if(d.sqrMagnitude<1.44f) p+=d.normalized*(1.2f-d.magnitude);
                }
            p.y=Height(p);
            return p;
        }
        void Generate(Vector2Int k)
        {
            var rand=new System.Random(unchecked(k.x*73856093 ^ k.y*19349663 ^ 1831));
            float Rand(float n)=>(float)rand.NextDouble()*n;
            var start=new Vector3(k.x*Tile,0,k.y*Tile);
            var s=new Sculpt();
            const int N=32;
            for(int z=0;z<=N;z++)
                for(int x=0;x<=N;x++)
                {
                    var p=start+new Vector3(x,0,z)*(Tile/(float)N);
                    p.y=Height(p);
                    var c=Color.Lerp(Ink(Soil[Zone(p-Vector3.right*3)]),Ink(Soil[Zone(p+Vector3.right*3)]),.5f);
                    c*=.64f+p.y*.46f+.32f*Mathf.PerlinNoise(p.x*.8f,p.z*.8f);
                    int a=s.Point(p,c);
                    if(z*x==0) continue;
                    s.Face(a-N-2,a-1,a);
                    s.Face(a-N-2,a,a-N-1);
                }
            stones[k]=new List<Vector3>();
            for(int i=0;i<45;i++)
            {
                var p=start+new Vector3(1.6f+Rand(16.8f),0,1.6f+Rand(16.8f));
                if(p.sqrMagnitude<10) continue;
                p.y=Height(p);
                int zone=Zone(p);
                var glow=Ink(Bloom[zone],.27f);
                var stem=Color.Lerp(Ink(Soil[zone]),Ink(Bloom[zone]),.31f);
                float h=.31f+Rand(.97f);
                if(zone==5 && i%5==0)
                {
                    s.Oval(p,2.38f,.115f,1.92f,Ink(0x1e8894,.12f),0,0,17);
                    for(int j=0;j<4;j++) s.Oval(p+new Vector3(.84f*j-1.3f,.11f,.3f),.36f,.023f,.055f,Ink(0x6abfc8,.25f));
                    continue;
                }
                if(zone==7 && i%6==0)
                {
                    s.Horn(p,p+Vector3.up*(1.9f+h),.66f,Ink(0x242037));
                    s.Horn(p,p+new Vector3(.45f,h,.45f),.34f,glow);
                    continue;
                }
                if(i==0)
                {
                    s.Oval(p,2.1f,.14f,1.48f,zone==1?glow:Ink(0x17778e,.32f),0,0,18);
                    continue;
                }
                if(i<5)
                {
                    stones[k].Add(p);
                    s.Oval(p,.86f,h,.74f,Ink(0x3e4151),Rand(40));
                    s.Oval(p+Vector3.right*.52f,.54f,h*.69f,.5f,Ink(0x616377),-21);
                    continue;
                }
                if((zone==0||zone==6) && i%6==0)
                {
                    var top=p+Vector3.up*(1.3f+h);
                    s.Oval(p+Vector3.up*h,.17f,1.35f,.2f,Ink(0x483433),9);
                    for(int j=0;j<7;j++)
                    {
                        var dir=new Vector3(Mathf.Sin(j*2.4f),0,Mathf.Cos(j*2.4f));
                        var tip=top+dir*(.8f+Rand(.6f))-Vector3.up*Rand(.48f);
                        s.Horn(top,tip,.29f,j%2==0?stem:Ink(Soil[zone]));
                        s.Horn(tip,tip-Vector3.up*Rand(1.3f),.034f,stem);
                    }
                }
                else if(zone==3 && i%4==0)
                {
                    for(int j=0;j<5;j++)
                        s.Oval(p+Vector3.forward*j*.28f,.083f,h*(1-.12f*j),.11f,Ink(0xc4b698),-32);
                }
                else if(zone==2 && i%3==0)
                {
                    s.Oval(p,.14f,h,.14f,stem);
                    s.Oval(p+Vector3.up*h,.66f,.26f,.59f,stem,10,0,16);
                    for(int j=0;j<7;j++) s.Oval(p+new Vector3(.38f*Mathf.Sin(j),h+.21f,.31f*Mathf.Cos(j)),.085f,.046f,.06f,glow);
                }
                else for(int j=0;j<5;j++)
                {
                    float a=j*2.4f;
                    var tip=p+new Vector3(.48f*Mathf.Sin(a),h*(.35f+Rand(.78f)),.48f*Mathf.Cos(a));
                    s.Horn(p-Vector3.up*.085f,tip,zone==3?.1f:.18f,j==0?glow:stem);
                    if(j==0) s.Oval(tip,.071f,.105f,.071f,glow);
                }
            }
            tiles[k]=s.Make(null,"Биом "+k);
        }
    }
}
