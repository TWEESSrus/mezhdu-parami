using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MezhduParami
{
    public sealed class DemoMenu : MonoBehaviour
    {
        public const string SceneName = "DemoMenu";
        public Button ContinueButton;
        public TMPro.TMP_Text StoryHint;
        private bool confirmNew;
        private StorySave saved;
        public Button StoryButton, SandboxButton, QuitButton;
        private bool loading;

        private void Awake()
        {
            Time.timeScale = 1;
            saved = StoryStorage.Load(out bool recovered);
            if (ContinueButton != null)
            {
                ContinueButton.interactable = saved != null;
                ContinueButton.onClick.AddListener(ContinueStory);
                if (saved != null)
                {
                    string place = saved.zone == "city" ? "Город" : saved.zone == "academic" ? "Учебный корпус" : "Общежитие";
                    StoryHint.text = (recovered ? "Резервная копия" : "Сохранено") + $" · День {saved.progress.day} · {place}";
                }
            }
            StoryButton.onClick.AddListener(StartStory);
            SandboxButton.onClick.AddListener(StartSandbox);
            QuitButton.onClick.AddListener(QuitGame);
        }

        public void StartStory()
        {
            if (saved != null && !confirmNew)
            {
                confirmNew = true;
                StoryHint.text = "Начать заново? Нажми ещё раз для замены сохранения.";
                return;
            }
            StoryStorage.Pending = null;
            StartMode("PrototypeDorm");
        }

        public void ContinueStory()
        {
            if (saved == null || loading) return;
            StoryStorage.Pending = saved;
            StartMode("PrototypeDorm");
        }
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
