using UnityEngine;

namespace MezhduParami
{
    public sealed class WorldInteraction : MonoBehaviour
    {
        public string Id;
        public string DisplayName;
        public ActivityDefinition Activity;
        public WorldZone Destination;
        public Vector2 Arrival;
        public bool SellsSnack;
        [TextArea] public string Conversation;
    }
}
