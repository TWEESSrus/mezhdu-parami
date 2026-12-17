using System;
using UnityEngine;

namespace MezhduParami
{
    // One active environment shares the story's player, calendar and UI.
    public sealed class WorldZone : MonoBehaviour
    {
        [Serializable]
        public struct Landmark
        {
            public string Caption;
            public Transform Target;
        }

        public string Id;
        public string Title;
        public string Directions;
        public SpriteRenderer Map;
        public Landmark[] Landmarks;
        public RectInt[] Awnings;
        public RectInt[] ShopSigns;
        private Sprite[] overheadSprites;

        private void Awake()
        {
            if (Awnings == null || Awnings.Length == 0) return;
            // Reuse the artwork above each doorway, leaving the player partly
            // visible under the canopy. No extra textures or physics barriers.
            var source = Map.sprite;
            overheadSprites = new Sprite[Awnings.Length + (ShopSigns?.Length ?? 0)];
            for (int i = 0; i < overheadSprites.Length; i++)
            {
                bool sign = i >= Awnings.Length;
                var area = sign ? ShopSigns[i - Awnings.Length] : Awnings[i];
                var rect = new Rect(area.x, source.rect.height - area.yMax, area.width, area.height);
                var overlay = new GameObject((sign ? "Sign " : "Awning ") + i).AddComponent<SpriteRenderer>();
                overlay.transform.SetParent(Map.transform, false);
                overlay.transform.localPosition = (rect.center - source.pivot) / source.pixelsPerUnit;
                overheadSprites[i] = Sprite.Create(source.texture, rect, Vector2.one * .5f,
                    source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                overlay.sprite = overheadSprites[i];
                overlay.sharedMaterial = Map.sharedMaterial;
                overlay.sortingOrder = 500;
                overlay.color = sign ? Color.white : new Color(1, 1, 1, .62f);
            }
        }

        private void OnDestroy()
        {
            if (overheadSprites == null) return;
            foreach (var sprite in overheadSprites) Destroy(sprite);
        }

        public void Enter(PlayerMotor player, Vector2 arrival, CampusMinimap minimap, CampusCamera camera)
        {
            gameObject.SetActive(true);
            var body = player.GetComponent<Rigidbody2D>();
            body.linearVelocity = Vector2.zero;
            body.position = arrival;
            player.transform.position = arrival;
            player.ResetFacing();
            Physics2D.SyncTransforms();
            var bounds = Map.bounds;
            var area = new Rect(bounds.min, bounds.size);
            camera.Focus(area);
            minimap.ShowZone(this, area);
            if (TryGetComponent<CityInteriors>(out var shops))
                shops.Arrive(player, minimap, camera, area);
        }
    }
}
