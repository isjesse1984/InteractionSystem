using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using Phoretell.InteractionSystem.Examples;
namespace Phoretell.InteractionSystem.Tests
{
    public sealed class DoorAcceptanceTests
    {
        GameObject player, door;
        Interactor interactor;
        ManualInteractionInput input;
        DemoMechanism mechanism;
        PhoretellInteractable target;
        [UnitySetUp] public IEnumerator Setup()
        {
            player = new GameObject("Player"); input = player.AddComponent<ManualInteractionInput>();
            var detector = player.AddComponent<RaycastInteractionDetector>(); detector.RayOrigin = player.transform;
            interactor = player.AddComponent<Interactor>(); interactor.InputComponent = input; interactor.DetectorComponent = detector;
            door = GameObject.CreatePrimitive(PrimitiveType.Cube); door.name = "Door"; door.transform.position = Vector3.forward * 2;
            mechanism = door.AddComponent<DemoMechanism>(); mechanism.Kind = DemoMechanismKind.Door;
            target = door.AddComponent<PhoretellInteractable>();
            Add("toggle", InteractionGesture.Press); Add("knock", InteractionGesture.DoublePress); Add("manual", InteractionGesture.Hold); Add("stop", InteractionGesture.Release);
            target.Actions.Add(new InteractionAction { Id = "inspect", Channel = InteractionChannel.Secondary, Executor = mechanism });
            Physics.SyncTransforms(); yield return null;
        }
        void Add(string id, InteractionGesture gesture) => target.Actions.Add(new InteractionAction { Id = id, Gesture = gesture, Executor = mechanism, HoldThreshold = .15f });
        [UnityTearDown] public IEnumerator Cleanup() { if (player) Object.Destroy(player); if (door) Object.Destroy(door); yield return null; }
        IEnumerator Tap() { input.SetPrimary(true); yield return null; input.SetPrimary(false); yield return null; }
        IEnumerator Hold() { input.SetPrimary(true); yield return new WaitForSecondsRealtime(.2f); Assert.That(mechanism.Moving, Is.True); }
        [UnityTest] public IEnumerator SingleWaitsThenOpens() { yield return Tap(); Assert.That(mechanism.PressCount, Is.Zero); yield return new WaitForSecondsRealtime(.3f); Assert.That(mechanism.PressCount, Is.EqualTo(1)); }
        [UnityTest] public IEnumerator DoubleKnocksWithoutOpening() { yield return Tap(); yield return Tap(); yield return new WaitForSecondsRealtime(.3f); Assert.That(mechanism.KnockCount, Is.EqualTo(1)); Assert.That(mechanism.PressCount, Is.Zero); }
        [UnityTest] public IEnumerator HoldMovesReleaseStopsWithoutClick() { yield return Hold(); input.SetPrimary(false); yield return null; yield return new WaitForSecondsRealtime(.3f); Assert.That(mechanism.Moving, Is.False); Assert.That(mechanism.HoldCount, Is.EqualTo(1)); Assert.That(mechanism.PressCount, Is.Zero); Assert.That(interactor.PrimaryActive, Is.Null); }
        [UnityTest] public IEnumerator LookingAwayCancels() { yield return Hold(); player.transform.rotation = Quaternion.Euler(0, 180, 0); yield return null; Assert.That(mechanism.Moving, Is.False); Assert.That(interactor.Target, Is.Null); }
        [UnityTest] public IEnumerator WalkingOutOfRangeCancels() { yield return Hold(); player.transform.position = Vector3.back * 10; yield return null; Assert.That(mechanism.Moving, Is.False); }
        [UnityTest] public IEnumerator DisablingTargetCancels() { yield return Hold(); target.enabled = false; yield return null; Assert.That(mechanism.Moving, Is.False); }
        [UnityTest] public IEnumerator DisablingInteractorCancels() { yield return Hold(); interactor.enabled = false; Assert.That(mechanism.Moving, Is.False); Assert.That(interactor.PrimaryActive, Is.Null); }
        [UnityTest] public IEnumerator DestroyingTargetClearsState() { yield return Hold(); Object.Destroy(door); yield return null; yield return null; Assert.That(interactor.Target, Is.Null); Assert.That(interactor.PrimaryActive, Is.Null); }
        [UnityTest] public IEnumerator SceneUnloadClearsFocus() { var scene = SceneManager.CreateScene("InteractionCleanup"); SceneManager.MoveGameObjectToScene(door, scene); yield return Hold(); yield return SceneManager.UnloadSceneAsync(scene); yield return null; Assert.That(interactor.Target, Is.Null); Assert.That(interactor.PrimaryActive, Is.Null); }
    }
}
