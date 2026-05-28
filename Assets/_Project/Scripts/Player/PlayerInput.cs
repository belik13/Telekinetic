using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Telekinetic.Player
{
    /// <summary>
    /// Thin wrapper around the new Input System. Loads an <see cref="InputActionAsset"/>,
    /// enables the "Player" map and exposes typed values plus C# events so the rest of
    /// the game code does not depend on Input System types directly.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerInput : MonoBehaviour
    {
        [Header("Asset")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string playerMapName = "Player";

        private InputActionMap playerMap;
        private InputAction lookAction;
        private InputAction grabAction;
        private InputAction releaseAction;
        private InputAction pauseAction;

        /// <summary>Current frame mouse delta in screen pixels.</summary>
        public Vector2 LookDelta { get; private set; }

        public event Action GrabPressed;
        public event Action ReleasePressed;
        public event Action PausePressed;

        private void Awake()
        {
            ResolveActions();
        }

        private void OnEnable()
        {
            ResolveActions();
            if (playerMap == null) return;
            if (grabAction    != null) grabAction.performed    += OnGrab;
            if (releaseAction != null) releaseAction.performed += OnRelease;
            if (pauseAction   != null) pauseAction.performed   += OnPause;
            playerMap.Enable();
        }

        private void OnDisable()
        {
            if (playerMap == null) return;
            if (grabAction    != null) grabAction.performed    -= OnGrab;
            if (releaseAction != null) releaseAction.performed -= OnRelease;
            if (pauseAction   != null) pauseAction.performed   -= OnPause;
            playerMap.Disable();
        }

        /// <summary>
        /// Re-resolves map and actions from the asset. Called from both Awake and OnEnable
        /// so that reimporting the .inputactions asset in the editor (which invalidates
        /// previously cached <see cref="InputActionMap"/> references) does not leave the
        /// component pointing at a dead state.
        /// </summary>
        private void ResolveActions()
        {
            if (inputActions == null)
            {
                Debug.LogError("[PlayerInput] InputActionAsset is not assigned.", this);
                enabled = false;
                return;
            }

            playerMap = inputActions.FindActionMap(playerMapName, throwIfNotFound: false);
            if (playerMap == null)
            {
                Debug.LogError($"[PlayerInput] Action map '{playerMapName}' not found in {inputActions.name}.", this);
                return;
            }
            lookAction    = playerMap.FindAction("Look");
            grabAction    = playerMap.FindAction("Grab");
            releaseAction = playerMap.FindAction("Release");
            pauseAction   = playerMap.FindAction("Pause");
        }

        private void Update()
        {
            LookDelta = lookAction != null ? lookAction.ReadValue<Vector2>() : Vector2.zero;
        }

        private void OnGrab(InputAction.CallbackContext _) => GrabPressed?.Invoke();
        private void OnRelease(InputAction.CallbackContext _) => ReleasePressed?.Invoke();
        private void OnPause(InputAction.CallbackContext _) => PausePressed?.Invoke();
    }
}
