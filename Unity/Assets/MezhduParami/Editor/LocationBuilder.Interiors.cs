using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MezhduParami.Editor
{
    public static partial class LocationBuilder
    {
        private const string Parts = Root + "Art/CityParts/";

        // Upgrade the existing city in place, keeping unrelated scene objects and IDs.
        public static void InstallCityLayers()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save the current scene and exit Play Mode first.");
            var scene = EditorSceneManager.OpenScene(PrototypeSceneBuilder.ScenePath);
            var city = scene.GetRootGameObjects().Single(r => r.name == "CityEnvironment").GetComponent<WorldZone>();
            if (city.TryGetComponent<CityInteriors>(out _))
                throw new InvalidOperationException("City layers are already installed.");
            FitCity(city, Object.FindFirstObjectByType<PrototypeUI>());
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Save failed.");
            AssetDatabase.SaveAssets();
        }

        private static void FitCity(WorldZone city, PrototypeUI ui)
        {
            var lens = ui.FollowCamera.GetComponent<Camera>();
            lens.orthographicSize = 6f;
            EditorUtility.SetDirty(lens);
            city.Map.sharedMaterial.SetFloat("_Detail", .52f);
            EditorUtility.SetDirty(city.Map.sharedMaterial);
            ConfigureParts();
            Assemble(city);
        }

        public static void ConfigureParts()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Parts.TrimEnd('/') }))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 1 / Scale;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }

        }

        private static void Assemble(WorldZone city)
        {
            var layout = city.transform.Find("CampusObstacles");
            var layers = new GameObject("City artwork").transform;
            layers.SetParent(city.transform, false);

            SpriteRenderer Art(string name, float x, float y, float w, float h, int order, Transform parent = null)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Parts + name + ".png");
                if (sprite == null) throw new InvalidOperationException("Missing " + name);
                var view = new GameObject(name).AddComponent<SpriteRenderer>();
                view.transform.SetParent(parent ?? layers, false);
                view.transform.position = Point(x,y);
                view.transform.localScale = new Vector3(w / sprite.rect.width, h / sprite.rect.height, 1);
                view.sprite = sprite;
                view.sortingOrder = order;
                view.sharedMaterial = city.Map.sharedMaterial;
                return view;
            }

            Rect Area(int x, int y, int right, int bottom) =>
                new Rect(Point(x, bottom), new Vector2(right - x, bottom - y) * Scale);

            CityInteriors.Room Room(string title, string sign, string front, int l, int t, int r, int b, int threshold)
            {
                var facade = Art(front, (l+r)/2f, (t+b)/2f, r-l, b-t, 400);
                var plate = layout.Find("Sign " + sign).gameObject;
                plate.SetActive(false);
                return new CityInteriors.Room
                {
                    Title = title, Facade = facade.gameObject, Sign = plate,
                    Frame = Area(l,t,r,threshold + 30),
                    Inside = Area(l,t+8,r,threshold)
                };
            }

            var interiors = city.gameObject.AddComponent<CityInteriors>();
            interiors.Rooms = new[]
            {
                Room("Книжный", "Магазин", "BooksFront", 90,116,458,381,435),
                Room("Продукты", "Продукты", "MarketFront", 458,116,796,381,435),
                Room("Кафе", "Кафе", "CafeFront", 796,116,1165,381,435),
                Room("Копицентр", "Работа", "CopyFront", 86,637,418,883,940)
            };

            // Floor pieces remain on the map when their independent furniture moves.
            var floor = new GameObject("Floor inlays").transform;
            floor.SetParent(layers, false);
            void Floor(string name, int l, int t, int r, int b, int strips = 1)
            {
                float width = (float)(r-l) / strips;
                for (int i = 0; i < strips; i++)
                    Art(name, l + width * (i+.5f), (t+b)/2f, width+.25f, b-t, -1800, floor);
            }
            Floor("Boards",178,232,249,349,2);
            Floor("Boards",290,232,366,349,2);
            Floor("Tiles",564,228,689,358,5);
            Floor("StudioFloor",235,753,340,833,3);
            Floor("CafeFloor",840,240,921,360,3);

            // Keep each interactive object's identity, prompt, sprite and solid footprint together.
            void Furnish(Transform item, string sprite, float width, float height, float dy, float foot)
            {
                var pos = item.position;
                var view = Art(sprite, Side/2 + pos.x/Scale, Side/2 - pos.y/Scale + dy, width,height,0,item);
                view.gameObject.AddComponent<PropDepth>().FootOffset = foot * Scale;
            }
            void Counter(string name, string sprite, string sign, float width, float height, float dy)
            {
                var item = layout.Find(name);
                Furnish(item, sprite, width,height,dy,height/2 - 5);
                layout.Find("Sign " + sign).SetParent(item, true);
            }
            Counter("Bookshop","BookDisplay","Магазин",64,107,-1);
            Counter("Grocery","Produce","Продукты",112,123,-1);
            Counter("CopyDesk","CopyTable","Работа",105,79,-1);

            void Separate(string group, int cx, int cy, string sprite, int width, int height, int dy = 0)
            {
                var box = layout.Find(group).GetComponents<BoxCollider2D>()
                    .Single(c => Vector2.Distance(c.offset, Point(cx,cy)) < Scale);
                var item = new GameObject(sprite + " " + cx + "-" + cy).transform;
                item.SetParent(layers,false);
                item.position = box.offset;
                item.gameObject.AddComponent<BoxCollider2D>().size = box.size;
                Object.DestroyImmediate(box);
                Furnish(item, sprite,width,height,dy,height/2 - 4);
            }
            Separate("Bookcases and reading corner",326,291,"BookDisplay",64,107);
            Separate("Cafe",882,271,"CafeSet",75,54,-3);
            Separate("Cafe",882,331,"CafeSet",75,54,-3);
            foreach (int x in new[] { 777, 968, 701, 1042 })
            {
                int y = x == 777 || x == 968 ? 702 : 863;
                Floor("Lawn", x-37, y-21, x+37, y+21);
                Separate("Park benches and planters",x,y,"Bench",70,39,-1);
            }
            foreach (var (x,y) in new[] { (1187,745), (687,949) })
            {
                var trunk = layout.Find("Trees, shrubs and lamps").GetComponents<CircleCollider2D>()
                    .Single(c => Vector2.Distance(c.offset, Point(x,y)) < Scale);
                var tree = new GameObject("Linden " + x).transform;
                tree.SetParent(layers,false);
                tree.position = trunk.offset;
                tree.gameObject.AddComponent<CircleCollider2D>().radius = 13 * Scale;
                Object.DestroyImmediate(trunk);
                Furnish(tree,"Linden",88,98,-42,42);
            }
            FinishCity(city);
        }

        public static void FinishCity(WorldZone city)
        {
            // Keep the solid shop emblem separate from the translucent fabric below it.
            city.Awnings = new[]
            {
                new RectInt(209,381,138,41), new RectInt(558,381,156,41),
                new RectInt(894,381,157,41), new RectInt(197,883,162,44)
            };
            city.ShopSigns = new[]
            {
                new RectInt(245,363,66,18), new RectInt(604,363,66,18),
                new RectInt(942,363,66,18), new RectInt(239,867,79,16)
            };
            var walnut = AssetDatabase.LoadAssetAtPath<Sprite>(Parts + "Walnut.png");
            foreach (var view in city.transform.Find("City artwork/Floor inlays").GetComponentsInChildren<SpriteRenderer>(true))
            {
                float x = view.transform.position.x / Scale + Side / 2;
                if (view.name == "Boards" && (x < 210 || x > 330))
                {
                    float width = view.sprite.bounds.size.x * view.transform.localScale.x;
                    view.sprite = walnut;
                    var size = view.transform.localScale;
                    size.x = width / walnut.bounds.size.x;
                    view.transform.localScale = size;
                }
                if (view.name == "CafeFloor")
                {
                    view.transform.localScale = new Vector3(27.25f / view.sprite.rect.width, 1, 1);
                    if (x < 867) view.color = new Color(.8f, .8f, .85f);
                }
            }
        }
    }
}
