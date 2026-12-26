using UnityEngine;
using static Evolution.Core.Sculpt;

namespace Evolution.Core
{
    internal sealed class Organism
    {
        public readonly Transform root, thorax, jaw;
        readonly Transform[] legs=new Transform[6];
        public static readonly int[] Palette={0xff6542,0xe7ac51,0xa1fa58,0xff51a6,0xc189ff,0x71bcff,0x27fedd};
        float phase;
        readonly Transform shadow, abdomen;
        readonly Transform[] wings=new Transform[2];
        readonly bool winged;
        readonly float stride;
        float hit;
        public void Impact(){hit=1;}
        public void Lift(float height)
        {
            root.position+=Vector3.up*height;
            shadow.localPosition=Vector3.up*(-height/root.localScale.y);
        }

        public Organism(int species,int[] traits,float size,int family=0,int habitat=0,int[] anatomy=null)
        {
            root=new GameObject(species==6?"Восход":"Организм "+species).transform;
            winged=family==5||family==11||anatomy!=null&&anatomy[8]>0;
            bool heavy=family==1||family==7||family==11;
            bool narrow=family==3||family==8||family==5;
            stride=heavy?.71f:narrow?1.19f:1;
            root.localScale=new Vector3(heavy?1.23f:narrow?.78f:1,heavy?1.15f:1,narrow?1.22f:1)*size;
            var shade=new Sculpt();
            shade.Oval(Vector3.up*.033f,.69f,.04f,1.09f,Ink(0x132331,.42f),0,0,14);
            if(species==6)
                for(int i=0;i<32;i++)
                {
                    if(i%8==0) continue;
                    float a=i*Mathf.PI/16,b=a+Mathf.PI/16;
                    int first=shade.Point(new Vector3(1.15f*Mathf.Cos(a),.084f,1.15f*Mathf.Sin(a)),Ink(0x63ffe1,1));
                    shade.Point(new Vector3(1.2f*Mathf.Cos(a),.084f,1.2f*Mathf.Sin(a)),Ink(0x2da992,.85f));
                    shade.Point(new Vector3(1.15f*Mathf.Cos(b),.084f,1.15f*Mathf.Sin(b)),Ink(0x63ffe1,1));
                    shade.Point(new Vector3(1.2f*Mathf.Cos(b),.084f,1.2f*Mathf.Sin(b)),Ink(0x2da992,.85f));
                    shade.Face(first,first+2,first+1);shade.Face(first+1,first+2,first+3);
                }
            shadow=shade.Make(root,"Контактная тень");
            int Rank(int i)=>traits==null?(species==i?2:0):Mathf.Min(4,traits[i]);
            var shell=Color.Lerp(Ink(Palette[species]),Ink(Variant.Tint[habitat]),species==6?0:.34f);
            var light=Ink(Palette[species],1);
            var bone=Ink(0xffe6af);
            var skin=Color.Lerp(shell,Ink(0x101329),.71f);
            int Morph(int i)=>anatomy==null||anatomy[i]==0?0:Adaptation.Cost(anatomy[i]);
            float width=.43f+.032f*Morph(6)+.075f*Rank(1);
            var s=new Sculpt{surface=Surface.Shell};
            s.Oval(Vector3.zero,width,.4f,.79f,skin);
            for(int i=0;i<5;i++)
            {
                float f=1-(heavy?.052f:.108f)*i;
                var p=new Vector3(0,.14f-.045f*i,.31f-.29f*i);
                s.Oval(p,width*f,.34f*f,.36f,Color.Lerp(shell,skin,.105f*i),0,-18,12);
                for(int side=-1;side<=1;side+=2)
                {
                    var joint=p+new Vector3(side*width*f*.27f,.28f*f,.13f);
                    var end=p+new Vector3(side*width*f*.99f,.036f,-.21f);
                    s.Blade(joint,end,.104f,.069f,light,skin);
                }
                s.Oval(p+Vector3.up*(.31f*f),.075f,.052f,.16f,light,0,-18);
                if(Rank(1)>0) s.Horn(p+Vector3.up*.21f,p+new Vector3(0,.55f,-.35f),.15f,bone);
                if(Rank(5)>0 && i<3)
                    foreach(int k in new[]{-1,1})
                        s.Oval(p+new Vector3(k*.52f,.18f,-.12f),.13f,.08f,.48f,Ink(0x76ceff,.6f),k*25,22);
            }
            var tail=new Sculpt{surface=Surface.Shell};
            for(int i=0;i<6;i++)
            {
                float r=.19f-i*.024f;
                tail.Oval(new Vector3(.045f*Mathf.Sin(i),i*.042f,-.08f-i*.16f),r,r,.2f,i==5?light:skin);
            }
            foreach(int k in new[]{-1,1})
            {
                if(Rank(2)>0)
                    for(int i=0;i<3;i++)
                        s.Oval(new Vector3(k*width,.2f,-.26f*i),.14f,.12f,.135f,Ink(0xa6ff45,.85f));
                if(Rank(4)>0)
                {
                    var tip=new Vector3(k*.44f,.67f+.08f*Rank(4),.42f);
                    s.Horn(new Vector3(k*.18f,.18f,.48f),tip,.09f,skin);
                    s.Oval(tip,.09f,.09f,.09f,Ink(0xe39aff,1));
                }
            }
            if(Morph(5)>0) s.Horn(new Vector3(0,0,-1.34f),new Vector3(0,.35f,-1.63f-.19f*Morph(5)),.13f,bone);
            if(Morph(4)>0)
                for(int sign=-1;sign<=1;sign+=2)
                    s.Horn(new Vector3(sign*.29f,.08f,-.5f),new Vector3(sign*1.1f,-.58f,-.83f),.13f,shell);
            Variant.Crest(s,family,anatomy);
            thorax=s.Make(root,"Панцирь");
            s=new Sculpt{surface=Surface.Shell};
            abdomen=tail.Make(thorax,"Брюшко");
            abdomen.localPosition=new Vector3(0,-.13f,-.85f);
            if(winged)
                for(int j=0;j<2;j++)
                {
                    int sign=j==0?1:-1;
                    var wing=new Sculpt{surface=Surface.Shell};
                    for(int i=0;i<3;i++)
                    {
                        var tip=new Vector3(sign*(1.34f-.19f*i),.08f,.18f-.53f*i);
                        wing.Blade(Vector3.zero,tip,.216f,.093f,skin,Ink(0x8beada,.27f));
                        wing.Horn(Vector3.up*.08f,tip,.048f,light);
                    }
                    wings[j]=wing.Make(thorax,"Крыло");
                    wings[j].localPosition=new Vector3(sign*.23f,.27f,.09f);
                }
            s.Oval(Vector3.zero,.36f,.28f,.38f,skin);
            s.Oval(Vector3.up*.13f,.32f,.2f,.34f,shell);
            foreach(int k in new[]{-1,1})
            {
                var feeler=new Vector3(k*.36f,.36f,.58f+.08f*Morph(0));
                s.Horn(new Vector3(k*.12f,.16f,.14f),feeler,.042f,skin);
                s.Oval(feeler,.042f,.048f,.063f,light);
                for(int i=0;i<3;i++)
                    s.Oval(new Vector3(k*(.16f+.065f*i),.09f,.32f-.083f*i),.056f,.062f,.057f,Ink(0xfffa99,1));
                s.Horn(new Vector3(k*.23f,-.08f,.17f),new Vector3(k*.13f,-.18f,.57f+.1f*Rank(3)),.105f,Rank(3)>0?Ink(0xff528a,.7f):bone);
            }
            jaw=s.Make(thorax,"Жвалы");
            jaw.localScale=Vector3.one*(1+.082f*Morph(1));
            for(int i=0;i<6;i++)
            {
                int k=i%2==0?1:-1;
                s=new Sculpt{surface=Surface.Shell};
                s.Oval(new Vector3(k*.24f,.09f,0),.32f,.103f,.125f,shell,k*23);
                s.Oval(new Vector3(k*.47f,.18f,0),.117f,.117f,.13f,skin);
                s.Horn(new Vector3(k*.47f,.18f,0),new Vector3(k*.61f,-.53f,.12f),.122f,skin);
                if(i<2)
                    s.Horn(new Vector3(k*.46f,.13f,0),new Vector3(k*.38f,-.21f,.54f+.14f*Rank(0)),.11f+.028f*Rank(0),bone);
                legs[i]=s.Make(thorax,"Лапа");
                legs[i].localPosition=new Vector3(k*width*.78f,-.065f,.4f-(i/2)*.4f);
            }
        }

