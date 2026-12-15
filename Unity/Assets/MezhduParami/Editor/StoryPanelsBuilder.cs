using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MezhduParami.Editor
{
    public static class StoryPanelsBuilder
    {
        [MenuItem("Между парами/Обновить рюкзак и навыки")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save the current scene first.");
            var scene = EditorSceneManager.OpenScene(PrototypeSceneBuilder.ScenePath);
            var ui = Object.FindFirstObjectByType<PrototypeUI>();
            var sandbox = EditorSceneManager.OpenScene(MechanicsSandboxBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                var source = Object.FindFirstObjectByType<MechanicsSandboxUI>();
                if (ui.ItemWindow != null) Object.DestroyImmediate(ui.ItemWindow.gameObject);
                if (ui.Skills != null) Object.DestroyImmediate(ui.Skills.gameObject);
                if (ui.BagButton != null) Object.DestroyImmediate(ui.BagButton.gameObject);
                if (ui.SkillsButton != null) Object.DestroyImmediate(ui.SkillsButton.gameObject);

                var window = Object.Instantiate(source.Window, ui.transform, false);
                window.name = "StoryItems";
                var backing = new Color32(48, 36, 29, 247);
                window.GetComponent<Image>().color = backing;
                var panel = window.AddComponent<SandboxWindowPresentation>();
                panel.Window = (RectTransform)window.transform;
                T Copy<T>(T original) where T : Component
                {
                    string path = AnimationUtility.CalculateTransformPath(original.transform, source.Window.transform);
                    return window.transform.Find(path).GetComponent<T>();
                }
                panel.Title = Copy(source.Title);
                panel.Body = Copy(source.Body);
                panel.CloseButton = Copy(source.CloseButton);
                panel.Choices = source.Choices.Select(button => Copy(button)).ToArray();
                ui.ItemWindow = panel;
                ui.Bag = Copy(source.InventoryView);
                ui.Shop = Copy(source.ShopView);
                window.SetActive(false);

                ui.Skills = Object.Instantiate(source.CharacterView, ui.transform, false);
                ui.Skills.name = "StorySkills";
                ui.Skills.GetComponent<Image>().color = backing;
                var rect = (RectTransform)ui.Skills.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
                rect.anchoredPosition = Vector2.zero;
                ui.Skills.gameObject.SetActive(false);
                ui.BagButton = Shortcut(source.InventoryButton, ui, "I  Рюкзак", -16);
                ui.SkillsButton = Shortcut(source.SkillsButton, ui, "C  Навыки", -138);
                EditorUtility.SetDirty(ui);
            }
            finally { EditorSceneManager.CloseScene(sandbox, true); }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Story scene not saved.");
        }

        private static Button Shortcut(Button source, PrototypeUI ui, string label, int x)
        {
            var button = Object.Instantiate(source, ui.transform, false);
            button.name = source.name;
            var rect = (RectTransform)button.transform;
            rect.SetSiblingIndex(ui.ModalBackdrop.transform.GetSiblingIndex());
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 0);
            rect.anchoredPosition = new Vector2(x, 14);
            rect.sizeDelta = new Vector2(114, 34);
            button.GetComponentInChildren<TMP_Text>(true).text = label;
            button.gameObject.SetActive(false);
            return button;
        }
    }
}
