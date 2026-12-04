using UnityEngine;

namespace Hydrosphere.UI
{
    // Show tutorial when the scene starts or when need to debug
    public class TutorialTrigger : MonoBehaviour
    {
        [SerializeField] private TutorialData _tutorial;
        [SerializeField] private bool _showOnStart = true;

        private void Start()
        {
            if (_showOnStart) Show();
        }

        [ContextMenu("Show Tutorial")]
        public void Show()
        {
            WindowManager.Instance?.ShowTutorial(_tutorial);
        }
    }
}
