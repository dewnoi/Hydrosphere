using UnityEngine;

namespace Hydrosphere.Dialogue
{
    [CreateAssetMenu(fileName = "NewSpeakerData", menuName = "Hydrosphere/Dialogue/Speaker Data")]
    public class SpeakerData : ScriptableObject
    {
        public string DisplayName;

        public Sprite Portrait;

        public DialogueVoice Voice = new DialogueVoice();
    }
}
