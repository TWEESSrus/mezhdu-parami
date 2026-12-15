using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MezhduParami
{
    public sealed partial class PrototypeUI
    {
        public SandboxWindowPresentation ItemWindow;
        public SandboxInventoryView Bag;
        public SandboxShopView Shop;
        public SandboxCharacterView Skills;
        public Button BagButton, SkillsButton;
        private bool started, restoring;
        private Vector2 savedPosition;
        private float nextSave;
        private bool energyChanged;

        private void BindPanels()
        {
            if (ItemWindow == null) return;
            Bag.StoryMode = true;
            BagButton.onClick.AddListener(ToggleBag);
            SkillsButton.onClick.AddListener(ToggleSkills);
            Skills.CloseButton.onClick.AddListener(CloseDialog);
            ItemWindow.CloseButton.onClick.AddListener(CloseDialog);
            for (int i = 0; i < ItemWindow.Choices.Length; i++)
            {
                int item = i;
                ItemWindow.Choices[i].onClick.AddListener(() => Purchase(item));
            }
            Bag.UseButton.onClick.AddListener(UseItem);
            HidePanels();
        }

        public void ToggleBag()
        {
            if (screen == Screen.Inventory) CloseDialog();
            else if (screen == Screen.Explore) OpenPanel(Screen.Inventory);
        }

        public void ToggleSkills()
        {
            if (screen == Screen.Skills) CloseDialog();
            else if (screen == Screen.Explore) OpenPanel(Screen.Skills);
        }

        private void HidePanels()
        {
            if (ItemWindow == null) return;
            ItemWindow.Window.gameObject.SetActive(false);
            Skills.gameObject.SetActive(false);
        }

        private void OpenPanel(Screen next)
        {
            if (ItemWindow == null || screen != Screen.Explore) return;
            screen = next;
            SetPrompt("");
            var state = Day.Progress;
            if (next == Screen.Skills)
            {
                Skills.Refresh(state);
                Skills.SkillAccess[0].text = "Аудитории и библиотека";
                Skills.SkillAccess[1].text = "Спортзал общежития";
                Skills.SkillAccess[2].text = "Семинарская аудитория";
                Skills.gameObject.SetActive(true);
                Skills.transform.SetAsLastSibling();
                return;
            }
            bool shop = next == Screen.Shop;
            ItemWindow.Window.gameObject.SetActive(true);
            ItemWindow.Window.SetAsLastSibling();
            ItemWindow.Apply(shop, !shop);
            ItemWindow.Title.text = shop ? "Магазин" : "Рюкзак";
            ItemWindow.Body.gameObject.SetActive(false);
            ItemWindow.CloseButton.GetComponentInChildren<TMPro.TMP_Text>().text = "Закрыть / Esc";
            Shop.gameObject.SetActive(shop);
            Bag.gameObject.SetActive(!shop);
            foreach (var choice in ItemWindow.Choices) choice.gameObject.SetActive(shop);
            if (shop) Shop.Refresh(state, ItemWindow.Choices);
            else
            {
                Bag.Open(state);
                if (Promise.State == PromiseState.Promised && Promise.IsDecisionTime(Day))
                    ItemWindow.Title.text = "Рюкзак · чтение нарушит обещание Саше";
            }
        }

        private void Purchase(int index)
        {
            if (screen != Screen.Shop || lastInputFrame == Time.frameCount ||
                !ItemWindow.Choices[index].IsInteractable()) return;
            lastInputFrame = Time.frameCount;
            if (!Day.Progress.Buy(index, out var message)) return;
            Shop.Refresh(Day.Progress, ItemWindow.Choices);
            ItemWindow.Title.text = "Куплено · I — рюкзак";
            Feedback.text = message;
            RefreshStatus();
            SaveStory();
        }

        private void UseItem()
        {
            if (screen != Screen.Inventory || lastInputFrame == Time.frameCount ||
                !Bag.UseButton.IsInteractable() || Day.IsComplete) return;
            lastInputFrame = Time.frameCount;
            bool reading = Bag.IsReading;
            var state = Day.Progress;
            bool wasRead = state.BookRead, guideRead = state.CommunicationGuideRead;
            string message = Bag.UseSelected();
            if (reading && (state.BookRead != wasRead || state.CommunicationGuideRead != guideRead))
            {
                Day.FinishReading();
                CompleteAction(true, "", "Чтение завершено. Опыт навыка +3.");
                return;
            }
            RefreshStatus();
            SaveStory();
        }

        private void UpdateStory()
        {
            if (!started || screen != Screen.Explore) return;
            if (Day.Progress.TickEnergy(Time.deltaTime))
            {
                energyChanged = true;
                RefreshStatus();
            }
            if (Time.unscaledTime >= nextSave && (energyChanged ||
                Vector2.Distance(savedPosition, Player.transform.position) > .01f)) SaveStory();
        }

        private void OnApplicationQuit() => SaveStory();
        private void OnApplicationPause(bool paused) { if (paused) SaveStory(); }
        private void OnApplicationFocus(bool focused) { if (!focused) SaveStory(); }

        public bool SaveStory(bool notify = false)
        {
            if (!started || restoring || Zone == null) return false;
            if (!StoryStorage.Enabled)
            {
                nextSave = Time.unscaledTime + 3;
                return true;
            }
            nextSave = Time.unscaledTime + 3;
            Vector2 position = Player.transform.position;
            bool ok = StoryStorage.Write(new StorySave
            {
                version = 1, zone = Zone.Id, position = position, facing = Player.Facing,
                female = Player.GetComponent<PlayerAppearance>().CurrentSkin == PlayerSkin.Female,
                period = Day.Period, worked = Day.HasWorked, progress = Day.Progress.Capture(),
                quest = QuestDefinition.Id, promise = Promise.State, shift = Promise.SpecialShiftTaken
            });
            if (ok)
            {
                savedPosition = position;
                energyChanged = false;
                if (notify) Feedback.text = "Игра сохранена · " + Zone.Title;
            }
            else
            {
                Feedback.text = "Не удалось сохранить игру. Проверь свободное место.";
                if (screen == Screen.Pause) DialogBody.text = Feedback.text;
            }
            return ok;
        }

        private void ResumeStory()
        {
            var data = StoryStorage.Pending;
            StoryStorage.Pending = null;
            if (data == null) return;
            var destination = FindObjectsByType<WorldZone>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .SingleOrDefault(zone => zone.Id == data.zone);
            if (destination == null || data.quest != QuestDefinition.Id)
            {
                Feedback.text = "Сохранение относится к другой версии игры.";
                return;
            }

            restoring = true;
            Day = new PrototypeDay(data);
            Promise = new SashaPromise(QuestDefinition, data);
            SelectStudent(data.female);
            MoveTo(destination, data.position);
            Player.ResetFacing(data.facing);
            savedPosition = data.position;
            nextSave = Time.unscaledTime + 3;
            Feedback.text = "Игра загружена · " + Zone.Title;
            restoring = false;
            if (Day.IsFinished) ShowSummary();
            else if (Day.IsComplete) OpenNight();
            RefreshStatus();
        }
    }
}
