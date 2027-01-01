using UnityEngine;
using UnityEngine.EventSystems;
using Bainovia.Netcode;

namespace Bainovia.UI
{
    public sealed class MinimapCameraController : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private MobaCameraRig _rig;

        private void EnsureRig()
        {
            if (_rig == null) _rig = Object.FindAnyObjectByType<MobaCameraRig>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            EnsureRig();
            Move(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            EnsureRig();
            Move(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_rig != null) _rig.EndMinimapPan();
        }

        private void Move(PointerEventData eventData)
        {
            if (_rig == null) return;
            RectTransform rt = transform as RectTransform;
            if (rt == null) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, eventData.position, eventData.pressEventCamera, out local)) return;
            // minimap: 1 world unit = 1 pixel, center origin.
            Vector3 world = new Vector3(local.x, 0f, local.y);
            // clamp to map
            world.x = Mathf.Clamp(world.x, -97f, 97f);
            world.z = Mathf.Clamp(world.z, -97f, 97f);
            _rig.PanTo(world, true);
        }
    }
}