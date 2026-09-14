using UnityEngine;

namespace Hydrosphere.Structures
{
    /*  Just a marker for ScenePlacer to know whether it should place this object or not.
     */
    [RequireComponent(typeof(Structure))]
    public class ScenePlacedStructure : MonoBehaviour
    {
    }
}
