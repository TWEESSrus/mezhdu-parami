using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace MezhduParami.Editor
{
    public static class DemoBuildBuilder
    {
        public const string MenuPath = "Assets/MezhduParami/Scenes/DemoMenu.unity";
        private static TMP_FontAsset font, titleFont;

        [MenuItem("Между парами/Создать меню демоверсии")]
        public static void CreateMenu()
        {
            if (EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Stop Play Mode and save the active scene first.");
            WalnutUiAssets.Ensure();
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/MezhduParami/Fonts/Interface/MellowPixelRegularSDF.asset");
            titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/MezhduParami/Fonts/Interface/MellowPixelLightSDF.asset");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("MenuCamera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>(); camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.13f, .10f, .08f); camera.orthographic = true; cameraObject.tag = "MainCamera";
            var root = new GameObject("DemoMenuUI", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var background = Rect(root.transform, "Campus", 0, 0, 1280, 720);
            background.anchorMin = Vector2.zero; background.anchorMax = Vector2.one; background.offsetMin = background.offsetMax = Vector2.zero;
            var picture = background.gameObject.AddComponent<UnityEngine.UI.Image>();
            picture.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MezhduParami/Art/Locations/Dorm.png");
            background.pivot = new Vector2(.5f, .5f);
            var fitter = background.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            fitter.aspectRatio = 1;
            fitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            picture.color = new Color(.5f, .46f, .40f, .6f); picture.raycastTarget = false;
            var panel = Rect(root.transform, "Menu", 0, 0, 540, 452);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f); panel.anchoredPosition = Vector2.zero;
            var backing = panel.gameObject.AddComponent<UnityEngine.UI.Image>(); backing.color = new Color(.188f, .141f, .114f, .91f);
            var border = Rect(panel, "Border", 0, 0, 540, 452);
            var frame = border.gameObject.AddComponent<UnityEngine.UI.Image>(); frame.sprite = WalnutUiAssets.Frame;
            frame.type = UnityEngine.UI.Image.Type.Sliced; frame.pixelsPerUnitMultiplier = 7; frame.raycastTarget = false;
            Text(panel, "Title", "Между парами", 36, 28, 24, 484, 50, true);
            Text(panel, "Subtitle", "Демоверсия · текущий этап разработки", 15, 28, 82, 484, 24);
            var menu = root.AddComponent<DemoMenu>();
            menu.ContinueButton = Button(panel, "Continue", "Продолжить", 28, 128, 236, 44);
            menu.StoryButton = Button(panel, "Story", "Новая игра", 276, 128, 236, 44);
            Text(panel, "StoryHint", "Три дня · общежитие, учебный корпус и город", 13, 32, 181, 476, 32);
            menu.StoryHint = panel.Find("StoryHint").GetComponent<TMP_Text>();
            menu.SandboxButton = Button(panel, "Sandbox", "Полигон механик", 28, 225, 484, 44);
            Text(panel, "SandboxHint", "Работы, навыки, магазин, предметы и мини-игры.", 13, 32, 278, 476, 32);
            menu.QuitButton = Button(panel, "Quit", "Выйти из игры", 148, 327, 244, 38);
            Text(panel, "Controls", "Esc в игре — пауза и возврат в меню.\nСюжет сохраняется автоматически. Полигон — отдельно.", 13, 28, 385, 484, 46);
            EditorSceneManager.SaveScene(scene, MenuPath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MenuPath, true),
                new EditorBuildSettingsScene(PrototypeSceneBuilder.ScenePath, true), new EditorBuildSettingsScene(MechanicsSandboxBuilder.ScenePath, true) };
            var story = EditorSceneManager.OpenScene(PrototypeSceneBuilder.ScenePath);
            var ui = UnityEngine.Object.FindFirstObjectByType<PrototypeUI>();
            for (int i = ui.CancelButton.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                UnityEditor.Events.UnityEventTools.RemovePersistentListener(ui.CancelButton.onClick, i);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(ui.CancelButton.onClick, ui.OnSecondary);
            EditorSceneManager.MarkSceneDirty(story); EditorSceneManager.SaveScene(story);
            EditorSceneManager.OpenScene(MenuPath);
            AssetDatabase.SaveAssets();
            Debug.Log("Demo menu ready: story, sandbox, return and quit.");
        }

        public static void BuildWindows()
        {
            CreateMenu();
            string output = Path.GetFullPath("../Builds/MezhduParami-Demo/MezhduParami.exe");
            var args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args, "--demo-build-output");
            if (index >= 0 && index + 1 < args.Length) output = Path.GetFullPath(args[index + 1]);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MenuPath,
                PrototypeSceneBuilder.ScenePath, MechanicsSandboxBuilder.ScenePath }, locationPathName = output,
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            if (result.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Demo build failed: " + result.summary.result);
            Debug.Log("Demo build succeeded: " + output);
        }

        private static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height); return rect;
        }
        private static void Text(Transform parent, string name, string value, int size, float x, float y, float width, float height, bool title = false)
        {
            var rect = Rect(parent, name, x, y, width, height); var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = title ? titleFont : font; text.fontSize = size; text.text = value;
            text.color = new Color32(244, 231, 201, 255); text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
        }
        private static UnityEngine.UI.Button Button(Transform parent, string name, string value, float x, float y, float width, float height)
        {
            var rect = Rect(parent, name, x, y, width, height); var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = WalnutUiAssets.Button; image.type = UnityEngine.UI.Image.Type.Sliced; image.pixelsPerUnitMultiplier = 8;
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = new Color(1, .94f, .82f); colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.7f, .65f, .58f); colors.disabledColor = new Color(.56f, .52f, .46f); button.colors = colors;
            Text(rect, "Label", value, 18, 8, 5, width - 16, height - 10); return button;
        }
    }
}
