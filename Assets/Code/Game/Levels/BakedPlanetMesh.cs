using UnityEngine;

namespace Bubbling.Game.Levels
{
    /// <summary>
    /// The file a Level's baked Planet mesh is stored in (ADR 0009): the Mesh is a sub-asset of this object, so the whole file is serialized
    /// binary even though the project forces text, and Git LFS stores it. Scenes reference the Mesh, never this object.
    /// </summary>
    [PreferBinarySerialization]
    public sealed class BakedPlanetMesh : ScriptableObject
    {
        [SerializeField] private Mesh _mesh;

        /// <summary>The baked Planet mesh, in the unit-diameter space of Unity's sphere.</summary>
        public Mesh Mesh => _mesh;
    }
}
