using UnityEngine;
using System.Collections.Generic;
using static Evolution.Core.Sculpt;
using static Evolution.Core.Adaptation;

namespace Evolution.Core
{
    public sealed partial class SurvivalLoop
    {
        [System.Serializable]
        sealed class Resident
        {
            public Vector3 pos, home;
            public float hp,hunger,control,damage,armour;
            public int family,region,generation,role,faction;
            public bool friend,rare,boss;
        }
        [System.Serializable]
        sealed class Record
        {
            public int schema=1,food,kills,trophies,tier,eggs,role,order,quality=1,volume=1,crisis=-1,epoch;
            public float nextSeason=55,stamina=100,satiety=100,zoom=7,clock,incubation,nextEvent=135,raid=80;
            public Vector3 position,basePoint;
            public float health,baseHealth,poison,bleed,claw,leg;
            public int[] parts=new int[10],owners=new int[9],strength=new int[9],species=new int[9];
            public int[] stock,level;
            public int rare,legacy;
            public bool unique,manualAttack;
            public List<Resident> wildlife=new List<Resident>();
        }
        Record state=new Record();
        int zone, slot, option=1, page;
        float autosave,scan,resource;
        Transform den,camp;
        int marked=-1;
        AudioSource sound;
        readonly AudioClip[] calls=new AudioClip[4];
        int StageNow=>Beast?Stage(state.kills):state.tier;
        int BonusFor(int d)=>Bonus(state.parts,d);
        int Part(int i)=>state.parts[i]==0?0:Cost(state.parts[i]);
        int GroupSize()
        {
            int n=0;
            foreach(var a in animals) if(a.friend&&a.life.Alive)n++;
            return n;
        }
        int Population=>state.quality==0?24:Capacity;
        bool NearBase=>state.tier>0&&(hero.pos-state.basePoint).sqrMagnitude<100;
        static readonly string[] Ages={"Детёныш","Молодая особь","Взрослая особь","Альфа","Древний"};
        static readonly string[] Roles={"Добытчик","Воин","Разведчик"};
        static readonly string[] Orders={"За мной","Охрана","Набег"};
        const string SaveId="ecosystem.1";
        void ReadRecord()
        {
            for(int i=0;i<9;i++)
            {
                state.strength[i]=90+i*12;
                state.species[i]=(1<<Variant.Families.Length)-1;
                state.owners[i]=1+i%3;
            }
            if(PlayerPrefs.HasKey(SaveId))
            {
                var data=JsonUtility.FromJson<Record>(PlayerPrefs.GetString(SaveId));
                if(data!=null&&data.schema==1&&data.parts?.Length==10&&data.stock?.Length==6)
                {
                    state=data; resource=Now+18;
                    state.stock.CopyTo(dna.stock,0);
                    state.level.CopyTo(Rank,0);
                    dna.unique=state.unique; dna.rare=state.rare; dna.legacyRegen=state.legacy;
                }
            }
            hero.pos=state.position;
            zone=PrototypeWorld.Zone(hero.pos);
        }
        void Snapshot()
        {
            if(world==null||hero.life==null) return;
            state.stock=dna.stock; state.level=Rank;
            state.unique=dna.unique; state.rare=dna.rare; state.legacy=dna.legacyRegen;
            state.poison=hero.life.poison;state.bleed=hero.life.bleed;
            state.claw=hero.life.claw;state.leg=hero.life.leg;
            state.health=hero.life.hp; state.position=hero.pos;
            state.wildlife.Clear();
            foreach(var a in animals)
            {
                if(!a.life.Alive) continue;
                state.wildlife.Add(new Resident{pos=a.pos,home=a.home,hp=a.life.hp,hunger=a.hunger,
                    damage=a.power,armour=a.life.armour,family=a.family,region=a.region,generation=a.generation,role=a.role,faction=a.faction,
                    friend=a.friend,rare=a.rare,boss=a.boss,control=Mathf.Max(0,a.controlled-Now)});
            }
            PlayerPrefs.SetString(SaveId,JsonUtility.ToJson(state));
            PlayerPrefs.Save();
            autosave=Now+16;
        }
        bool webHidden;
        [UnityEngine.Scripting.Preserve]
        public void WebVisibility(int hidden)
        {
            webHidden=hidden!=0;
            finger=-1;
            Time.timeScale=webHidden||page!=0?0:1;
            if(webHidden) Snapshot();
        }
        void OnApplicationFocus(bool active)
        {
            if(!active){finger=-1;Snapshot();}
        }
        void OnApplicationPause(bool paused){if(paused)Snapshot();}
        void OnApplicationQuit()=>Snapshot();
        void Restore()
        {
            if(PlayerPrefs.HasKey(SaveId)) hero.life.hp=Mathf.Clamp(state.health,0,hero.life.max);
            hero.life.poison=state.poison;hero.life.bleed=state.bleed;
            hero.life.claw=state.claw;hero.life.leg=state.leg;
            foreach(var r in state.wildlife)
            {
                var a=Spawn(r.family,r.pos,r.generation,r.friend,r.role,r.faction,r.boss,r.region,r.rare);
                if(a==null) continue;
                a.life.hp=Mathf.Min(a.life.max,r.hp);a.hunger=r.hunger;
                a.power=r.damage; a.life.armour=r.armour; a.home=r.home; a.controlled=Now+r.control;
            }
            if(state.wildlife.Count==0)
                for(int i=0;i<16;i++) Spawn(i%Variant.Families.Length,hero.pos+Ring(i<6?7+i:Random.Range(12,21)),0,false);
            if(state.tier>0) BuildBase();
            if(!view.GetComponent<AudioListener>()) view.gameObject.AddComponent<AudioListener>();
            sound=view.gameObject.AddComponent<AudioSource>();
            for(int i=0;i<4;i++)
            {
                float[] data=new float[3600+i*1200];
                var rand=new System.Random(i+205);
                for(int j=0;j<data.Length;j++)
                {
                    float t=(float)j/data.Length;
                    float tone=Mathf.Sin((90+i*55)*t*(2-t));
                    data[j]=(.28f*tone+(.24f-i*.05f)*((float)rand.NextDouble()-.5f))*(1-t)*(1-t);
                }
                calls[i]=AudioClip.Create("Отклик "+i,data.Length,1,22050,false);
                calls[i].SetData(data,0);
            }
            Settings();
            autosave=Now+10;
        }
        void Play(int i){if(state.volume>0 && sound) sound.PlayOneShot(calls[i]);}
        void Settings()
        {
            Application.targetFrameRate=state.quality==0?30:60;
            view.orthographicSize=Mathf.Min(state.zoom,19f/view.aspect);
        }
        void Refresh()
        {
            float ratio=hero.life.hp/hero.life.max;
            var previous=hero.life;
            Rebuild();
            hero.life.hp=ratio*hero.life.max;
            hero.life.immunity=previous.immunity;hero.life.stun=previous.stun;
            hero.life.bleed=previous.bleed;hero.life.poison=previous.poison;
            hero.life.leg=previous.leg;hero.life.claw=previous.claw;
        }
        void Reward(Animal a)
        {
            int previous=StageNow;
            state.food+=a.boss?14:a.rare?5:2;
            state.kills++; BranchVictory(a);
            state.satiety=Mathf.Min(100,state.satiety+23);
            if(a.boss)
            {
                state.trophies++; dna.rare++;
                if(a.faction!=5) state.strength[a.region]=0;
            }
            if(StageNow!=previous) Refresh();
            Play(a.boss?3:2);
        }
        void BuildBase()
        {
            if(den) Release(den);
            den=Landmark(state.basePoint,true,state.tier);
        }
        Transform Landmark(Vector3 pos,bool owned,int tier)
        {
            var s=new Sculpt();
            var c=owned?Ink(0x56ebbc,.5f):Ink(0xf57448,.5f);
            for(int i=0;i<11;i++)
            {
                var p=new Vector3(Mathf.Cos(i*6.283f/11),0,Mathf.Sin(i*6.283f/11))*1.65f;
                s.Oval(p,.43f,.43f,.54f,Ink(0x513541));
                if(i%2==0) s.Horn(p,p*1.25f+Vector3.up*(.84f+tier*.27f),.21f,c);
            }
            if(!Beast) s.Oval(Vector3.up*.42f,.79f,.84f,.72f,c);
            if(owned) BranchDen(s,tier);
            var obj=s.Make(null,owned?"Убежище":"Чужая территория");
            obj.position=pos; return obj;
        }
        // Each region has a persistent stronghold at the centre of its band.
        Vector3 Site(int i)
        {
            var p=new Vector3(i==0?-12:(i>4?i-9:i)*48,0,5);
            p.y=PrototypeWorld.Height(p);
            return p;
        }
        bool Seize()
        {
            if((hero.pos-Site(zone)).sqrMagnitude>36||state.strength[zone]>0||state.owners[zone]==0) return false;
            foreach(var a in animals)
                if(a.life.Alive&&!a.Allied&&a.faction!=0&&a.region==zone&&(a.pos-hero.pos).sqrMagnitude<100) return false;
            state.owners[zone]=0;
            if(!Beast) state.food+=state.strength.Length;
            state.food+=6; marked=-1;
            Play(3); return true;
        }
        void Command(int id)
        {
            string msg="Не хватает биомассы";
            int cost=4+state.tier*4;
            if(id==0)
            {
                if(state.tier>=4) msg="Достигнут предел развития";
                else if(state.tier>0&&!NearBase) msg="Вернитесь в убежище";
                else if(state.food>=cost)
                {
                    if(state.tier==0) state.basePoint=hero.pos;
                    state.food-=cost;state.tier++;state.baseHealth=120+state.tier*60;
                    BuildBase(); Refresh();msg="Убежище улучшено";
                }
            }
            if(id==1)
            {
                if(!NearBase) msg="Нужна база рядом";
                else if(state.eggs>0) msg="Уже идёт пополнение";
                else if(GroupSize()>=Limit(state.tier)) msg="Достигнут предел группы";
                else if(state.food>=3)
                {
                    state.food-=3; state.eggs=1;state.incubation=Beast?5:12;
                    msg=Beast?"Зов услышан":"Яйцо отложено";
                }
            }
            if(id==2)
            {
                msg=Seize()?"Территория захвачена":"Разбейте стражу и укрепление рядом";
            }
            if(id==3)
            {
                if(!NearBase) msg="Подойдите к убежищу";
                else if(state.food>=2)
                {
                    state.food-=2;
                    state.baseHealth=Mathf.Min(120+60*state.tier,state.baseHealth+75);
                    state.satiety=100;msg="Запасы пополнены";
                }
            }
            page=0;Time.timeScale=1; Tell(msg); Snapshot();
        }
        void Siege(float damage,Vector3 position)
        {
            if(state.owners[zone]!=0&&(position-Site(zone)).sqrMagnitude<11)
            {
                state.strength[zone]=Mathf.Max(0,state.strength[zone]-Mathf.CeilToInt(damage));
                Tell("Защита территории • "+state.strength[zone]);
            }
        }
        void Politics()
        {
            if(marked!=zone)
            {
                if(camp) Release(camp);
                camp=Landmark(Site(zone),state.owners[zone]==0,2);marked=zone;
            }
            if(state.clock>=state.nextEvent)
            {
                state.epoch++;
                state.crisis=Random.Range(0,9);
                state.nextEvent=state.clock+130;
                int i=state.crisis;
                int bit=1<<Random.Range(0,Variant.Families.Length);
                int remaining=state.species[i]&~bit;
                if(remaining!=0) state.species[i]=remaining;
                int next=(i+1)%9;
                state.species[next]|=bit;
                if(state.owners[i]!=0&&state.owners[next]!=0&&state.strength[next]>0)
                {
                    state.owners[next]=state.owners[i];
                    state.strength[next]=100+state.epoch*3;
                }
                Tell("Катаклизм • "+PrototypeWorld.Names[i]);
            }
            if(state.crisis>=0&&state.nextEvent-state.clock<105) state.crisis=-1;
            if(state.tier>0&&state.clock>=state.raid)
            {
                state.raid=state.clock+76;
                if(NearBase)
                {
                    for(int i=0;i<2+state.tier;i++)
                        Spawn(i%2==0?0:3,state.basePoint+Ring(10),state.tier,false,1,4);
                    Tell("Нападение на убежище");
                }
                else state.baseHealth=Mathf.Max(1,state.baseHealth-12);
            }
            if(state.owners[zone]==0||(hero.pos-Site(zone)).sqrMagnitude>120) return;
            foreach(var a in animals)
                if(a.faction!=0&&a.region==zone&&a.life.Alive&&!a.Allied) return;
            if(state.strength[zone]<=0) return;
            bool boss=zone!=0||state.kills>=8;
            var guard=Spawn(boss?7:0,Site(zone)+Ring(3),1+zone/2,false,1,state.owners[zone],boss);
            if(guard!=null) guard.home=Site(zone);
        }
        void Domain(float dt)
        {
            zone=PrototypeWorld.Zone(hero.pos);
            state.clock+=dt; BranchStep();
            state.stamina=Mathf.Min(100,state.stamina+dt*(10+Part(9)*2));
            if(Beast)
            {
                state.satiety=Mathf.Max(0,state.satiety-dt*(.33f+.04f*StageNow));
                if(state.satiety<=0) hero.life.hp=Mathf.Max(0,hero.life.hp-dt*1.3f);
            }
            if(state.crisis==zone && !NearBase) hero.life.hp=Mathf.Max(0,hero.life.hp-dt*1.8f);
            if(state.eggs>0&&(state.incubation-=dt)<=0&&NearBase)
            {
                var hatch=Spawn(state.role==1?0:state.role==2?5:1,state.basePoint+Ring(2),state.tier,true,state.role);
                if(hatch!=null){state.eggs=0;Tell("Пополнение • "+Roles[state.role]);Play(3);}
            }
            if(Now>=scan){scan=Now+1;Politics();}
            if(Now>=resource)
            {
                resource=Now+18;
                foreach(int owner in state.owners) if(owner==0) state.food++;
                foreach(var a in animals) if(a.friend&&a.role==0&&a.life.Alive) state.food++;
            }
            if(Now>=autosave) Snapshot();
        }
    }
}
