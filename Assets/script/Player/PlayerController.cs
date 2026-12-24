using UnityEngine;

namespace FPS
{
    /// <summary>
    /// Контроллер игрока от третьего лица на CharacterController:
    /// движение WASD относительно камеры, бег Shift, прыжок Space и гравитация.
    /// Тело игрока поворачивается по направлению движения, а при прицеле/огне — по взгляду камеры.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public class PlayerController : MonoBehaviour
    {
        [Header("Ссылки")]
        [Tooltip("Компонент ввода на этом же объекте. Если пусто — ищется на предках.")]
        [SerializeField] private FPSInput input;

        [Tooltip("Орбитальная камера: задаёт направление движения и поворот тела при прицеле.")]
        [SerializeField] private MouseLook cameraLook;

        [Header("Движение")]
        [Tooltip("Скорость ходьбы, м/с.")]
        [SerializeField] private float walkSpeed = 4f;

        [Tooltip("Скорость бега при удержании Shift, м/с.")]
        [SerializeField] private float sprintSpeed = 6.5f;

        [Tooltip("Скорость сглаживания разгона и торможения.")]
        [SerializeField] private float movementSmoothing = 12f;

        [Tooltip("Скорость поворота тела, градусов/сек.")]
        [SerializeField] private float turnSpeed = 360f;

        [Header("Прыжок и гравитация")]
        [Tooltip("Высота прыжка, м.")]
        [SerializeField] private float jumpHeight = 1.2f;

        [Tooltip("Ускорение свободного падения, м/с² (отрицательное значение).")]
        [SerializeField] private float gravity = -20f;

        private CharacterController controller;
        private Vector2 horizontalVelocity;
        private float verticalVelocity;
        private bool grounded;

        /// <summary>Касается ли игрок земли в текущем кадре.</summary>
        public bool IsGrounded => grounded;

        /// <summary>Бежит ли игрок сейчас.</summary>
        public bool IsSprinting => input != null && input.Sprint;

        /// <summary>Сбрасывает накопленную скорость (используется при респауне).</summary>
        public void ResetMovement()
        {
            horizontalVelocity = Vector2.zero;
            verticalVelocity = 0f;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (input == null)
            {
                input = GetComponentInParent<FPSInput>();
            }

            if (cameraLook == null)
            {
                cameraLook = GetComponentInParent<MouseLook>();
            }

            if (input == null)
            {
                Debug.LogError("[PlayerController] Не найден компонент FPSInput.", this);
            }
        }

        private void Update()
        {
            if (input == null)
            {
                return;
            }

            // CharacterController сам определяет касание земли по коллизиям
            grounded = controller.isGrounded;

            // Небольшая постоянная скорости вниз примагничивает игрока к полу,
            // чтобы флаг isGrounded не «мигал» на неровностях и лестницах
            if (grounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            // Направление движения задаётся орбитой камеры, спроецированной на плоскость XZ
            Vector3 cameraForward = GetCameraForwardFlat();
            Vector3 cameraRight = Vector3.Cross(Vector3.up, cameraForward).normalized;
            Vector2 moveInput = input.Move;
            Vector3 moveDirection = cameraForward * moveInput.y + cameraRight * moveInput.x;
            if (moveDirection.sqrMagnitude > 1f)
            {
                moveDirection.Normalize();
            }

            // При прицеле или стрельбе игрок разворачивается по взгляду камеры,
            // иначе — по направлению движения
            if (input.AimHeld || input.FireHeld)
            {
                RotateBodyTowards(cameraForward);
            }
            else if (moveDirection.sqrMagnitude > 0.0001f)
            {
                RotateBodyTowards(moveDirection);
            }

            float speed = input.Sprint ? sprintSpeed : walkSpeed;
            Vector2 targetVelocity = new Vector2(moveDirection.x, moveDirection.z) * speed;
            horizontalVelocity = Vector2.Lerp(
                horizontalVelocity,
                targetVelocity,
                Mathf.Clamp01(movementSmoothing * Time.deltaTime));

            // Прыжок возможен только на земле: v = sqrt(2 * g * h)
            if (grounded && input.JumpPressed)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            verticalVelocity += gravity * Time.deltaTime;

            Vector3 totalMove = new Vector3(horizontalVelocity.x, verticalVelocity, horizontalVelocity.y);
            controller.Move(totalMove * Time.deltaTime);
        }

        /// <summary>Возвращает горизонтальную проекцию взгляда камеры.</summary>
        private Vector3 GetCameraForwardFlat()
        {
            Vector3 forward = cameraLook != null ? cameraLook.CameraForward : transform.forward;
            forward.y = 0f;
            return forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
        }

        /// <summary>Плавно разворачивает тело игрока в сторону заданного направления.</summary>
        private void RotateBodyTowards(Vector3 direction)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                turnSpeed * Time.deltaTime);
        }
    }
}
