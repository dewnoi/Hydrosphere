using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Structures
{
    // auto find every buildable (PlayerStructure) prefab under Resources/Structures.
    public static class StructureCatalog
    {
        private const string k_AssetFolder = "Structures";

        private static PlaceableOption[] _options;

        // clear the cache each Play to pick up structure asset changes
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            _options = null;
        }

        public static IReadOnlyList<PlaceableOption> AllOptions
        {
            get
            {
                InitializeData();
                return _options;
            }
        }

        private static void InitializeData()
        {
            // return if already load all data
            if (_options != null) return;

            GameObject[] prefabs = Resources.LoadAll<GameObject>(k_AssetFolder);
            List<PlaceableOption> found = new List<PlaceableOption>();

            foreach (GameObject prefab in prefabs)
            {
                if (prefab.GetComponent<PlayerStructure>() == null) continue;

                Structure structure = prefab.GetComponent<Structure>();
                if (structure.Data == null)
                {
                    Debug.LogWarning($"[StructureCatalog] {prefab.name} has no Data.", prefab);
                    continue;
                }

                found.Add(new PlaceableOption { prefab = prefab, data = structure.Data });
            }

            _options = found.ToArray();
        }
    }
}
