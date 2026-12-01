using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Kturker.UnityBase.Core.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace Kturker.UnityBase.Tests.PlayMode
{
    // The kit's motion at Time.timeScale = 0 (the pause panel): everything runs on unscaled time. The tests run in every
    // game, dressed or not: they start from their own style and an empty skin, never the project's (a game's skin font,
    // colours or button sprites would change what they measure), and give the project's skin back afterwards
    public sealed class KitMotionTests
    {
        // Frames in a batchmode editor can be long; a tween ends on the first frame past its duration
        private const float Slack = 0.15f;

        private readonly List<Object> made = new List<Object>();
        private GameObject canvas;
        private Palette palette;
        private IThemeSource theme;

        [SetUp]
        public void Pause()
        {
            GameSkin.ForTests(GameSkin.Parse("{}", _ => null, _ => null));
            canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            palette = ScriptableObject.CreateInstance<Palette>();
            theme = new FixedThemeSource(palette, Style("{}"));
            Time.timeScale = 0f;
        }

        [TearDown]
        public void Resume()
        {
            Time.timeScale = 1f;
            Time.captureDeltaTime = 0f;
            GameSkin.ForTests(null);
            Object.Destroy(canvas);
            Object.Destroy(palette);
            foreach (var o in made)
                if (o != null) Object.Destroy(o);
            made.Clear();
        }

        // A style of the kit's defaults (clean, Snappy, no fonts: the texts keep theirs) with json's fields over them
        private ThemeStyle Style(string json)
        {
            var style = ScriptableObject.CreateInstance<ThemeStyle>();
            JsonUtility.FromJsonOverwrite(json, style);
            made.Add(style);
            return style;
        }

        // A version 1 skin that dresses the kit (GameSkin.DressesKit): every button, card, sheet and dialog sprite, each
        // pressed sprite its own
        private GameSkin DressingSkin()
        {
            const string json = @"{""version"":1,""ui"":{""pack"":""test"",""sliceScale"":2,
 ""buttons"":{""primary"":{""normal"":""primary"",""pressed"":""primary_pressed"",""text"":""#FFFFFF""},
   ""secondary"":{""normal"":""secondary"",""pressed"":""secondary_pressed"",""text"":""#222222""},
   ""play"":{""normal"":""play"",""pressed"":""play_pressed"",""text"":""#331100""},
   ""icon"":{""normal"":""icon"",""pressed"":""icon_pressed"",""text"":""#FFEEDD""}},
 ""card"":""card"",""sheet"":""sheet"",""dialog"":""dialog""}}";
            var skin = GameSkin.Parse(json, path =>
            {
                var texture = new Texture2D(48, 48) { name = path };
                made.Add(texture);
                // A pressed sprite sits lower on its face than the normal one (a shorter lip): the label moves on a press
                var lip = path.EndsWith("_pressed") ? 4f : 12f;
                var sprite = Sprite.Create(texture, new Rect(0f, 0f, 48f, 48f), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                    new Vector4(12f, 12f + lip, 12f, 12f));
                sprite.name = path;
                made.Add(sprite);
                return sprite;
            }, _ => null);
            Assert.That(skin != null && skin.DressesKit, Is.True, "the test skin dresses the kit");
            return skin;
        }

        private MotionTimings Timings => UiMotion.Timings(theme.Style.Motion);

        private static async UniTask Realtime(float seconds)
        {
            var end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) await UniTask.Yield();
        }

        [UnityTest]
        public IEnumerator PressFeedbackPlaysWhilePaused() => UniTask.ToCoroutine(async () =>
        {
            var button = KitFactory.Button(canvas.transform, "Resume", KitButtonVariant.Primary);
            button.Bind(theme);
            var press = button.GetComponent<PressFeedback>();
            var timings = Timings;

            press.OnPointerDown(new PointerEventData(EventSystem.current));
            await Realtime(timings.Press + Slack);
            Assert.That(button.transform.localScale.x, Is.EqualTo(timings.PressScale).Within(0.001f), "pressed down at timeScale 0");
            Assert.That(press.Busy, Is.True);

            press.OnPointerUp(new PointerEventData(EventSystem.current));
            await Realtime(timings.Release + Slack);
            Assert.That(button.transform.localScale, Is.EqualTo(Vector3.one), "back to 1 within the release time");
            Assert.That(press.Busy, Is.False);
            Assert.That(Time.timeScale, Is.Zero);
        });

        // Like the button's edge (KitButton): the finger that slides off lets it spring back, and coming back with the same
        // finger presses it again; another pointer passing over it does not
        [UnityTest]
        public IEnumerator PressFeedbackFollowsTheFingerOffAndBack() => UniTask.ToCoroutine(async () =>
        {
            var button = KitFactory.Button(canvas.transform, "Play", KitButtonVariant.Primary);
            button.Bind(theme);
            var press = button.GetComponent<PressFeedback>();
            var timings = Timings;
            var finger = new PointerEventData(EventSystem.current) { pointerPress = button.gameObject };

            press.OnPointerDown(finger);
            await Realtime(timings.Press + Slack);
            Assert.That(button.transform.localScale.x, Is.EqualTo(timings.PressScale).Within(0.001f));

            press.OnPointerExit(finger);
            await Realtime(timings.Release + Slack);
            Assert.That(button.transform.localScale, Is.EqualTo(Vector3.one), "slid off: back to 1 while the finger is still down");
            Assert.That(press.Busy, Is.False);

            press.OnPointerEnter(new PointerEventData(EventSystem.current));
            await Realtime(timings.Press + Slack);
            Assert.That(button.transform.localScale, Is.EqualTo(Vector3.one), "another pointer passing over does not press it");

            press.OnPointerEnter(finger);
            await Realtime(timings.Press + Slack);
            Assert.That(button.transform.localScale.x, Is.EqualTo(timings.PressScale).Within(0.001f), "back on with the same finger");

            press.OnPointerUp(finger);
            await Realtime(timings.Release + Slack);
            Assert.That(button.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(press.Busy, Is.False);
        });

        [UnityTest]
        public IEnumerator SheetOpensWhilePaused() => UniTask.ToCoroutine(async () =>
        {
            var sheet = KitFactory.Sheet(canvas.transform, "Sheet", SheetPlacement.Bottom, 900f);
            sheet.Bind(theme);
            var timings = Timings;

            sheet.Open();
            Assert.That(sheet.gameObject.activeSelf, Is.True);
            await UniTask.Yield();
            Assert.That(sheet.Panel.anchoredPosition.y, Is.LessThan(-KitFactory.SheetOverhang - 100f), "starts below the screen");
            await Realtime(timings.Sheet + Slack);
            Assert.That(sheet.Animating, Is.False);
            Assert.That(sheet.Progress, Is.EqualTo(1f));
            Assert.That(sheet.Dim.alpha, Is.EqualTo(1f));
            Assert.That(sheet.Panel.anchoredPosition.y, Is.EqualTo(-KitFactory.SheetOverhang).Within(0.01f));

            sheet.Close();
            await Realtime(timings.Transition + Slack);
            Assert.That(sheet.gameObject.activeSelf, Is.False);
            Assert.That(sheet.IsOpen, Is.False);
        });

        [UnityTest]
        public IEnumerator Switch_slides_and_count_up_counts_while_paused() => UniTask.ToCoroutine(async () =>
        {
            var toggle = KitFactory.Switch(canvas.transform, "Music");
            var score = KitFactory.CountUp(canvas.transform, "Score", TextRole.Display, 96f);
            toggle.Bind(theme);
            score.Bind(theme);
            var timings = Timings;
            await UniTask.Yield();

            toggle.Toggle.isOn = false;
            score.CountTo(120);
            await Realtime(Mathf.Max(timings.Release, timings.CountUp) + Slack);
            Assert.That(toggle.Position, Is.EqualTo(0f));
            Assert.That(score.Value, Is.EqualTo(120));
        });

        [UnityTest]
        public IEnumerator A_segmented_picker_built_at_run_time_answers_taps() => UniTask.ToCoroutine(async () =>
        {
            var picker = KitFactory.Segmented(canvas.transform, "Difficulty", 3);
            picker.Bind(theme);
            var changes = new System.Collections.Generic.List<int>();
            picker.Changed += changes.Add;
            await UniTask.Yield();

            picker.Option(2).onClick.Invoke();
            picker.Option(2).onClick.Invoke();
            Assert.That(picker.Selected, Is.EqualTo(2));
            Assert.That(changes, Is.EqualTo(new[] { 2 }), "a tap on the chosen option changes nothing");
            await Realtime(Timings.Release + Slack);
            Assert.That(picker.Indicator.rectTransform.anchorMin.x, Is.EqualTo(2f / 3f).Within(0.001f));
        });

        // Disabling the component alone (enabled = false, its object still active) while it moves leaves no coroutine
        // behind: pressed again at once, it shrinks at the profile's speed, not twice as fast with two coroutines stepping
        // its tween. Frames are 1/60 s (captureDeltaTime) so the count is exact
        [UnityTest]
        public IEnumerator PressFeedback_disabled_mid_press_runs_one_tween_when_pressed_again() => UniTask.ToCoroutine(async () =>
        {
            var calm = new FixedThemeSource(palette, Style("{\"motion\":0}"));
            var button = KitFactory.Button(canvas.transform, "Resume", KitButtonVariant.Primary);
            button.Bind(calm);
            var press = button.GetComponent<PressFeedback>();
            var timings = UiMotion.Timings(MotionProfile.Calm);
            Time.captureDeltaTime = 1f / 60f;
            press.OnPointerDown(new PointerEventData(EventSystem.current));
            await UniTask.Yield();
            await UniTask.Yield();
            Assert.That(button.transform.localScale.x, Is.LessThan(1f), "moving");

            press.enabled = false;
            Assert.That(button.transform.localScale, Is.EqualTo(Vector3.one), "disabled: back up at once");
            press.enabled = true;
            press.OnPointerDown(new PointerEventData(EventSystem.current));
            // Three quarters of the press: one coroutine is still on its way down, two would have arrived at half of it
            var elapsed = 0f;
            while (elapsed < timings.Press * 0.75f)
            {
                await UniTask.Yield();
                elapsed += Time.unscaledDeltaTime;
            }
            Assert.That(button.transform.localScale.x, Is.GreaterThan(timings.PressScale + 1e-4f),
                $"still shrinking after {elapsed:0.000} s of a {timings.Press} s press");
            await Realtime(timings.Press + Slack);
            Assert.That(button.transform.localScale.x, Is.EqualTo(timings.PressScale).Within(0.001f), "pressed down");
        });

        // A pressed button (Pause's Menu, at timeScale 0) comes back at once when its object is disabled or it stops being
        // interactable while the finger is still down: a chunky button's body off its edge, and a skin's pressed sprite
        // (the label back on the normal sprite's face)
        [UnityTest]
        public IEnumerator Pressed_button_comes_back_when_disabled_or_made_uninteractable() => UniTask.ToCoroutine(async () =>
        {
            var chunky = Style("{\"familyId\":\"bright\",\"cornerRadius\":28,\"shadowStrength\":0.4}");
            Assert.That(KitShape.Chunky(chunky), Is.True, "a chunky style (no skin dressing the kit)");
            await PressedComesBack("chunky", new FixedThemeSource(palette, chunky), false);

            GameSkin.ForTests(DressingSkin());
            await PressedComesBack("skinned", new FixedThemeSource(palette, Style("{}")), true);
        });

        private async UniTask PressedComesBack(string kind, IThemeSource source, bool skinned)
        {
            var button = KitFactory.Button(canvas.transform, $"Menu {kind}", KitButtonVariant.Danger);
            button.Bind(source);
            await UniTask.Yield();
            var body = button.Body.rectTransform;
            var label = button.Label.rectTransform;
            var before = (body.offsetMin, body.offsetMax, label.anchoredPosition, button.Body.sprite);
            void AssertBack(string what)
            {
                Assert.That(button.Pressed, Is.False, $"{kind}, {what}: up");
                Assert.That(Vector2.Distance(body.offsetMin, before.Item1), Is.LessThan(1e-4f), $"{kind}, {what}: body min");
                Assert.That(Vector2.Distance(body.offsetMax, before.Item2), Is.LessThan(1e-4f), $"{kind}, {what}: body max");
                Assert.That(Vector2.Distance(label.anchoredPosition, before.Item3), Is.LessThan(1e-4f), $"{kind}, {what}: label");
                Assert.That(button.Body.sprite, Is.SameAs(before.Item4), $"{kind}, {what}: body sprite");
            }

            button.OnPointerDown(new PointerEventData(EventSystem.current));
            Assert.That(button.Pressed, Is.True, $"{kind}: down");
            if (skinned)
            {
                Assert.That(button.Body.sprite, Is.Not.SameAs(before.Item4), "skinned: the pressed sprite shows");
                Assert.That(label.anchoredPosition, Is.Not.EqualTo(before.Item3), "skinned: the label sits on the pressed face");
            }
            button.gameObject.SetActive(false);
            AssertBack("disabled");
            button.gameObject.SetActive(true);
            await UniTask.Yield();
            AssertBack("enabled again");

            button.OnPointerDown(new PointerEventData(EventSystem.current));
            Assert.That(button.Pressed, Is.True, $"{kind}: down again");
            button.Button.interactable = false;
            await UniTask.Yield();
            await UniTask.Yield();
            AssertBack("made uninteractable");
            button.OnPointerUp(new PointerEventData(EventSystem.current));
            AssertBack("the finger's up after");
        }

        [UnityTest]
        public IEnumerator Decor_drifts_while_paused() => UniTask.ToCoroutine(async () =>
        {
            var decor = KitFactory.Decor(canvas.transform, "Circle", KitDecorShape.Circle, ThemeRole.Primary, 0.1f, 200f, 0f, 20f, 0f);
            decor.Bind(theme);
            var rect = (RectTransform)decor.transform;
            await UniTask.Yield();
            var start = rect.anchoredPosition.y;
            // A quarter of the cycle (KitDecor.Breaths breaths) at timeScale 0 lifts it most of its drift
            await Realtime(Timings.Breath * KitDecor.Breaths / 4f);
            Assert.That(rect.anchoredPosition.y - start, Is.GreaterThan(10f), "moved at timeScale 0");
            Assert.That(Time.timeScale, Is.Zero);
        });
    }
}
