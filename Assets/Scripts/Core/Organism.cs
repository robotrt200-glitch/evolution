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
        readonly Transform shadow;
        public void Lift(float height)
        {
            root.position+=Vector3.up*height;
            shadow.localPosition=Vector3.up*(-height/root.localScale.y);
        }

        public Organism(int species,int[] traits,float size,int family=0,int habitat=0,int[] anatomy=null)
        {
            root=new GameObject(species==6?"Восход":"Организм "+species).transform;
            root.localScale=new Vector3(1+.045f*(family%4),1+.07f*(family%3),1+.05f*(family/3))*size;
            var shade=new Sculpt();
            shade.Oval(Vector3.up*.015f,.62f,.046f,1.05f,Ink(0x0b121a,.9f),0,0,14);
            shadow=shade.Make(root,"Контактная тень");
            int Rank(int i)=>traits==null?(species==i?2:0):Mathf.Min(4,traits[i]);
            var shell=Color.Lerp(Ink(Palette[species]),Ink(Variant.Tint[habitat]),species==6?0:.34f);
            var light=Ink(Palette[species],1);
            var bone=Ink(0xffe6af);
            var skin=Color.Lerp(shell,Ink(0x101329),.71f);
            int Morph(int i)=>anatomy==null||anatomy[i]==0?0:Adaptation.Cost(anatomy[i]);
            float width=.43f+.032f*Morph(6)+.075f*Rank(1);
            var s=new Sculpt();
            s.Oval(Vector3.zero,width,.4f,.79f,skin);
            for(int i=0;i<5;i++)
            {
                float f=1-.09f*i;
                var p=new Vector3(0,.14f-.045f*i,.31f-.29f*i);
                s.Oval(p,width*f,.34f*f,.36f,shell,0,-18);
                s.Oval(p+Vector3.up*(.31f*f),.075f,.052f,.16f,light,0,-18);
                if(Rank(1)>0) s.Horn(p+Vector3.up*.21f,p+new Vector3(0,.55f,-.35f),.15f,bone);
                if(Rank(5)>0 && i<3)
                    foreach(int k in new[]{-1,1})
                        s.Oval(p+new Vector3(k*.52f,.18f,-.12f),.13f,.08f,.48f,Ink(0x76ceff,.6f),k*25,22);
            }
            for(int i=0;i<6;i++)
            {
                float r=.19f-i*.024f;
                s.Oval(new Vector3(.13f*Mathf.Sin(i),-.13f+i*.042f,-.93f-i*.16f),r,r,.2f,i==5?light:skin);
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
            s=new Sculpt();
            s.Oval(Vector3.zero,.36f,.28f,.38f,skin);
            s.Oval(Vector3.up*.13f,.32f,.2f,.34f,shell);
            foreach(int k in new[]{-1,1})
            {
                for(int i=0;i<3;i++)
                    s.Oval(new Vector3(k*(.16f+.065f*i),.09f,.32f-.083f*i),.056f,.062f,.057f,Ink(0xfffa99,1));
                s.Horn(new Vector3(k*.23f,-.08f,.17f),new Vector3(k*.13f,-.18f,.57f+.1f*Rank(3)),.105f,Rank(3)>0?Ink(0xff528a,.7f):bone);
            }
            jaw=s.Make(thorax,"Жвалы");
            jaw.localScale=Vector3.one*(1+.082f*Morph(1));
            for(int i=0;i<6;i++)
            {
                int k=i%2==0?1:-1;
                s=new Sculpt();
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
            phase+=Time.deltaTime*(2+speed*2.7f);
            float step=Mathf.Min(1,speed*.4f);
            jaw.localRotation=Quaternion.Euler(attack*-28,Mathf.Sin(phase)*6,0);
            thorax.localPosition=new Vector3(0,.61f+.04f*Mathf.Sin(phase*2)-death*.34f,.23f*attack);
            thorax.localRotation=Quaternion.Euler(attack*18,Mathf.Sin(phase)*step*6,death*95);
            jaw.localPosition=new Vector3(0,-.045f,.69f+.27f*attack);
            for(int i=0;i<6;i++)
            {
                int k=i%2==0?1:-1;
                float swing=Mathf.Sin(phase+(i/2)*Mathf.PI)*step;
                legs[i].localRotation=Quaternion.Euler(0,20*k*(i/2-1)+swing*24,
                    k*(curled||death>0?52:Mathf.Max(0,k*swing)*28));
                if(i==0&&legs[i].gameObject.activeSelf==crippled) legs[i].gameObject.SetActive(!crippled);
            }
        }
    }
}
