using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.UI
{
    [Serializable]
    public class TutorialPage
    {
        public string Title;

        public Sprite Image;

        [TextArea(3, 10)] public string Description;
    }

    [CreateAssetMenu(fileName = "NewTutorialData", menuName = "Hydrosphere/Tutorial Data")]
    public class TutorialData : ScriptableObject
    {
        // Allow the player to skip with ESC
        public bool CanSkip = true;

        public List<TutorialPage> Pages = new List<TutorialPage>();
    }
}
