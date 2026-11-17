using UnityEngine;

namespace Hydrosphere.Dialogue
{
    // For debug
    public class DialogueTrigger : MonoBehaviour
    {
        [SerializeField] private DialogueData _dialogue;
        [SerializeField] private bool _playOnStart = true;

        private void Start()
        {
            if (_playOnStart) Play();
        }

        [ContextMenu("Play")]
        public void Play()
        {
            if (DialogueManager.Instance == null)
            {
                Debug.LogError("[DialogueTrigger] No DialogueManager in the scene.");
                return;
            }

            DialogueManager.Instance.Play(_dialogue);
        }
    }
}
