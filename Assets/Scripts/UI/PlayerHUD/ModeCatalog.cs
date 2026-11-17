using System;
using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.UI
{
    //  Modes the ModeBar shows.
    [CreateAssetMenu(fileName = "ModeCatalog", menuName = "Hydrosphere/UI/Mode Catalog")]
    public class ModeCatalog : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public GameMode Mode;
            public string Label;
            public Sprite Icon;
        }

        [SerializeField] private Entry[] _entries =
        {
            new Entry { Mode = GameMode.Build, Label = "Build" },
            new Entry { Mode = GameMode.Grid, Label = "Grid" }
        };

        public Entry[] Entries => _entries;
    }
}