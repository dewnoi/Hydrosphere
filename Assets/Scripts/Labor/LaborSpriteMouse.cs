using UnityEngine;

namespace Hydrosphere.Labor
{
    public class LaborSpriteMouse : MonoBehaviour
    {
        private LaborView _view;

        public void Bind(LaborView view)
        {
            _view = view;
        }

        private void OnMouseEnter()
        {
            if (_view != null) _view.HandleMouseEnter();
        }

        private void OnMouseExit()
        {
            if (_view != null) _view.HandleMouseExit();
        }

        private void OnMouseDown()
        {
            if (_view != null) _view.HandleMouseDown();
        }
    }
}
