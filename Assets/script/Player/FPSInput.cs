using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FPS
{
    /// <summary>
    /// Единая точка ввода игрока на новом Input System.
    /// По умолчанию использует ассет InputSystem_Actions.inputactions из папки Assets.
    /// Если ассет не назначен в инспекторе, минимальный набор биндингов создаётся в коде,
    /// чтобы не приходилось править существующие ассеты проекта.
    /// </summary>
    [DisallowMultipleComponent]
    public class FPSInput : MonoBehaviour
    {
        [Header("Input System")]
        [Tooltip("Ссылка на Assets/InputSystem_Actions.inputactions. Можно оставить пустым — тогда биндинги создадутся в коде.")]
        [SerializeField] private InputActionAsset inputActionAsset;

        private InputActionMap playerMap;
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction sprintAction;
        private InputAction jumpAction;
        private InputAction fireAction;
        private InputAction aimAction;
        private InputAction reloadAction;

        // Действия, созданные в коде, если в назначенном ассете их не нашлось
        private readonly List<InputAction> fallbackActions = new List<InputAction>();

        // Созданный в коде ассет, чтобы корректно очистить его при удалении компонента
        private InputActionAsset runtimeAsset;

        /// <summary>Ввод движения в плоскости XZ (WASD, стрелки, левый стик).</summary>
        public Vector2 Move => ReadVector2(moveAction);

        /// <summary>Смещение указателя мыши за кадр (в пикселях).</summary>
        public Vector2 Look => ReadVector2(lookAction);

        /// <summary>Удерживается ли кнопка бега (Shift).</summary>
        public bool Sprint => IsPressed(sprintAction);

        /// <summary>Нажата ли кнопка прыжка в этом кадре (Space).</summary>
        public bool JumpPressed => WasPressed(jumpAction);

        // Заготовки ввода для ШАГА 2 (стрельба, прицеливание, перезарядка)
        /// <summary>Нажата ли кнопка огня в этом кадре (ЛКМ).</summary>
        public bool FirePressed => WasPressed(fireAction);

        /// <summary>Удерживается ли кнопка огня (ЛКМ, для автоматического оружия).</summary>
        public bool FireHeld => IsPressed(fireAction);

        /// <summary>Удерживается ли кнопка прицеливания (ПКМ).</summary>
        public bool AimHeld => IsPressed(aimAction);

        /// <summary>Нажата ли кнопка перезарядки в этом кадре (R).</summary>
        public bool ReloadPressed => WasPressed(reloadAction);

        private void Awake()
        {
            InputActionAsset asset = inputActionAsset;
            if (asset == null)
            {
                runtimeAsset = CreateDefaultAsset();
                asset = runtimeAsset;
            }

            playerMap = asset.FindActionMap("Player");
            if (playerMap == null)
            {
                Debug.LogError($"[FPSInput] В ассете '{asset.name}' отсутствует карта действий 'Player'.", this);
                return;
            }

            // Движение: в стандартном ассете уже есть WASD-композит
            moveAction = playerMap.FindAction("Move");
            if (moveAction == null)
            {
                moveAction = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
                moveAction.AddCompositeBinding("Dpad")
                    .With("Up", "<Keyboard>/w")
                    .With("Down", "<Keyboard>/s")
                    .With("Left", "<Keyboard>/a")
                    .With("Right", "<Keyboard>/d");
                fallbackActions.Add(moveAction);
            }

            lookAction = Resolve(new[] { "Look" }, InputActionType.Value, "<Pointer>/delta", "Vector2");
            sprintAction = Resolve(new[] { "Sprint" }, InputActionType.Button, "<Keyboard>/leftShift", null);
            jumpAction = Resolve(new[] { "Jump" }, InputActionType.Button, "<Keyboard>/space", null);

            // В InputSystem_Actions действие стрельбы называется Attack
            fireAction = Resolve(new[] { "Fire", "Attack" }, InputActionType.Button, "<Mouse>/leftButton", null);
            aimAction = Resolve(new[] { "Aim" }, InputActionType.Button, "<Mouse>/rightButton", null);
            reloadAction = Resolve(new[] { "Reload" }, InputActionType.Button, "<Keyboard>/r", null);
        }

        private void OnEnable()
        {
            playerMap?.Enable();
            for (int i = 0; i < fallbackActions.Count; i++)
            {
                fallbackActions[i].Enable();
            }
        }

        private void OnDisable()
        {
            for (int i = 0; i < fallbackActions.Count; i++)
            {
                fallbackActions[i].Disable();
            }
            playerMap?.Disable();
        }

        private void OnDestroy()
        {
            if (runtimeAsset != null)
            {
                Destroy(runtimeAsset);
                runtimeAsset = null;
            }
        }

        /// <summary>
        /// Ищет действие в карте Player по одному из имён.
        /// Если не найдено — создаёт резервное действие с указанным биндингом (ассет на диске не меняется).
        /// </summary>
        private InputAction Resolve(string[] names, InputActionType type, string fallbackBinding, string expectedControlType)
        {
            for (int i = 0; i < names.Length; i++)
            {
                InputAction existing = playerMap.FindAction(names[i]);
                if (existing != null)
                {
                    return existing;
                }
            }

            InputAction action = new InputAction(
                names[0],
                type,
                fallbackBinding,
                expectedControlType: expectedControlType);

            fallbackActions.Add(action);
            return action;
        }

        /// <summary>Создаёт минимальный InputActionAsset в памяти, если файл ассета не назначен.</summary>
        private static InputActionAsset CreateDefaultAsset()
        {
            InputActionAsset asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "FPSInput (runtime)";
            InputActionMap map = asset.AddActionMap("Player");

            InputAction move = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("Dpad")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            map.AddAction("Look", InputActionType.Value, "<Pointer>/delta", expectedControlLayout: "Vector2");
            map.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            map.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            map.AddAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
            map.AddAction("Aim", InputActionType.Button, "<Mouse>/rightButton");
            map.AddAction("Reload", InputActionType.Button, "<Keyboard>/r");
            return asset;
        }

        private static Vector2 ReadVector2(InputAction action)
        {
            return action != null && action.enabled ? action.ReadValue<Vector2>() : Vector2.zero;
        }

        private static bool IsPressed(InputAction action)
        {
            return action != null && action.enabled && action.IsPressed();
        }

        private static bool WasPressed(InputAction action)
        {
            return action != null && action.enabled && action.WasPressedThisFrame();
        }
    }
}
