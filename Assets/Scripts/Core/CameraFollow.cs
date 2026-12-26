using UnityEngine;
namespace Evolution.Core
{
    public sealed class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float zoom=7;
        Camera lens;
        Vector3 focus;
        bool ready;
        static readonly Vector3 Offset=new Vector3(0,18,-12);
        void Awake(){lens=GetComponent<Camera>();}
        void LateUpdate()
        {
            if(!target) return;
            Vector3 p=target.position+Vector3.up*.45f;
            float amount=!ready||(p-focus).sqrMagnitude>36?1:1-Mathf.Exp(-14*Time.deltaTime);
            focus=Vector3.Lerp(focus,p,amount);
            float limit=19f/Mathf.Max(.1f,lens.aspect);
            lens.orthographicSize=Mathf.Min(limit,Mathf.Lerp(lens.orthographicSize,zoom,amount));
            transform.position=focus+Offset;
            transform.rotation=Quaternion.LookRotation(-Offset);
            ready=true;
        }
    }
}
