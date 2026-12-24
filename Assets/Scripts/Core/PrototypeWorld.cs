using UnityEngine;
using Evolution.Creatures;

namespace Evolution.Core
{
    public sealed class PrototypeWorld : MonoBehaviour
    {
        private CreatureController player;
        private int finger = -1;
        private Vector2 origin, current;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindFirstObjectByType<PrototypeWorld>() == null)
                new GameObject("Prototype World").AddComponent<PrototypeWorld>();
        }
        private void Start()
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Application.targetFrameRate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = Vector3.one * 10;
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Creature";
            body.transform.position = Vector3.up;
            Destroy(body.GetComponent<CapsuleCollider>());
            body.AddComponent<CharacterController>();
            player = body.AddComponent<CreatureController>();
            var cam = Camera.main;
            if (!cam)
            {
                cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
                cam.gameObject.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 9;
            cam.gameObject.AddComponent<CameraFollow>().target = body.transform;
            if (FindFirstObjectByType<Light>() == null)
            {
                var light = new GameObject("Sun").AddComponent<Light>();
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(50, -30, 0);
            }
            for (int i = 0; i < 12; i++)
            {
                var rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
                float angle = i * Mathf.PI * 2 / 12;
                rock.transform.position = new Vector3(Mathf.Cos(angle)*12, 0.75f, Mathf.Sin(angle)*12);
                rock.transform.localScale = new Vector3(2, 1.5f, 2);
            }
        }
        private void Update()
        {
            Vector2 move = Vector2.zero;
            foreach (Touch touch in Input.touches)
            {
                if (finger == -1 && touch.phase == TouchPhase.Began && touch.position.x < Screen.width * 0.5f)
                { finger = touch.fingerId; origin = touch.position; current = origin; }
                if (touch.fingerId != finger) continue;
                current = touch.position;
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) finger = -1;
            }
            if (finger != -1) move = Vector2.ClampMagnitude((current-origin)/(Screen.height*0.12f),1);
#if UNITY_EDITOR
            if (finger == -1) move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
            if (player) player.SetMovement(move);
        }
        private void OnGUI()
        {
            GUI.Label(new Rect(16, 16, 300, 40), "EVOLUTION | " + Application.version + " Alpha");
            if (finger == -1) return;
            float radius = Screen.height * 0.12f;
            GUI.Box(new Rect(origin.x-radius, Screen.height-origin.y-radius, radius*2, radius*2), "");
            Vector2 knob = origin + Vector2.ClampMagnitude(current-origin,radius);
            GUI.Box(new Rect(knob.x-20, Screen.height-knob.y-20,40,40),"");
        }
    }
}
