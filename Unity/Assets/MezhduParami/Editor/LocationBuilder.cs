using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MezhduParami.Editor
{
    // All layout coordinates are pixels measured from the top left of each illustration.
    public static partial class LocationBuilder
    {
        private const string Root = "Assets/MezhduParami/";
        private const float Side = 1254;
        private const float Scale = 40.96f / Side;
        private static Vector2 Point(float x, float y) => new Vector2(x - Side / 2, Side / 2 - y) * Scale;

        [MenuItem("Между парами/Обновить три локации")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save the current scene and exit Play Mode first.");
            CharacterArtIntegration.ConfigureCharacterTextures();
            var scene = EditorSceneManager.OpenScene(PrototypeSceneBuilder.ScenePath);
            var ui = Object.FindFirstObjectByType<PrototypeUI>();
            var campusRoot = GameObject.Find("CampusEnvironment");
            var oldLayout = campusRoot.transform.Find("CampusObstacles");
            if (oldLayout != null) Object.DestroyImmediate(oldLayout.gameObject);
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "AcademicEnvironment" || root.name == "CityEnvironment")
                    Object.DestroyImmediate(root);

            var campus = new Layout(campusRoot, "campus", "Общежитие", "Dorm",
                "Саша у входа. На востоке — путь в корпус, на юге — автобус в город. E — действие.");
            var academic = new Layout(new GameObject("AcademicEnvironment"), "academic", "Учебный корпус", "Academic",
                "Вверху — аудитории, справа от холла — столовая. Выход к общежитию на юге.");
            var city = new Layout(new GameObject("CityEnvironment"), "city", "Город", "City",
                "Вдоль площади — магазины и кафе. В копицентре есть работа. Автобус обратно внизу слева.");

            var study = AssetDatabase.LoadAssetAtPath<ActivityDefinition>(Root + "Data/study.asset");
            var work = AssetDatabase.LoadAssetAtPath<ActivityDefinition>(Root + "Data/work_simple.asset");
            var textbook = Textbook();
            BuildCampus(campus, academic.Zone, city.Zone);
            BuildAcademic(academic, campus.Zone, study);
            BuildCity(city, campus.Zone, work, textbook);
            Signs(campus, academic, city, ui.Feedback.font);
            academic.Zone.gameObject.SetActive(false);
            city.Zone.gameObject.SetActive(false);

            ui.Zone = campus.Zone;
            ui.WakeUpPosition = Point(458, 220);
            ui.Player.transform.position = Point(470, 455);
            ui.FollowCamera = Camera.main.GetComponent<CampusCamera>();
            ui.Minimap = ui.GetComponentInChildren<CampusMinimap>(true);
            BindMinimap(ui.Minimap, campus.Zone);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save story scene.");
            AssetDatabase.SaveAssets();
        }

        private static void Signs(Layout campus, Layout academic, Layout city, TMP_FontAsset font)
        {
            var sample = campus.Zone.transform.Find("САША");
            void Style(Transform plate, string title, float width)
            {
                var background = plate.GetComponent<SpriteRenderer>();
                background.size = new Vector2(width, .36f);
                background.color = new Color32(54, 36, 26, 220);
                var label = plate.GetComponentInChildren<TMP_Text>();
                label.font = font;
                label.fontSize = 2.15f;
                label.text = title;
                label.color = new Color32(255, 235, 184, 255);
                label.rectTransform.sizeDelta = background.size;
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
            void Sign(Layout map, string title, float width, int x, int y)
            {
                var plate = Object.Instantiate(sample, map.Zone.transform.Find("CampusObstacles"), false);
                plate.name = "Sign " + title;
                plate.position = Point(x, y);
                Style(plate, title, width);
            }
            Style(sample, "Саша", 1.05f);
            Style(campus.Zone.transform.Find("КРОВАТЬ"), "Кровать", 1.4f);
            Style(campus.Zone.transform.Find("ПОДРАБОТКА"), "Работа", 1.3f);
            Style(campus.Zone.transform.Cast<Transform>().Single(t => t.name == "СТОЛ / УЧЁБА"), "Учёба", 1.1f);
            Sign(campus, "В корпус", 1.55f, 1192, 834);
            Sign(campus, "В город", 1.5f, 313, 1050);
            Sign(academic, "Лекция", 1.4f, 234, 310);
            Sign(academic, "Лабораторная", 2.22f, 725, 294);
            Sign(academic, "Практика", 1.65f, 895, 303);
            Sign(academic, "Семинар", 1.52f, 242, 650);
            Sign(academic, "Столовая", 1.65f, 958, 534);
            Sign(academic, "К общежитию", 2.24f, 612, 1115);
            Sign(city, "Учебник", 1.5f, 216, 259);
            Sign(city, "Продукты", 1.65f, 625, 249);
            Sign(city, "Кафе", 1.05f, 1015, 216);
            Sign(city, "Работа", 1.4f, 290, 779);
            Sign(city, "К общежитию", 2.24f, 215, 1051);
        }

        private static ActivityDefinition Textbook()
        {
            const string path = Root + "Data/city_textbook.asset";
            var book = AssetDatabase.LoadAssetAtPath<ActivityDefinition>(path);
            if (book != null) return book;
            book = ScriptableObject.CreateInstance<ActivityDefinition>();
            book.Id = "city.textbook";
            book.Title = "Книжный • вводный учебник";
            book.Description = "Купить учебник и сразу прочитать его в зале. Опыт за эту книгу начисляется один раз.";
            book.MoneyDelta = -60;
            book.EnergyDelta = -15;
            book.IntelligenceExperience = 3;
            AssetDatabase.CreateAsset(book, path);
            return book;
        }

        private static Sprite MapSprite(string name)
        {
            string path = Root + "Art/Locations/" + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 1 / Scale;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null || sprite.rect.size != Vector2.one * Side)
                throw new InvalidOperationException("Check the dimensions of " + path);
            return sprite;
        }

        private static void BindMinimap(CampusMinimap map, WorldZone campus)
        {
            var panel = (RectTransform)map.transform;
            panel.GetComponent<UnityEngine.UI.Image>().color = new Color32(48, 36, 29, 222);
            panel.sizeDelta = new Vector2(180, 240);
            map.ZoneTitle = panel.Find("Title").GetComponent<TMP_Text>();
            map.ZoneTitle.fontSize = 12;
            map.ZoneTitle.rectTransform.sizeDelta = new Vector2(136, 21);
            map.MapArea.anchoredPosition = new Vector2(20, -32);
            string[] names = { "Sasha", "Bed", "Noticeboard", "StudyDesk", "Exit", "Shuttle" };
            map.Markers = new RectTransform[names.Length];
            map.Legends = new TMP_Text[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string key = names[i] + "Marker";
                var marker = (RectTransform)map.MapArea.Find(key);
                var legend = (RectTransform)panel.Find("Legend" + i);
                if (marker == null)
                {
                    marker = Object.Instantiate(map.Markers[i - 4], map.MapArea, false);
                    marker.name = key;
                    marker.Find("Number").GetComponent<TMP_Text>().text = (i + 1).ToString();
                    legend = Object.Instantiate(map.Legends[i - 4].rectTransform, panel, false);
                    legend.name = "Legend" + i;
                }
                legend.anchoredPosition = new Vector2(9 + i % 2 * 83, -180 - i / 2 * 18);
                legend.sizeDelta = new Vector2(83, 18);
                map.Legends[i] = legend.GetComponent<TMP_Text>();
                map.Legends[i].fontSize = 11;
                map.Markers[i] = marker;
            }
            map.PlayerMarker.SetAsLastSibling();
            map.ShowZone(campus, new Rect(-20.48f, -20.48f, 40.96f, 40.96f));
        }

        private sealed class Layout
        {
            public readonly WorldZone Zone;
            private readonly Transform layout;
            private readonly List<WorldZone.Landmark> landmarks = new List<WorldZone.Landmark>();

            public Layout(GameObject root, string id, string title, string map, string directions)
            {
                Zone = root.GetComponent<WorldZone>() ?? root.AddComponent<WorldZone>();
                Zone.Id = id;
                Zone.Title = title;
                Zone.Directions = directions;
                layout = Child(root.transform, "CampusObstacles").transform;
                var backdrop = root.transform.Find("CampusMap");
                Zone.Map = backdrop != null ? backdrop.GetComponent<SpriteRenderer>()
                    : Child(root.transform, "CampusMap").AddComponent<SpriteRenderer>();
                Zone.Map.sprite = MapSprite(map);
                Zone.Map.transform.localScale = Vector3.one;
                Zone.Map.sortingOrder = -2000;
                Zone.Map.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "Art/Locations/PixelMap.mat");
                if (Zone.Map.sharedMaterial == null) throw new InvalidOperationException("Missing PixelMap material.");
            }

            private static GameObject Child(Transform parent, string name)
            {
                var child = new GameObject(name);
                child.transform.SetParent(parent, false);
                return child;
            }

            public void Mark(string caption, Transform target)
            {
                landmarks.Add(new WorldZone.Landmark { Caption = caption, Target = target });
                Zone.Landmarks = landmarks.ToArray();
            }

            public void Boxes(string name, params (int left, int top, int right, int bottom)[] rects)
            {
                var group = Child(layout, name);
                foreach (var r in rects)
                {
                    var collider = group.AddComponent<BoxCollider2D>();
                    collider.offset = Point((r.left + r.right) / 2f, (r.top + r.bottom) / 2f);
                    collider.size = new Vector2(r.right - r.left, r.bottom - r.top) * Scale;
                }
            }

            public void Circles(string name, params (int x, int y, int radius)[] circles)
            {
                var group = Child(layout, name);
                foreach (var c in circles)
                {
                    var collider = group.AddComponent<CircleCollider2D>();
                    collider.offset = Point(c.x, c.y);
                    collider.radius = c.radius * Scale;
                }
            }

            public WorldInteraction Place(string name, string id, string caption, int x, int y, int width, int height,
                ActivityDefinition activity = null, bool trigger = false)
            {
                var obj = Child(layout, name);
                obj.transform.position = Point(x, y);
                var box = obj.AddComponent<BoxCollider2D>();
                box.size = new Vector2(width, height) * Scale;
                box.isTrigger = trigger;
                var interaction = obj.AddComponent<WorldInteraction>();
                interaction.Id = id;
                interaction.DisplayName = caption;
                interaction.Activity = activity;
                return interaction;
            }

            public void Exit(string id, string label, string legend, int x, int y, int width, int height,
                WorldZone destination, int arrivalX, int arrivalY)
            {
                var exit = Place(id, id, label, x, y, width, height, trigger: true);
                exit.Destination = destination;
                exit.Arrival = Point(arrivalX, arrivalY);
                Mark(legend, exit.transform);
            }

            public Transform Existing(string name, string sign, int x, int y, int width, int height, int signY)
            {
                var obj = Zone.transform.Find(name);
                obj.position = Point(x, y);
                var box = obj.GetComponent<BoxCollider2D>();
                box.size = new Vector2(width, height) * Scale;
                box.isTrigger = false;
                // A label can contain a slash, which Transform.Find treats as a path separator.
                Zone.transform.Cast<Transform>().Single(child => child.name == sign).position = Point(x, signY);
                return obj;
            }
        }
    }
}
