using UnityEditor;
using UnityEngine;

namespace MezhduParami.Editor
{
    public static partial class LocationBuilder
    {
        private static void BuildCampus(Layout map, WorldZone academic, WorldZone city)
        {
            map.Boxes("Fence and curb",
                (0, 0, 1254, 80), (0, 0, 37, 1128), (1215, 0, 1254, 840), (1215, 896, 1254, 1128),
                (1238, 840, 1254, 896), (0, 1039, 249, 1126), (374, 1039, 1254, 1126),
                (0, 1154, 1254, 1254), (0, 1104, 220, 1154), (407, 1104, 1254, 1154));
            map.Boxes("Exterior walls",
                (143, 94, 1140, 109), (143, 95, 169, 427), (1119, 95, 1140, 306),
                (1120, 273, 1170, 328), (1153, 281, 1171, 708),
                (147, 392, 429, 428), (397, 406, 429, 440), (506, 392, 676, 427), (506, 403, 538, 440),
                (646, 401, 668, 711), (648, 648, 787, 709), (856, 648, 1170, 709),
                (774, 675, 871, 736));
            map.Boxes("Interior partitions",
                (357, 99, 385, 280), (549, 99, 575, 280), (738, 99, 767, 300),
                (164, 278, 299, 320), (353, 278, 444, 328), (493, 278, 633, 328), (681, 278, 763, 330),
                (729, 391, 847, 419), (895, 391, 994, 418), (1044, 391, 1160, 418),
                (934, 405, 955, 655));
            var gym = map.Place("Training", "campus.gym", "Тренировка в спортзале", 263, 160, 68, 31,
                Practice("story.train", "Тренировка", SandboxState.TrainingCost));
            gym.Conversation = "Позаниматься на тренажёрах. Курс из рюкзака применяется автоматически.";
            map.Boxes("Hall vending machines",
                (1118, 298, 1149, 341), (674, 288, 737, 342));
            map.Circles("Indoor plants and bins", (752, 328, 14), (402, 375, 14),
                (534, 375, 14));
            map.Boxes("Parking and gatehouse",
                (89, 750, 142, 780), (89, 790, 142, 817), (88, 824, 184, 874),
                (88, 880, 184, 927), (88, 935, 184, 985), (257, 749, 298, 824), (320, 749, 366, 830),
                (405, 980, 486, 1096), (444, 1104, 701, 1207));
            map.Boxes("Benches, racks and hoops",
                (390, 457, 411, 500), (523, 456, 542, 501),
                (390, 653, 409, 698), (523, 652, 542, 697), (88, 617, 103, 664), (287, 617, 302, 663));
            map.Circles("Lampposts", (57, 419, 8), (57, 597, 8), (393, 822, 8), (539, 821, 8),
                (539, 916, 8), (219, 1042, 8));
            map.Circles("Trees and shrubs",
                (85, 112, 31), (124, 166, 17), (1178, 113, 30), (153, 470, 21), (210, 451, 34),
                (335, 439, 32), (371, 441, 14), (593, 454, 38), (618, 508, 24), (584, 549, 15),
                (360, 622, 22), (335, 684, 21), (346, 705, 25), (596, 645, 40), (616, 677, 16),
                (628, 742, 41), (688, 733, 31), (708, 813, 13), (601, 934, 29), (663, 972, 33),
                (712, 969, 37), (747, 910, 25), (895, 815, 24), (936, 747, 14),
                (1014, 726, 33), (1058, 726, 21), (1136, 746, 15), (1088, 823, 15),
                (1174, 800, 36), (1195, 920, 15),
                (83, 1036, 30), (181, 1031, 15));

            var sasha = map.Existing("Sasha", "САША", 437, 513, 16, 13, 466);
            DressSasha(sasha);
            map.Mark("Саша", sasha);
            map.Mark("Кровать", map.Existing("Bed", "КРОВАТЬ", 404, 162, 34, 65, 114));
            map.Mark("Работа", map.Existing("Noticeboard", "ПОДРАБОТКА", 519, 307, 52, 45, 290));
            map.Mark("Учёба", map.Existing("StudyDesk", "СТОЛ / УЧЁБА", 866, 226, 98, 91, 174));
            map.Exit("campus.academic", "В учебный корпус", "Корпус", 1212, 868, 42, 54, academic, 613, 971);
            map.Exit("campus.city", "Автобус в город", "Город", 312, 1092, 124, 58, city, 458, 1030);

            var door = map.Place("DormEntrance", "campus.door.in", "Войти в общежитие", 822, 748, 62, 18, trigger: true);
            door.Destination = map.Zone;
            door.Arrival = Point(818, 630);
            var back = map.Place("DormExit", "campus.door.out", "Выйти во двор", 821, 667, 60, 12, trigger: true);
            back.Destination = map.Zone;
            back.Arrival = Point(824, 791);
            DressDorm(map);
        }

        private static void DressSasha(Transform actor)
        {
            const string path = Root + "Art/Player/Sasha.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 512;
            importer.spritePixelsPerUnit = 1060;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.mipmapFilter = TextureImporterMipFilter.BoxFilter;
            importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(.5f, .08f);
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            var head = actor.Find("Head");
            if (head != null) Object.DestroyImmediate(head.gameObject);
            var picture = actor.GetComponent<SpriteRenderer>();
            picture.drawMode = SpriteDrawMode.Simple;
            actor.localScale = Vector3.one;
            picture.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            picture.color = Color.white;
            picture.sortingOrder = Mathf.RoundToInt(-actor.position.y * 16);
        }
    }
}
