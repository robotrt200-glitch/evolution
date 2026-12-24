using UnityEngine;
namespace Evolution.Creatures
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class CreatureController : MonoBehaviour
    {
        [SerializeField] private float speed = 5f;
        private CharacterController controller;
        private Vector2 movement;
        private float verticalSpeed;
        private void Awake() => controller = GetComponent<CharacterController>();
        public void SetMovement(Vector2 value) => movement = Vector2.ClampMagnitude(value, 1f);
        private void Update()
        {
            Vector3 direction = new Vector3(movement.x, 0, movement.y);
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 720f * Time.deltaTime);
            verticalSpeed = controller.isGrounded ? -2f : verticalSpeed + Physics.gravity.y * Time.deltaTime;
            controller.Move((direction * speed + Vector3.up * verticalSpeed) * Time.deltaTime);
        }
    }
}
