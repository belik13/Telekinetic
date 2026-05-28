using UnityEngine;

namespace Telekinetic.Player
{
    /// <summary>
    /// First-person look. Yaw is applied to <see cref="yawRoot"/> (typically the Player root),
    /// pitch is applied to <see cref="pitchTarget"/> (a child transform the Cinemachine camera follows).
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerLook : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerInput playerInput;
        [SerializeField] private Transform yawRoot;
        [SerializeField] private Transform pitchTarget;

        [Header("Sensitivity")]
        [Tooltip("Degrees per pixel of mouse delta.")]
        [SerializeField] private float mouseSensitivity = 0.12f;

        [Header("Pitch clamp")]
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        [Header("Cursor")]
        [SerializeField] private bool lockCursor = true;

        private float currentPitch;
        private float currentYaw;

        private void Start()
        {
            if (lockCursor)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            currentYaw = NormalizeAngle(yawRoot.localEulerAngles.y);
            currentPitch = NormalizeAngle(pitchTarget.localEulerAngles.x);
        }

        private void Update()
        {
            if (playerInput == null || yawRoot == null || pitchTarget == null) return;

            Vector2 delta = playerInput.LookDelta * mouseSensitivity;
            currentYaw += delta.x;
            currentPitch -= delta.y;
            currentPitch = Mathf.Clamp(currentPitch, minPitch, maxPitch);

            yawRoot.localRotation = Quaternion.Euler(0f, currentYaw, 0f);
            pitchTarget.localRotation = Quaternion.Euler(currentPitch, 0f, 0f);
        }

        private static float NormalizeAngle(float a)
        {
            a %= 360f;
            if (a > 180f) a -= 360f;
            return a;
        }
    }
}
