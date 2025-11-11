using UnityEngine;
using Game.Core.Systems;
using Game.Core.Utils;

namespace Game.Core.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class ThirdPersonController : MonoBehaviour
    {
        [Header("References")] public Transform cameraTransform;
        public Animator animator;

        [Header("Movement Settings")] public float rotationSpeed = 720f;
        public float gravity = -9.81f;
        public float cameraSmooth = 6f;
        public float mouseSensitivity = 2f;

        [Header("Movement Speeds")] public float speedRun = 5f;
        public float speedAim = 2f;
        public float speedNotAim = 1.2f;

        [Header("Camera Offsets")] public float cameraDistance = 4f;
        public float cameraHeight = 2f;
        public float aimCameraDistance = 3f;
        public float aimCameraHeight = 2f;

        [Header("Enemy Lock-On")] public float lockOnRange = 12f;
        public float aimRotationSpeed = 10f;
        public float lockSmooth = 5f;

        [Header("Camera Limits")] public float minPitch = -20f;
        public float maxPitch = 40f;
        public float minYaw = -70f;
        public float maxYaw = 70f;

        private CharacterController controller;
        private Transform currentEnemy;
        private Vector3 velocity;
        private float cameraYaw;
        private float cameraPitch = 10f;
        private float currentSpeed;

        public bool isRunning;
        public bool isMoving;
        public bool isAiming;
        private bool isLockingOn;

        [Header("Markers")] public BillboardUI enemyMarkerPrefab;
        private BillboardUI enemyMarkerInstance;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            Cursor.lockState = CursorLockMode.Locked;

            if (animator != null)
                animator.applyRootMotion = false;
        }

        private void Update()
        {
            // Detectar enemigos cercanos
            DetectEnemy();

            // Lock-on toggle
            if (InputReader.Instance.LockOnPressed)
            {
                if (currentEnemy != null)
                {
                    isLockingOn = !isLockingOn;
                    Debug.Log($"[LockOn] Cambiado a: {isLockingOn}, enemigo: {currentEnemy.name}");
                }
                else
                {
                    Debug.Log("[LockOn] No hay enemigo disponible para fijar");
                }
            }

            HandleMovement();
            HandleCamera();
            HandleMarkers();
        }

        private void HandleMarkers()
        {
            if (isAiming && currentEnemy != null)
            {
                if (enemyMarkerInstance == null)
                {
                    enemyMarkerInstance = Instantiate(enemyMarkerPrefab);
                    enemyMarkerInstance.Configure(cameraTransform);
                }

                enemyMarkerInstance.gameObject.transform.SetParent(currentEnemy);
                Vector3 headOffset = new Vector3(0, 0, 0);
                enemyMarkerInstance.transform.position = currentEnemy.position + headOffset;
                enemyMarkerInstance.gameObject.SetActive(true);
            }
            else
            {
                if (enemyMarkerInstance != null)
                {
                    enemyMarkerInstance.gameObject.SetActive(false);
                    enemyMarkerInstance.transform.SetParent(null);
                }
            }
        }

        private void HandleMovement()
        {
            Vector3 inputDir = InputReader.Instance.MoveInput;
            isMoving = inputDir.sqrMagnitude > 0.01f;

            isAiming = InputReader.Instance.IsAiming;
            isRunning = InputReader.Instance.IsRunning && !isAiming;

            Vector3 moveDir = Quaternion.Euler(0, cameraYaw, 0) * inputDir;
            bool isGrounded = controller.isGrounded;

            float targetSpeed = isRunning ? speedRun : (isAiming ? speedAim : speedNotAim);
            currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime * 10f);

            if (animator)
            {
                animator.SetBool("isMoving", isMoving);
                animator.SetBool("isRunning", isRunning);
                animator.SetBool("isAiming", isAiming);
            }

            // 🚶 movimiento normal
            if (isMoving && !isAiming && !isLockingOn)
            {
                controller.Move(moveDir * currentSpeed * Time.deltaTime);
                Quaternion targetRotation = Quaternion.LookRotation(moveDir);
                transform.rotation =
                    Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }

            // 🎯 apuntado libre (no lock-on)
            if (isAiming && !isLockingOn)
            {
                Vector3 forward = cameraTransform.forward;
                forward.y = 0;
                Quaternion targetRot = Quaternion.LookRotation(forward);
                transform.rotation = Quaternion.Lerp(transform.rotation, targetRot, Time.deltaTime * aimRotationSpeed);

                Vector3 right = transform.right;
                Vector3 move = (right * inputDir.x + forward * inputDir.z).normalized;
                controller.Move(move * currentSpeed * Time.deltaTime);
                Debug.Log("[Aim] Apuntando libremente");
            }

            // 🔒 lock-on activo
            if (isLockingOn && currentEnemy != null)
            {
                Vector3 dirToEnemy = (currentEnemy.position - transform.position);
                dirToEnemy.y = 0;
                if (dirToEnemy.sqrMagnitude > 0.01f)
                {
                    Quaternion enemyRot = Quaternion.LookRotation(dirToEnemy);
                    transform.rotation =
                        Quaternion.Slerp(transform.rotation, enemyRot, Time.deltaTime * aimRotationSpeed);
                }
            }

            // 👁️ Si no hay lock-on, puede hacer que el personaje mire donde apunta la cámara (modo libre)
            if (!isLockingOn && !isAiming && !isMoving)
            {
                Vector3 forward = cameraTransform.forward;
                forward.y = 0;
                Quaternion targetRot = Quaternion.LookRotation(forward);
                transform.rotation = Quaternion.Lerp(transform.rotation, targetRot,
                    Time.deltaTime * (aimRotationSpeed * 0.5f));
            }

            // gravedad
            if (isGrounded)
                velocity.y = -2f;
            else
                velocity.y += gravity * Time.deltaTime;

            controller.Move(velocity * Time.deltaTime);
        }

        private void HandleCamera()
        {
            Vector2 look = InputReader.Instance.LookInput * mouseSensitivity;
            cameraYaw += look.x;
            cameraPitch -= look.y;

            // Limitar ángulos
            // cameraYaw = Mathf.Clamp(cameraYaw, minYaw, maxYaw);
            // cameraPitch = Mathf.Clamp(cameraPitch, minPitch, maxPitch);

            Vector3 targetPos = transform.position + Vector3.up * cameraHeight;
            Quaternion rotation = Quaternion.Euler(cameraPitch, cameraYaw, 0);

            if (!isAiming && !isLockingOn)
            {
                // 🌎 Cámara libre
                Vector3 desiredPos = targetPos + rotation * new Vector3(0, 0, -cameraDistance);
                cameraTransform.position =
                    Vector3.Lerp(cameraTransform.position, desiredPos, Time.deltaTime * cameraSmooth);
                cameraTransform.LookAt(targetPos);
            }
            else if (isAiming && !isLockingOn)
            {
                // 🎯 Apuntado libre (over-shoulder)
                Vector3 offset = new Vector3(0.6f, aimCameraHeight, -aimCameraDistance);
                Vector3 desiredPos = targetPos + rotation * offset;
                cameraTransform.position =
                    Vector3.Lerp(cameraTransform.position, desiredPos, Time.deltaTime * cameraSmooth);
                cameraTransform.LookAt(targetPos + rotation * Vector3.forward * 10f);
                Debug.Log("[Camera] Cámara en modo apuntado libre");
            }
            else if (isLockingOn && currentEnemy != null)
            {
                // 🔒 Lock-on
                Vector3 midpoint = (transform.position + currentEnemy.position) / 2f;
                Vector3 offset = new Vector3(0, aimCameraHeight, -aimCameraDistance);
                Vector3 desiredCamPos = transform.position + transform.TransformDirection(offset);

                cameraTransform.position =
                    Vector3.Lerp(cameraTransform.position, desiredCamPos, Time.deltaTime * cameraSmooth);
                cameraTransform.LookAt(midpoint);
                Debug.Log("[Camera] Cámara en lock-on hacia " + currentEnemy.name);
            }
        }

        private void DetectEnemy()
        {
            currentEnemy = null;
            Collider[] hits = Physics.OverlapSphere(transform.position, lockOnRange);
            float closestDist = Mathf.Infinity;

            foreach (var c in hits)
            {
                if (c.CompareTag("enemy"))
                {
                    float dist = Vector3.Distance(transform.position, c.transform.position);
                    if (dist < closestDist)
                    {
                        closestDist = dist;
                        currentEnemy = c.transform;
                    }
                }
            }

            // if (currentEnemy != null)
                // Debug.Log($"[Enemy] Detectado enemigo: {currentEnemy.name}");
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, lockOnRange);
        }

        public void FixBugCinematicBoludon()
        {
            animator?.SetBool("isMoving", false);
        }
    }
}