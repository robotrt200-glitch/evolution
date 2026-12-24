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
        private readonly string[] names = {"Когти", "Панцирь", "Регенерация"};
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
            body.GetComponent<Renderer>().material.color=new[]{new Color(1f,0.27f,0.17f),new Color(0.85f,0.55f,1f),new Color(0.74f,0.97f,0.18f)}[type];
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
            player.GetComponent<Renderer>().material.color=cocoon ? Color.yellow : PrototypeWorld.PlayerColor;
        }
        private GUIStyle label;
        private GUIStyle button;

        private static void Fill(Rect area, Color tint)
        {
            var previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private bool ActionButton(Rect area, string title, Color tint)
        {
            Fill(area, tint);
            return GUI.Button(area, title, button);
        }

        private void OnGUI()
        {
            if (!player) return;
            Rect safe = Screen.safeArea;
            float s = Mathf.Min(safe.height / 720f, safe.width / 1024f);
            if (s <= 0) return;
            float left = safe.xMin, top = Screen.height - safe.yMax;
            Rect Box(float x, float y, float width, float height) =>
                new Rect(left + x*s, top + y*s, width*s, height*s);
            float w = safe.width/s, h = safe.height/s;
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
                label.normal.textColor = Color.white;
                button = new GUIStyle(label) { fontStyle = FontStyle.Bold };
                button.active.textColor = Color.yellow;
            }
            Color panel = new Color(0.025f, 0.055f, 0.09f, 0.96f);
            Color teal = new Color(0.04f, 0.34f, 0.34f);
            Fill(Box(18,18,302,100), panel);
            label.fontSize = Mathf.RoundToInt(19*s);
            GUI.Label(Box(25,21,288,30), "EVOLUTION   " + Application.version + " Alpha", label);
            label.fontSize = button.fontSize = Mathf.RoundToInt(26*s);
            GUI.Label(Box(25,51,288,36), "Здоровье  " + Mathf.CeilToInt(hp) + " / " + maxHp, label);
            Fill(Box(36,94,266,10), Color.gray);
            Fill(Box(36,94,266*Mathf.Clamp01(hp/maxHp),10), PrototypeWorld.PlayerColor);
            if (hp <= 0)
            {
                if (ActionButton(Box(w/2-160,h/2-44,320,88), "Возродиться", teal))
                {
                    if (cocoon) ToggleCocoon();
                    player.position = Vector3.up;
                    hp = maxHp;
                }
                return;
            }
            if (!cocoon && ActionButton(Box(w-210,h-138,184,112), "Атака", new Color(0.59f,0.18f,0.11f)))
                Attack();
            if (ActionButton(Box(w-210,h-252,184,98), cocoon ? "Выйти" : "Кокон", teal))
                ToggleCocoon();
            if (!cocoon) return;
            float x = w/2 - 270, y = h/2 - 178;
            Fill(Box(x,y,540,356), panel);
            GUI.Label(Box(x,y+6,540,62), "Эволюция", label);
            button.fontSize = Mathf.RoundToInt(23*s);
            for (int i=0; i<3; i++)
            {
                string title = names[i] + "   ·   Ур. " + levels[i] + "   ·   Генов " + genes[i];
                if (ActionButton(Box(x+20,y+72+i*90,500,78), title, genes[i]>0 ? teal : new Color(0.20f,0.23f,0.27f)) && genes[i]>0)
                {
                    genes[i]--;
                    levels[i]++;
                    ApplyStats();
                    hp=maxHp;
                    Save();
                    ToggleCocoon();
                    break;
                }
            }
        }
    }
}
