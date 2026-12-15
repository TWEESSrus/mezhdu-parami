using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MezhduParami.Editor
{
    public static class WalnutUiTheme
    {
        private static TMP_FontAsset body, heading;
        private static Sprite rounded;
        private static readonly Color Ink = Hex("F4E7C9"), Muted = Hex("D3C2A3");

        private static void Prepare()
        {
            WalnutUiAssets.Ensure();
            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/MezhduParami/Fonts/Interface/MellowPixelRegularSDF.asset");
            heading = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/MezhduParami/Fonts/Interface/MellowPixelLightSDF.asset");
            rounded = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MezhduParami/Art/InterfaceRounded.asset");
            if (body == null || heading == null || rounded == null) throw new InvalidOperationException("Missing existing Mellow Pixel UI assets.");
        }

        [MenuItem("Между парами/Применить лёгкий ореховый интерфейс")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Stop Play Mode and save the active scene first.");
            AssetDatabase.Refresh(); Prepare();
            var scene = EditorSceneManager.OpenScene(PrototypeSceneBuilder.ScenePath);
            ConfigurePrototype(UnityEngine.Object.FindFirstObjectByType<PrototypeUI>());
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            scene = EditorSceneManager.OpenScene(MechanicsSandboxBuilder.ScenePath);
            ConfigureSandbox(UnityEngine.Object.FindFirstObjectByType<MechanicsSandboxUI>());
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Walnut UI applied: Mellow Pixel, separate translucent backing, centered shop and five item icons.");
        }

        public static void BuildWindows()
        {
            Apply();
            MechanicsSandboxBuilder.BuildWindows();
        }

        public static void ConfigureSandbox(MechanicsSandboxUI ui)
        {
            Prepare();
            if (ui == null || ui.Window == null || ui.InventoryView == null) throw new InvalidOperationException("Incomplete sandbox UI.");
            PreserveFonts(ui.transform);
            var root = ui.transform;
            var header = (RectTransform)root.Find("Header");
            Place(header, 18, 18, 330, 74); Card(header, .70f);
            Place(ui.Resources.rectTransform, 12, 8, 306, 23); ui.Resources.fontSize = 16;
            Place(ui.Progress.rectTransform, 12, 34, 306, 20); ui.Progress.fontSize = 14;
            Place((RectTransform)header.Find("EnergyBar"), 12, 60, 306, 6);
            var toolbar = (RectTransform)root.Find("Toolbar");
            toolbar.sizeDelta = new Vector2(412, 32);
            Place((RectTransform)ui.SkillsButton.transform, 0, 0, 120, 32);
            Place((RectTransform)ui.InventoryButton.transform, 128, 0, 96, 32);
            Place((RectTransform)ui.Tasks.ToggleButton.transform, 232, 0, 102, 32);
            Place((RectTransform)ui.HelpButton.transform, 342, 0, 70, 32);
            foreach (var button in new[] { ui.SkillsButton, ui.InventoryButton, ui.Tasks.ToggleButton, ui.HelpButton }) WoodButton(button, 14);

            var tasks = (RectTransform)ui.Tasks.Panel.transform;
            tasks.sizeDelta = new Vector2(296, 260);
            tasks.anchoredPosition = new Vector2(-18, -62);
            Card(tasks, .78f);
            Place(ui.Tasks.Caption.rectTransform, 14, 12, 268, 28); ui.Tasks.Caption.fontSize = 18;
            Place(ui.Tasks.Entries.rectTransform, 14, 50, 268, 196); ui.Tasks.Entries.fontSize = 14;
            Card((RectTransform)ui.CharacterView.transform, .78f);
            ((RectTransform)ui.CharacterView.transform).anchoredPosition = new Vector2(18, -106);
            foreach (string name in new[] { "Summary", "Skill0", "Skill1", "Skill2", "Status" })
                Inset((RectTransform)ui.CharacterView.transform.Find(name), .12f);
            WoodButton(ui.CharacterView.CloseButton, 16);

            var prompt = (RectTransform)ui.PromptCard.transform; prompt.sizeDelta = new Vector2(480, 36); Card(prompt, .62f);
            Place(ui.Prompt.rectTransform, 12, 6, 456, 25); ui.Prompt.fontSize = 15;
            var toast = (RectTransform)ui.ToastCard.transform; toast.sizeDelta = new Vector2(640, 48); Card(toast, .68f);
            Place(ui.Toast.rectTransform, 12, 6, 616, 38); ui.Toast.fontSize = 13;
            ui.Backdrop.GetComponent<UnityEngine.UI.Image>().color = new Color(.08f, .06f, .04f, .08f);
            Card((RectTransform)ui.Window.transform, .79f, true);
            ui.Title.font = heading; ui.Title.fontSize = 23;
            ui.Body.font = body; ui.Body.fontSize = 17;
            foreach (var button in ui.Choices) WoodButton(button, 15);
            WoodButton(ui.CloseButton, 15);
            BuildShop(ui);
            ConfigureInventory(ui.InventoryView);
            var layout = ui.GetComponent<SandboxWindowPresentation>() ?? ui.gameObject.AddComponent<SandboxWindowPresentation>();
            layout.Window = (RectTransform)ui.Window.transform; layout.Title = ui.Title; layout.Body = ui.Body;
            layout.Choices = ui.Choices; layout.CloseButton = ui.CloseButton;
            ui.Presentation = layout; layout.Apply(false, false);
            StyleSelection(ui.CharacterSelectionPanel);
            EditorUtility.SetDirty(layout); EditorUtility.SetDirty(ui); EditorUtility.SetDirty(ui.InventoryView);
        }

        private static void BuildShop(MechanicsSandboxUI ui)
        {
            var content = Rect(ui.Window.transform, "ShopContent"); Stretch(content);
            content.SetSiblingIndex(1);
            var view = content.GetComponent<SandboxShopView>() ?? content.gameObject.AddComponent<SandboxShopView>();
            view.Balance = Text(content, "Balance", "", 16, 420, 23, 166, 26);
            view.Balance.alignment = TextAlignmentOptions.TopRight;
            view.Descriptions = new TMP_Text[5];
            string[] names = { "Вводный учебник", "Перекус", "Энергетик", "Курс тренировок", "Практикум общения" };
            string[] descriptions = { "Опыт интеллекта после чтения", "До 20 энергии", "Временная энергия",
                "Бонус к трём тренировкам", "Опыт харизмы после чтения" };
            int[] prices = { 60, 20, SandboxState.EnergyDrinkPrice, SandboxState.TrainingCoursePrice, SandboxState.CommunicationGuidePrice };
            for (int i = 0; i < 5; i++)
            {
                var row = Rect(content, "Product" + i); Place(row, 20, 70 + i * 52, 600, 48);
                Icon(row, "Icon", WalnutUiAssets.Items[i], 0, 2, 40);
                Text(row, "Name", names[i], 17, 52, 0, 350, 23);
                view.Descriptions[i] = Text(row, "Description", descriptions[i], 13, 52, 25, 358, 21);
                view.Descriptions[i].color = Muted;
                var price = Text(row, "Price", prices[i].ToString(), 18, 432, 9, 48, 27);
                price.alignment = TextAlignmentOptions.TopRight;
                var line = Rect(row, "Divider"); Place(line, 0, 49, 600, 1);
                var image = Component<UnityEngine.UI.Image>(line); image.color = new Color(.60f, .52f, .40f, .38f); image.raycastTarget = false;
            }
            ui.ShopView = view; content.gameObject.SetActive(false); EditorUtility.SetDirty(view);
        }

        private static void ConfigureInventory(SandboxInventoryView view)
        {
            var area = (RectTransform)view.transform; Place(area, 0, 0, 720, 432);
            var slots = new[] { view.BookSlot, view.SnackSlot, view.DrinkSlot, view.CourseSlot, view.GuideSlot };
            var icons = new[] { view.BookIcon, view.SnackIcon, view.DrinkIcon, view.CourseIcon, view.GuideIcon };
            var labels = new[] { view.BookLabel, view.SnackLabel, view.DrinkLabel, view.CourseLabel, view.GuideLabel };
            var counts = new[] { view.BookCount, view.SnackCount, view.DrinkCount, view.CourseCount, view.GuideCount };
            for (int i = 0; i < slots.Length; i++)
            {
                Place((RectTransform)slots[i].transform, 20 + i % 3 * 98, 72 + i / 3 * 98, 90, 90);
                Inset((RectTransform)slots[i].transform, .36f); slots[i].targetGraphic = slots[i].GetComponent<UnityEngine.UI.Image>();
                var colors = slots[i].colors; colors.normalColor = Color.white; colors.highlightedColor = new Color(1, .94f, .82f);
                colors.selectedColor = Color.white; colors.disabledColor = Color.white; slots[i].colors = colors;
                var outline = slots[i].GetComponent<UnityEngine.UI.Outline>() ?? slots[i].gameObject.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = new Color(.68f, .57f, .42f, .4f); outline.effectDistance = new Vector2(1, -1);
                icons[i].sprite = WalnutUiAssets.Items[i]; icons[i].material = WalnutUiAssets.IconMaterial;
                CenterImage(icons[i], 18, 10, 54, 54);
                Place(labels[i].rectTransform, 3, 67, 84, 20); labels[i].fontSize = 12;
                Place(counts[i].rectTransform, 57, 5, 28, 18); counts[i].fontSize = 12;
            }
            for (int i = 5; i < 9; i++)
            {
                var empty = Rect(area, "EmptySlot" + i);
                Place(empty, 20 + i % 3 * 98, 72 + i / 3 * 98, 90, 90); Inset(empty, .28f);
                empty.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            }
            Place(view.Feedback.rectTransform, 20, 372, 286, 54); view.Feedback.fontSize = 13;
            var details = (RectTransform)view.ItemName.transform.parent;
            Place(details, 326, 72, 374, 358); Inset(details, .14f);
            Place(view.Category.rectTransform, 16, 12, 342, 20); view.Category.fontSize = 13;
            Place(view.ItemName.rectTransform, 16, 37, 342, 34); view.ItemName.fontSize = 21;
            CenterImage(view.PreviewIcon, 16, 82, 64, 64); view.PreviewIcon.material = WalnutUiAssets.IconMaterial;
            Place(view.Description.rectTransform, 94, 81, 264, 114); view.Description.fontSize = 15;
            var effect = (RectTransform)view.Effect.transform.parent; Place(effect, 16, 206, 342, 74); Inset(effect, .24f);
            Place(view.Effect.rectTransform, 10, 10, 322, 54); view.Effect.fontSize = 14;
            Place((RectTransform)view.UseButton.transform, 16, 296, 342, 34); WoodButton(view.UseButton, 16);
        }

        public static void ConfigurePrototype(PrototypeUI ui)
        {
            Prepare();
            if (ui == null || ui.MoneyValue == null) throw new InvalidOperationException("Incomplete campus UI.");
            PreserveFonts(ui.transform);
            var top = (RectTransform)ui.Header.transform.parent;
            var resources = ui.transform.Find("Hud/Resources");
            Place(top, 16, 16, 438, 68); Card(top, .70f);
            Place(ui.Header.rectTransform, 12, 7, 122, 29); ui.Header.fontSize = 22;
            Place(ui.Status.rectTransform, 12, 42, 122, 19); ui.Status.fontSize = 12;
            TMP_Text[] values = { ui.MoneyValue, ui.EnergyValue, ui.StudyValue };
            string[] names = { "MoneyCaption", "EnergyCaption", "StudyCaption" };
            float[] xs = { 146, 236, 354 };
            for (int i = 0; i < values.Length; i++)
            {
                var caption = resources != null ? resources.Find(names[i]) : null;
                if (caption == null) caption = top.Find(names[i]);
                Reparent(values[i].transform, top);
                Place(values[i].rectTransform, xs[i], 26, i == 1 ? 108 : 74, 28); values[i].fontSize = i == 1 ? 19 : 21;
                if (caption != null)
                {
                    Reparent(caption, top); Place((RectTransform)caption, xs[i], 7, i == 1 ? 108 : 74, 17);
                    caption.GetComponent<TMP_Text>().fontSize = 10;
                }
            }
            Reparent(ui.EnergyBar.transform, top); Place((RectTransform)ui.EnergyBar.transform, 236, 57, 100, 5);
            if (resources != null) resources.gameObject.SetActive(false);
            var quest = (RectTransform)ui.QuestStatus.transform.parent;
            Place(quest, 16, 92, 376, 34); Card(quest, .60f);
            Place(ui.QuestStatus.rectTransform, 10, 6, 312, 23); ui.QuestStatus.fontSize = 14;
            var journal = quest.Find("Journal").GetComponent<UnityEngine.UI.Button>();
            Place((RectTransform)journal.transform, 332, 4, 34, 26); WoodButton(journal, 13);
            Card((RectTransform)ui.PromptCard.transform, .62f);
            ((RectTransform)ui.PromptCard.transform).sizeDelta = new Vector2(440, 34);
            Place(ui.Prompt.rectTransform, 10, 6, 420, 24); ui.Prompt.fontSize = 15;
            var feedback = (RectTransform)ui.Feedback.transform.parent;
            feedback.sizeDelta = new Vector2(540, 48); Card(feedback, .68f);
            Place(ui.Feedback.rectTransform, 12, 6, 516, 38); ui.Feedback.fontSize = 13;
            ConfigureMinimap(ui);
            ui.ModalBackdrop.GetComponent<UnityEngine.UI.Image>().color = new Color(.08f, .06f, .04f, .08f);
            var dialog = (RectTransform)ui.DialogPanel.transform;
            dialog.sizeDelta = new Vector2(720, 480); Card(dialog, .79f, true);
            var captionText = dialog.Find("Caption"); if (captionText != null) Place((RectTransform)captionText, 20, 12, 680, 18);
            Place(ui.DialogTitle.rectTransform, 20, 36, 680, 36); ui.DialogTitle.fontSize = 24;
            var divider = dialog.Find("Divider"); if (divider != null) Place((RectTransform)divider, 20, 78, 680, 1);
            Place(ui.DialogBody.rectTransform, 20, 90, 680, 288); ui.DialogBody.fontSize = 17;
            Place((RectTransform)ui.PrimaryButton.transform, 20, 428, 330, 34); WoodButton(ui.PrimaryButton, 16);
            Place((RectTransform)ui.CancelButton.transform, 370, 428, 330, 34); WoodButton(ui.CancelButton, 16);
            if (ui.SleepOption != null) { Place((RectTransform)ui.SleepOption.transform, 20, 386, 680, 32); WoodButton(ui.SleepOption, 15); }
            StyleSelection(ui.SelectionPanel); EditorUtility.SetDirty(ui);
        }

        private static void ConfigureMinimap(PrototypeUI ui)
        {
            var map = ui.GetComponentInChildren<CampusMinimap>(true);
            if (map == null) return;
            var panel = (RectTransform)map.transform; panel.sizeDelta = new Vector2(168, 220); Card(panel, .64f);
            Place((RectTransform)panel.Find("Title"), 10, 6, 116, 21);
            Place((RectTransform)panel.Find("North"), 132, 7, 28, 18);
            Place(map.MapArea, 14, 32, 140, 140);
            string[] names = { "Sasha", "Bed", "Noticeboard", "StudyDesk" };
            for (int i = 0; i < names.Length; i++)
            {
                var marker = (RectTransform)map.MapArea.Find(names[i] + "Marker");
                var landmark = GameObject.Find(names[i]);
                marker.anchoredPosition = CampusMinimap.WorldToMapPosition(landmark.transform.position, map.WorldBounds, new Rect(0, -140, 140, 140));
                var legend = panel.Find("Legend" + i).GetComponent<TMP_Text>();
                Place(legend.rectTransform, 10 + i % 2 * 76, 180 + i / 2 * 18, 76, 18); legend.fontSize = 11;
            }
        }

        public static void StyleSelection(GameObject panel)
        {
            if (panel == null) return;
            Prepare(); PreserveFonts(panel.transform); Card((RectTransform)panel.transform, .82f, true);
            foreach (var button in panel.GetComponentsInChildren<UnityEngine.UI.Button>(true)) WoodButton(button, 17);
        }

        private static void PreserveFonts(Transform root)
        {
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                bool light = text.font != null && text.font.name.Contains("Light");
                text.font = light ? heading : body;
                var color = text.color; color.a = 1; text.color = color;
            }
        }

        private static void Card(RectTransform rect, float opacity, bool ornate = false)
        {
            Inset(rect, opacity);
            var frame = Rect(rect, "WalnutBorder"); Stretch(frame); frame.SetAsFirstSibling();
            var image = Component<UnityEngine.UI.Image>(frame); image.sprite = WalnutUiAssets.Frame;
            image.type = UnityEngine.UI.Image.Type.Sliced; image.pixelsPerUnitMultiplier = ornate ? 7 : 13;
            image.color = new Color(1, 1, 1, .87f); image.raycastTarget = false;
            frame.gameObject.SetActive(true);
        }

        private static void Inset(RectTransform rect, float opacity)
        {
            var image = Component<UnityEngine.UI.Image>(rect); image.sprite = rounded; image.type = UnityEngine.UI.Image.Type.Sliced;
            image.color = new Color(48 / 255f, 36 / 255f, 29 / 255f, opacity);
            var oldBorder = rect.Find("WalnutBorder"); if (oldBorder != null) oldBorder.gameObject.SetActive(false);
        }

        private static void WoodButton(UnityEngine.UI.Button button, int fontSize)
        {
            var image = button.GetComponent<UnityEngine.UI.Image>();
            image.sprite = WalnutUiAssets.Button; image.type = UnityEngine.UI.Image.Type.Sliced; image.pixelsPerUnitMultiplier = 8;
            image.color = Color.white; image.raycastTarget = true; button.targetGraphic = image;
            var colors = button.colors; colors.normalColor = new Color(1, 1, 1, .90f);
            colors.highlightedColor = new Color(1, .96f, .87f, 1); colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.73f, .68f, .60f, 1); colors.disabledColor = new Color(.62f, .62f, .62f, .65f);
            colors.fadeDuration = .12f; button.colors = colors;
            var text = button.GetComponentInChildren<TMP_Text>(true);
            if (text == null) return;
            text.font = body; text.fontSize = fontSize; text.color = Ink; text.alignment = TextAlignmentOptions.Center;
            Stretch(text.rectTransform); text.margin = new Vector4(8, 3, 8, 3);
        }

        private static void Reparent(Transform child, Transform parent)
        {
            var previous = parent.Find(child.name);
            if (previous != null && previous != child) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            child.SetParent(parent, false);
        }

        private static TMP_Text Text(Transform parent, string name, string value, int size, float x, float y, float width, float height)
        {
            var rect = Rect(parent, name); Place(rect, x, y, width, height);
            var text = Component<TextMeshProUGUI>(rect); text.font = body; text.fontSize = size; text.color = Ink;
            text.text = value; text.raycastTarget = false; text.enableAutoSizing = false; return text;
        }

        private static void Icon(Transform parent, string name, Sprite sprite, float x, float y, float size)
        {
            var rect = Rect(parent, name); var image = Component<UnityEngine.UI.Image>(rect);
            image.sprite = sprite; image.material = WalnutUiAssets.IconMaterial; CenterImage(image, x, y, size, size);
            image.color = Color.white; image.raycastTarget = false;
        }

        private static void CenterImage(UnityEngine.UI.Image image, float x, float y, float width, float height)
        {
            Place(image.rectTransform, x, y, width, height); image.rectTransform.pivot = new Vector2(.5f, .5f);
            image.rectTransform.anchoredPosition = new Vector2(x + width / 2, -y - height / 2); image.preserveAspect = true;
        }

        private static RectTransform Rect(Transform parent, string name)
        {
            var rect = parent.Find(name) as RectTransform;
            if (rect != null) return rect;
            rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false); return rect;
        }
        private static T Component<T>(RectTransform rect) where T : Component => rect.GetComponent<T>() ?? rect.gameObject.AddComponent<T>();
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
        }
        private static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static Color Hex(string value) { ColorUtility.TryParseHtmlString("#" + value, out var color); return color; }
    }
}
