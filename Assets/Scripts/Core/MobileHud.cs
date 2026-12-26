using UnityEngine;
using static Evolution.Core.Sculpt;

namespace Evolution.Core
{
    public sealed partial class SurvivalLoop
    {
        static readonly string[] Names={"Хищник","Броня","Токсин","Паразит","Псионик","Рой","Сердце улья"};
        static readonly string[] Benefits={"Когти, скорость, кровотечение","Защита и запас здоровья","Яд и усиление плевка","Лечение при ударе","Оглушение и контроль","Призыв помощника","+55 здоровья и регенерация"};
        static readonly string[] Actions={"Удар","Рывок","Плевок","Разум","Кокон"};
        static readonly Color Panel=new Color(.025f,.077f,.095f,.88f);
        static readonly Color Aqua=new Color(.23f,1,.84f);
        int finger=-1;
        Vector2 origin, stick;
        GUIStyle style;
        float Scale=>Mathf.Min(Screen.safeArea.height/720,Screen.safeArea.width/1024);
        float W=>Screen.safeArea.width/Scale;
        float H=>Screen.safeArea.height/Scale;
        Rect ButtonArea(int i)
        {
            switch(i)
            {
                case 0:return new Rect(W-182,H-162,154,134);
                case 1:return new Rect(W-332,H-120,136,92);
                case 2:return new Rect(W-326,H-230,130,96);
                case 3:return new Rect(W-174,H-268,146,92);
                default:return new Rect(W-174,H-374,146,92);
            }
        }
        Vector2 ToHud(Vector2 p)=>new Vector2(p.x-Screen.safeArea.xMin,Screen.safeArea.yMax-p.y)/Scale;
        Vector3 Controls()
        {
            stick=Vector2.zero;
            if(Scale<=0 || cocoon) return Vector3.zero;
            bool found=false;
            for(int i=0;i<Input.touchCount;i++)
            {
                var t=Input.GetTouch(i);
                if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled) continue;
                var p=ToHud(t.position);
                if(p.y<98 && t.fingerId!=finger) continue;
                if(t.phase==TouchPhase.Began && p.x<W*.5f && finger<0)
                {finger=t.fingerId;origin=p;}
                if(t.fingerId==finger){stick=Vector2.ClampMagnitude((p-origin)/85,1);found=true;}
                else for(int j=0;j<5;j++)
                    if((j==0||t.phase==TouchPhase.Began)&&ButtonArea(j).Contains(p)) Action(j);
            }
            if(!found) finger=-1;
            if(Input.touchCount==0)
            {
                float wheel=Input.mouseScrollDelta.y;
                if(wheel!=0)
                {
                    state.zoom=Mathf.Clamp(state.zoom-Mathf.Sign(wheel),4,10);
                    Settings();
                }
                var cursor=ToHud(Input.mousePosition);
                if(Input.GetMouseButton(0) && cursor.y>100 && cursor.y<H && cursor.x>=0 && cursor.x<W)
                {
                    int action=0;
                    for(int i=0;i<5;i++)
                        if(ButtonArea(i).Contains(cursor)){action=i;break;}
                    if(action==0 || Input.GetMouseButtonDown(0)) Action(action);
                }
                if(Input.GetMouseButtonDown(1)) Action(2);
            }
            if(Input.GetKeyDown(KeyCode.Space)) Action(1);
            if(Input.GetKeyDown(KeyCode.Q)) Action(3);
            if(Input.GetKeyDown(KeyCode.E)) Action(4);
            if(finger<0)
            {
                float horizontal=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)
                                -(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
                float vertical=(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0)
                              -(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0);
                stick=Vector2.ClampMagnitude(new Vector2(horizontal,vertical),1);
            }
            if(!state.manualAttack && Now>=hero.attack && Nearest(3.1f+.24f*Part(5))!=null)
                Action(0);
            if(cocoon) return Vector3.zero;
            return new Vector3(stick.x,0,-stick.y);
        }
        static void Fill(Rect r,Color color)
        {
            GUI.color=color; GUI.DrawTexture(r,Texture2D.whiteTexture); GUI.color=Color.white;
        }
        void Text(Rect r,string value,int size,Color color)
        {
            style.fontSize=size;
            style.normal.textColor=color;
            GUI.Label(r,value,style);
        }
        bool Choice(Rect r,string value,bool enabled)
        {
            Fill(r,enabled?new Color(.06f,.33f,.34f):new Color(.1f,.14f,.2f));
            Text(r,value,21,enabled?Color.white:Color.gray);
            return GUI.Button(r,GUIContent.none,GUIStyle.none)&&enabled;
        }
        void OnGUI()
        {
            if(hero.rig==null || Scale<=0) return;
            if(style==null) style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter};
            var previous=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.safeArea.xMin,Screen.height-Screen.safeArea.yMax,0),
                Quaternion.identity,Vector3.one*Scale);
            if(page==0) Draw();
            Field();
            GUI.matrix=previous;
        }
        void Draw()
        {
            var v=hero.life;
            Fill(new Rect(18,16,312,94),Panel);
            Fill(new Rect(18,16,4,94),Aqua);
            Text(new Rect(18,18,312,30),"EVOLUTION   /   "+Application.version+" WEB",19,Aqua);
            Text(new Rect(18,46,312,32),"Здоровье   "+Mathf.CeilToInt(v.hp)+" / "+v.max,23,Color.white);
            Fill(new Rect(34,84,280,9),new Color(.31f,.16f,.19f));
            Fill(new Rect(34,84,280*v.hp/v.max,9),Aqua);
            for(int i=1;i<10;i++) Fill(new Rect(34+i*28,84,2,9),Panel);
            Fill(new Rect(W-344,16,326,82),Panel);
            Fill(new Rect(W-22,16,4,82),Ink(Variant.Tint[PrototypeWorld.Zone(hero.pos)],1));
            Text(new Rect(W-344,18,326,38),PrototypeWorld.Names[PrototypeWorld.Zone(hero.pos)],22,Color.white);
            Text(new Rect(W-344,54,326,34),(world.night?"Ночь":"День")+(world.wet?"  •  Ливень":"  •  Ясно"),19,Aqua);
            if(!v.Alive)
            {
                if(Choice(new Rect(W/2-160,H/2-50,320,100),"Возродиться",true))
                {
                    hero.pos=state.tier>0?state.basePoint:Vector3.zero; state.satiety=100; Rebuild(); finger=-1;
                    foreach(var e in effects) Release(e.shape);
                    effects.Clear();
                }
                return;
            }
            if(cocoon)
            {
                float x=W/2-415,y=H/2-284;
                Fill(new Rect(x,y,830,568),Panel);
                Text(new Rect(x,y+5,830,56),Now<form?"Формирование кокона…":"Геном   /   выберите одну мутацию",26,Aqua);
                for(int i=0;i<7;i++)
                {
                    var r=new Rect(x+18+i%2*405,y+66+i/2*109,389,97);
                    bool can=i==6?dna.rare>=2&&!dna.unique:dna.stock[i]>0&&Rank[i]<5;
                    string count=i==6?(dna.unique?"активно":"редких "+dna.rare+"/2"):"ур. "+Rank[i]+"   •   генов "+dna.stock[i];
                    if(Choice(r,Names[i]+"   "+count+"\n"+Benefits[i],can&&Now>=form)&&dna.Mutate(i))
                    {
                        Save(); Wrap(false); Rebuild(); Tell("Мутация • "+Names[i]);return;
                    }
                    Fill(new Rect(r.x,r.y,5,r.height),Ink(Organism.Palette[i],1));
                }
                if(Choice(new Rect(x+423,y+393,389,97),"Выйти из кокона",true)) Wrap(false);
                Text(new Rect(x,y+502,830,46),"Удар прерывает эволюцию. Потраченные гены сохраняются в мутациях.",19,Color.white);
                return;
            }
            if(Event.current.type==EventType.Repaint && view)
                foreach(var a in animals)
                {
                    if(!a.life.Alive || (!a.rare && !a.Allied && a.life.hp>=a.life.max)) continue;
                    var point=ToHud(view.WorldToScreenPoint(a.rig.root.position+Vector3.up*(1.55f*a.rig.root.localScale.y)));
                    if(point.x<0||point.x>W||point.y<0||point.y>H) continue;
                    if(a.boss) Text(new Rect(point.x-116,point.y-29,232,26),Variant.Name(a.family,a.region),17,Color.yellow);
                    Fill(new Rect(point.x-31,point.y,62,7),Panel);
                    Fill(new Rect(point.x-30,point.y+1,60*a.life.hp/a.life.max,5),
                        a.Allied?Aqua:a.rare?Color.yellow:new Color(1,.38f,.21f));
                }
            if(noticeUntil>Now)
            {
                Fill(new Rect(W/2-256,153,512,44),Panel);
                Text(new Rect(W/2-256,153,512,44),notice,20,Aqua);
            }
            string states=(v.poison>0?"Яд  ":"")+(v.bleed>0?"Кровотечение  ":"")+(v.stun>0?"Оглушение  ":"")+
                (v.leg>0?"Хромота  ":"")+(v.claw>0?"Потеря лапы":"");
            if(states.Length>0) Text(new Rect(W/2-280,H-70,560,50),states,22,new Color(1,.64f,.35f));
            var center=finger<0?new Vector2(146,H-146):origin;
            Disc(new Rect(center.x-84,center.y-84,168,168),new Color(.34f,.93f,.74f,.38f));
            Disc(new Rect(center.x-81,center.y-81,162,162),new Color(.02f,.06f,.1f,.66f));
            var knob=center+stick*68;
            Disc(new Rect(knob.x-28,knob.y-28,56,56),Aqua);
            for(int i=0;i<5;i++)
            {
                var r=ButtonArea(i);
                float left=(i==0?hero.attack:i==1?dodge:i==2?shot:i==3?skill:0)-Now;
                Color accent=i==0?new Color(1,.47f,.27f):i==2?new Color(.72f,.91f,.33f):
                    i==3?new Color(.76f,.6f,1):Aqua;
                Disc(r,left>0?Color.gray:accent);
                Disc(new Rect(r.x+3,r.y+3,r.width-6,r.height-6),Panel);
                string title=i==3&&Rank[5]>0?"Рой":Actions[i];
                Symbol(i,r);
                Text(new Rect(r.x,r.y+13,r.width,r.height),left>.5f?title+" "+Mathf.CeilToInt(left):title,i==0?27:20,left>0?Color.gray:Color.white);
            }
        }
    }
}
