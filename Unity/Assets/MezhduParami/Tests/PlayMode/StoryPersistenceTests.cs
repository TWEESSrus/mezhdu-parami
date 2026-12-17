using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MezhduParami.Tests
{
    public sealed partial class PrototypeInteractionTests
    {
        private string testFolder;

        private void EnableTestSave()
        {
            testFolder = Path.Combine(Application.temporaryCachePath, "StoryTest-" + System.Guid.NewGuid().ToString("N"));
            StoryStorage.TestDirectory = testFolder;
        }

        [TearDown] public void ClearTestSave()
        {
            if (testFolder == null) return;
            StoryStorage.TestDirectory = null;
            foreach (string file in new[] { "story-v1.json", "story-v1.json.bak", "story-v1.json.tmp" })
                File.Delete(Path.Combine(testFolder, file));
            if (Directory.Exists(testFolder)) Directory.Delete(testFolder);
            testFolder = null;
        }

        private IEnumerator LoadThroughMenu()
        {
            SceneManager.LoadScene("DemoMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<DemoMenu>();
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            ui = Object.FindFirstObjectByType<PrototypeUI>();
            player = ui.Player;
            Assert.That(ui.SelectionPanel.activeSelf, Is.False);
        }

        [UnityTest] public IEnumerator ResumeBesideFurnitureAddedSinceSave()
        {
            EnableTestSave();
            // The former empty patch beside the old beds now contains a sofa.
            var oldSpot = Point(737,513);
            Teleport(oldSpot);
            Assert.That(ui.SaveStory(), Is.True);
            yield return LoadThroughMenu();
            Assert.That(ui.Zone.Id, Is.EqualTo("campus"));
            Assert.That(Vector2.Distance(player.transform.position,oldSpot), Is.InRange(.25f,1.3f));
            var body = player.GetComponent<Collider2D>();
            foreach (var hit in Physics2D.OverlapBoxAll(body.bounds.center,body.bounds.size,0))
                Assert.That(hit == body || hit.isTrigger, Is.True, hit.name);
        }

        [UnityTest] public IEnumerator ResumeAtBookshelfWithPromiseAndNoDuplicateRewards()
        {
            EnableTestSave();
            yield return Confirm("Sasha");
            yield return Interact(312, 1080, "город");
            yield return Interact(270, 308, "Книжный");
            Assert.That(ui.Shop.gameObject.activeInHierarchy, Is.True);
            ui.ItemWindow.Choices[0].onClick.Invoke();
            yield return null;
            ui.ItemWindow.Choices[1].onClick.Invoke();
            ui.CloseDialog();
            yield return Press(Key.I);
            yield return Press();
            ui.Bag.BookSlot.onClick.Invoke();
            ui.Bag.UseButton.onClick.Invoke();
            Assert.That(ui.Day.BookRead, Is.True);
            yield return Press(Key.D);
            yield return new WaitForSeconds(.12f);
            yield return Press();
            Assert.That(player.Facing, Is.EqualTo("right"));
            yield return Press(Key.F5);
            yield return Press();
            var position = player.transform.position;
            int money = ui.Day.Money, energy = ui.Day.Energy, experience = ui.Day.IntelligenceExperience;
            Assert.That(File.Exists(Path.Combine(testFolder,"story-v1.json")), Is.True);
            yield return LoadThroughMenu();
            Assert.That(ui.Zone.Id, Is.EqualTo("city"));
            Assert.That(ui.Zone.GetComponent<CityInteriors>().CurrentTitle, Is.EqualTo("Книжный"));
            Assert.That(ui.Zone.GetComponent<CityInteriors>().Fading, Is.False);
            Assert.That(Vector3.Distance(player.transform.position, position), Is.LessThan(.02f));
            Assert.That(player.GetComponent<PlayerAppearance>().CurrentSkin, Is.EqualTo(PlayerSkin.Female));
            Assert.That(player.Facing, Is.EqualTo("right"));
            Assert.That(ui.Day.Money, Is.EqualTo(money));
            Assert.That(ui.Day.Energy, Is.EqualTo(energy));
            Assert.That(ui.Day.Progress.Snacks, Is.EqualTo(1));
            Assert.That(ui.Day.Period, Is.EqualTo(2));
            Assert.That(ui.Promise.State, Is.EqualTo(PromiseState.Promised));
            Assert.That(ui.Day.Progress.ReadBook(out _), Is.False);
            Assert.That(ui.Day.IntelligenceExperience, Is.EqualTo(experience));
            yield return Press(Key.C);
            Assert.That(ui.Skills.gameObject.activeInHierarchy, Is.True);
            Assert.That(ui.Skills.SkillLevels[0].text, Does.Contain("1"));
        }

        [UnityTest] public IEnumerator PauseSavesPositionAndTemporaryEnergyWithoutReplacingTheRunOnOneClick()
        {
            EnableTestSave();
            yield return Interact(312, 1080, "город");
            yield return Interact(555, 287, "Продукты");
            ui.ItemWindow.Choices[2].onClick.Invoke();
            ui.CloseDialog();
            yield return null;
            ui.ToggleBag();
            ui.Bag.DrinkSlot.onClick.Invoke();
            ui.Bag.UseButton.onClick.Invoke();
            Assert.That(ui.Day.Progress.HasEnergyDrink, Is.False);
            Assert.That(ui.Day.Progress.BonusEnergy, Is.GreaterThan(0));
            ui.CloseDialog();
            yield return Press(Key.S);
            yield return new WaitForSeconds(.15f);
            yield return Press();
            yield return Press(Key.Escape);
            yield return Press();
            var position = player.transform.position;
            int bonus = ui.Day.Progress.BonusEnergy;
            ui.CancelButton.onClick.Invoke();
            yield return null;
            var menu = Object.FindFirstObjectByType<DemoMenu>();
            menu.StoryButton.onClick.Invoke();
            yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("DemoMenu"));
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            ui = Object.FindFirstObjectByType<PrototypeUI>();
            Assert.That(Vector3.Distance(ui.Player.transform.position, position), Is.LessThan(.02f));
            Assert.That(ui.Day.Progress.BonusEnergy, Is.InRange(bonus - 1, bonus));
            Assert.That(ui.Day.Progress.HasEnergyDrink, Is.False);
            Assert.That(ui.Day.Money, Is.EqualTo(120 - SandboxState.EnergyDrinkPrice));
            Assert.That(ui.Day.Period, Is.Zero);
        }

        [UnityTest] public IEnumerator CourseAndSkillsPersistAcrossNightAndCorruptedPrimary()
        {
            EnableTestSave();
            yield return Interact(312, 1080, "город");
            yield return Interact(555, 287, "Продукты");
            ui.ItemWindow.Choices[3].onClick.Invoke();
            ui.CloseDialog();
            yield return Interact(215, 1006, "общежитию");
            yield return Interact(261, 199, "Тренировка");
            ui.PrimaryButton.onClick.Invoke();
            Assert.That(ui.Day.Progress.StrengthExperience, Is.EqualTo(2));
            yield return Interact(1190, 868, "корпус");
            yield return Interact(245, 625, "Репетиция");
            ui.PrimaryButton.onClick.Invoke();
            yield return Confirm("LectureDesk");
            Assert.That(ui.Day.IsComplete, Is.True);
            Assert.That(ui.SaveStory(), Is.True);
            File.WriteAllText(Path.Combine(testFolder, "story-v1.json"), "{bad");
            yield return LoadThroughMenu();
            Assert.That(ui.Zone.Id, Is.EqualTo("academic"));
            Assert.That(ui.Day.IsComplete, Is.True);
            Assert.That(ui.DialogPanel.activeInHierarchy, Is.True);
            Assert.That(ui.Day.Progress.Experience, Is.EqualTo(12));
            Assert.That(ui.Day.Progress.CharismaExperience, Is.EqualTo(1));
            Assert.That(ui.Day.Progress.TrainingCourseRemaining, Is.EqualTo(2));
            ui.PrimaryButton.onClick.Invoke();
            yield return null;
            yield return LoadThroughMenu();
            Assert.That(ui.Zone.Id, Is.EqualTo("campus"));
            Assert.That(ui.Day.DayNumber, Is.EqualTo(2));
            Assert.That(ui.Day.Progress.StrengthExperience, Is.EqualTo(2));
            Assert.That(ui.Day.Energy, Is.EqualTo(100));
        }
    }
}
