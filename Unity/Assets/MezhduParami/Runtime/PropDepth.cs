using UnityEngine;

namespace MezhduParami
{
    // Match PlayerMotor's Y order at the base, even after moving a prop in the editor.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PropDepth : MonoBehaviour
    {
        public float FootOffset;

        private void OnEnable()
        {
            GetComponent<SpriteRenderer>().sortingOrder =
                Mathf.RoundToInt((FootOffset - transform.position.y) * 16);
        }
    }
}
