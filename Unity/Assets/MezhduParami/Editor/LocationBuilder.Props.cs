using System;
using UnityEditor;
using UnityEngine;

namespace MezhduParami.Editor
{
    public static partial class LocationBuilder
    {
        private static void ConfigureFurniture(string directory, int density)
        {
            foreach (var path in System.IO.Directory.GetFiles(directory, "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = density / Scale;
                importer.mipmapEnabled = true;
                importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Trilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                if (AssetDatabase.WriteImportSettingsIfDirty(importer.assetPath))
                    AssetDatabase.ImportAsset(importer.assetPath);
            }
        }

        // All coordinates use the source illustration's top-left origin. Move a
        // prop's parent in Unity to carry the art, shadow and physical footprint.
        private sealed class Props
        {
            private readonly Transform root;
            private readonly Material material;

            public Props(Layout map, string room)
            {
                root = new GameObject(room).transform;
                root.SetParent(map.Zone.transform.Find("CampusObstacles"),false);
                material = map.Zone.Map.sharedMaterial;
            }

            private SpriteRenderer Art(Transform item, string name, float width, float height, float lift)
            {
                string folder = name == "Linden" || name == "Bench" ? Parts : Furniture;
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(folder + name + ".png");
                if (sprite == null) throw new InvalidOperationException(name);
                var art = new GameObject(name).AddComponent<SpriteRenderer>();
                art.transform.SetParent(item,false);
                art.transform.localPosition = Vector3.up * (lift * Scale);
                art.sprite = sprite;
                art.sharedMaterial = material;
                art.transform.localScale = new Vector3(width*Scale/sprite.bounds.size.x,
                    height*Scale/sprite.bounds.size.y,1);
                return art;
            }

            // Pictures and floor coverings sit flush with the wall or floor.
            public void Decor(string name, int x, int y, int width, int height)
            {
                var art = Art(root,name,width,height,0);
                art.transform.position = Point(x,y);
                art.sortingOrder = -1100;
                art.color = new Color(.90f,.86f,.84f);
            }

            public Transform Place(string name, int x, int y, int width, int height,
                int bodyWidth, int bodyHeight, int lift = 0, bool round = false, Transform existing = null)
            {
                var item = existing;
                if (item == null)
                {
                    item = new GameObject(name + " " + x + "-" + y).transform;
                    item.SetParent(root,false);
                    item.position = Point(x,y);
                    if (round) item.gameObject.AddComponent<CircleCollider2D>().radius = bodyWidth * .5f * Scale;
                    else item.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(bodyWidth,bodyHeight)*Scale;
                }
                var art = Art(item,name,width,height,lift);
                var depth = art.gameObject.AddComponent<PropDepth>();
                depth.FootOffset = (lift + bodyHeight*.31f)*Scale;
                art.sortingOrder = Mathf.RoundToInt((depth.FootOffset - art.transform.position.y)*16);
                return item;
            }

            public void Tree(int x, int y, int width)
            {
                int h = Mathf.RoundToInt(width*1.12f);
                Place("Linden",x,y,width,h,24,24,h/2-9,true);
            }

            public void Bench(int x, int y) => Place("Bench",x,y,70,37,66,29,1);
        }

        private static void DressDorm(Layout campus)
        {
            var gym = new Props(campus,"Gym");
            gym.Place("Weights",263,160,70,50,68,31,7,false,
                campus.Zone.transform.Find("CampusObstacles/Training"));
            gym.Place("GymLockers",328,164,45,58,43,32,13);
            gym.Place("Treadmill",194,220,39,73,36,64,3);
            gym.Place("Treadmill",241,220,39,73,36,64,3);
            gym.Decor("Clock",197,126,27,27);
            gym.Decor("Mat",326,260,50,26);

            var library = new Props(campus,"Reading room");
            foreach (int x in new[] {808,887,966,1045})
                library.Place("Bookcase",x,145,78,67,77,34,2);
            library.Place("ReadingTable",866,226,98,113,98,91,0,false,campus.Zone.transform.Find("StudyDesk"));
            library.Place("ReadingTable",1025,226,98,113,98,91);
            library.Place("Plant",1101,182,32,46,22,22,14,true);
            library.Place("Plant",790,303,31,45,21,21,13,true);

            var corridor = new Props(campus,"Hall amenities");
            corridor.Place("Vending",198,331,40,58,37,35,10);
            corridor.Place("Plant",270,337,29,44,21,21,13,true);
            corridor.Decor("Board",248,304,43,27);

            var beds = new Props(campus,"Student rooms");
            var bed = campus.Zone.transform.Find("Bed");
            beds.Place("RubyBed",404,162,36,77,34,65,0,false,bed);
            beds.Place("BlueBed",529,165,36,77,34,68);
            beds.Place("BlueBed",594,165,36,77,34,68);
            beds.Place("RubyBed",720,165,36,77,34,68);
            foreach (int x in new[] { 408, 524, 598, 717 })
                beds.Place("Desk",x,252,44,48,41,38,4);
            foreach (int x in new[] { 468,656 })
                beds.Place("Wardrobe",x,157,48,62,46,25,17);

            beds.Decor("Landscape",526,119,38,21);
            beds.Decor("Board",598,120,38,22);
            beds.Decor("Landscape",719,119,35,20);
            beds.Decor("Rug",465,212,69,44);
            beds.Decor("Mat",655,259,46,23);

            var lobby = new Props(campus,"Entrance lounge");
            lobby.Decor("Mat",818,630,65,33);
            lobby.Decor("Rug",746,553,106,65);
            lobby.Place("Lockers",787,450,89,61,87,29,13);
            lobby.Place("Planter",689,486,34,52,30,26,13);
            lobby.Place("Sofa",746,513,81,56,74,40,6);
            lobby.Place("TeaTable",746,561,62,39,57,28,2);
            lobby.Place("Sofa",888,527,77,53,71,38,5);
            lobby.Place("Planter",909,467,34,52,30,26,13);
            lobby.Place("Lockers",902,622,59,45,57,32,6);
            lobby.Place("Plant",692,627,32,49,21,21,14,true);

            var computers = new Props(campus,"Computer lounge");
            computers.Place("Plant",974,453,30,45,19,19,14,true);
            computers.Place("ComputerPair",1090,452,93,66,88,49,4);
            computers.Place("ComputerPair",1002,535,86,66,79,49,5);
            computers.Place("ComputerPair",1108,535,86,66,79,49,5);
            computers.Place("Sofa",1002,621,78,50,73,37,5);
            computers.Place("Plant",1126,624,32,48,19,19,14,true);

            var grounds = new Props(campus,"Courtyard");
            grounds.Bench(266,487);
            grounds.Bench(660,814);
            grounds.Bench(1016,773);
            grounds.Bench(1007,976);
            grounds.Tree(1128,1002,94);
            grounds.Place("Boxwood",972,750,36,32,28,28,4,true);
            grounds.Place("Boxwood",1099,1009,36,30,26,26,5,true);
            grounds.Place("Boxwood",1175,1021,59,48,39,39,7,true);
            grounds.Place("Boxwood",221,470,40,33,26,26,5,true);
            foreach (int x in new[] {762,880})
            {
                grounds.Place("Lantern",x,809,22,82,16,16,35,true);
                grounds.Place("Boxwood",x,1006,40,37,29,29,5,true);
            }
            grounds.Place("Flowers",821,1009,86,42,82,27,6);
        }

        private static void DressAcademic(Layout academic, Transform lecture, Transform lab, Transform computer)
        {
            var room = new Props(academic,"Lecture benches");
            foreach (int x in new[] { 233,404 })
            foreach (int y in new[] { 216,268,320 })
                room.Place("LectureBench",x,y,120,46,118,29,0,false,x == 233 && y == 320 ? lecture : null);

            room.Place("Lectern",318,176,77,47,75,31,5);
            var labRows = new Props(academic,"Science stations");
            foreach (int x in new[] { 593,724 })
            foreach (int y in new[] { 230,307 })
                labRows.Place("ScienceBench",x,y,98,63,94,42,3,false,x == 724 && y == 307 ? lab : null);
            var pcRows = new Props(academic,"Computing stations");
            foreach (int x in new[] { 897,1044 })
            foreach (int y in new[] { 209,267,325 })
                pcRows.Place("PCRow",x,y,102,51,98,31,1,false,x == 897 && y == 325 ? computer : null);

            var foyer = new Props(academic,"Foyer details");
            foyer.Decor("Mat",609,678,77,34);
            foyer.Decor("Clock",930,392,20,20);
            var cafe = new Props(academic,"Dining area");
            foreach (var (x,y) in new[] { (997,614),(1109,614),(930,669),(1044,669) })
                cafe.Place("RoundTable",x,y,60,58,56,56,0,true);

            var quad = new Props(academic,"University garden");
            foreach (int x in new[] { 386,829 })
            foreach (int y in new[] { 902,970 }) quad.Bench(x,y);
            quad.Place("Flowers",366,845,71,35,68,24,4);
            quad.Place("Flowers",849,845,71,35,68,24,4);
            quad.Place("Azalea",432,858,59,42,40,40,5,true);
            quad.Place("Azalea",783,858,59,42,40,40,5,true);
            quad.Tree(258,915,82);
            quad.Tree(959,941,98);
        }

        private static void GroundProps(WorldZone zone)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Sprite>(Furniture + "Contact.png");
            foreach (var depth in zone.GetComponentsInChildren<PropDepth>(true))
            {
                var art = depth.GetComponent<SpriteRenderer>();
                var parent = art.transform.parent;
                var scale = art.transform.localScale;
                var collider = parent.GetComponent<Collider2D>();
                var box = collider as BoxCollider2D;
                float height = box != null ? box.size.y : ((CircleCollider2D)collider).radius * 2;
                float width = art.sprite.bounds.size.x*scale.x;
                var shadow = new GameObject("Contact").AddComponent<SpriteRenderer>();
                shadow.transform.SetParent(parent,false);
                shadow.sprite = texture;
                shadow.sharedMaterial = zone.Map.sharedMaterial;
                shadow.sortingOrder = -900;
                shadow.transform.localPosition = new Vector3(.045f,-height*.2f,0);
                shadow.transform.localScale = new Vector3(width*1.46f/texture.bounds.size.x,
                    height*1.38f/texture.bounds.size.y,1);
                // Cooler exterior light, restrained saturation in bright furniture.
                art.color = art.name == "Linden" || art.name == "Bench"
                    ? new Color(.86f,.91f,.92f) : new Color(.95f,.93f,.94f);
            }
        }
    }
}
