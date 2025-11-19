using UnityEngine;

namespace Game.Core.Utils
{
    public class BillboardUI : MonoBehaviour
    {
        [Header("References")] [Tooltip("Si se deja vacío, buscará automáticamente la cámara principal.")]
        public Transform cameraTransform;

        [Tooltip(
            "Si se activa, el UI rotará completamente para mirar a la cámara. Si no, solo girará en el eje Y (útil para 3D).")]
        public bool fullRotation = false;

        public void Configure(Transform cameraTrans)
        {
            cameraTransform = cameraTrans;
        }

        private void LateUpdate()
        {
            if (!cameraTransform) return;

            if (fullRotation)
            {
                // 🔄 Siempre mira directamente a la cámara
                transform.LookAt(transform.position + cameraTransform.transform.rotation * Vector3.forward,
                    cameraTransform.transform.rotation * Vector3.up);
            }
            else
            {
                // ↩️ Solo gira en el eje Y (más natural en juegos 3D)
                Vector3 camForward = cameraTransform.transform.forward;
                camForward.y = 0f;
                if (camForward.sqrMagnitude < 0.001f) return;
                transform.rotation = Quaternion.LookRotation(camForward);
            }
        }
    }
}