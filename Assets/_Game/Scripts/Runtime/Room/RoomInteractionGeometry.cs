using UnityEngine;

namespace Signal.Room
{
    /// <summary>Isolates the room pointer queries while retaining occluding geometry.</summary>
    public static class RoomInteractionGeometry
    {
        public static int RaycastMask { get; private set; } = Physics.DefaultRaycastLayers;

        public static void Prepare(Transform root)
        {
            int layer=LayerMask.NameToLayer("RoomInteraction");
            if(layer<0)return;
            RaycastMask=1<<layer;
            foreach(var collider in root.GetComponentsInChildren<Collider>(true))
                collider.gameObject.layer=layer;
            // Keep the inexpensive authored primitives: walls and solid furniture
            // prevent pointer clicks passing through to interactive objects behind them.
        }
    }
}
