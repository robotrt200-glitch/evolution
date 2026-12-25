using UnityEngine;
using static Evolution.Core.Sculpt;

namespace Evolution.Core
{
    internal sealed class Organism
    {
        public readonly Transform root;
        readonly Transform spine, head, mouth, tail;
        readonly Transform[] legs = new Transform[4];
        readonly float hip, stride, length;
        float phase;
        readonly Transform shadow;
        public void Lift(float height)
        {
            root.position+=Vector3.up*height;
            shadow.localPosition=Vector3.up*(-height/root.localScale.y);
        }
        public static readonly int[] Palette = {
            0xe15d35, 0xd5a769, 0x9aca57, 0xc8446e, 0xb28bea, 0x699dd9, 0x32d4bf
        };

        // Cross sections follow the spine, with a varying radius.
        static void Sweep(Sculpt s, Color color, params Vector4[] rings)
        {
            const int count=12;
            int last=0;
            Vector3 right=Vector3.right;
            for(int j=0;j<rings.Length;j++)
            {
                Vector3 p=rings[j], before=rings[Mathf.Max(j-1,0)], after=rings[Mathf.Min(j+1,rings.Length-1)];
                Vector3 forward=(after-before).normalized;
                right=Vector3.ProjectOnPlane(right,forward).normalized;
                var up=Vector3.Cross(forward,right);
                int start=0;
                for(int i=0;i<count;i++)
                {
                    float t=i*2*Mathf.PI/count;
                    int index=s.Point(p+rings[j].w*(right*Mathf.Cos(t)+up*.88f*Mathf.Sin(t)),color);
                    if(i==0) start=index;
                }
                if(j>0)
                    for(int i=0;i<count;i++)
                    {
                        int n=(i+1)%count;
                        s.Face(last+i,last+n,start+i);
                        s.Face(start+i,last+n,start+n);
                    }
                last=start;
            }
        }

