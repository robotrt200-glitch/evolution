using UnityEngine;
using static Evolution.Core.Sculpt;
namespace Evolution.Core
{
    public sealed partial class SurvivalLoop
    {
        void BranchTrait(Animal a)
        {
            if(a.friend)
            {
                a.speed+=StageNow*.19f;
                a.power+=state.trophies;
            }
            if(a.boss)
            {
                a.life.armour+=a.region%3;
                a.speed+=.11f*a.region;
            }
        }
        void BranchStep()
        {
            // Mature rivals periodically challenge the strongest member of the pack.
            if(state.clock<state.nextSeason) return;
            state.nextSeason=state.clock+65;
            Animal strongest=null;
            foreach(var a in animals)
                if(a.friend&&a.life.Alive&&(strongest==null||a.power>strongest.power)) strongest=a;
            if(strongest!=null)
            {
                strongest.power+=1;
                strongest.life.armour=Mathf.Min(8,strongest.life.armour+1);
            }
            if(StageNow>=2)
            {
                var rival=Spawn(7,hero.pos+Ring(13),StageNow,false,1,5,true);
                if(rival!=null) Tell("Вызов вожаку • древний исполин");
            }
            if(state.satiety<12&&strongest!=null&&GroupSize()>1)
            {
                strongest.friend=false; strongest.faction=5;
                Tell("Голод • соперник оспаривает лидерство");
            }
        }
        void BranchDen(Sculpt s,int tier)
        {
            for(int i=0;i<tier+2;i++)
            {
                var p=new Vector3(i*.54f-1.42f,0,1.42f);
                s.Oval(p,.47f,.9f,.38f,Ink(0x594355));
                s.Horn(p+Vector3.up*.68f,p+new Vector3(.21f,1.54f,-.41f),.2f,Ink(0xcfb074));
            }
        }
        string BranchTitle()=>StageNow==4&&state.trophies>=3?"Первобытный владыка":Ages[StageNow];
        void BranchVictory(Animal a)
        {
            if(a.boss)
            {
                state.satiety=100;
                state.food+=6;
                foreach(var b in animals)
                    if(b.friend&&b.life.Alive) b.life.hp=b.life.max;
            }
        }
    }
}
