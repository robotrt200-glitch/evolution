using UnityEngine;
using static Evolution.Core.Sculpt;

namespace Evolution.Core
{
    internal static class Variant
    {
        public static readonly int[] Tint={0x4abc75,0xc0df54,0x9664db,0xd4bea1,0xef5935,0x52cff5,0xffad48,0xb865ff,0xdfffff};
        public static readonly string[] Regions={"Лесной","Болотный","Споровый","Костяной","Огненный","Приливный","Степной","Пещерный","Морозный"};
        public static readonly string[] Families={"резак","рогач","плевун","цепень","певец","летун","землерой","страж","вилохвост","иглокрыл","оракул","маточник"};
        public static readonly int[] Gene={0,1,2,3,4,5,0,1,3,2,4,5};
        public static string Name(int family,int zone)=>Regions[zone]+" "+Families[family];

        public static void Crest(Sculpt s,int family,int[] slots)
        {
            var bone=Ink(0xead6ac);
            var ridge=Ink(0x613552);
            for(int side=-1;side<=1;side+=2)
            {
                if(family==5||family==11||slots!=null&&slots[8]>0)
                    for(int i=0;i<4;i++)
                        s.Oval(new Vector3(side*(.55f+.12f*i),.24f,.21f-.18f*i),.56f,.049f,.16f,
                            Ink(i%2==0?0x43838f:0x79c6be,.18f),side*(23-i*4),8);
                if(family==7||family==1)
                    s.Horn(new Vector3(side*.31f,.15f,.6f),new Vector3(side*.43f,.61f,1.51f),.16f,bone);
                if(family==6||family==9)
                    for(int i=0;i<4;i++)
                        s.Horn(new Vector3(side*.34f,.09f,.38f-i*.24f),new Vector3(side*.81f,.15f,-.2f-i*.24f),.138f,ridge);
                if(family==8||family==3)
                    s.Horn(new Vector3(side*.15f,.02f,-.66f),new Vector3(side*.53f,.28f,-1.62f),.13f,bone);
                if(family==4||family==10)
                    s.Horn(new Vector3(side*.18f,.18f,.38f),new Vector3(side*.29f,.99f,-.45f),.127f,ridge);
                if(slots==null) continue;
                for(int i=0;i<slots.Length;i++)
                {
                    if(slots[i]==0||i==0||i==1||i==5||i==8) continue;
                    float z=.75f-i*.15f;
                    var p=new Vector3(side*.21f,.19f,z);
                    var tint=Ink(Tint[(slots[i]-1)%9],.25f);
                    s.Oval(p,.136f,.15f,.16f,tint);
                    s.Horn(p,p+new Vector3(side*(.14f+slots[i]*.011f),.36f,-.21f),.086f,bone);
                }
            }
        }
    }
}
