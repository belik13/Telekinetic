using Telekinetic.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Telekinetic.Core
{
    /// <summary>
    /// Central state machine for the game scene. Drives Playing / Paused / GameOver
    /// / Won transitions, toggles overlay panels, handles Escape, and exposes
    /// Restart / GoToMainMenu methods for UI buttons.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameManager : MonoBehaviour
    {
        public enum GameState { Playing, Paused, GameOver, Won }

        [Header("References")]
        [SerializeField] private PlayerInput playerInput;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject winPanel;

        [Header("Scene names")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        public GameState State { get; private set; } = GameState.Playing;

        private void OnEnable()
        {
            GameEvents.OnGameOver += HandleGameOver;
            GameEvents.OnGameWon  += HandleGameWon;
            if (playerInput != null) playerInput.PausePressed += HandlePauseInput;
        }

        private void OnDisable()
        {
            GameEvents.OnGameOver -= HandleGameOver;
            GameEvents.OnGameWon  -= HandleGameWon;
            if (playerInput != null) playerInput.PausePressed -= HandlePauseInput;
        }

        private void Start()
        {
            // Reset timescale (it may have been frozen by a previous run / pause / death in editor).
            Time.timeScale = 1f;
            HidePanel(pausePanel);
            HidePanel(gameOverPanel);
            HidePanel(winPanel);
            State = GameState.Playing;
            GameEvents.RaiseGameStarted();
        }

        // ---------- public API for UI buttons ----------

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuSceneName);
        }

        public void TogglePause()
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        // ---------- internals ----------

        private void HandlePauseInput()
        {
            if (State == GameState.Playing || State == GameState.Paused)
                TogglePause();
        }

        private void Pause()
        {
            State = GameState.Paused;
            Time.timeScale = 0f;
            ShowPanel(pausePanel);
            SetCursorState(visible: true);
        }

        private void Resume()
        {
            State = GameState.Playing;
            Time.timeScale = 1f;
            HidePanel(pausePanel);
            SetCursorState(visible: false);
        }

        private void HandleGameOver()
        {
            if (State == GameState.GameOver) return;
            Debug.Log("[GameManager] GAME OVER — ship destroyed.");
            State = GameState.GameOver;
            Time.timeScale = 0f;
            ShowPanel(gameOverPanel);
            SetCursorState(visible: true);
        }

        private void HandleGameWon()
        {
            if (State == GameState.Won) return;
            Debug.Log("[GameManager] GAME WON — all waves cleared.");
            State = GameState.Won;
            Time.timeScale = 0f;
            ShowPanel(winPanel);
            SetCursorState(visible: true);
        }

        private static void ShowPanel(GameObject panel)
        {
            if (panel != null) panel.SetActive(true);
        }

        private static void HidePanel(GameObject panel)
        {
            if (panel != null) panel.SetActive(false);
        }

        private static void SetCursorState(bool visible)
        {
            Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = visible;
        }
    }
}
