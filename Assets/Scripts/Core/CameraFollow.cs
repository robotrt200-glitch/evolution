using UnityEngine;
namespace Evolution.Core
{
    public sealed class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0, 10, -8);
        private void LateUpdate()
        {
            if (!target) return;
            transform.position = target.position + offset;
            transform.LookAt(target.position);
        }
    }
}