        public Organism(int species,int[] traits,float size,int family=0,int habitat=0,int[] anatomy=null)
        {
            int Rank(int i)=>traits==null?(species==i?3:0):Mathf.Clamp(traits[i],0,5);
            int fang=Rank(0), armour=Rank(1), toxin=Rank(2), leech=Rank(3), mind=Rank(4), brood=Rank(5);
            int Morph(int i)=>anatomy==null||anatomy[i]==0?0:Adaptation.Cost(anatomy[i]);
            fang+=Morph(1); armour+=Morph(6); leech+=Morph(5);
            float width=.35f+.052f*armour+.018f*brood;
            length=.69f+.055f*Morph(2)+.048f*leech+.025f*fang;
            hip=.82f+.04f*Morph(4)+.055f*mind-.066f*toxin-.032f*armour;
            stride=1+.09f*fang-.06f*armour;
            root=new GameObject(species==6?"Странник":"Зверь "+species).transform;
            root.localScale=new Vector3(1+.045f*(family%4),1+.07f*(family%3),1+.05f*(family/3))*size;
            var shade=new Sculpt();
            shade.Oval(Vector3.up*.015f,.62f,.046f,1.05f,Ink(0x0b121a,.9f),0,0,14);
            shadow=shade.Make(root,"Контактная тень");
            var mark=Color.Lerp(Ink(Palette[species]),Ink(Variant.Tint[habitat]),species==6?0:.34f);
            var hide=Color.Lerp(mark,Ink(0x282033),.51f);
            var dark=Color.Lerp(hide,Ink(0x110e21),.68f);
            var ivory=Ink(0xffdfaa);
            var s=new Sculpt();
            Sweep(s,hide,new Vector4(0,0,-length-.23f,.025f),
                new Vector4(0,0,-length*.76f,width),new Vector4(0,.01f,-.21f,width*.83f),
                new Vector4(0,.03f,.23f,width*1.14f),new Vector4(0,.06f,length*.78f,width*1.17f),
                new Vector4(0,.15f,length+.12f,.25f),new Vector4(0,.16f,length+.28f,.06f));
            for(int k=-1;k<=1;k+=2)
            {
                s.Oval(new Vector3(k*width*.75f,.08f,.41f),.21f,.31f,.36f,mark,k*16,24);
                for(int i=0;i<4;i++)
                {
                    var p=new Vector3(k*width*.72f,.13f,.19f-.19f*i);
                    s.Oval(p,.084f,.15f,.06f,dark,k*26,-31);
                    if(toxin>0) s.Oval(p+new Vector3(k*.05f,.09f,0),.09f,.08f+.026f*toxin,.09f,Ink(0xc8ee50,.48f));
                }
                if(brood>0)
                    for(int i=0;i<3;i++)
                    {
                        var basePoint=new Vector3(k*.21f,.18f,.39f-i*.2f);
                        s.Horn(basePoint,basePoint+new Vector3(k*(.43f+.09f*brood),.38f-i*.1f,-.59f),.15f,mark);
                    }
            }
            for(int i=0;i<6;i++)
            {
                var p=new Vector3(0,width*.77f+.06f,.56f-i*.21f);
                s.Oval(p,.09f+.078f*armour,.11f,.19f,armour>0?dark:mark,0,-19);
                if(fang+armour>0) s.Horn(p,p+new Vector3(0,.15f+.048f*fang,-.29f),.085f,ivory);
            }
            Variant.Crest(s,family,anatomy);
            spine=s.Make(root,"Позвоночник");
            s=new Sculpt();
            float snout=.44f+.045f*leech;
            Sweep(s,hide,new Vector4(0,0,-.28f,.08f),new Vector4(0,.05f,-.05f,.31f),
                new Vector4(0,.04f,.16f,.265f),new Vector4(0,0,snout,.16f),
                new Vector4(0,-.04f,snout+.05f,.01f));
            for(int k=-1;k<=1;k+=2)
            {
                s.Oval(new Vector3(k*.22f,.105f,.167f),.063f,.049f,.103f,Ink(0xffce56,1),k*25,12);
                s.Horn(new Vector3(k*.16f,.16f,0),new Vector3(k*.34f,.39f,-.31f),.132f,mark);
                if(armour+mind>0)
                {
                    float h=.24f+.14f*mind;
                    Sweep(s,mind>0?Ink(0xc5acff,.42f):ivory,
                        new Vector4(k*.2f,.11f,.06f,.113f),new Vector4(k*.38f,h*.77f,.1f,.075f),
                        new Vector4(k*.5f,h,.21f+.14f*armour,.004f));
                }
                s.Horn(new Vector3(k*.13f,-.041f,snout-.08f),
                    new Vector3(k*.16f,-.26f-.047f*(leech+fang),snout),.065f,ivory);
            }
            head=s.Make(spine,"Череп");
            head.localScale=Vector3.one*(1+.085f*Morph(0));
            s=new Sculpt();
            s.Oval(new Vector3(0,0,snout*.46f),.169f,.082f,snout*.55f,dark);
            mouth=s.Make(head,"Челюсть");
            mouth.localPosition=new Vector3(0,-.153f,0);
            s=new Sculpt();
            Sweep(s,hide,new Vector4(0,0,.16f,.18f),new Vector4(0,-.02f,-.21f,.155f),
                new Vector4(.08f,-.15f,-.56f,.103f),new Vector4(.18f,-.14f,-.87f,.071f),
                new Vector4(.24f,.08f,-1.16f-.1f*leech,.006f));
            if(armour>0) s.Oval(new Vector3(.18f,-.14f,-.87f),.2f,.17f,.25f,mark);
            tail=s.Make(spine,"Хвост");
            tail.localPosition=new Vector3(0,0,-length);
            for(int i=0;i<4;i++)
            {
                int k=i%2==0?1:-1;
                bool front=i<2;
                float bend=front?-.14f-.025f*Morph(3):.19f+.028f*Morph(4);
                s=new Sculpt();
                Sweep(s,hide,new Vector4(0,.19f,0,.04f),new Vector4(0,0,0,front?.175f+.027f*Morph(3):.214f+.022f*Morph(4)),
                    new Vector4(k*.046f,-hip*.45f,bend,.139f),
                    new Vector4(k*.052f,-hip*.76f,-bend*.6f,.078f),
                    new Vector4(k*.052f,-hip+.085f,0,.081f));
                s.Oval(new Vector3(k*.014f,-hip*.22f,bend*.46f),.14f,.22f,.13f,mark,0,front?19:-24);
                s.Horn(new Vector3(k*.046f,-hip*.45f,bend),new Vector3(k*.091f,-hip*.71f,-bend*.5f),.075f,ivory);
                s.Oval(new Vector3(k*.05f,-hip+.086f,.056f),.14f,.09f,.186f,dark);
                for(int j=-1;j<=1;j++)
                    s.Horn(new Vector3(k*.05f+j*.074f,-hip+.078f,.14f),
                        new Vector3(k*.05f+j*.097f,-hip+.018f,.28f+(front?.032f*fang:0)),.05f,ivory);
                legs[i]=s.Make(spine,front?"Передняя лапа":"Задняя лапа");
                legs[i].localPosition=new Vector3(k*width*.86f,0,front?.45f:-length*.72f);
            }
            Pose(0,0,0,false,false);
        }

        public void Pose(float speed,float attack,float death,bool crippled,bool curled)
        {
            float gait=Mathf.Clamp01(speed*.42f);
            phase+=Time.deltaTime*(1.9f+Mathf.Min(6,speed)*2.5f/stride);
            float fold=curled?1:0;
            float sway=Mathf.Sin(phase);
            shadow.localScale=new Vector3(1+attack*.14f,1,1+attack*.22f);
            spine.localPosition=new Vector3(.026f*sway*gait,hip+.018f*sway+.039f*gait*Mathf.Cos(phase*2)
                -death*hip*.61f-.19f*fold,.21f*attack);
            spine.localRotation=Quaternion.Euler(6*attack,4*sway*gait,death*93);
            head.localPosition=new Vector3(0,.15f+.026f*sway-.17f*fold,length+.22f+.19f*attack);
            head.localRotation=Quaternion.Euler(8-22*attack+31*fold,4*sway,0);
            mouth.localRotation=Quaternion.Euler(4+33*attack,0,0);
            tail.localRotation=Quaternion.Euler(6*sway,23*sway+75*fold,0);
            for(int i=0;i<4;i++)
            {
                float step=i==0||i==3?1:-1;
                legs[i].localRotation=Quaternion.Euler(step*sway*gait*29*stride+(i<2?1:-1)*(fold+death)*52,0,0);
            }
            if(legs[0].gameObject.activeSelf==crippled) legs[0].gameObject.SetActive(!crippled);
        }
    }
}
