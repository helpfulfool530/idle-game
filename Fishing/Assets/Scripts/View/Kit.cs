using UnityEngine;

namespace Fishing.View
{
    /// <summary>One kind of scenery that Tools/art/fetch.py downloaded and the editor prepared: its shapes from near to far.</summary>
    [System.Serializable]
    public sealed class Prop
    {
        public string Id, Use;
        /// <summary>Metres tall and wide, as it stands in the world at scale 1.</summary>
        public Vector3 Size;
        public Mesh[] Meshes;
        public Material[] Materials;
    }

    /// <summary>Everything the editor prepared, kept in Resources so that the game can find it.</summary>
    public sealed class Kit : ScriptableObject
    {
        public Prop[] Props = new Prop[0];
        public Texture2DArray GroundColour, GroundNormal;
        public Texture2D Bark, BarkNormal, Planks, PlanksNormal, Rock, RockNormal;
        public Material Sky, Ground, Water, Fish, Line, Thing;
    }
}
