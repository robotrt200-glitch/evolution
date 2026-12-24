using UnityEngine;
using System.Collections.Generic;
using Evolution.Creatures;

namespace Evolution.Core
{
    public sealed class SurvivalLoop : MonoBehaviour
    {
        private class Enemy
        {
            public GameObject body;
            public float hp, damage, speed, nextAttack;
            public int gene;
        }
        private readonly List<Enemy> enemies = new List<Enemy>();
        private Transform player;
        private float hp = 100, maxHp = 100, damage = 20, nextAttack, nextSpawn;
        private int[] genes = new int[3];
        private int[] levels = new int[3];
        private readonly string[] names = {"Claws", "Carapace", "Regeneration"};
        private bool cocoon;
        private float regenTimer;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            new GameObject("Survival Loop").AddComponent<SurvivalLoop>();
        }
        private void Update()
        {
            if (!player)
            {
                var controller = FindFirstObjectByType<CreatureController>();
                if (!controller) return;
                player = controller.transform;
                for (int i=0;i<3;i++) { genes[i]=PlayerPrefs.GetInt("gene"+i); levels[i]=PlayerPrefs.GetInt("level"+i); }
                ApplyStats(); hp=maxHp;
                for (int i=0;i<9;i++) Spawn();
            }
            if (hp<=0) return;
            if (Time.time>=nextSpawn && enemies.Count<12) { Spawn(); nextSpawn=Time.time+5; }
            foreach (var e in enemies)
            {
                Vector3 delta=player.position-e.body.transform.position; delta.y=0;
                float distance=delta.magnitude;
                if(distance<18 && distance>1.8f)
                    e.body.GetComponent<CharacterController>().Move(delta.normalized*e.speed*Time.deltaTime);
                if(distance<=2.1f && Time.time>=e.nextAttack)
                { hp=Mathf.Max(0,hp-e.damage*(cocoon?0.7f:1)); e.nextAttack=Time.time+1.5f; }
            }
            if(Time.time>=regenTimer)
            { hp=Mathf.Min(maxHp,hp+levels[2]*2); regenTimer=Time.time+1; }
        }
        private void Spawn()
        {
            int type=Random.Range(0,3);
            var body=GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Vector2 pos=Random.insideUnitCircle.normalized*Random.Range(18f,35f);
            body.transform.position=new Vector3(pos.x,1,pos.y);
            Destroy(body.GetComponent<CapsuleCollider>());
            body.AddComponent<CharacterController>();
            body.name=names[type]+" creature";
            body.GetComponent<Renderer>().material.color=new[]{Color.red,Color.gray,Color.green}[type];
            enemies.Add(new Enemy{body=body,hp=35+type*15,damage=5+type*2,speed=2+type*0.4f,gene=type});
        }
        private void Attack()
        {
            if(cocoon || Time.time<nextAttack) return;
            nextAttack=Time.time+0.6f;
            Enemy nearest=null; float range=3f;
            foreach(var e in enemies)
            {
                float d=Vector3.Distance(player.position,e.body.transform.position);
                if(d<range){range=d;nearest=e;}
            }
            if(nearest==null)return;
            nearest.hp-=damage;
            if(nearest.hp<=0)
            { genes[nearest.gene]++; Destroy(nearest.body); enemies.Remove(nearest); Save(); }
        }
        private void ApplyStats()
        { damage=20+levels[0]*8; maxHp=100+levels[1]*25; }
        private void Save()
        {
            for(int i=0;i<3;i++){PlayerPrefs.SetInt("gene"+i,genes[i]);PlayerPrefs.SetInt("level"+i,levels[i]);}
            PlayerPrefs.Save();
        }
        private void ToggleCocoon()
        {
            cocoon=!cocoon;
            var controller=player.GetComponent<CreatureController>();
            controller.SetMovement(Vector2.zero);
            controller.enabled=!cocoon;
            player.GetComponent<Renderer>().material.color=cocoon?Color.yellow:Color.white;
        }
        private void OnGUI()
        {
            if(!player)return;
            float w=Screen.width,h=Screen.height,b=Mathf.Max(70,h*0.13f);
            GUI.Label(new Rect(16,45,300,30),"HP: "+Mathf.CeilToInt(hp)+" / "+maxHp);
            if(hp<=0)
            {
                if(GUI.Button(new Rect(w/2-90,h/2-30,180,60),"Respawn"))
                { if(cocoon)ToggleCocoon(); player.position=Vector3.up; hp=maxHp; }
                return;
            }
            if(!cocoon && GUI.Button(new Rect(w-b-20,h-b-20,b,b),"Attack"))Attack();
            if(GUI.Button(new Rect(w-b-20,h-2*b-30,b,b),cocoon?"Exit":"Cocoon"))ToggleCocoon();
            if(cocoon)
            {
                GUI.Box(new Rect(w/2-130,50,260,220),"Evolution");
                for(int i=0;i<3;i++)
                {
                    if(GUI.Button(new Rect(w/2-120,85+i*55,240,48),names[i]+" Lv."+levels[i]+" | Genes: "+genes[i]) && genes[i]>0)
                    {genes[i]--;levels[i]++;ApplyStats();hp=maxHp;Save();ToggleCocoon();break;}
                }
            }
        }
    }
}
