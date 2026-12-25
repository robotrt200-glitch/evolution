using System;

namespace Evolution.Core
{
    // One exclusive allele per organ. New tiers require the matching hunting gene.
    internal static class Adaptation
    {
        public static readonly bool Beast=false;
        public static readonly int Choices=Beast?21:16;
        public static readonly string[] Parts=Beast
            ?new[]{"Череп","Челюсть","Хребет","Передние лапы","Задние лапы","Хвост","Шкура","Сердце","Крылья","Лёгкие"}
            :new[]{"Усики","Жвалы","Грудь","Когти","Лапки","Жало","Хитин","Железы","Крылья","Дыхальца"};
        public static readonly string[] Traits={"Режущий","Кремниевый","Желчный","Кровяной","Нейронный","Роевой",
            "Сухожильный","Костяной","Споровый","Вампирический","Чувствительный","Стремительный",
            "Разящий","Алмазный","Кислотный","Симбиотический","Волевой","Грозовой","Первобытный","Титановый","Реликтовый"};
        public static readonly string[] Effects={"удар","защита","плевок","лечение","контроль","скорость"};
        public static readonly string[] Local={"обзор","укус","здоровье","темп ударов","бег","дальность","броня","регенерация","полёт","восстановление"};
        public static int Cost(int option)=>1+(option-1)/6;
        public static int Donor(int option)=>(option-1)%6;
        public static string Block(int slot,int option,int[] parts,Lineage genes,int trophies)
        {
            if(slot<0||slot>=10||option<1||option>Choices) return "Недоступно";
            if(parts[slot]==option) return "Уже выбрано";
            if(option>18&&trophies==0) return "Победите древнего";
            int donor=Donor(option);
            if(genes.rank[donor]<Cost(option)-1) return "Нужен уровень "+(Cost(option)-1);
            if(slot==8 && parts[6]!=0 && Donor(parts[6])==1) return "Мешает тяжёлая броня";
            if(slot==6 && donor==1 && parts[8]!=0) return "Сначала уберите крылья";
            if(genes.stock[donor]<Cost(option)) return "Мало генов";
            return null;
        }
        public static bool Install(int slot,int option,int[] parts,Lineage genes,int trophies)
        {
            if(Block(slot,option,parts,genes,trophies)!=null) return false;
            genes.stock[Donor(option)]-=Cost(option);
            parts[slot]=option;
            return true;
        }
        public static int Bonus(int[] parts,int donor)
        {
            int sum=0;
            foreach(int n in parts) if(n>0&&Donor(n)==donor) sum+=Cost(n);
            return sum;
        }
        public static int Stage(int food)=>food>=75?4:food>=40?3:food>=18?2:food>=6?1:0;
        public static int Limit(int tier)=>Math.Min(10,3+tier*2);
        public static int Successor(int kind,int aliveMask,int count)
        {
            for(int i=0;i<count;i++)
            {
                int next=(kind+i)%count;
                if((aliveMask&(1<<next))!=0) return next;
            }
            return 0;
        }
    }
}
