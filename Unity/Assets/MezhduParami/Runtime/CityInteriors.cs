using System;
using UnityEngine;
using UnityEngine.UI;

namespace MezhduParami
{
    // Same physical space and save coordinates inside and outside. Only the view changes.
    [DefaultExecutionOrder(30)]
    public sealed class CityInteriors : MonoBehaviour
    {
        [Serializable]
        public sealed class Room
        {
            public string Title;
            public Rect Frame;
            public Rect Inside;
            public GameObject Facade;
            public GameObject Sign;
        }

        public Room[] Rooms;
        public string CurrentTitle => current?.Title;
        public bool Fading => fade != null && fade.enabled;
        private Room current;
        private PlayerMotor player;
        private CampusCamera cameraRig;
        private CampusMinimap minimap;
        private Rect street;
        private Vector2 last;
        private Image fade;
        private Sprite solid;
        private readonly Transform[] surround = new Transform[8];
        private float darkness;
        private const float HalfFade = .115f;

        private void Awake()
        {
            var canvas = new GameObject("Door transition", typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            fade = new GameObject("Fade", typeof(Image)).GetComponent<Image>();
            fade.transform.SetParent(canvas.transform, false);
            fade.rectTransform.anchorMin = Vector2.zero;
            fade.rectTransform.anchorMax = Vector2.one;
            fade.rectTransform.sizeDelta = Vector2.zero;
            fade.raycastTarget = false;
            fade.enabled = false;

            var white = Texture2D.whiteTexture;
            solid = Sprite.Create(white, new Rect(0,0,white.width,white.height), Vector2.one * .5f,
                white.width, 0, SpriteMeshType.FullRect);
            for (int i = 0; i < surround.Length; i++)
            {
                var bar = new GameObject("Room border " + i).AddComponent<SpriteRenderer>();
                bar.transform.SetParent(transform, false);
                bar.sprite = solid;
                bar.sortingOrder = i < 4 ? 1000 : 1001;
                bar.color = i < 4 ? new Color32(30, 22, 27, 255) : new Color32(179, 128, 79, 255);
                surround[i] = bar.transform;
            }
        }

        public void Arrive(PlayerMotor hero, CampusMinimap map, CampusCamera rig, Rect area)
        {
            player = hero;
            cameraRig = rig;
            minimap = map;
            street = area;
            last = player.transform.position;
            darkness = 0;
            fade.enabled = false;
            Show(RoomAt(last));
        }

        private Room RoomAt(Vector2 position)
        {
            foreach (var room in Rooms)
                if (room.Inside.Contains(position)) return room;
            return null;
        }

        private void LateUpdate()
        {
            if (player == null) return;
            Vector2 point = player.transform.position;
            var next = RoomAt(point);
            // A direct reposition (e.g. a loaded game) bypasses the doorway animation.
            if ((point - last).sqrMagnitude > 1f)
            {
                darkness = 0;
                if (next != current) Show(next);
            }
            else
            {
                darkness = Mathf.MoveTowards(darkness, current == next ? 0 : 1,
                    Time.unscaledDeltaTime / HalfFade);
                if (darkness >= 1 && current != next)
                {
                    Show(next);
                    player.UI.SaveStory();
                }
            }
            last = point;
            fade.enabled = darkness > 0;
            if (fade.enabled) fade.color = new Color(.045f, .029f, .04f, Mathf.SmoothStep(0, 1, darkness));
        }

        private void Show(Room room)
        {
            current = room;
            foreach (var r in Rooms)
            {
                r.Facade.SetActive(room != r);
                r.Sign.SetActive(room == r);
            }
            foreach (var bar in surround) bar.gameObject.SetActive(room != null);
            minimap.ZoneTitle.text = room == null ? GetComponent<WorldZone>().Title : room.Title;
            cameraRig.Focus(room == null ? street : room.Frame, room != null);
            if (room == null) return;
            Frame(room.Frame, 0, 100f);
            Frame(room.Frame, 4, .055f);
        }

        private void Frame(Rect r, int first, float width)
        {
            void Place(int index, float x, float y, float w, float h)
            {
                var bar = surround[first + index];
                bar.position = new Vector3(x, y, 0);
                bar.localScale = new Vector3(w, h, 1);
            }
            Place(0, r.xMin - width/2, r.center.y, width, r.height + width * 2);
            Place(1, r.xMax + width/2, r.center.y, width, r.height + width * 2);
            Place(2, r.center.x, r.yMin - width/2, r.width, width);
            Place(3, r.center.x, r.yMax + width/2, r.width, width);
        }

        private void OnDestroy()
        {
            if (solid != null) Destroy(solid);
        }
    }
}
