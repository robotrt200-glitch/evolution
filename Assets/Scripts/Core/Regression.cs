#if UNITY_EDITOR
using System;
using UnityEngine;
using static Evolution.Core.Adaptation;

namespace Evolution.Core
{
    public sealed partial class SurvivalLoop
    {
        [UnityEditor.MenuItem("Evolution/Проверить геном и сохранения")]
        static void ValidateRelease()
        {
            void Require(bool ok,string part)
            {
                if(!ok) throw new InvalidOperationException(part);
            }
            for(int i=0;i<10;i++)
                for(int j=1;j<=Choices;j++)
                {
                    var current=new int[10];
                    var genes=new Lineage();
                    int d=Donor(j);
                    Require(!Install(i,j,current,genes,0),"Бесплатная мутация");
                    genes.stock[d]=4;
                    genes.rank[d]=5;
                    if(j>18) Require(!Install(i,j,current,genes,0),"Реликт без трофея");
                    Require(Install(i,j,current,genes,1),"Мутация "+i+"/"+j);
                    Require(genes.stock[d]==4-Cost(j)&&current[i]==j,"Цена");
                    Require(!Install(i,j,current,genes,1),"Повторная установка");
                }
            int[] slots=new int[10];
            var source=new Lineage();
            source.stock[0]=source.stock[1]=5;
            Require(Install(6,2,slots,source,0)&&!Install(8,1,slots,source,0),"Броня и крылья");
            var snapshot=new Record{parts=slots,stock=source.stock,level=source.rank,tier=2,food=17};
            snapshot.wildlife.Add(new Resident{family=5,region=2,hp=17,friend=true});
            var copy=JsonUtility.FromJson<Record>(JsonUtility.ToJson(snapshot));
            Require(copy.parts[6]==2&&copy.stock[1]==4&&copy.wildlife[0].friend&&copy.food==17,"Данные мира");
            Debug.Log("Evolution • проверка пройдена");
        }
    }
}
#endif
