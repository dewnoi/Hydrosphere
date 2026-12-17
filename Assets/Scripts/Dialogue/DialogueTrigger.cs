using Hydrosphere.UI;
using System;
using UnityEngine;

namespace Hydrosphere.Dialogue
{
    // For debug
    public class DialogueTrigger : MonoBehaviour
    {
        [SerializeField] private DialogueData _dialogue;
        [SerializeField] private bool _playOnStart = true;
        [SerializeField] private TutorialData _tutorialOnFinished = null;

        private Action _onDialogueEnd = null;

        // Called by LevelBootstrapper before Start
        public void SetUp(DialogueData dialogue, TutorialData tutorialOnFinished)
        {
            _dialogue = dialogue;
            _tutorialOnFinished = tutorialOnFinished;
            _playOnStart = dialogue != null || tutorialOnFinished != null;
        }

        private void Start()
        {
            if (_playOnStart) Play();
        }

        [ContextMenu("Play")]
        public void Play()
        {
            // No dialogue, open the tutorial straight away
            if (_dialogue == null)
            {
                if (_tutorialOnFinished != null && WindowManager.Instance != null)
                    WindowManager.Instance.ShowTutorial(_tutorialOnFinished);
                return;
            }

            if (DialogueManager.Instance == null)
            {
                Debug.LogError("[DialogueTrigger] No DialogueManager in the scene.");
                return;
            }

            _onDialogueEnd = BuildOnDialogueEndCallback();

            DialogueManager.Instance.Play(_dialogue, _onDialogueEnd);
        }
        private Action BuildOnDialogueEndCallback()
        {
            if (_tutorialOnFinished == null || WindowManager.Instance == null)
            {
                return null;
            }

            return () => WindowManager.Instance.ShowTutorial(_tutorialOnFinished);
        }
    }
}
