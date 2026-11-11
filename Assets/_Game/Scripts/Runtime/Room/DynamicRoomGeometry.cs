using UnityEngine;

namespace Signal.Room
{
    /// <summary>Opt out a prop hierarchy from build-time merging when its transform, mesh or material can change.</summary>
    [DisallowMultipleComponent]
    public sealed class DynamicRoomGeometry : MonoBehaviour { }
}
