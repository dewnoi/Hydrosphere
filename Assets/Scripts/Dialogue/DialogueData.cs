using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Dialogue
{
    [Serializable]
    public class DialogueLine
    {
        public SpeakerData Speaker;

        [TextArea(2, 5)]
        public string Text;
    }

    [CreateAssetMenu(fileName = "NewDialogueData", menuName = "Hydrosphere/Dialogue/Dialogue Data")]
    public class DialogueData : ScriptableObject
    {
        public List<DialogueLine> Lines = new List<DialogueLine>();
    }
}
