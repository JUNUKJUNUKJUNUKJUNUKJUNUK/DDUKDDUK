using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    [DisallowMultipleComponent]
    public sealed class LiquidGlassInteractionController : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        public enum SurfaceState { Normal, Hover, Pressed, Released, Disabled, Selected }
        public SurfaceState State { get; private set; }
        [Range(80, 500)] public float SpringStiffness = 270;
        [Range(8, 50)] public float SpringDamping = 24;
        LiquidGlassSurface surface;
        Selectable selectable;
        bool hover, pressed, selected;
        float position, velocity, submitTime;

        void Start()
        {
            surface = GetComponent<LiquidGlassSurface>(); selectable = GetComponent<Selectable>();
            if (selectable == null) enabled = false;
            else selectable.transition = Selectable.Transition.None;
        }
        void Update() { Tick(Time.unscaledDeltaTime); }
        public void Tick(float delta)
        {
            if (surface == null) surface = GetComponent<LiquidGlassSurface>();
            if (selectable == null) selectable = GetComponent<Selectable>();
            if (surface == null || selectable == null) return;
            if (!selectable.IsInteractable())
            {
                pressed = false; position = velocity = 0;
                State = SurfaceState.Disabled; surface.SetResponse(-4); return;
            }
            if (submitTime > 0) { submitTime -= delta; pressed = submitTime > 0; }
            float target = pressed ? 1 : hover ? .22f : selected ? .12f : 0;
            float remaining = Mathf.Min(delta, .1f);
            while (remaining > 0)
            {
                float dt = Mathf.Min(remaining, 1f / 120f);
                velocity += ((target - position) * SpringStiffness - velocity * SpringDamping) * dt;
                position += velocity * dt;
                remaining -= dt;
            }
            bool moving = Mathf.Abs(position - target) > .001f || Mathf.Abs(velocity) > .01f;
            if (!moving) { position = target; velocity = 0; }
            State = pressed ? SurfaceState.Pressed : moving && position > target + .02f ? SurfaceState.Released :
                hover ? SurfaceState.Hover : selected ? SurfaceState.Selected : SurfaceState.Normal;
            surface.SetResponse(position);
        }
        public void OnPointerEnter(PointerEventData e) { hover = true; }
        public void OnPointerExit(PointerEventData e) { hover = false; pressed = false; }
        public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) pressed = true; }
        public void OnPointerUp(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) pressed = false; }
        public void OnSelect(BaseEventData e) { selected = true; }
        public void OnDeselect(BaseEventData e) { selected = false; pressed = false; }
        public void OnSubmit(BaseEventData e) { pressed = true; submitTime = .1f; }
        void OnDisable()
        {
            hover = pressed = selected = false; position = velocity = submitTime = 0;
            if (surface != null) surface.SetResponse(0);
        }
    }
}
