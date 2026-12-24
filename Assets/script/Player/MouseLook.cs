using UnityEngine;

namespace FPS
{
    /// <summary>
    /// Орбитальная камера от третьего лица (over-the-shoulder).
    /// Мышь задаёт yaw/pitch орбиты вокруг игрока; камера смещена за правое плечо.
    /// Позиция и поворот камеры рассчитываются в мире и не зависят от поворота тела игрока,
    /// поэтому тело может поворачиваться по движению, а камера — оставаться на своём курсе.
    /// </summary>
    [DisallowMultipleComponent]
    public class MouseLook : MonoBehaviour
    {
        [Header("Ссылки")]
        [Tooltip("Камера от третьего лица. Если пусто — ищется среди дочерних объектов.")]
        [SerializeField] private Transform cameraTransform;

        [Tooltip("Компонент ввода. Если пусто — ищется на этом объекте или предках.")]
        [SerializeField] private FPSInput input;

        [Tooltip("Скрипт столкновений камеры. Если пусто — ищется на камере.")]
        [SerializeField] private CameraCollision cameraCollision;

        [Header("Положение камеры")]
        [Tooltip("Высота точки вращения (плечо/голова) над основанием игрока, м.")]
        [SerializeField] private float pivotHeight = 1.6f;

        [Tooltip("Дистанция камеры от игрока, м.")]
        [SerializeField] private float cameraDistance = 3.5f;

        [Tooltip("Смещение камеры вправо от центра (за плечо), м.")]
        [SerializeField] private float shoulderOffset = 0.5f;

        [Tooltip("Минимальная дистанция камеры при приближении к стене, м.")]
        [SerializeField] private float minDistance = 0.7f;

        [Header("Настройки мыши")]
        [Tooltip("Чувствительность: градусов поворота на 1 пиксель смещения мыши.")]
        [SerializeField] private float mouseSensitivity = 0.15f;

        [Tooltip("Максимальный угол взгляда вверх, градусы (отрицательный pitch).")]
        [SerializeField] private float minPitch = -30f;

        [Tooltip("Максимальный угол взгляда вниз, градусы (положительный pitch).")]
        [SerializeField] private float maxPitch = 50f;

        [Tooltip("Инвертировать движение мыши по вертикали.")]
        [SerializeField] private bool invertY;

        [Tooltip("Блокировать и скрывать курсор при запуске.")]
        [SerializeField] private bool lockCursorOnStart = true;

        [Tooltip("Радиус сферы для проверки столкновений камеры, м.")]
        [SerializeField] private float collisionRadius = 0.25f;

        [Header("Прицеливание (ПКМ)")]
        [Tooltip("Дистанция камеры при прицеливании, м.")]
        [SerializeField] private float aimCameraDistance = 2.2f;

        [Tooltip("Смещение к плечу при прицеливании, м.")]
        [SerializeField] private float aimShoulderOffset = 0.35f;

        [Tooltip("Обычный FOV камеры, градусы.")]
        [SerializeField] private float normalFov = 60f;

        [Tooltip("FOV камеры в прицеле, градусы.")]
        [SerializeField] private float aimFov = 42f;

        [Tooltip("Скорость перехода между обычным видом и прицелом.")]
        [SerializeField] private float aimBlendSpeed = 10f;

        private float yaw;
        private float pitch = 10f;
        private bool isAiming;
        private float aimBlend;
        private Camera targetCamera;

        /// <summary>Текущая камера (используется WeaponSystem для стрельбы из центра экрана).</summary>
        public Transform CameraTransform => cameraTransform;

        /// <summary>Направление взгляда камеры в мире (для Raycast из центра экрана).</summary>
        public Vector3 CameraForward => cameraTransform != null ? cameraTransform.forward : transform.forward;

        /// <summary>Точка, вокруг которой вращается орбита камеры (плечо игрока).</summary>
        public Vector3 Pivot => transform.position + Vector3.up * pivotHeight;

        /// <summary>Находится ли камера в состоянии прицеливания.</summary>
        public bool IsAiming => isAiming;

        /// <summary>Задаёт состояние прицеливания: сужает FOV и приближает камеру к плечу.</summary>
        public void SetAiming(bool aiming)
        {
            isAiming = aiming;
        }

        private void Awake()
        {
            if (cameraTransform == null)
            {
                Camera camera = GetComponentInChildren<Camera>();
                cameraTransform = camera != null ? camera.transform : null;
            }

            if (cameraTransform != null)
            {
                targetCamera = cameraTransform.GetComponent<Camera>();
            }

            if (input == null)
            {
                input = GetComponentInParent<FPSInput>();
            }

            if (cameraCollision == null && cameraTransform != null)
            {
                cameraCollision = cameraTransform.GetComponent<CameraCollision>();
            }

            // Стартовый курс орбиты берём из поворота игрока, камера чуть сверху смотрит вперёд
            yaw = transform.eulerAngles.y;
            pitch = 10f;

            if (cameraTransform == null)
            {
                Debug.LogError("[MouseLook] Не найдена камера. Назначьте Camera Transform в инспекторе.", this);
            }

            if (input == null)
            {
                Debug.LogError("[MouseLook] Не найден компонент FPSInput.", this);
            }
        }

        private void Start()
        {
            if (lockCursorOnStart)
            {
                LockCursor();
            }
        }

        private void Update()
        {
            if (input == null || cameraTransform == null)
            {
                return;
            }

            // Когда курсор разблокирован (например, открыто меню), орбиту не крутим
            if (lockCursorOnStart && Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            Vector2 delta = input.Look;
            yaw += delta.x * mouseSensitivity;
            // В Unity положительный поворот по X — взгляд вниз, поэтому motion вверх уменьшает pitch
            pitch += (invertY ? 1f : -1f) * delta.y * mouseSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            // Плавный переход между обычным видом и прицелом
            aimBlend = Mathf.MoveTowards(aimBlend, isAiming ? 1f : 0f, aimBlendSpeed * Time.deltaTime);
            float currentDistance = Mathf.Lerp(cameraDistance, aimCameraDistance, aimBlend);
            float currentShoulder = Mathf.Lerp(shoulderOffset, aimShoulderOffset, aimBlend);
            if (targetCamera != null)
            {
                targetCamera.fieldOfView = Mathf.Lerp(normalFov, aimFov, aimBlend);
            }

            Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = Pivot;

            // Плечо поворачивается только вокруг Y, чтобы камера всегда была справа от игрока;
            // задний ход задаётся полной орбитой с учётом наклона
            Vector3 shoulder = Quaternion.Euler(0f, yaw, 0f) * new Vector3(currentShoulder, 0f, 0f);
            Vector3 back = orbit * new Vector3(0f, 0f, -currentDistance);
            Vector3 desiredPosition = pivot + shoulder + back;

            if (cameraCollision != null)
            {
                desiredPosition = cameraCollision.Resolve(pivot, desiredPosition, collisionRadius, minDistance);
            }
            else
            {
                // Без скрипта столкновений страхуем камеру от слишком близкого подхода к игроку
                Vector3 direction = desiredPosition - pivot;
                if (direction.sqrMagnitude > 0.0001f)
                {
                    Vector3 dir = direction.normalized;
                    desiredPosition = pivot + dir * Mathf.Max(minDistance, direction.magnitude);
                }
            }

            cameraTransform.position = desiredPosition;
            cameraTransform.rotation = orbit;
        }

        /// <summary>Захватывает и скрывает курсор для управления камерой.</summary>
        public void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
