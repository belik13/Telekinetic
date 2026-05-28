using Telekinetic.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Telekinetic.UI
{
    /// <summary>
    /// Attached to every UI button that controls game flow. Wires its
    /// <see cref="Button.onClick"/> in <see cref="Awake"/>; the same component
    /// is used by HUD panels and by the main menu (action enum selects behaviour).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class HudButton : MonoBehaviour
    {
        public enum Action
        {
            StartGame,
            Restart,
            MainMenu,
            Continue,
            Quit
        }

        [SerializeField] private Action action = Action.StartGame;
        [SerializeField] private string gameSceneName = "GameScene";
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(Invoke);
        }

        private void Invoke()
        {
            switch (action)
            {
                case Action.StartGame:
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(gameSceneName);
                    break;
                case Action.Restart:
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                    break;
                case Action.MainMenu:
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(mainMenuSceneName);
                    break;
                case Action.Continue:
                    var gm = FindAnyObjectByType<GameManager>();
                    if (gm != null) gm.TogglePause();
                    break;
                case Action.Quit:
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                    break;
            }
        }
    }
}
