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
                (164, 278, 299, 290), (353, 278, 444, 328), (493, 278, 633, 328), (681, 278, 763, 330),
                (729, 391, 847, 419), (895, 391, 994, 418), (1044, 391, 1160, 418),
                (934, 405, 955, 655), (709, 575, 800, 598), (708, 583, 735, 655),
                (837, 575, 947, 598), (835, 585, 861, 668));
            var gym = map.Place("Training", "campus.gym", "Тренировка в спортзале", 263, 156, 180, 42,
                Practice("story.train", "Тренировка", SandboxState.TrainingCost));
            gym.Conversation = "Позаниматься на тренажёрах. Курс из рюкзака применяется автоматически.";
            map.Boxes("Gym",
                (171, 183, 210, 264), (330, 182, 354, 230),
                (170, 286, 303, 343), (196, 319, 225, 361));
            map.Boxes("Dorm furniture",
                (421, 111, 448, 203), (390, 198, 409, 224), (482, 130, 509, 160),
                (511, 131, 546, 206), (386, 232, 418, 275), (497, 234, 546, 272),
                (577, 130, 611, 210), (672, 127, 705, 160), (705, 131, 736, 221),
                (577, 236, 628, 270), (688, 235, 737, 271),
                (709, 423, 831, 495), (898, 422, 927, 541), (740, 519, 800, 574),
                (833, 542, 897, 576), (870, 511, 891, 537), (738, 603, 799, 639), (860, 592, 931, 648));
            map.Boxes("Library and hall",
                (758, 108, 1088, 161), (766, 158, 785, 329), (1099, 210, 1120, 300),
                (975, 181, 1076, 273), (1030, 275, 1084, 298), (878, 274, 892, 298),
                (1096, 305, 1116, 329), (1118, 298, 1149, 341), (674, 288, 737, 342));
            map.Circles("Indoor plants and bins", (1103, 154, 15), (752, 328, 14), (402, 375, 14),
                (534, 375, 14), (976, 439, 15));
            map.Boxes("Computer club",
                (1023, 421, 1151, 473), (961, 461, 985, 482), (960, 513, 987, 612),
                (996, 515, 1015, 603), (1090, 514, 1152, 615), (959, 620, 982, 648));
            map.Boxes("Parking and gatehouse",
                (89, 750, 142, 780), (89, 790, 142, 817), (88, 824, 184, 874),
                (88, 880, 184, 927), (88, 935, 184, 985), (257, 749, 298, 824), (320, 749, 366, 830),
                (405, 980, 486, 1096), (444, 1104, 701, 1207));
            map.Boxes("Benches, racks and hoops",
                (228, 465, 303, 513), (390, 457, 411, 500), (523, 456, 542, 501),
                (390, 653, 409, 698), (523, 652, 542, 697), (628, 799, 692, 829),
                (984, 757, 1049, 785), (975, 962, 1038, 989), (88, 617, 103, 664), (287, 617, 302, 663));
            map.Circles("Lampposts", (57, 419, 8), (57, 597, 8), (393, 822, 8), (539, 821, 8),
                (539, 916, 8), (219, 1042, 8));
            map.Circles("Trees and shrubs",
                (85, 112, 31), (124, 166, 17), (1178, 113, 30), (153, 470, 21), (210, 451, 34),
                (335, 439, 32), (371, 441, 14), (593, 454, 38), (618, 508, 24), (584, 549, 15),
                (360, 622, 22), (335, 684, 21), (346, 705, 25), (596, 645, 40), (616, 677, 16),
                (628, 742, 41), (688, 733, 31), (708, 813, 13), (601, 934, 29), (663, 972, 33),
                (712, 969, 37), (747, 910, 25), (895, 815, 24), (936, 747, 14), (972, 745, 15),
                (1014, 726, 33), (1058, 726, 21), (1136, 746, 15), (1088, 823, 15),
                (1174, 800, 36), (1195, 920, 15), (1128, 970, 43), (1175, 1028, 29),
                (1099, 1006, 13), (83, 1036, 30), (181, 1031, 15));

            var sasha = map.Existing("Sasha", "САША", 437, 513, 16, 13, 466);
            DressSasha(sasha);
            map.Mark("Саша", sasha);
            map.Mark("Кровать", map.Existing("Bed", "КРОВАТЬ", 404, 162, 34, 65, 123));
            map.Mark("Работа", map.Existing("Noticeboard", "ПОДРАБОТКА", 519, 307, 52, 45, 271));
            map.Mark("Учёба", map.Existing("StudyDesk", "СТОЛ / УЧЁБА", 866, 226, 98, 91, 174));
            map.Exit("campus.academic", "В учебный корпус", "Корпус", 1212, 868, 42, 54, academic, 613, 971);
            map.Exit("campus.city", "Автобус в город", "Город", 312, 1092, 124, 58, city, 458, 1030);

            var door = map.Place("DormEntrance", "campus.door.in", "Войти в общежитие", 822, 748, 62, 18, trigger: true);
            door.Destination = map.Zone;
            door.Arrival = Point(818, 630);
            var back = map.Place("DormExit", "campus.door.out", "Выйти во двор", 821, 667, 60, 12, trigger: true);
            back.Destination = map.Zone;
            back.Arrival = Point(824, 791);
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
