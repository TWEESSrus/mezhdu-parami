using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

namespace MezhduParami.Editor
{
    public static class CharacterArtIntegration
    {
        private const string Art = "Assets/MezhduParami/Art/";
        private const string Female = Art + "Player/Female/move/";
        private const string Male = Art + "Player/Male/";
        private static readonly string[] Directions = { "front", "back", "left", "right" };
        private static bool ready;
        private static RuntimeAnimatorController maleController, femaleController;
        private static Sprite maleIdle, femaleIdle, wood, paper;

        [MenuItem("Между парами/Подключить новые образы персонажей")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save the active scene first.");
            AssetDatabase.Refresh();
            EnsureAssets();
            var scene = EditorSceneManager.OpenScene(PrototypeSceneBuilder.ScenePath);
            var prototype = UnityEngine.Object.FindFirstObjectByType<PrototypeUI>();
            ConfigurePlayer(prototype.Player);
            ConfigurePrototypeSelection(prototype);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            scene = EditorSceneManager.OpenScene(MechanicsSandboxBuilder.ScenePath);
            var sandbox = UnityEngine.Object.FindFirstObjectByType<MechanicsSandboxUI>();
            ConfigurePlayer(UnityEngine.Object.FindFirstObjectByType<PlayerMotor>());
            ConfigureSandboxSelection(sandbox);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Character integration complete: two skins, four directions, both scenes.");
        }

