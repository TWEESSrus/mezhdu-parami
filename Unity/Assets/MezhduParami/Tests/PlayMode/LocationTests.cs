using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace MezhduParami.Tests
{
    public sealed partial class PrototypeInteractionTests
    {
        private const float Pixel = 40.96f / 1254;
        private static readonly bool[] BothSkins = { false, true };

        [UnityTest]
        public IEnumerator WalkFromDormThroughLectureCafeAndShiftAndBack([ValueSource(nameof(BothSkins))] bool female)
        {
            var oldStep = Time.captureDeltaTime;
            try
            {
                // Advance three physics steps per input sample on slow and fast machines alike.
                Time.captureDeltaTime = 3 * Time.fixedDeltaTime;
                player.GetComponent<PlayerAppearance>().SelectSkin(female);
                yield return WalkTo((470,868), (1190,868));
                yield return Use("корпус");
                CheckZone("academic", 613, 971);
                yield return WalkTo((613,455), (317,455), (317,320));
                yield return Use("учёба", true);
                Assert.That(ui.Day.IntelligenceExperience, Is.EqualTo(1));
                yield return WalkTo((317,455), (610,455), (610,1070));
                yield return Use("общежитие");
                yield return WalkTo((470,868), (470,932), (310,932), (310,1080));
                yield return Use("город");
                CheckZone("city", 458, 1030);
                yield return WalkTo((458,520), (940,520), (940,280));
                yield return Use("Кафе", true);
                Assert.That(ui.Day.SnacksBought, Is.EqualTo(1));
                yield return WalkTo((940,520), (460,520), (460,1040), (335,1040),
                    (335,998), (250,998), (250,847));
                yield return Use("Копицентр", true);
                Assert.That(ui.Day.HasWorked, Is.True);
                yield return WalkTo((250,1007));
                yield return Use("общежитию");
                CheckZone("campus", 315, 995);
                Assert.That(ui.Day.Money, Is.EqualTo(125));
                Assert.That(ui.Day.Period, Is.EqualTo(2));
            }
            finally { Time.captureDeltaTime = oldStep; }
        }

        private IEnumerator WalkTo(params (int x, int y)[] points)
        {
            var body = player.GetComponent<Rigidbody2D>();
            foreach (var p in points)
            {
                var target = Point(p.x, p.y);
                float deadline = Time.time + 2f + Vector2.Distance(body.position, target) / player.Speed;
                while (true)
                {
                    var delta = target - body.position;
                    if (Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)) < 4 * Pixel) break;
                    if (Time.time > deadline)
                        Assert.Fail($"Blocked in {ui.Zone.Id} on way to {p}, remaining {delta / Pixel} px");
                    Key direction = Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                        ? (delta.x > 0 ? Key.D : Key.A) : (delta.y > 0 ? Key.W : Key.S);
                    heldKeys = new[] { direction };
                    yield return null;
                }
            }
            yield return Press();
        }

        private IEnumerator Use(string caption, bool confirm = false)
        {
            yield return null;
            Assert.That(ui.Prompt.text, Does.Contain(caption), ui.Zone.Id);
            yield return Press(Key.E);
            yield return Press();
            if (!confirm) yield break;
            Assert.That(ui.DialogPanel.activeInHierarchy && ui.PrimaryButton.interactable, Is.True);
            yield return Press(Key.Enter);
            yield return Press();
        }

        [UnityTest] public IEnumerator MapDetailsStayOnThePixelGridAsCameraMoves()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Requires the graphics device.");
            yield return CompareMovingFrames(275, 458, Key.S);
            yield return Interact(1190, 868, "корпус");
            yield return CompareMovingFrames(383, 911, Key.W);
            yield return Interact(610, 1070, "общежитие");
            yield return Interact(312, 1080, "город");
            yield return CompareMovingFrames(647, 952, Key.W);
        }

        private IEnumerator CompareMovingFrames(int x, int y, Key key)
        {
            var camera = Camera.main;
            var oldTarget = camera.targetTexture;
            var oldStep = Time.captureDeltaTime;
            var target = RenderTexture.GetTemporary(1280, 720, 24);
            var sample = new Texture2D(192, 96, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                Time.captureDeltaTime = .04f;
                ui.FollowCamera.Focus(ui.Minimap.WorldBounds);
                var start = camera.transform.position;
                var anchor = camera.WorldToScreenPoint(Point(x,y));
                var material = ui.Zone.Map.sharedMaterial;
                Assert.That(material.shader.name, Is.EqualTo("MezhduParami/PixelMap"));
                Assert.That(material.shader.isSupported, Is.True);
                Color32[] ReadPatch()
                {
                    camera.Render();
                    var old = RenderTexture.active;
                    try
                    {
                        RenderTexture.active = target;
                        var origin = camera.WorldToScreenPoint(Vector3.zero);
                        var offset = camera.WorldToScreenPoint(Point(x,y)) - origin;
                        sample.ReadPixels(new Rect(Mathf.Round(origin.x) + Mathf.Round(offset.x) - 96,
                            Mathf.Round(origin.y) + Mathf.Round(offset.y) - 48, 192, 96), 0, 0, false);
                        return sample.GetPixels32();
                    }
                    finally { RenderTexture.active = old; }
                }
                var reference = ReadPatch();
                Assert.That(System.Array.Exists(reference, c => !c.Equals(reference[0])), Is.True,
                    $"Blank patch in {ui.Zone.Id} at {anchor}");
                heldKeys = new[] { key };
                for (int step = 0; step < 3; step++)
                {
                    for (int frame = 0; frame < 5; frame++) yield return null;
                    var moved = ReadPatch();
                    int changed = 0;
                    for (int i = 0; i < reference.Length; i++)
                        if (!reference[i].Equals(moved[i])) changed++;
                    Assert.That(changed, Is.LessThan(reference.Length / 50),
                        $"Unstable detail in {ui.Zone.Id}, pass {step}");
                }
                Assert.That(Vector3.Distance(camera.transform.position, start), Is.GreaterThan(.3f));
                yield return Press();
            }
            finally
            {
                Time.captureDeltaTime = oldStep;
                camera.targetTexture = oldTarget;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(sample);
            }
        }

        private static Vector2 Point(int x, int y) => new Vector2(x - 627, 627 - y) * Pixel;

        private IEnumerator Interact(int x, int y, string caption)
        {
            Teleport(Point(x, y));
            yield return Press();
            yield return null;
            Assert.That(ui.Prompt.text, Does.Contain(caption), $"{ui.Zone.Id} at {x},{y}");
            yield return Press(Key.E);
            yield return Press();
        }

        private void CheckZone(string id, int x, int y)
        {
            Assert.That(ui.Zone.Id, Is.EqualTo(id));
            Assert.That(Object.FindObjectsByType<WorldZone>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(ui.Minimap.ZoneTitle.text, Is.EqualTo(ui.Zone.Title));
            Assert.That(ui.Minimap.MapArea.GetComponent<UnityEngine.UI.Image>().sprite, Is.SameAs(ui.Zone.Map.sprite));
            Assert.That(Vector2.Distance(player.transform.position, Point(x, y)), Is.LessThan(.05f));
            Assert.That(ui.InputBlocked, Is.False);
        }

        [UnityTest] public IEnumerator TravelByKeyboardKeepsThePromiseCalendarAndCash()
        {
            yield return Confirm("Sasha");
            int period = ui.Day.Period;
            int money = ui.Day.Money;
            yield return Interact(820, 750, "Войти");
            CheckZone("campus", 818, 630);
            yield return Interact(820, 660, "Выйти");
            CheckZone("campus", 824, 791);
            yield return Interact(1190, 868, "корпус");
            CheckZone("academic", 613, 971);
            yield return Interact(610, 1070, "общежитие");
            CheckZone("campus", 1120, 868);
            yield return Interact(312, 1080, "город");
            CheckZone("city", 458, 1030);
            yield return Interact(215, 1006, "общежитию");
            CheckZone("campus", 315, 995);
            Assert.That(ui.Day.Period, Is.EqualTo(period));
            Assert.That(ui.Day.Money, Is.EqualTo(money));
            Assert.That(ui.Promise.State, Is.EqualTo(PromiseState.Promised));
        }

        [UnityTest] public IEnumerator CampusAndCityActionsShareLimitsAndSleepReturnsHome()
        {
            yield return Interact(1190, 868, "корпус");
            yield return Interact(316, 320, "учёба");
            ui.PrimaryButton.onClick.Invoke();
            Assert.That(ui.Day.Period, Is.EqualTo(1));
            yield return Interact(900, 600, "Столовая");
            ui.PrimaryButton.onClick.Invoke();
            ui.PrimaryButton.onClick.Invoke();
            Assert.That(ui.Day.SnacksBought, Is.EqualTo(1));
            Assert.That(ui.Day.Energy, Is.EqualTo(80));
            yield return Interact(610, 1070, "общежитие");
            yield return Interact(312, 1080, "город");
            yield return Interact(270, 308, "Книжный");
            var guide = ui.ItemWindow.Choices[4];
            guide.onClick.Invoke();
            guide.onClick.Invoke();
            Assert.That(guide.interactable, Is.False);
            Assert.That(ui.Day.Money, Is.EqualTo(40));
            Assert.That(ui.Day.Period, Is.EqualTo(1));
            ui.CloseDialog();
            yield return Press(Key.I);
            yield return Press();
            ui.Bag.GuideSlot.onClick.Invoke();
            ui.Bag.UseButton.onClick.Invoke();
            ui.Bag.UseButton.onClick.Invoke();
            Assert.That(ui.Day.Period, Is.EqualTo(2));
            Assert.That(ui.Day.IntelligenceExperience, Is.EqualTo(1));
            Assert.That(ui.Day.Progress.CharismaExperience, Is.EqualTo(3));
            yield return Interact(555, 287, "Продукты");
            ui.ItemWindow.Choices[1].onClick.Invoke();
            Assert.That(ui.Day.Progress.Snacks, Is.EqualTo(1));
            ui.CloseDialog();
            Assert.That(ui.Day.SnacksBought, Is.EqualTo(2));
            Assert.That(ui.Day.Money, Is.EqualTo(20));
            yield return Interact(940, 280, "Кафе");
            Assert.That(ui.PrimaryButton.interactable, Is.False);
            ui.CloseDialog();
            yield return Interact(219, 794, "Копицентр");
            Assert.That(ui.DialogBody.text, Does.Contain("конспекты"));
            ui.PrimaryButton.onClick.Invoke();
            Assert.That(ui.Day.Money, Is.EqualTo(45));
            yield return null;
            ui.PrimaryButton.onClick.Invoke();
            yield return null;
            Assert.That(ui.Day.DayNumber, Is.EqualTo(2));
            CheckZone("campus", 458, 220);
        }

        [UnityTest] public IEnumerator WalkUnderTheAwningAndStopAtTheGroceryShelf()
        {
            yield return Interact(312, 1080, "город");
            var interiors = ui.Zone.GetComponent<CityInteriors>();
            Assert.That(interiors.CurrentTitle, Is.Null);
            var activeScene = ui.gameObject.scene;
            var exteriorSize = Camera.main.orthographicSize;
            Teleport(Point(625, 488));
            yield return Press(Key.W);
            yield return new WaitForSeconds(1.95f);
            yield return Press();
            Assert.That(interiors.CurrentTitle, Is.EqualTo("Продукты"));
            Assert.That(ui.Minimap.ZoneTitle.text, Is.EqualTo("Продукты"));
            Assert.That(Camera.main.orthographicSize, Is.GreaterThan(exteriorSize));
            Assert.That(interiors.Rooms[1].Facade.activeInHierarchy, Is.False);
            Assert.That(interiors.Fading, Is.False);
            var shelf = GameObject.Find("Grocery").GetComponent<Collider2D>();
            var body = player.GetComponent<Collider2D>();
            Assert.That(body.bounds.max.y, Is.EqualTo(shelf.bounds.min.y).Within(.05f));
            Assert.That(ui.Prompt.text, Does.Contain("Продукты"));
            yield return Press(Key.S);
            yield return new WaitForSeconds(1.45f);
            yield return Press();
            Assert.That(body.bounds.center.y, Is.LessThan(Point(625, 460).y));
            Assert.That(interiors.CurrentTitle, Is.Null);
            Assert.That(interiors.Rooms[1].Facade.activeInHierarchy, Is.True);
            Assert.That(Camera.main.orthographicSize, Is.EqualTo(exteriorSize));
            Assert.That(ui.gameObject.scene, Is.EqualTo(activeScene));
            Assert.That(ui.Day.Period, Is.Zero);
        }

        [UnityTest] public IEnumerator WalkIntoEachRoomAndReturnThroughTheSameDoor()
        {
            yield return Interact(312, 1080, "город");
            var view = ui.Zone.GetComponent<CityInteriors>();
            foreach (var door in new[] { (277,435), (636,435), (971,435), (279,940) })
            {
                Teleport(Point(door.Item1,door.Item2 + 38));
                yield return Press();
                bool sawFade = false;
                heldKeys = new[] { Key.W };
                float start = Time.time;
                while (Time.time - start < .85f)
                {
                    yield return null;
                    sawFade |= view.Fading;
                }
                yield return Press();
                Assert.That(sawFade, Is.True, door.ToString());
                Assert.That(view.CurrentTitle, Is.Not.Null, door.ToString());
                Assert.That(view.Fading, Is.False);
                yield return Press(Key.S);
                yield return new WaitForSeconds(.95f);
                yield return Press();
                Assert.That(view.CurrentTitle, Is.Null, door.ToString());
                Assert.That(view.Fading, Is.False);
            }
            Assert.That(ui.Day.Period, Is.Zero);
        }

        [UnityTest] public IEnumerator MovingADisplayCarriesItsFootprintSignAndArt()
        {
            yield return Interact(312, 1080, "город");
            var shelf = GameObject.Find("Bookshop").transform;
            var original = shelf.position;
            var label = shelf.GetComponentInChildren<TMPro.TMP_Text>(true);
            Assert.That(label, Is.Not.Null);
            var display = shelf.Find("BookDisplay").GetComponent<SpriteRenderer>();
            Assert.That(display.sprite.name, Is.EqualTo("BookDisplay"));
            shelf.position += Vector3.down * 7.5f;
            Physics2D.SyncTransforms();
            Assert.That(Physics2D.OverlapPoint(original), Is.Null);
            Assert.That(Physics2D.OverlapPoint(shelf.position), Is.EqualTo(shelf.GetComponent<Collider2D>()));
            Assert.That(Vector3.Distance(display.transform.position, shelf.position), Is.LessThan(.1f));
        }

        [UnityTest] public IEnumerator SouthEntranceLeadsThroughLoungeToBedroomsAndBack()
        {
            float oldStep = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = .04f;
                yield return Interact(820,750,"Войти");
                yield return WalkTo((818,482),(871,482),(871,362),(616,362),(616,348),(468,348),(468,219),(437,219),(437,161));
                Assert.That(ui.Prompt.text, Does.Contain("Кровать"));
                yield return WalkTo((437,218),(468,218),(468,348),(616,348),(616,362),(871,362),(871,482),(818,482),(818,658));
                yield return Use("Выйти");
                CheckZone("campus",824,791);
                Assert.That(ui.Day.Period, Is.Zero);
            }
            finally { Time.captureDeltaTime = oldStep; }
        }

        [UnityTest] public IEnumerator LargeMapsAndMovablePropsKeepTheirWorldScale()
        {
            void CheckLayer(int minimum)
            {
                Assert.That(ui.Zone.Map.sprite.texture.width, Is.EqualTo(2508));
                Assert.That(ui.Zone.Map.sprite.texture.height, Is.EqualTo(2508));
                Assert.That(ui.Zone.Map.bounds.size.x, Is.EqualTo(40.96f).Within(.001f));
                var props = ui.Zone.GetComponentsInChildren<PropDepth>();
                Assert.That(props.Length, Is.GreaterThanOrEqualTo(minimum));
                foreach (var prop in props)
                {
                    var item = prop.transform.parent;
                    Assert.That(item.Find("Contact"), Is.Not.Null, item.name);
                    var obstacle = item.GetComponent<Collider2D>();
                    Assert.That(obstacle, Is.Not.Null, item.name);
                    var bounds = prop.GetComponent<SpriteRenderer>().bounds;
                    Assert.That(bounds.Intersects(obstacle.bounds), Is.True, item.name);
                    if (prop.name.EndsWith("Bed"))
                        Assert.That(bounds.center.y, Is.GreaterThan(Point(0,275).y), "Beds belong in the residential wing.");
                }
            }
            CheckLayer(30);
            yield return Interact(1190,868,"корпус");
            CheckLayer(15);
            yield return Interact(610,1070,"общежитие");
            yield return Interact(312,1080,"город");
            CheckLayer(10);
        }

        [UnityTest] public IEnumerator WalkBehindTheTreeButStopAtItsTrunk()
        {
            var tree = ui.Zone.transform.Find("CampusObstacles/Courtyard/Linden 1128-1002");
            var canopy = tree.GetComponentInChildren<SpriteRenderer>();
            var trunk = tree.GetComponent<CircleCollider2D>();
            var hero = player.GetComponent<UnityEngine.Rendering.SortingGroup>();
            Teleport(Point(1128,950));
            yield return Press();
            yield return null;
            Assert.That(hero.sortingOrder, Is.LessThan(canopy.sortingOrder));
            yield return Press(Key.S);
            yield return new WaitForSeconds(.85f);
            yield return Press();
            Assert.That(player.GetComponent<Collider2D>().bounds.min.y, Is.EqualTo(trunk.bounds.max.y).Within(.05f));
        }

        [UnityTest] public IEnumerator DoorsConnectAllRoomsAndFurnitureHasSolidFootprints()
        {
            CheckReachable((320, 245), (467, 220), (655, 245), (945, 224), (695, 520),
                (1030, 499), (818, 630), (820, 750), (193, 679), (1190, 868), (312, 1080), (520, 351), (818, 540), (788, 622), (871, 409), (700, 410), (1017, 412), (938, 226));
            CheckSolid((404, 162), (375, 208), (866, 226), (1070, 449), (122, 851), (592, 645),
                (403, 484), (824, 706), (262, 485), (717, 317), (607, 406));
            yield return Interact(1190, 868, "корпус");
            CheckReachable((320, 314), (660, 268), (973, 318), (280, 547), (900, 600),
                (540, 453), (610, 1070), (699, 912), (235, 242), (404, 295), (903, 242), (904, 296), (1044, 240), (1044, 295), (959, 893), (258, 865), (833, 612));
            CheckSolid((492, 736), (249, 315), (721, 305), (908, 326), (156, 586),
                (1005, 550), (997, 616), (982, 494), (1045, 269), (960, 942), (258, 914), (397, 904), (196, 991));
            yield return Interact(610, 1070, "общежитие");
            yield return Interact(312, 1080, "город");
            CheckReachable((270, 308), (555, 287), (940, 280), (219, 794), (855, 917),
                (215, 1006), (869, 714), (420, 540));
            CheckSolid((221, 294), (497, 273), (625, 294), (1040, 232), (240, 707),
                (290, 794), (869, 817), (672, 764), (385, 429), (208, 1060));
        }

        private static void CheckSolid(params (int x, int y)[] samples)
        {
            foreach (var p in samples)
            {
                var hit = Physics2D.OverlapPoint(Point(p.x, p.y));
                Assert.That(hit != null && !hit.isTrigger, Is.True, $"Missing obstacle at {p}");
            }
        }

        // Flood fill the actual Physics2D scene with the player's footprint. A step
        // is shorter than the thinnest partition so a path cannot skip a wall.
        private void CheckReachable(params (int x, int y)[] samples)
        {
            const int step = 5, size = 1254 / step + 1;
            var filter = new ContactFilter2D { useTriggers = false };
            var hits = new Collider2D[12];
            var body = player.GetComponent<Collider2D>();
            var seen = new bool[size, size];
            var free = new bool[size, size];
            var queue = new Queue<Vector2Int>();
            int Grid(int pixel) => Mathf.RoundToInt((float)pixel / step);
            void Visit(int x, int y)
            {
                if (x <= 0 || x >= size - 1 || y <= 0 || y >= size - 1)
                    Assert.Fail($"Escape from {ui.Zone.Id} at {x * step},{y * step}");
                if (seen[x,y]) return;
                seen[x,y] = true;
                var count = Physics2D.OverlapBox(Point(x * step, y * step), body.bounds.size, 0, filter, hits);
                for (int i = 0; i < count; i++) if (hits[i] != body) return;
                free[x,y] = true;
                queue.Enqueue(new Vector2Int(x, y));
            }
            Vector2 start = player.transform.position / Pixel;
            Visit(Grid(627 + Mathf.RoundToInt(start.x)), Grid(627 - Mathf.RoundToInt(start.y)));
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                Visit(p.x + 1, p.y);
                Visit(p.x - 1, p.y);
                Visit(p.x, p.y + 1);
                Visit(p.x, p.y - 1);
            }
            foreach (var p in samples)
                Assert.That(free[Grid(p.x), Grid(p.y)], Is.True, $"No path in {ui.Zone.Id} to {p}");
        }
    }
}
