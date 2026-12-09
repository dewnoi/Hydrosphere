using UnityEngine;

namespace Hydrosphere.Rendering
{
    // For adding backdrop for camera.
    [RequireComponent(typeof(Camera))]
    public class CameraBackground : MonoBehaviour
    {
        [SerializeField] private Sprite _sprite;
        [SerializeField] private int _sortingOrder = -10000;

        private Camera _camera;
        private SpriteRenderer _renderer;

        private void Awake()
        {
            _camera = GetComponent<Camera>();

            var backdrop = new GameObject("CameraBackground");
            backdrop.transform.SetParent(transform, false);

            _renderer = backdrop.AddComponent<SpriteRenderer>();
            _renderer.sprite = _sprite;
            _renderer.sortingOrder = _sortingOrder;
        }

        // to update after moving camera.
        private void LateUpdate()
        {
            if (_sprite == null || !_camera.orthographic) return;

            float viewHeight = _camera.orthographicSize * 2f;
            float viewWidth = viewHeight * _camera.aspect;
            Vector2 spriteSize = _sprite.bounds.size;

            float scale = Mathf.Max(viewWidth / spriteSize.x, viewHeight / spriteSize.y);

            Transform backdrop = _renderer.transform;
            backdrop.localScale = new Vector3(scale, scale, 1f);
            backdrop.localPosition = new Vector3(0f, 0f, _camera.farClipPlane - 1f);
            backdrop.localRotation = Quaternion.identity;
        }
    }
}