        private static void EnsureAssets()
        {
            if (ready) return;
            ConfigureCharacterTextures();
            foreach (string direction in Directions)
            {
                AlignFeet(Female + "walk_" + direction + "_sprites.png");
                AlignFeet(Male + "walk_" + direction + ".png");
            }
            ConfigureTexture(Art + "UI/button.png", new Vector4(24, 18, 24, 18));
            ConfigureTexture(Art + "UI/panel_.png", new Vector4(48, 48, 48, 48));
            wood = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "UI/button.png");
            paper = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "UI/panel_.png");
            maleIdle = Frames(Male + "walk_front.png")[0];
            femaleIdle = Frames(Female + "walk_front_sprites.png")[0];
            string generated = Male + "move";
            if (!AssetDatabase.IsValidFolder(generated)) AssetDatabase.CreateFolder(Male.TrimEnd('/'), "move");
            string controllerPath = generated + "/main_walk_anim_controller.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath)
                ?? AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine = controller.layers[0].stateMachine;
            foreach (string direction in Directions)
            {
                string stateName = "walk_" + direction + "_clip";
                string clipPath = generated + "/" + stateName + ".anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, clipPath); }
                clip.name = stateName;
                clip.frameRate = 12;
                var sprites = Frames(Male + "walk_" + direction + ".png");
                var keys = new ObjectReferenceKeyframe[sprites.Length + 1];
                for (int i = 0; i < keys.Length; i++)
                    keys[i] = new ObjectReferenceKeyframe { time = i / 12f, value = sprites[i % sprites.Length] };
                AnimationUtility.SetObjectReferenceCurve(clip, new EditorCurveBinding { path = "", type = typeof(SpriteRenderer), propertyName = "m_Sprite" }, keys);
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == stateName)
                    ?? machine.AddState(stateName);
                state.motion = clip;
                if (direction == "front") machine.defaultState = state;
                EditorUtility.SetDirty(clip);
                EditorUtility.SetDirty(state);
            }
            maleController = controller;
            femaleController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Female + "main_walk_anim_controller.controller");
            if (femaleController == null || wood == null || paper == null) throw new InvalidOperationException("Missing designer assets.");
            EditorUtility.SetDirty(controller);
            ready = true;
        }

        // The source frames are already pixel art, drawn at 4x. Filter the
        // reduction to the in-game footprint so small steps don't shimmer.
        public static void ConfigureCharacterTextures()
        {
            foreach (string direction in Directions)
            {
                ConfigureTexture(Female + "walk_" + direction + "_sprites.png");
                ConfigureTexture(Male + "walk_" + direction + ".png");
            }
        }

        private static void ConfigureTexture(string path, Vector4? border = null)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing texture " + path);
            bool single = border.HasValue;
            var filter = single ? FilterMode.Point : FilterMode.Trilinear;
            bool changed = importer.filterMode != filter || importer.mipmapEnabled != !single
                || importer.textureCompression != TextureImporterCompression.Uncompressed || !importer.alphaIsTransparency
                || (single && (importer.spriteImportMode != SpriteImportMode.Single || importer.spriteBorder != border.Value));
            if (!changed) return;
            importer.filterMode = filter;
            importer.mipmapEnabled = !single;
            importer.mipmapFilter = TextureImporterMipFilter.BoxFilter;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            if (single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border.Value;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
            }
            importer.SaveAndReimport();
        }

        private static Sprite[] Frames(string path)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
            if (sprites.Length != 8) throw new InvalidOperationException("Expected eight frames: " + path);
            return sprites;
        }

        private static void AlignFeet(string path)
        {
            var importer = AssetImporter.GetAtPath(path);
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null) throw new InvalidOperationException("No sprite provider: " + path);
            provider.InitSpriteEditorDataProvider();
            var capability = provider.GetDataProvider<ISpriteFrameEditCapability>();
            if (capability == null || !capability.GetEditCapability().HasCapability(EEditCapability.EditPivot))
                throw new InvalidOperationException("Importer cannot edit sprite pivots: " + path);
            var rects = provider.GetSpriteRects();
            var pivot = new Vector2(.5f, 0f);
            if (rects.All(r => r.alignment == SpriteAlignment.BottomCenter && r.pivot == pivot)) return;
            foreach (var rect in rects) { rect.alignment = SpriteAlignment.BottomCenter; rect.pivot = pivot; }
            provider.SetSpriteRects(rects);
            provider.Apply();
            importer.SaveAndReimport();
        }

        public static void ConfigurePlayer(PlayerMotor motor)
        {
            EnsureAssets();
            var visual = motor.transform.Find("DesignerHero");
            if (visual == null) visual = new GameObject("DesignerHero", typeof(SpriteRenderer), typeof(Animator)).transform;
            visual.SetParent(motor.transform, false);
            var collider = motor.GetComponent<BoxCollider2D>();
            visual.localPosition = collider != null ? (Vector3)collider.offset : Vector3.zero;
            visual.localScale = Vector3.one * .58104f;
            var sprite = visual.GetComponent<SpriteRenderer>();
            var animator = visual.GetComponent<Animator>();
            foreach (var old in motor.GetComponentsInChildren<SpriteRenderer>()) old.enabled = old == sprite;
            sprite.color = Color.white;
            sprite.sprite = maleIdle;
            sprite.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Art + "PrototypeUnlit.mat");
            animator.runtimeAnimatorController = maleController;
            motor.WalkAnimator = animator;
            var appearance = motor.GetComponent<PlayerAppearance>() ?? motor.gameObject.AddComponent<PlayerAppearance>();
            appearance.Visual = sprite; appearance.Animator = animator;
            appearance.MaleController = maleController; appearance.FemaleController = femaleController;
            appearance.MaleIdle = maleIdle; appearance.FemaleIdle = femaleIdle;
            EditorUtility.SetDirty(appearance); EditorUtility.SetDirty(motor);
        }

        public static void ConfigurePrototypeSelection(PrototypeUI ui)
        {
            EnsureAssets();
            var panel = (RectTransform)ui.SelectionPanel.transform;
            Center(panel, 620, 460); Frame(panel);
            Move(panel.Find("Caption"), 28, 22, 564, 22);
            Move(panel.Find("Title"), 28, 52, 564, 58);
            Move(panel.Find("Description"), 28, 121, 564, 52);
            var hint = panel.Find("ChoiceHint")?.GetComponent<TMP_Text>();
            if (hint != null) hint.text = "Внешность не влияет на навыки и возможности.";
            Move(hint != null ? hint.transform : null, 28, 184, 564, 23);
            Preview(panel, "MalePreview", maleIdle, 58, 220);
            Preview(panel, "FemalePreview", femaleIdle, 352, 220);
            var male = panel.Find("Student").GetComponent<Button>();
            var female = panel.Find("StudentFemale").GetComponent<Button>();
            Place((RectTransform)male.transform, 28, 383, 270, 48); WoodButton(male);
            Place((RectTransform)female.transform, 322, 383, 270, 48); WoodButton(female);
            panel.SetAsLastSibling();
            WalnutUiTheme.StyleSelection(panel.gameObject);
        }

        public static void ConfigureSandboxSelection(MechanicsSandboxUI ui)
        {
            EnsureAssets();
            var panel = Rect(ui.transform, "SkinSelection"); Center(panel, 620, 428); Frame(panel);
            Label(panel, "Caption", "МЕЖДУ ПАРАМИ", 13, 28, 22, 564, 22);
            Label(panel, "Title", "Выбери героя", 30, 28, 54, 564, 46);
            Label(panel, "Description", "Внешность не меняет навыки и ресурсы.", 17, 28, 112, 564, 28);
            Preview(panel, "MalePreview", maleIdle, 58, 159);
            Preview(panel, "FemalePreview", femaleIdle, 352, 159);
            ui.MaleSkinButton = MakeButton(panel, "Male", "Студент", 28, 322, 270, 48);
            ui.FemaleSkinButton = MakeButton(panel, "Female", "Студентка", 322, 322, 270, 48);
            ui.SkinCloseButton = MakeButton(panel, "Close", "Оставить текущий / Esc", 28, 382, 564, 28);
            ui.CharacterSelectionPanel = panel.gameObject;
            ui.CharacterSelectionPanel.SetActive(false);
            panel.SetAsLastSibling();
            EditorUtility.SetDirty(ui);
            WalnutUiTheme.StyleSelection(panel.gameObject);
        }

        private static void Preview(Transform parent, string name, Sprite sprite, float x, float y)
        {
            var rect = Rect(parent, name); Place(rect, x, y, 210, 142);
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x + 105, -y - 71);
            var image = rect.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
            image.sprite = sprite; image.type = Image.Type.Simple; image.preserveAspect = true;
            image.color = Color.white; image.raycastTarget = false;
        }
        private static void Frame(RectTransform rect)
        {
            var image = rect.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
            image.sprite = paper; image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 2;
            image.color = new Color(1, 1, 1, .96f); image.raycastTarget = true;
        }
        private static void WoodButton(Button button)
        {
            var image = button.GetComponent<Image>(); image.sprite = wood; image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1; image.color = new Color(.72f, .66f, .55f, 1);
            image.raycastTarget = true; button.targetGraphic = image;
            var text = button.GetComponentInChildren<TMP_Text>(true);
            text.color = new Color32(255, 242, 214, 255); text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(8, 4); text.rectTransform.offsetMax = new Vector2(-8, -4);
        }
        private static Button MakeButton(Transform parent, string name, string caption, float x, float y, float w, float h)
        {
            var rect = Rect(parent, name); Place(rect, x, y, w, h);
            if (rect.GetComponent<Image>() == null) rect.gameObject.AddComponent<Image>();
            var button = rect.GetComponent<Button>() ?? rect.gameObject.AddComponent<Button>();
            Label(rect, "Label", caption, 18, 8, 4, w - 16, h - 8);
            WoodButton(button);
            return button;
        }
        private static void Label(Transform parent, string name, string caption, int size, float x, float y, float w, float h)
        {
            var rect = Rect(parent, name); Place(rect, x, y, w, h);
            var text = rect.GetComponent<TextMeshProUGUI>() ?? rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/MezhduParami/Fonts/Interface/MellowPixelRegularSDF.asset");
            text.fontSize = size; text.color = new Color32(244, 231, 201, 255);
            text.text = caption; text.raycastTarget = false;
        }
        private static RectTransform Rect(Transform parent, string name)
        {
            var rect = parent.Find(name) as RectTransform;
            if (rect != null) return rect;
            rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); return rect;
        }
        private static void Center(RectTransform rect, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(width, height);
        }
        private static void Move(Transform target, float x, float y, float w, float h)
        { if (target != null) Place((RectTransform)target, x, y, w, h); }
        private static void Place(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h);
        }
    }
}
