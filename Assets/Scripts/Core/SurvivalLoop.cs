using UnityEngine;
using System.Collections.Generic;
using static Evolution.Core.Sculpt;
using static Evolution.Core.Adaptation;

namespace Evolution.Core
{
    public sealed partial class SurvivalLoop : MonoBehaviour
    {
        sealed class Animal
        {
            public Organism rig;
            public Vitality life;
            public Vector3 pos, home, direction;
            public int type,generation,family,region,role,faction;
            public bool boss;
            public bool Flying=>family==5||family==11;
            public bool Buried=>family==6 && Time.time%7f<2.8f;
            public bool Hidden=>family==3 && Time.time%8f<3;
            public float special;
            public float speed, power, attack, fed, breed, death, controlled, hunger, think;
            public bool friend, credit, rare;
            public bool Predator=>boss||faction>0||type==0||type==3||type==4;
            public bool Allied=>friend||controlled>Time.time;
        }
        sealed class Effect
        {
            public Transform shape;
            public Vector3 start;
            public Animal target;
            public float ttl;
            public bool gene;
        }
        readonly List<Animal> animals=new List<Animal>();
        readonly List<Effect> effects=new List<Effect>();
        readonly Lineage dna=new Lineage();
        Camera view;
        int[] Rank=>dna.rank;
        readonly Animal hero=new Animal{type=6,friend=true};
        PrototypeWorld world;
        Transform shell;
        bool cocoon;
        float form, dash, dodge, skill, shot, spawn, noticeUntil;
        Vector3 heading=Vector3.forward;
        string notice;
        const int Capacity=34;
        static float Now=>Time.time;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if(!FindFirstObjectByType<SurvivalLoop>())
                new GameObject("Evolution").AddComponent<SurvivalLoop>();
        }
        void Start()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput=false;
#endif
            paint=new Material(Resources.Load<Shader>("Chitin"));
            Load();
            ReadRecord();
            Rebuild();
            world=new PrototypeWorld(hero.rig.root);
            view=Camera.main;
            var chrysalis=new Sculpt();
            for(int i=0;i<10;i++)
            {
                float a=i*Mathf.PI*.2f;
                chrysalis.Oval(new Vector3(.66f*Mathf.Sin(a),.83f,.66f*Mathf.Cos(a)),.38f,1.08f,.38f,
                    i%2==0?Ink(0x187272):Ink(0x66edcb,.6f));
            }
            shell=chrysalis.Make(null,"Кокон");
            shell.gameObject.SetActive(false);
            Restore();
            Tell("Охотьтесь и собирайте гены для кокона");
        }
        static Vector3 Ring(float r)
        {
            var a=Random.Range(0,6.283185f);
            return new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*r;
        }
        void Load()
        {
            bool old=PlayerPrefs.GetInt("evo6")==0;
            for(int i=0;i<6;i++)
            {
                dna.stock[i]=PlayerPrefs.GetInt("gene"+i);
                Rank[i]=PlayerPrefs.GetInt("level"+i);
            }
            dna.legacyRegen=PlayerPrefs.GetInt("regen",old?Rank[2]:0);
            if(old)
            {
                dna.legacyRegen+=dna.stock[2];
                dna.stock[2]=Rank[2]=0;
            }
            dna.rare=PlayerPrefs.GetInt("rare");
            dna.unique=PlayerPrefs.GetInt("unique")!=0;
        }
        void Save()
        {
            for(int i=0;i<6;i++)
            {
                PlayerPrefs.SetInt("gene"+i,dna.stock[i]);
                PlayerPrefs.SetInt("level"+i,Rank[i]);
            }
            PlayerPrefs.SetInt("evo6",1);
            PlayerPrefs.SetInt("regen",dna.legacyRegen);
            PlayerPrefs.SetInt("rare",dna.rare);
            PlayerPrefs.SetInt("unique",dna.unique?1:0);
            Snapshot();
        }
        void Rebuild()
        {
            if(hero.rig!=null) Release(hero.rig.root);
            float size=(dna.unique?1.23f:1f)+.099f*StageNow;
            hero.rig=new Organism(6,Rank,size,Part(8)>0?5:Part(6)>0?1:Part(5)>0?3:0,zone,state.parts);
            hero.rig.root.position=hero.pos;
            if(world!=null) view.GetComponent<CameraFollow>().target=hero.rig.root;
            hero.life=new Vitality(100+25*Rank[1]+(dna.unique?55:0)+18*StageNow+12*Part(2)){armour=Rank[1]*1.3f+Part(6)+.45f*BonusFor(1),immunity=1.5f};
            hero.speed=5.4f+.13f*BonusFor(5)+.22f*Part(4)+Rank[0]*.37f-Rank[1]*.14f;
            hero.power=22+state.trophies*2+8*Rank[0]+4*StageNow+2*BonusFor(0)+3*Part(1);
        }
        Animal Spawn(int family,Vector3 p,int generation,bool ally,int role=1,int faction=0,bool boss=false,int origin=-1,bool? savedRare=null)
        {
            if(animals.Count>=Capacity) return null;
            int region=origin<0?PrototypeWorld.Zone(p):origin;
            int type=Variant.Gene[family];
            bool rare=savedRare??(!ally && (boss||Random.value<.14f));
            float size=ally?.62f:(type==1?1.11f:.85f)+.04f*generation+(rare?.2f:0);
            if(boss) size=2.15f+.08f*region;
            else if(family==7) size*=1.33f;
            var a=new Animal{family=family,region=region,role=role,faction=faction,boss=boss,type=type,friend=ally,rare=rare,generation=generation,
                pos=world.Walk(p),home=p,rig=new Organism(type,null,size,family,region),
                speed=(type==1?1.55f:2.35f)+generation*.15f,
                power=(ally?10+Rank[5]*3:6+type)+generation,
                life=new Vitality((type==1?69:41)+7*generation+(rare?18:0)),
                breed=Now+Random.Range(18,37),fed=Now,hunger=Random.value*7};
            a.speed+=.14f*(region%3)+(family==0?.79f:0)+(role==2?.86f:0);
            a.power+=region/3+(boss?9:0)+(ally&&role==1?7:0);
            a.life.max+=region*3+(boss?250+region*19:0)+(family==7?38:0);
            a.life.hp=a.life.max;
            a.life.armour=family==1||family==7?3:0;
            a.rig.root.position=a.pos;
            BranchTrait(a);
            animals.Add(a);
            return a;
        }
        void Tell(string s){notice=s; noticeUntil=Now+3;}
        void EffectTo(Vector3 from,Animal target,bool gene,int color)
        {
            var s=new Sculpt();
            s.Oval(Vector3.zero,.16f,.16f,.2f,Ink(color,1));
            for(int i=0;i<8;i++)
            {
                float t=i*.89f;
                s.Oval(new Vector3(.2f*Mathf.Sin(t),.063f*i-.21f,.2f*Mathf.Cos(t)),.054f,.062f,.054f,Ink(color,1));
            }
            var obj=s.Make(null,gene?"Геном":"Кислота");
            obj.position=from+Vector3.up*.62f;
            effects.Add(new Effect{start=obj.position,shape=obj,target=target,ttl=2,gene=gene});
        }
        void Effects(float dt)
        {
            for(int i=effects.Count-1;i>=0;i--)
            {
                var e=effects[i];
                var end=e.target.pos+Vector3.up*.6f;
                if(e.gene)
                {
                    float f=Mathf.Clamp01((2-e.ttl+dt)*2.65f);
                    float arc=4*f*(1-f);
                    e.shape.position=Vector3.Lerp(e.start,end,f)+new Vector3(.43f,1.28f,0)*arc;
                    e.shape.localScale=Vector3.one*(1+.34f*arc-.7f*f);
                }
                else e.shape.position=Vector3.MoveTowards(e.shape.position,end,dt*16);
                e.shape.Rotate(0,dt*430,0);
                if((e.ttl-=dt)>0 && (e.shape.position-end).sqrMagnitude>.04f && e.target.life.Alive) continue;
                if(!e.gene && e.ttl>0 && hero.life.Alive && e.target.life.Alive)
                    Strike(hero,e.target,15+Rank[2]*8+3*BonusFor(2),true);
                Release(e.shape); effects.RemoveAt(i);
            }
        }
        void Strike(Animal a,Animal b,float damage,bool acid=false)
        {
            bool mine=a==hero;
            bool cut=mine?Rank[0]>0:a.type==0;
            bool toxic=acid || (mine?Rank[2]>0:a.type==2);
            if(b.Buried&&!acid) return;
            if(mine) Play(0);
            if(a.life.claw>0) damage*=.55f;
            if(b==hero && !hero.life.Alive) return;
            if(!b.life.Hit(damage,Random.value<.5f,toxic,cut,
                a.type==4?.45f:(mine&&Rank[4]>0?.18f:0))) return;
            b.rig.Impact();
            a.fed=Now; a.hunger=0;
            if(a.Allied && b!=hero) b.credit=true;
            if(mine && Rank[3]>0) a.life.hp=Mathf.Min(a.life.max,a.life.hp+2*Rank[3]);
            if(b==hero && cocoon){Wrap(false);Tell("Удар прервал формирование кокона");}
        }
        Animal Nearest(float range)
        {
            Animal best=null;
            foreach(var b in animals)
            {
                if(!b.life.Alive||b.Allied||(b.Hidden&&(b.pos-hero.pos).sqrMagnitude>9)) continue;
                float d=Vector3.Distance(hero.pos,b.pos);
                if(d<range){best=b;range=d;}
            }
            return best;
        }
        void Action(int id)
        {
            if(!hero.life.Alive || hero.life.stun>0 || cocoon) return;
            if(id==0 && Now>=hero.attack)
            {
                hero.attack=Now+.46f-Part(3)*.035f;
                Siege(hero.power,hero.pos);
                var b=Nearest(3.1f+.24f*Part(5));
                if(b!=null)
                {
                    FaceTarget(hero,b.pos-hero.pos);
                    Strike(hero,b,hero.power);
                    foreach(var other in animals)
                        if(other!=b && !other.Allied && other.life.Alive && (other.pos-hero.pos).sqrMagnitude<5)
                            Strike(hero,other,hero.power*.56f);
                }
            }
            if(id==1 && Now>=dodge)
            {
                if(state.stamina<22){Tell("Мало выносливости");return;}
                state.stamina-=22; Play(1);
                dodge=Now+2.6f; dash=Now+.19f; hero.life.immunity=.32f;
            }
            if(id==2 && Now>=shot)
            {
                var b=Nearest(13+Part(0));
                if(b==null){Tell("Нет цели в радиусе плевка");return;}
                shot=Now+2.8f;
                EffectTo(hero.pos,b,false,0xaffb48);
            }
            if(id==3 && Now>=skill)
            {
                if(Rank[4]+Rank[5]==0){Tell("Нужны гены псионика или роя");return;}
                bool used=false;
                var b=Nearest(10);
                if(Rank[4]>0 && b!=null){b.controlled=Now+5+Rank[4]*2+BonusFor(4);used=true;}
                if(Rank[5]>0 && animals.Count<Capacity)
                {
                    int count=animals.FindAll(x=>x.friend&&x.life.Alive).Count;
                    if(count<Mathf.Min(Limit(state.tier),Rank[5]+1)){Spawn(5,hero.pos+Ring(2),0,true);used=true;}
                }
                if(used) skill=Now+9;
                else Tell("Нет цели или достигнут предел роя");
            }
            if(id==4 && Now>=dash) Wrap(true);
        }
        void Wrap(bool on)
        {
            cocoon=on; form=Now+1.25f; finger=-1;
            shell.gameObject.SetActive(on);
            if(on) shell.position=hero.pos;
        }
        static void FaceTarget(Animal a,Vector3 v)
        {
            v.y=0;
            if(v.sqrMagnitude>.0001f) a.rig.root.rotation=Quaternion.LookRotation(v);
        }
        void Move(Animal a,Vector3 velocity,float dt)
        {
            velocity.y=0;
            if(a.life.stun>0) velocity=Vector3.zero;
            if(a.life.leg>0) velocity*=.48f;
            if(PrototypeWorld.Zone(a.pos)==5 && !a.Flying && a.family!=8 && (a!=hero || Part(9)==0)) velocity*=.74f;
            if(a==hero&&Beast&&state.satiety<15)velocity*=.78f;
            bool airborne=a==hero?Part(8)>0&&Now<dash:a.Flying||a.Buried;
            if(a.family==8&&PrototypeWorld.Zone(a.pos)==5) velocity*=1.5f;
            Vector3 next=a.pos+velocity*dt;
            a.pos=airborne?next:world.Walk(next);
            if(airborne) a.pos.y=PrototypeWorld.Height(a.pos);
            a.rig.root.position=a.pos;
            float lift=airborne?(a.Buried?-.76f:.82f+.15f*Mathf.Sin(Now*6)):0;
            if(a==hero&&Beast&&Now<dash&&!airborne) lift=.63f*Mathf.Sin((dash-Now)*16);
            a.rig.Lift(lift);
            if(velocity.sqrMagnitude>.01f) FaceTarget(a,velocity);
            float snap=Mathf.Clamp01((a.attack-Now-(a==hero?.18f:.95f))*4);
            a.rig.Pose(velocity.magnitude,snap,0,a.life.claw>0,a==hero&&cocoon);
        }
        void Update()
        {
            if(webHidden) return;
            if(hero.life.Alive)
            {
                if(cocoon && (Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Escape)))
                {
                    Wrap(false);
                    return;
                }
                if(!cocoon && (Input.GetKeyDown(KeyCode.Tab)||Input.GetKeyDown(KeyCode.Escape)))
                {
                    ToggleMenu(page==0?1:0);
                    if(page==0) Snapshot();
                    return;
                }
            }
            if(page!=0) return;
            float dt=Mathf.Min(.08f,Time.deltaTime);
            world.clock=state.clock;
            world.Tick(hero.pos);
            hero.life.Tick(dt,2*dna.legacyRegen+.21f*BonusFor(3)+.4f*Part(7)+(NearBase?2:0)+(dna.unique?3:0));
            if(!hero.life.Alive)
            {
                if(cocoon) Wrap(false);
                hero.rig.Pose(0,0,1,false,false);
                return;
            }
            Domain(dt);
            var input=Controls();
            if(input.sqrMagnitude>.01f) heading=input.normalized;
            Move(hero,cocoon?Vector3.zero:Now<dash?heading*22:input*hero.speed,dt);
            if(cocoon) shell.localScale=Vector3.one*Mathf.Clamp(1.35f-(form-Now),.12f,1.35f);
            Effects(dt);
            Ecology(dt);
        }
    }
}
