using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kturker.UnityBase.Core.Presentation
{
    // Shrinks the object under the finger and springs it back on release, on unscaled time (it plays in the pause
    // panel). Sizes and curves come from the theme's motion profile. A non-interactable Selectable on the same object
    // does not move. Like the button's edge (KitButton), the finger that slides off lets it spring back and pressing
    // it again takes that finger coming back. It animates in a coroutine that runs only while it moves: no Update on
    // every button of a screen.
    public sealed class PressFeedback : KitElement, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler,
        IPointerEnterHandler
    {
        private KitTween scale;
        private bool pressed;
        private Selectable selectable;
        private Coroutine moving;

        // Pressed, or still on its way back
        public bool Busy => pressed || scale.Running;

        public void OnPointerDown(PointerEventData eventData) => Press();

        // uGUI sends the up to the pressed object wherever the finger is now
        public void OnPointerUp(PointerEventData eventData) => Release();

        // The finger slid off: back up until it comes back (the up may follow off the object)
        public void OnPointerExit(PointerEventData eventData) => Release();

        // Back on with the finger that pressed it (uGUI keeps the pressed object until the up); another finger or a mouse
        // passing over it does not press it
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (eventData != null && eventData.pointerPress == gameObject) Press();
        }

        private void Press()
        {
            if (selectable == null) selectable = GetComponent<Selectable>();
            if (selectable != null && !selectable.IsInteractable()) return;
            pressed = true;
            var timings = Timings;
            Move(timings.PressScale, timings.Press, Ease.OutCubic);
        }

        private void Release()
        {
            if (!pressed) return;
            pressed = false;
            var timings = Timings;
            Move(1f, timings.Release, timings.ReleaseEase);
        }

        private void Move(float target, float seconds, Ease ease)
        {
            scale.Start(transform.localScale.x, target, seconds, ease);
            Draw();
            if (scale.Running && moving == null && isActiveAndEnabled) moving = StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            while (scale.Running)
            {
                yield return null;
                if (scale.Step(Time.unscaledDeltaTime)) Draw();
            }
            moving = null;
        }

        private void Draw()
        {
            var value = scale.Value;
            transform.localScale = new Vector3(value, value, 1f);
        }

        // Disabling the component alone (enabled = false) does not stop its coroutines: stopped here, so a press after it is
        // enabled again runs one tween, not two at twice the speed
        private void OnDisable()
        {
            pressed = false;
            scale.Snap(1f);
            if (moving != null) StopCoroutine(moving);
            moving = null;
            transform.localScale = Vector3.one;
        }

        protected override void Apply(Palette palette, ThemeStyle style)
        {
        }
    }
}
