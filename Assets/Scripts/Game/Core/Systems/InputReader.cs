using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Core.Systems
{
    public class InputReader : MonoBehaviour
    {
        public static InputReader Instance { get; private set; }

        public Vector3 MoveInput { get; private set; }
        public Vector2 LookInput { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsAiming { get; private set; }

        // 🧩 Nuevo: toggle de lock-on
        public bool LockOnPressed { get; private set; }

        private Becado inputActions;
        private bool lockOnPressedBuffer; // buffer interno para detectar "performed"

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            inputActions = new Becado();
            inputActions.Player.Enable();

            // 🔘 Subscribirse al LockOn (si existe en el InputActions)
            if (inputActions.Player.LockOn != null)
            {
                inputActions.Player.LockOn.performed += OnLockOnPerformed;
            }
        }

        private void OnDestroy()
        {
            if (inputActions?.Player != null)
                inputActions.Player.LockOn.performed -= OnLockOnPerformed;
        }

        private void OnLockOnPerformed(InputAction.CallbackContext ctx)
        {
            lockOnPressedBuffer = true;
        }

        private void Update()
        {
            // Movimiento y cámara
            Vector2 move = inputActions.Player.Move.ReadValue<Vector2>();
            MoveInput = new Vector3(move.x, 0, move.y);
            LookInput = inputActions.Player.Look.ReadValue<Vector2>();

            // Estados
            IsRunning = inputActions.Player.Run.IsPressed();
            IsAiming = inputActions.Player.Aim.IsPressed();

            // Detectar LockOn como evento puntual (no mantenido)
            if (lockOnPressedBuffer)
            {
                LockOnPressed = true;
                lockOnPressedBuffer = false;
            }
            else
            {
                LockOnPressed = false;
            }
        }
    }
}