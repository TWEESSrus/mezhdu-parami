using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MezhduParami.Tests
{
    public sealed class WalnutUiTests
    {
        private MechanicsSandboxUI ui;

        [UnitySetUp] public IEnumerator SetUp()
        {
            PlayerAppearance.ResetSelection();
            SceneManager.LoadScene("MechanicsSandbox");
            yield return null;
            ui = Object.FindFirstObjectByType<MechanicsSandboxUI>();
            ui.SelectCharacter(false);
            yield return null;
        }

        [TearDown] public void TearDown() => PlayerAppearance.ResetSelection();

        [UnityTest] public IEnumerator CenteredShopUsesTheSamePurchasesAndSharesIconsWithTheBackpack()
        {
            ui.OpenStation(SandboxStationKind.Shop);
            yield return null;
            Assert.That(ui.InputBlocked, Is.True);
            Assert.That(ui.ShopView.gameObject.activeInHierarchy, Is.True);
            Assert.That(ui.Body.gameObject.activeSelf, Is.False);
            Assert.That(ui.ShopView.Balance.text, Does.Contain("120"));
            var window = (RectTransform)ui.Window.transform;
            var canvas = (RectTransform)ui.transform;
            Assert.That(window.anchoredPosition, Is.EqualTo(Vector2.zero));
            Assert.That(window.rect.width, Is.LessThan(canvas.rect.width * .6f));
            Assert.That(window.rect.height, Is.LessThan(canvas.rect.height * .65f));
            Assert.That(ui.PromptCard.activeSelf, Is.False);
            var icon = ui.ShopView.transform.Find("Product0/Icon").GetComponent<Image>();
            Assert.That(icon.sprite, Is.SameAs(ui.InventoryView.BookIcon.sprite));
            Assert.That(icon.sprite.name, Is.EqualTo("BlueTextbook"));
            Assert.That(icon.material.shader.isSupported, Is.True);

            ui.Choices[0].onClick.Invoke();
            ui.Choices[0].onClick.Invoke();
            yield return null;
            Assert.That(ui.State.BookOwned, Is.True);
            Assert.That(ui.State.Money, Is.EqualTo(60), "One click sequence must charge only once");
            Assert.That(ui.InputBlocked, Is.False);
            ui.OpenStation(SandboxStationKind.Shop);
            yield return null;
            Assert.That(ui.Choices[0].interactable, Is.False);
            Assert.That(ui.Choices[0].GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Куплено"));
            ui.Close(); yield return null;
            ui.OpenInventory(); yield return null;
            Assert.That(ui.InventoryView.PreviewIcon.sprite, Is.SameAs(icon.sprite));
            ui.InventoryView.UseButton.onClick.Invoke();
            yield return null;
            Assert.That(ui.State.BookRead, Is.True);
            Assert.That(ui.State.IntelligenceExperience, Is.EqualTo(3));
            Assert.That(ui.State.Energy, Is.EqualTo(65));
        }

        [UnityTest] public IEnumerator TranslucentWindowsKeepMellowTextOpaqueAndRestoreTheActionLayout()
        {
            ui.OpenStation(SandboxStationKind.Shop); yield return null;
            float shopWidth = ((RectTransform)ui.Window.transform).rect.width;
            Assert.That(ui.Window.GetComponent<Image>().color.a, Is.LessThan(.81f));
            Assert.That(ui.Backdrop.GetComponent<Image>().color.a, Is.LessThan(.15f));
            var frame = ui.Window.transform.Find("WalnutBorder").GetComponent<Image>();
            Assert.That(frame.raycastTarget, Is.False, "A decorative border must not intercept buttons");
            foreach (var text in ui.GetComponentsInChildren<TMP_Text>())
            {
                Assert.That(text.font.name, Does.Contain("MellowPixel"), text.name);
                Assert.That(text.color.a, Is.EqualTo(1).Within(.001f), text.name);
            }
            ui.Close(); yield return null;
            ui.OpenInventory(); yield return null;
            Assert.That(ui.ShopView.gameObject.activeInHierarchy, Is.False);
            Assert.That(((RectTransform)ui.Window.transform).rect.width, Is.GreaterThan(shopWidth));
            ui.Close(); yield return null;
            ui.OpenStation(SandboxStationKind.Study); yield return null;
            Assert.That(ui.Body.gameObject.activeSelf, Is.True);
            Assert.That(ui.Choices[0].interactable, Is.True);
            Assert.That(((RectTransform)ui.Choices[0].transform).rect.width, Is.GreaterThan(shopWidth * .8f));
            Canvas.ForceUpdateCanvases();
            ui.Title.ForceMeshUpdate();
            Assert.That(ui.Title.isTextOverflowing, Is.False);
        }
    }
}
