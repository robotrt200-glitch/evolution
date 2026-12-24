using UnityEngine;
using Evolution.Creatures;

namespace Evolution.Core
{
    public sealed class PrototypeWorld : MonoBehaviour
    {
        internal static readonly Color PlayerColor = new Color(0.13f, 0.94f, 0.88f);
        private CreatureController player;
        private Texture2D soil;

        private static Material Paint(GameObject obj, Color color)
        {
            var mat = obj.GetComponent<Renderer>().material;
            mat.color = color;
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.04f);
            return mat;
        }

        private void CreateSoil(GameObject ground)
        {
            const int size = 512;
            soil = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; ++i)
            {
                float u = (i % size) / 32f, v = (i / size) / 32f;
                float n = Mathf.PerlinNoise(u, v) * 0.55f
                        + Mathf.PerlinNoise(u * 5, v * 5) * 0.3f
                        + Mathf.PerlinNoise(u * 17, v * 17) * 0.15f;
                pixels[i] = Color.Lerp(new Color(0.055f, 0.09f, 0.14f),
                    new Color(0.25f, 0.44f, 0.33f), Mathf.InverseLerp(0.27f, 0.73f, n));
            }
            soil.SetPixels32(pixels);
            soil.Apply(true, true);
            Paint(ground, Color.white).mainTexture = soil;
        }

        private void OnDestroy()
        {
            if (soil) Destroy(soil);
        }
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
            CreateSoil(ground);
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Paint(body, PlayerColor);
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
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.06f, 0.09f);
            cam.allowHDR = false;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.40f, 0.46f);
            RenderSettings.reflectionIntensity = 0;
            cam.orthographic = true;
            cam.orthographicSize = 9;
            cam.gameObject.AddComponent<CameraFollow>().target = body.transform;
            if (FindFirstObjectByType<Light>() == null)
            {
                var light = new GameObject("Sun").AddComponent<Light>();
                light.intensity = 0.82f;
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(50, -30, 0);
            }
            for (int i = 0; i < 12; i++)
            {
                var rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Paint(rock, new Color(0.53f, 0.42f, 0.50f));
                float angle = i * Mathf.PI * 2 / 12;
                rock.transform.position = new Vector3(Mathf.Cos(angle)*12, 0.75f, Mathf.Sin(angle)*12);
                rock.transform.localScale = new Vector3(2, 1.5f, 2);
            }
        }
        private void Update()
        {
            Vector2 move = Vector2.zero;
            if (Input.touchCount == 0) finger = -1;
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
            if (!player || !player.enabled) return;
            float radius = Screen.height * 0.12f;
            Vector2 center = finger < 0
                ? new Vector2(Screen.safeArea.xMin + radius*1.5f, Screen.safeArea.yMin + radius*1.5f)
                : origin;
            Vector2 knob = center;
            if (finger >= 0) knob += Vector2.ClampMagnitude(current-origin, radius);
            GUI.Box(new Rect(center.x-radius, Screen.height-center.y-radius, radius*2, radius*2), "");
            float k = radius * 0.34f;
            GUI.Box(new Rect(knob.x-k, Screen.height-knob.y-k, 2*k, 2*k), "");
        }
    }
}
