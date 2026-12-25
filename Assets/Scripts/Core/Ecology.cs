using UnityEngine;
using static Evolution.Core.Sculpt;

namespace Evolution.Core
{
    public sealed partial class SurvivalLoop
    {
        void Ecology(float dt)
        {
            if(Now>=spawn && animals.Count<Population-8)
            {
                spawn=Now+1.6f;
                var p=hero.pos+Ring(21);
                int zone=PrototypeWorld.Zone(p);
                int kinds=Variant.Families.Length;
                int local=zone==5?8:zone==7?6:zone%kinds;
                int pick=Random.value<.45f?local:Random.Range(0,kinds);
                Spawn(Adaptation.Successor(pick,state.species[zone],kinds),p,0,false);
            }
            for(int i=animals.Count-1;i>=0;i--)
            {
                var a=animals[i];
                float distance=(a.pos-hero.pos).sqrMagnitude;
                a.life.Tick(dt,Now-a.fed<4?.9f:0);
                if(!a.life.Alive)
                {
                    if(a.death==0 && a.credit && !a.friend)
                    {
                        Reward(a);
                        dna.stock[a.type]++;
                        if(a.rare) dna.rare++;
                        EffectTo(a.pos,hero,true,Organism.Palette[a.type]);
                        Tell(Variant.Name(a.family,a.region)+" • "+Names[a.type]+(a.rare?"   +1 редкий ген":""));
                        Save();
                    }
                    a.death+=dt;
                    a.rig.Pose(0,0,Mathf.Clamp01(a.death*2),false,false);
                    if(a.death<.78f) continue;
                }
                if(!a.life.Alive || (distance>34*34 && !a.friend))
                {
                    Release(a.rig.root); animals.RemoveAt(i); continue;
                }
                if(a.friend && distance>20*20 && state.order!=1) a.pos=hero.pos+Ring(2);
                if(Now>=a.think)
                {
                    a.think=Now+Random.Range(.12f,.23f);
                    Think(a);
                }
                Move(a,a.direction*a.speed,dt);
                a.hunger+=dt;
                if(!a.Allied && a.faction==0 && a.hunger>48) a.life.hp=Mathf.Max(0,a.life.hp-dt*3);
            }
        }

        void Think(Animal a)
        {
            bool hunter=a.Predator||a.Allied;
            if(a.faction==4&&!a.Allied&&state.tier>0)
            {
                var delta=state.basePoint-a.pos;
                a.direction=delta.normalized;
                if(delta.sqrMagnitude<5 && Now>a.attack)
                {
                    state.baseHealth-=a.power; a.attack=Now+1.6f;
                    if(state.baseHealth<=0)
                    {
                        state.tier=0;state.eggs=0;
                        if(den) Release(den);
                        Refresh(); Tell("Убежище разрушено");
                    }
                }
                return;
            }
            if(a.boss&&!a.Allied&&Now>=a.special&&(hero.pos-a.pos).sqrMagnitude<23)
            {
                a.special=Now+5;
                Strike(a,hero,10+a.region,a.region==1||a.region==5);
                if(a.region==8) hero.life.stun=.85f;
                if(a.region==4) hero.life.bleed=4;
                Tell("Рёв • "+Variant.Name(a.family,a.region));
            }
            if(a.friend&&state.order==2) Siege(a.power*.12f,a.pos);
            float radius=hunter?(world.night?13:10):6;
            if(world.wet) radius*=.82f;
            if(a.role==2&&a.friend) radius+=6;
            if(a.faction>0) radius=14;
            float best=radius*radius;
            Animal target=null, mate=null;
            Vector3 avoid=Vector3.zero, flock=Vector3.zero;
            int herd=0;
            if(!a.Allied && hero.life.Alive)
            {
                float d=(hero.pos-a.pos).sqrMagnitude;
                if(d<best){best=d;target=hero;}
            }
            foreach(var b in animals)
            {
                if(a==b || !b.life.Alive) continue;
                var delta=b.pos-a.pos;
                float d=delta.sqrMagnitude;
                if(d<1.6f) avoid-=delta.normalized;
                if(!a.Allied && !b.Allied && a.family==b.family&&a.faction==b.faction)
                {
                    if(d<49){flock+=delta;herd++;}
                    if(d<16 && b.breed<=Now) mate=b;
                    continue;
                }
                bool rival=a.Predator && b.Predator && (b.pos-a.home).sqrMagnitude<25;
                bool interested=a.Allied?!b.Allied:b.Allied || (a.Predator?!b.Predator||rival:b.Predator);
                if(a.faction>0) interested=b.Allied||b.faction>0&&a.faction!=b.faction;
                if(interested && d<best){best=d;target=b;}
            }
            if(target!=null)
            {
                var toward=(target.pos-a.pos).normalized;
                bool defend=best<3.6f && a.type!=5;
                a.direction=hunter?(best<3.1f?Vector3.zero:toward):-toward*1.35f;
                if((hunter||defend) && best<4.6f && Now>=a.attack && a.life.stun<=0)
                {
                    a.attack=Now+1.25f;
                    FaceTarget(a,toward);
                    Strike(a,target,a.power);
                }
            }
            else
            {
                if(a.Allied)
                {
                    var goal=state.order==1&&state.tier>0?state.basePoint:state.order==2?Site(zone):hero.pos;
                    a.direction=(goal-a.pos).sqrMagnitude>6?(goal-a.pos).normalized*2.7f:Vector3.zero;
                }
                else
                {
                    float season=Now*.046f+a.type;
                    Vector3 migration=new Vector3(Mathf.Cos(season),0,Mathf.Sin(season));
                    if(!hunter)
                    {
                        if(a.hunger>8 && PrototypeWorld.Zone(a.pos)!=4){a.fed=Now;a.hunger=0;}
                        a.direction=migration*.52f+(herd>0?flock.normalized*.32f:Vector3.zero);
                    }
                    else
                    {
                        a.home+=migration*.055f;
                        a.direction=(a.home+Ring(3)-a.pos).normalized*.48f;
                    }
                    if(a.faction==0 && mate!=null && Now>=a.breed && a.hunger<14 && a.life.hp>a.life.max*.55f && animals.Count<Capacity-3)
                    {
                        a.breed=mate.breed=Now+32;
                        int g=Mathf.Max(a.generation,mate.generation);
                        Spawn(a.family,a.pos+Ring(1.7f),Mathf.Min(5,g+(Random.value<.48f?1:0)),false);
                    }
                }
            }
            a.direction=Vector3.ClampMagnitude(a.direction+avoid*.65f,a.Allied?3:1.45f);
        }
    }
}
