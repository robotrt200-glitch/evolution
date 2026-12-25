using UnityEngine;
using static Evolution.Core.Sculpt;
namespace Evolution.Core
{
    public sealed partial class SurvivalLoop
    {
        void BranchTrait(Animal a)
        {
            if(!a.friend) return;
            a.life.armour+=Rank[1]*.45f;
            a.power+=Rank[0]+state.tier;
            a.speed+=.14f*Rank[5];
        }
        void BranchStep()
        {
            // Satellite colonies exchange resources and send expeditions.
            if(state.clock<state.nextSeason) return;
            state.nextSeason=state.clock+45;
            for(int i=0;i<9;i++)
            {
                if(state.owners[i]==0||state.strength[i]==0) continue;
                state.strength[i]=Mathf.Min(260,state.strength[i]+4+state.owners[i]);
                int j=(i+1)%9;
                if(state.owners[i]==state.owners[j]||state.owners[j]==0||state.strength[j]<=0)continue;
                if(state.strength[i]>state.strength[j]+25)
                {
                    state.strength[i]-=12; state.strength[j]-=21;
                    if(state.strength[j]<=0)
                    {
                        state.owners[j]=state.owners[i];state.strength[j]=62;
                    }
                }
            }
            if(state.tier>=2&&NearBase)
            {
                foreach(var a in animals)
                    if(a.friend&&a.life.Alive) a.life.hp=Mathf.Min(a.life.max,a.life.hp+19);
                if(state.tier>=3)state.food+=2;
            }
        }
        void BranchDen(Sculpt s,int tier)
        {
            for(int i=0;i<tier;i++)
            {
                var p=new Vector3(i%2==0?2.45f:-2.45f,0,i<2?.83f:-.83f);
                s.Oval(p,.6f,.68f,.63f,Ink(0x293449));
                for(int j=0;j<3;j++)
                    s.Oval(p+new Vector3(.23f*(j-1),.6f,.1f),.15f,.38f,.17f,Ink(0x46c9a1,.54f));
            }
        }
        string BranchTitle()=>state.tier==4?"Матка роя":"Улей • ур. "+state.tier;
        void BranchVictory(Animal a)
        {
            if(a.faction>0) state.food+=3;
            if(a.boss) Rank[5]=Mathf.Min(5,Rank[5]+1);
        }
    }
}
