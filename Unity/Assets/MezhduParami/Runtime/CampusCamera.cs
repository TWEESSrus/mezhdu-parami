using UnityEngine;

namespace MezhduParami
{
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(50)]
    public sealed class CampusCamera : MonoBehaviour
    {
        public Transform Target;
        public Rect MapBounds;
        [SerializeField, Min(0.01f)] private float smoothTime = 0.18f;
        private Camera view;
        private Vector2 velocity;
        private float streetSize;
        private bool framed;

        private void Awake()
        {
            view = GetComponent<Camera>();
            streetSize = view.orthographicSize;
            if (Target != null) PositionAt(ClampToMap(Target.position));
        }

        public void Focus(Rect area, bool frameRoom = false)
        {
            MapBounds = area;
            framed = frameRoom;
            UpdateLens();
            velocity = Vector2.zero;
            PositionAt(ClampToMap(Target.position));
        }

        private void UpdateLens()
        {
            // Keep the doorway above the HUD and fit the whole shop even in a narrow window.
            view.orthographicSize = framed
                ? Mathf.Max(MapBounds.height * .64f, MapBounds.width * .55f / view.aspect)
                : streetSize;
        }

        private void LateUpdate()
        {
            if (Target == null) return;
            if (framed) UpdateLens();
            var target = ClampToMap(Target.position);
            PositionAt(ClampToMap(Vector2.SmoothDamp(transform.position, target, ref velocity, smoothTime)));
        }

        private Vector2 ClampToMap(Vector2 position)
        {
            float halfHeight = view.orthographicSize;
            float halfWidth = halfHeight * view.aspect;
            return new Vector2(
                ClampAxis(position.x, MapBounds.xMin, MapBounds.xMax, halfWidth),
                ClampAxis(position.y, MapBounds.yMin, MapBounds.yMax, halfHeight));
        }

        private static float ClampAxis(float value, float min, float max, float halfView) =>
            max - min > halfView * 2f ? Mathf.Clamp(value, min + halfView, max - halfView) : (min + max) * 0.5f;

        private void PositionAt(Vector2 position) => transform.position = new Vector3(position.x, position.y, transform.position.z);
    }
}
