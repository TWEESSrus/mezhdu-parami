using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MezhduParami
{
    public sealed class DemoMenu : MonoBehaviour
    {
        public const string SceneName = "DemoMenu";
        public Button StoryButton, SandboxButton, QuitButton;
        private bool loading;

        private void Awake()
        {
            Time.timeScale = 1;
            StoryButton.onClick.AddListener(StartStory);
            SandboxButton.onClick.AddListener(StartSandbox);
            QuitButton.onClick.AddListener(QuitGame);
        }

        public void StartStory() => StartMode("PrototypeDorm");
        public void StartSandbox() => StartMode("MechanicsSandbox");
        private void StartMode(string scene)
        {
            if (loading) return;
            loading = true;
            PlayerAppearance.ResetSelection();
            Time.timeScale = 1;
            SceneManager.LoadScene(scene);
        }
        public static void ReturnToMenu()
        {
            Time.timeScale = 1;
            SceneManager.LoadScene(SceneName);
        }
        public static void QuitGame()
        {
            Time.timeScale = 1;
            Application.Quit();
        }
    }
}
