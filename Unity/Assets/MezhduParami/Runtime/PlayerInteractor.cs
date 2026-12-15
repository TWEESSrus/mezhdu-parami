using UnityEngine;
using UnityEngine.InputSystem;

namespace MezhduParami
{
    public sealed class PlayerInteractor : MonoBehaviour
    {
        public PrototypeUI UI;
        [SerializeField] private float radius = 1.15f;
        private WorldInteraction target;

        private void Update()
        {
            if (UI == null || UI.InputBlocked) return;
            target = null;
            float closest = float.PositiveInfinity;
            foreach (var hit in Physics2D.OverlapCircleAll(transform.position, radius))
            {
                var candidate = hit.GetComponentInParent<WorldInteraction>();
                if (candidate == null) continue;
                Vector2 nearest = hit.ClosestPoint(transform.position);
                float distance = ((Vector2)transform.position - nearest).sqrMagnitude;
                if (distance >= closest) continue;
                if (BlockedByWall(hit, nearest)) continue;
                closest = distance;
                target = candidate;
            }
            UI.SetPrompt(target == null ? ""
                : "E — " + target.DisplayName);
            if (target != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                UI.OpenInteraction(target);
        }

        private readonly RaycastHit2D[] sightline = new RaycastHit2D[12];

        private bool BlockedByWall(Collider2D targetCollider, Vector2 nearest)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            int count = Physics2D.Linecast(transform.position, nearest, filter, sightline);
            for (int i = 0; i < count; i++)
            {
                var obstacle = sightline[i].collider;
                if (obstacle != targetCollider && obstacle.transform != transform) return true;
            }
            return false;
        }
    }
}