        public void Pose(float speed,float attack,float death,bool crippled,bool curled)
        {
            phase+=Time.deltaTime*(2+speed*2.7f*stride);
            hit=Mathf.Max(0,hit-Time.deltaTime*6);
            thorax.localScale=new Vector3(1+.11f*hit,1-.21f*hit,1-.09f*hit);
            abdomen.localRotation=Quaternion.Euler(13*Mathf.Sin(phase*.73f)+32*attack,17*Mathf.Sin(phase*.46f),0);
            if(winged)
                for(int j=0;j<2;j++)
                    wings[j].localRotation=Quaternion.Euler(0,0,(j==0?1:-1)*(curled||death>0?72:16+28*Mathf.Sin(Time.time*26+phase*.18f)));
            float step=Mathf.Min(1,speed*.4f);
            jaw.localRotation=Quaternion.Euler(attack*-28,Mathf.Sin(phase)*6,0);
            thorax.localPosition=new Vector3(0,.61f+.04f*Mathf.Sin(phase*2)-death*.34f,.23f*attack);
            thorax.localRotation=Quaternion.Euler(attack*18,Mathf.Sin(phase)*step*6,death*95);
            jaw.localPosition=new Vector3(0,-.045f,.69f+.27f*attack);
            for(int i=0;i<6;i++)
            {
                int k=i%2==0?1:-1;
                float swing=Mathf.Sin(phase)*(i/2==1?-1:1)*step;
                legs[i].localRotation=Quaternion.Euler(0,20*k*(i/2-1)+swing*24+(i<2?k*attack*36:0),
                    k*(curled||death>0?52:Mathf.Max(0,k*swing)*28));
                if(i==0&&legs[i].gameObject.activeSelf==crippled) legs[i].gameObject.SetActive(!crippled);
            }
        }
    }
}
