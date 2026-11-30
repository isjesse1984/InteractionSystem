#if PHORETELL_INPUT_SYSTEM
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Phoretell.InteractionSystem.InputSystemIntegration;
namespace Phoretell.InteractionSystem.Tests
{
    public sealed class InputAdapterTests
    {
        GameObject obj;
        Keyboard keyboard;
        InputSystemInteractionInput adapter;
        InputSettings.BackgroundBehavior background;
        InputSettings.UpdateMode updateMode;
#if UNITY_EDITOR
        InputSettings.EditorInputBehaviorInPlayMode editorInput;
#endif
        [SetUp] public void Setup()
        {
            background = InputSystem.settings.backgroundBehavior; updateMode = InputSystem.settings.updateMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
#if UNITY_EDITOR
            editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            keyboard = InputSystem.AddDevice<Keyboard>(); obj = new GameObject("Input Adapter"); adapter = obj.AddComponent<InputSystemInteractionInput>(); InputSystem.Update();
        }
        [TearDown] public void Cleanup()
        {
            Object.DestroyImmediate(obj); InputSystem.RemoveDevice(keyboard); InputSystem.settings.backgroundBehavior = background; InputSystem.settings.updateMode = updateMode;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
#endif
        }
        [Test] public void DefaultPrimaryHasPressHoldReleaseEdges()
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E)); InputSystem.Update();
            var input = adapter.ReadInput(); Assert.That(input.Primary.Pressed, Is.True, "Keyboard=" + keyboard.eKey.isPressed + ", held=" + input.Primary.Held + ", binding=" + adapter.GetBindingLabel(InteractionChannel.Primary) + ", play=" + Application.isPlaying); Assert.That(input.Primary.Held, Is.True); Assert.That(input.Secondary.Held, Is.False);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
            input = adapter.ReadInput(); Assert.That(input.Primary.Released, Is.True); Assert.That(input.Primary.Held, Is.False);
        }
        [Test] public void DefaultSecondaryIsIndependent()
        { InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q)); InputSystem.Update(); var input = adapter.ReadInput(); Assert.That(input.Secondary.Pressed, Is.True, "Keyboard=" + keyboard.qKey.isPressed + ", held=" + input.Secondary.Held + ", play=" + Application.isPlaying); Assert.That(input.Primary.Held, Is.False); }
        [Test] public void DisableStopsInput()
        { adapter.enabled = false; InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E)); InputSystem.Update(); Assert.That(adapter.ReadInput().Primary.Held, Is.False); }
        [Test] public void SharedActionRemainsEnabledUntilLastOwnerReleases()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>(); var map = new InputActionMap("Player"); asset.AddActionMap(map); var action = map.AddAction("Primary", InputActionType.Button, "<Keyboard>/e"); var reference = InputActionReference.Create(action);
            var second = new GameObject("Second"); second.SetActive(false);
            try
            {
                adapter.enabled = false; adapter.Primary = reference; adapter.enabled = true;
                var other = second.AddComponent<InputSystemInteractionInput>(); other.Primary = reference; second.SetActive(true);
                Assert.That(action.enabled, Is.True); adapter.enabled = false; Assert.That(action.enabled, Is.True); other.enabled = false; Assert.That(action.enabled, Is.False);
            }
            finally { Object.DestroyImmediate(second); Object.DestroyImmediate(reference); Object.DestroyImmediate(asset); }
        }
    }
}
#endif
