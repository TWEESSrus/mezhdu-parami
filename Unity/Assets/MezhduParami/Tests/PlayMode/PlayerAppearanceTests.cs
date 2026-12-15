using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MezhduParami.Tests
{
    public sealed class PlayerAppearanceTests
    {
        private MechanicsSandboxUI ui;
        private PlayerMotor player;
        private Keyboard keyboard;
        private Key[] keys = new Key[0];
        private InputSettings.BackgroundBehavior previousBackground;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
#endif

        [UnitySetUp] public IEnumerator SetUp()
        {
            PlayerAppearance.ResetSelection();
            SceneManager.LoadScene("MechanicsSandbox");
            yield return null;
            ui = Object.FindFirstObjectByType<MechanicsSandboxUI>();
            player = Object.FindFirstObjectByType<PlayerMotor>();
            keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            previousBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.onAfterUpdate += FeedInput;
            yield return null;
        }

        [TearDown] public void TearDown()
        {
            InputSystem.onAfterUpdate -= FeedInput;
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = previousBackground;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
#endif
            PlayerAppearance.ResetSelection();
        }

        private void FeedInput()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            keyboard.MakeCurrent();
            InputState.Change(keyboard, new KeyboardState(keys), InputUpdateType.Dynamic);
        }

        private IEnumerator Press(params Key[] held)
        {
            keys = held;
            yield return null;
            yield return new WaitForFixedUpdate();
        }

        private void TeleportToOpenGround()
        {
            var body = player.GetComponent<Rigidbody2D>();
            player.transform.position = Vector3.zero;
            body.position = Vector2.zero;
            body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
        }

        [UnityTest] public IEnumerator SelectionBlocksMovementAndMenuCanChangeSkinWithoutResettingProgress()
        {
            Assert.That(ui.IsChoosingCharacter, Is.True);
            var start = player.transform.position;
            yield return Press(Key.D);
            yield return new WaitForSeconds(.15f);
            yield return Press();
            Assert.That(Vector2.Distance(start, player.transform.position), Is.LessThan(.02f));

            ui.FemaleSkinButton.onClick.Invoke();
            yield return null;
            var appearance = player.GetComponent<PlayerAppearance>();
            Assert.That(ui.InputBlocked, Is.False);
            Assert.That(appearance.CurrentSkin, Is.EqualTo(PlayerSkin.Female));
            Assert.That(appearance.Visual.sprite, Is.EqualTo(appearance.FemaleIdle));
            Assert.That(appearance.Animator.runtimeAnimatorController, Is.EqualTo(appearance.FemaleController));
            Assert.That(ui.State.BuyBook(out _), Is.True);
            Assert.That(ui.State.ReadBook(out _), Is.True);
            int money = ui.State.Money, energy = ui.State.Energy, fatigue = ui.State.Fatigue, experience = ui.State.Experience;

            yield return Press(Key.Escape);
            yield return Press();
            ui.Choices[2].onClick.Invoke();
            yield return null;
            Assert.That(ui.IsChoosingCharacter, Is.True);
            ui.MaleSkinButton.onClick.Invoke();
            yield return null;
            Assert.That(ui.InputBlocked, Is.False);
            Assert.That(appearance.CurrentSkin, Is.EqualTo(PlayerSkin.Male));
            Assert.That(appearance.Visual.sprite, Is.EqualTo(appearance.MaleIdle));
            Assert.That(appearance.Animator.runtimeAnimatorController, Is.EqualTo(appearance.MaleController));
            Assert.That(ui.State.Money, Is.EqualTo(money));
            Assert.That(ui.State.Energy, Is.EqualTo(energy));
            Assert.That(ui.State.Fatigue, Is.EqualTo(fatigue));
            Assert.That(ui.State.Experience, Is.EqualTo(experience));
            Assert.That(ui.State.BookRead, Is.True);
        }

        [UnityTest] public IEnumerator BothSkinsWalkInFourDirectionsAndStopFacingTheLastDirection()
        {
            var directions = new[] { Key.S, Key.W, Key.A, Key.D };
            var names = new[] { "front", "back", "left", "right" };
            for (int skin = 0; skin < 2; skin++)
            {
                if (!ui.IsChoosingCharacter) ui.OpenCharacterSelection();
                (skin == 0 ? ui.MaleSkinButton : ui.FemaleSkinButton).onClick.Invoke();
                yield return null;
                var appearance = player.GetComponent<PlayerAppearance>();
                for (int i = 0; i < directions.Length; i++)
                {
                    TeleportToOpenGround();
                    yield return Press(directions[i]);
                    yield return new WaitForSeconds(.1f);
                    var firstFrame = appearance.Visual.sprite;
                    yield return new WaitForSeconds(.15f);
                    Assert.That(appearance.Visual.sprite, Is.Not.EqualTo(firstFrame), "Walking must advance sprite frames");
                    Assert.That(appearance.Visual.sprite.texture.name, Does.Contain("walk_" + names[i]));
                    int state = Animator.StringToHash("Base Layer.walk_" + names[i] + "_clip");
                    Assert.That(appearance.Animator.GetCurrentAnimatorStateInfo(0).fullPathHash, Is.EqualTo(state));
                    Assert.That(player.GetComponent<Rigidbody2D>().linearVelocity.magnitude, Is.EqualTo(player.Speed).Within(.01f));
                    yield return Press();
                    yield return null;
                    Assert.That(appearance.Animator.speed, Is.Zero);
                    Assert.That(appearance.Animator.GetCurrentAnimatorStateInfo(0).fullPathHash, Is.EqualTo(state));
                    var idleFrame = appearance.Visual.sprite;
                    Assert.That(appearance.Visual.bounds.min.y, Is.EqualTo(player.transform.position.y).Within(.08f),
                        "Both skins must stand on their collider origin, without a vertical jump when changing skin");
                    yield return new WaitForSeconds(.15f);
                    Assert.That(appearance.Visual.sprite, Is.EqualTo(idleFrame));
                }
            }
        }

        [UnityTest] public IEnumerator SkinSurvivesSceneChangesAndStoryButtonsChooseTheActualAppearance()
        {
            ui.FemaleSkinButton.onClick.Invoke();
            yield return null;
            SceneManager.LoadScene("PrototypeDorm");
            yield return null;
            var story = Object.FindFirstObjectByType<PrototypeUI>();
            var appearance = story.Player.GetComponent<PlayerAppearance>();
            Assert.That(appearance.CurrentSkin, Is.EqualTo(PlayerSkin.Female));
            GameObject.Find("Student").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(story.InputBlocked, Is.False);
            Assert.That(appearance.Visual.sprite, Is.EqualTo(appearance.MaleIdle));
            Assert.That(story.Day.Money, Is.EqualTo(120));

            SceneManager.LoadScene("PrototypeDorm");
            yield return null;
            story = Object.FindFirstObjectByType<PrototypeUI>();
            GameObject.Find("StudentFemale").GetComponent<Button>().onClick.Invoke();
            yield return null;
            appearance = story.Player.GetComponent<PlayerAppearance>();
            Assert.That(appearance.CurrentSkin, Is.EqualTo(PlayerSkin.Female));
            Assert.That(appearance.Visual.sprite, Is.EqualTo(appearance.FemaleIdle));
            Assert.That(story.Day.Money, Is.EqualTo(120));
            yield return Press(Key.D);
            yield return new WaitForSeconds(.15f);
            yield return Press(Key.Escape, Key.D);
            yield return new WaitForSeconds(.1f);
            Assert.That(story.InputBlocked, Is.True);
            var stopped = story.Player.transform.position;
            yield return new WaitForSeconds(.15f);
            Assert.That(Vector2.Distance(stopped, story.Player.transform.position), Is.LessThan(.02f));
            Assert.That(appearance.Animator.speed, Is.Zero);
            yield return Press();

            SceneManager.LoadScene("MechanicsSandbox");
            yield return null;
            ui = Object.FindFirstObjectByType<MechanicsSandboxUI>();
            Assert.That(ui.IsChoosingCharacter, Is.False);
            Assert.That(Object.FindFirstObjectByType<PlayerAppearance>().CurrentSkin, Is.EqualTo(PlayerSkin.Female));
        }

        [UnityTest] public IEnumerator ClosingTheInitialSelectorKeepsTheDefaultSkinAndEnablesControl()
        {
            yield return Press(Key.Escape);
            yield return Press();
            Assert.That(ui.InputBlocked, Is.False);
            Assert.That(PlayerAppearance.HasSelection, Is.True);
            Assert.That(PlayerAppearance.SelectedSkin, Is.EqualTo(PlayerSkin.Male));
            var start = player.transform.position;
            yield return Press(Key.D);
            yield return new WaitForSeconds(.2f);
            yield return Press();
            Assert.That(player.transform.position.x, Is.GreaterThan(start.x + .3f));
        }
    }
}
