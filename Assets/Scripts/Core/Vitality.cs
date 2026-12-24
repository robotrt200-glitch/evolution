using System;

namespace Evolution.Core
{
    internal sealed class Vitality
    {
        public float hp, max, armour, poison, bleed, stun, leg, claw, immunity;
        float legDamage, clawDamage;
        public bool Alive=>hp>0;
        public Vitality(float health)
        {
            hp=max=health;
        }
        public bool Hit(float amount,bool lower,bool toxic,bool cut,float shock)
        {
            if(!Alive || immunity>0) return false;
            float injury=Math.Max(1,amount-armour);
            hp=Math.Max(0,hp-injury);
            if(toxic) poison=4;
            if(cut) bleed=3;
            stun=Math.Max(stun,shock);
            if(lower)
            {
                legDamage+=injury;
                if(legDamage>=max*.27f){leg=7; legDamage=0;}
            }
            else
            {
                clawDamage+=injury;
                if(clawDamage>=max*.27f){claw=6; clawDamage=0;}
            }
            return true;
        }
        public void Tick(float dt,float regen)
        {
            if(!Alive) return;
            float loss=2*Math.Min(dt,poison)+3*Math.Min(dt,bleed);
            hp=Math.Max(0,Math.Min(max,hp+regen*dt-loss));
            immunity=Math.Max(0,immunity-dt);
            leg=Math.Max(0,leg-dt);
            claw=Math.Max(0,claw-dt);
            poison=Math.Max(0,poison-dt);
            bleed=Math.Max(0,bleed-dt);
            stun=Math.Max(0,stun-dt);
        }
    }

    internal sealed class Lineage
    {
        public readonly int[] stock=new int[6], rank=new int[6];
        public int rare;
        public bool unique;
        public int legacyRegen;
        public bool Mutate(int i)
        {
            if(i==6)
            {
                if(unique || rare<2) return false;
                rare-=2;
                unique=true;
                return true;
            }
            if(i<0 || i>=6 || stock[i]<1 || rank[i]>=5) return false;
            stock[i]--;
            rank[i]++;
            return true;
        }
    }
}
