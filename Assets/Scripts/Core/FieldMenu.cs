using UnityEngine;
using static Evolution.Core.Adaptation;

namespace Evolution.Core
{
    public sealed partial class SurvivalLoop
    {
        Texture2D circle;
        void Disc(Rect rect,Color color)
        {
            if(!circle)
            {
                circle=new Texture2D(96,96,TextureFormat.RGBA32,true);
                for(int y=0;y<96;y++) for(int x=0;x<96;x++)
                {
                    float d=new Vector2(x-47.5f,y-47.5f).magnitude;
                    circle.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(47.5f-d)));
                }
                circle.Apply(true,true);
            }
            GUI.color=color;GUI.DrawTexture(rect,circle);GUI.color=Color.white;
        }
        void Symbol(int id,Rect r)
        {
            float x=r.x+r.width*.5f,y=r.y+r.height*.5f-15;
            if(id==0)
            {
                for(int i=-1;i<=1;i++)
                    for(int j=0;j<5;j++)
                        Fill(new Rect(x+9*i+j*1.6f-4,y-j*3,3,4),new Color(1,.51f,.28f));
            }
            if(id==1)
                for(int i=0;i<5;i++)
                    for(int j=-1;j<=1;j+=2) Fill(new Rect(x+4-i*3,y-5+j*i*2,4,3),Aqua);
            if(id==2)
            {
                Disc(new Rect(x-7,y-14,14,15),Aqua);
                Disc(new Rect(x+8,y-18,6,6),Aqua);
            }
            if(id==3)
                for(int i=0;i<3;i++) Disc(new Rect(x-15+i*11,y-9-i%2*8,9,9),Aqua);
            if(id==4)
            {
                Disc(new Rect(x-8,y-17,16,19),Aqua);
                Disc(new Rect(x-5,y-13,10,12),Panel);
            }
        }
        void ToggleMenu(int next)
        {
            page=next;finger=-1;
            Time.timeScale=next==0?1:0;
        }
        void Field()
        {
            if(page!=0){Menu();return;}
            if(!hero.life.Alive||cocoon) return;
            if(Choice(new Rect(W/2-101,16,202,58),Beast?"Стая и тело":"Рой и геном",true))
                ToggleMenu(1);
            Fill(new Rect(18,110,312,34),Panel);
            Fill(new Rect(18,110,4,34),Aqua);
            Fill(new Rect(32,112,2.84f*state.stamina,4),new Color(1,.75f,.36f));
            Text(new Rect(18,116,312,26),"Биомасса "+state.food+(Beast?"   •   Сытость "+(int)state.satiety:"   •   Рой "+GroupSize()),17,Color.white);
            if((hero.pos-Site(zone)).sqrMagnitude<100)
                Text(new Rect(W-345,106,327,39),state.owners[zone]==0?"Своя территория":"Защита "+state.strength[zone],19,Aqua);
        }
        void Menu()
        {
            float x=W/2-472,y=H/2-337;
            Rect R(float a,float b,float w,float h)=>new Rect(x+a,y+b,w,h);
            Fill(R(0,0,944,674),Panel);
            if(Choice(R(15,14,219,64),Beast?"Стая":"Колония",true)) page=1;
            if(Choice(R(247,14,219,64),Beast?"Анатомия":"Мутации",true)) page=2;
            if(Choice(R(479,14,219,64),"Мир",true)) page=3;
            if(Choice(R(711,14,218,64),"Настройки",true)) page=4;
            if(page==1)
            {
                string rank=BranchTitle();
                Text(R(10,92,924,50),rank+"   /   Охота "+state.kills+"    Биомасса "+state.food+"    Союзники "+GroupSize()+"/"+Limit(state.tier),23,Aqua);
                Text(R(10,145,924,44),state.tier==0?"Постройте убежище за 4 биомассы или продолжайте одиночную охоту":
                    "Убежище • ур. "+state.tier+"   Прочность "+(int)state.baseHealth+"   До базы "+(int)(hero.pos-state.basePoint).magnitude+" м",21,Color.white);
                if(Choice(R(26,207,438,75),(state.tier==0?"Построить":"Развить")+"  •  "+(4+4*state.tier),state.tier<4)) Command(0);
                if(Choice(R(480,207,438,75),"Восстановить  •  2",NearBase)) Command(3);
                if(Choice(R(26,299,438,75),"Роль • "+Roles[state.role],state.eggs==0)) state.role=(state.role+1)%3;
                if(Choice(R(480,299,438,75),state.eggs!=0?"Ожидание • "+Mathf.Max(0,(int)state.incubation)+" с":Beast?"Позвать в стаю  •  3":"Отложить яйцо  •  3",NearBase&&state.eggs==0)) Command(1);
                if(Choice(R(26,391,438,75),"Приказ • "+Orders[state.order],true)) state.order=(state.order+1)%3;
                if(Choice(R(480,391,438,75),"Захватить территорию",state.owners[zone]!=0)) Command(2);
                Text(R(14,480,916,51),"Добытчик приносит биомассу, воин сильнее бьёт, разведчик видит дальше.",20,Color.white);
                Text(R(14,530,916,48),"Уничтожьте защитников и бейте по центру укрепления, затем захватите его.",19,Aqua);
            }
            else if(page==2)
            {
                if(Choice(R(24,103,145,64),"Назад",true)) slot=(slot+9)%10;
                if(Choice(R(775,103,145,64),"Дальше",true)) slot=(slot+1)%10;
                Text(R(173,104,598,61),Parts[slot]+"   •   "+Local[slot]+"   "+(slot+1)+"/10",24,Aqua);
                int active=state.parts[slot];
                Text(R(20,176,904,54),"Сейчас • "+(active==0?"Базовая форма":Traits[active-1]),22,Color.white);
                if(Choice(R(24,245,145,65),"−",true)) option=(option+Choices-2)%Choices+1;
                if(Choice(R(775,245,145,65),"+",true)) option=option%Choices+1;
                int donor=Donor(option);
                Text(R(170,245,604,65),Traits[option-1]+" • "+Adaptation.Effects[donor]+"   "+option+"/"+Choices,24,Aqua);
                Text(R(20,318,904,52),"Ген • "+Names[donor]+"     Цена "+Cost(option)+"     В запасе "+dna.stock[donor],22,Color.white);
                string block=Block(slot,option,state.parts,dna,state.trophies);
                if(Choice(R(26,391,438,76),block??"Применить",block==null)&&Install(slot,option,state.parts,dna,state.trophies))
                {Refresh();Save();Play(2);}
                if(Choice(R(480,391,438,76),"Снять",active>0))
                {state.parts[slot]=0; Refresh();Save();}
                Text(R(10,490,924,45),"Для сильных мутаций развивайте соответствующий ген в коконе.",21,Color.white);
                Text(R(10,537,924,39),"Замена и снятие не возвращают гены.",19,Aqua);
            }
            else if(page==3)
            {
                for(int i=0;i<9;i++)
                {
                    var r=R(18+i%3*305,102+i/3*119,294,106);
                    Fill(r,i==zone?new Color(.06f,.28f,.29f):Panel);
                    Text(r,PrototypeWorld.Names[i]+"\n"+(state.owners[i]==0?"Свои":"Клан "+state.owners[i])+
                        " • "+(int)(Site(i)-hero.pos).magnitude+" м\nX "+(int)Site(i).x+"   Z 5",18,state.crisis==i?Color.yellow:Color.white);
                }
                Text(R(18,467,908,49),"Позиция  X "+(int)hero.pos.x+"  Z "+(int)hero.pos.z+"    Древних побеждено "+state.trophies,22,Aqua);
                var a=Nearest(12);
                Text(R(18,520,908,50),a==null?"Рядом нет добычи":Variant.Name(a.family,a.region)+" • "+Names[a.type]+" • поколение "+a.generation,22,Color.white);
            }
            else
            {
                if(Choice(R(40,123,415,78),"Приблизить",state.zoom>4)){state.zoom--;Settings();}
                if(Choice(R(488,123,415,78),"Отдалить",state.zoom<10)){state.zoom++;Settings();}
                if(Choice(R(40,225,415,78),state.quality==0?"Экономия • 30 FPS":"Плавность • 60 FPS",true))
                {state.quality=1-state.quality;Settings();}
                if(Choice(R(488,225,415,78),state.volume==0?"Звук выключен":"Звук включён",true))
                {state.volume=1-state.volume;Play(2);}
                if(Choice(R(40,327,863,78),"Сохранить мир",true)){Snapshot();ToggleMenu(0);Tell("Мир сохранён");}
                if(Choice(R(40,417,863,68),state.manualAttack?"Автоатака выключена":"Автоатака включена",true))
                    state.manualAttack=!state.manualAttack;
                Text(R(20,488,904,66),"Автосохранение каждые 16 секунд и при сворачивании игры.",21,Aqua);
            }
            if(Choice(R(24,592,896,64),"Продолжить",true)){ToggleMenu(0);Snapshot();}
        }
    }
}
