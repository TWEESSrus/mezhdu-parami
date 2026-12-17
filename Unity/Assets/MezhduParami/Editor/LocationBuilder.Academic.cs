namespace MezhduParami.Editor
{
    public static partial class LocationBuilder
    {
        private static void BuildAcademic(Layout map, WorldZone campus, ActivityDefinition study)
        {
            map.Boxes("Fence and street",
                (0, 0, 1254, 95), (0, 92, 37, 1112), (1215, 95, 1254, 1112),
                (0, 1039, 541, 1126), (686, 1039, 1254, 1126), (0, 1112, 1254, 1254));
            map.Boxes("Building perimeter",
                (118, 94, 1137, 159), (118, 94, 139, 359), (1117, 94, 1137, 360),
                (69, 350, 130, 414), (1124, 350, 1186, 415),
                (69, 350, 94, 710), (1161, 350, 1188, 710),
                (62, 701, 493, 789), (731, 701, 1195, 789),
                (482, 691, 554, 775), (554, 701, 580, 762), (637, 701, 666, 762), (666, 691, 734, 775));
            map.Boxes("Corridor and classroom partitions",
                (499, 98, 516, 370), (795, 98, 818, 370),
                (94, 360, 289, 417), (348, 360, 626, 417), (679, 360, 945, 417), (1001, 360, 1167, 417),
                (87, 477, 259, 523), (301, 477, 403, 523), (383, 485, 403, 710),
                (798, 477, 1168, 514), (798, 478, 821, 580), (798, 638, 821, 709));
            var lecture = map.Place("LectureDesk", "academic.lecture", "Аудитория • учёба", 233, 320, 118, 29, study);
            lecture.Conversation = "Послушать лекцию и записать основные тезисы.";
            map.Boxes("Lab cabinetry", (520, 106, 793, 178));
            var lab = map.Place("Laboratory", "academic.lab", "Лабораторная работа", 724, 307, 94, 42, study);
            lab.Conversation = "Закончить измерения и оформить отчёт по лабораторной работе.";
            var computer = map.Place("ComputerDesk", "academic.pc", "Компьютерный класс", 897, 325, 98, 31, study);
            computer.Conversation = "Выполнить практическое задание за компьютером.";
            map.Boxes("Seminar room",
                (144, 501, 248, 546), (305, 505, 355, 546), (100, 565, 120, 668), (361, 564, 379, 693),
                (144, 566, 232, 605), (260, 566, 338, 605),
                (144, 603, 183, 663), (299, 603, 338, 663));
            var seminar = map.Place("SeminarDesk", "academic.seminar", "Репетиция выступления", 240, 663, 169, 43,
                Practice("story.rehearse", "Репетиция", SandboxState.RehearsalCost));
            seminar.Conversation = "Потренироваться выступать перед группой и отвечать на вопросы.";
            map.Boxes("Hall furniture",
                (697, 386, 777, 437), (1036, 393, 1063, 431), (1113, 383, 1152, 439),
                (423, 519, 464, 564), (423, 637, 464, 683), (742, 519, 784, 565), (742, 637, 784, 683));
            var board = map.Place("Timetable", "academic.info", "Стенд факультета", 519, 408, 98, 36);
            board.Conversation = "Слева — лекционная и семинарская аудитории. В центре — лаборатория. Справа — компьютерный класс. Для занятия выбери место у стола. В столовую можно пройти из холла.";
            var canteen = map.Place("Canteen", "academic.canteen", "Столовая", 1005, 547, 305, 65);
            canteen.SellsSnack = true;
            map.Circles("Plants",
                (165, 165, 14), (473, 165, 14), (843, 167, 14), (1094, 167, 14),
                (116, 425, 13), (394, 425, 13), (801, 425, 13), (1083, 425, 13),
                (114, 546, 13), (369, 545, 13), (86, 126, 28), (97, 171, 21), (83, 319, 28),
                (1178, 118, 29), (1175, 311, 34));
            map.Boxes("Bicycles", (118, 967, 264, 1030));
            map.Circles("Garden",
                (103, 797, 32), (178, 797, 28), (294, 792, 28), (400, 795, 32),
                (823, 794, 28), (907, 797, 31), (1044, 795, 28), (1128, 795, 28),
                (105, 886, 40), (188, 904, 23),
                (88, 1008, 24), (315, 1012, 21),
                (1074, 960, 46), (1164, 884, 35), (1173, 1016, 24), (981, 982, 19), (922, 1012, 20),
                (481, 877, 8), (482, 1009, 8), (732, 878, 8), (732, 1009, 8));

            DressAcademic(map, lecture.transform, lab.transform, computer.transform);
            map.Mark("Лекция", lecture.transform);
            map.Mark("Лаб.", lab.transform);
            map.Mark("ПК", computer.transform);
            map.Mark("Столовая", canteen.transform);
            map.Mark("Стенд", board.transform);
            map.Exit("academic.campus", "Вернуться в общежитие", "Выход", 613, 1082, 140, 55, campus, 1120, 868);
        }
    }
}
