# Connect your own gameplay

[Back to the User Guide](UserGuide.md)

Start with a working player and interactable. If you do not have those yet, complete the User Guide's light-switch tutorial first.

## Choose the simplest connection

| What your action needs | Use |
| --- | --- |
| Call a public method once, such as OpenDoor() | On Begin in the Inspector |
| Update while held, or know which player interacted | A component implementing IInteractionExecutor |
| Check a rule, such as whether power is available | A component implementing IInteractionCondition |

You can use events and an executor together, but both will run. Connect a toggle through only one of them unless you intentionally want both callbacks.

## 1. Call an existing public method

Your component can expose a method such as:

```csharp
public void OpenDoor()
{
    // Run your game's door-opening code here.
}
```

This is a method to put inside your existing MonoBehaviour, not a complete script.

1. Attach your gameplay component to a scene object.
2. Select the interactable and expand its action.
3. Choose **Primary / Press** for a first test.
4. Under **On Begin**, click **+**.
5. Drag the object with your component into the event's object field.
6. Choose your component and its public method from the dropdown.
7. Leave Executor empty and test in Play Mode.

The [User Guide](UserGuide.md) includes a complete copyable light-switch script.

## 2. Make a valve turn while held

An executor receives four callbacks. For a Hold action:

| Method | When it runs |
| --- | --- |
| Begin | Once, when the hold threshold is reached. |
| Tick | Each update while the hold remains active. |
| Complete | When the player releases the button normally. |
| Cancel | When interrupted, such as when the player looks away. |

Create `ValveAction.cs` in your own scripts folder:

```csharp
using UnityEngine;
using Phoretell.InteractionSystem;

public sealed class ValveAction : MonoBehaviour, IInteractionExecutor
{
    public Transform Valve;
    public float DegreesPerSecond = 30f;

    public void Begin(in InteractionContext context) { }

    public void Tick(in InteractionContext context)
    {
        if (Valve != null)
        {
            Valve.Rotate(Vector3.forward,
                DegreesPerSecond * context.DeltaTime, Space.Self);
        }
    }

    public void Complete(in InteractionContext context) { }
    public void Cancel(in InteractionContext context,
        CancellationReason reason) { }
}
```

Wire it up:

1. Add ValveAction to the interactable object.
2. Drag the transform that should rotate into **Valve**.
3. Add an action with a unique Id, such as `valve.turn`.
4. Choose **Primary / Hold** and set **Hold Threshold** to 0.4 seconds.
5. Drag the ValveAction component into the action's **Executor** field.
6. Leave the UnityEvent callbacks empty for this example.
7. Enter Play Mode, look at the object, and hold E. After the threshold, the assigned transform should turn. Release E or look away to stop it.

`context.DeltaTime` keeps rotation speed consistent across frame rates. This example needs no cleanup because it changes rotation only inside Tick. If your Begin starts audio, particles, or another ongoing effect, stop that effect in both Complete and Cancel. Cleanup should tolerate destroyed objects.

Do not read raw keyboard input inside the executor. The framework has already resolved the gesture that started it.

## 3. Require power before an action can run

A condition answers: “Can this action run now?” It also supplies a reason when the answer is no.

Create `PowerCondition.cs`:

```csharp
using UnityEngine;
using Phoretell.InteractionSystem;

public sealed class PowerCondition : MonoBehaviour, IInteractionCondition
{
    public bool Powered;

    public bool Evaluate(in InteractionContext context, out string reason)
    {
        reason = Powered ? null : "Power unavailable";
        return Powered;
    }
}
```

1. Attach PowerCondition to a scene object.
2. Add it to the interaction action's **Conditions** list.
3. Enable **Show When Unavailable** if you want the prompt to explain the lock.
4. Test with Powered off: the action should be unavailable.
5. Turn Powered on: the action should become available.

Every condition assigned to an action must pass. A missing or invalid condition blocks the action.

Keep Evaluate free of gameplay changes: the framework and UI may call it several times. Put changes such as consuming an item in your action code. Use `context.Interactor` to find the player who is acting and query your own inventory or permission system.

The included Boolean Condition already provides a simple allowed/not-allowed switch if you do not need custom code.

## Assembly definitions

All public extension types use the `Phoretell.InteractionSystem` namespace. If your scripts use an assembly definition, add a reference to the **Phoretell.InteractionSystem** assembly. A using statement alone does not add an assembly reference.

---

# Advanced extensions

Most projects can use the event or component approaches above. The following options are for code-driven composition and custom target/detection systems.

## Plain C# composition

`InteractionAction.CustomExecutor` and `CustomCondition` accept plain C# interface instances. They are nonserialized. Assign them when your gameplay component initializes. Component executors and UnityEvents remain serialized for Inspector workflows.

For dynamic action sets implement `IInteractable` on your own component. Return the currently relevant actions from `GetActions(in InteractionContext, List<InteractionAction>)`. Append to the supplied list without clearing it. Reuse action instances. Removing the active action cancels it on the next tick. Changing Enabled or a condition also cancels it.

For new detection implement `IInteractionDetector` and assign the component to Detector Component, or inject a plain C# detector through DetectorOverride. Return an InteractionHit with your target and relevant geometry. Keep selection deterministic and respect obstruction/range rules appropriate to your game.

All public extension contracts are in namespace `Phoretell.InteractionSystem`. Consumer assembly definitions should reference `Phoretell.InteractionSystem`.


---

<a id="architecture"></a>

<a id="architecture-architecture-reference"></a>
## Architecture reference

[Back to the User Guide](UserGuide.md)

This document is for developers extending or reviewing the framework. To configure your first object, start with the User Guide instead.

<a id="architecture-what-happens-when-a-player-presses-e"></a>
### What happens when a player presses E?

1. **Input component** reports Primary pressed, held, or released. It translates a physical control into a channel.
2. **Detector** finds the target. The default Raycast Detector checks forward from an origin or camera and respects range, layers, and blocking colliders.
3. **Target resolver** finds the interactable on the hit object or its parents, or uses an explicit Target Reference.
4. **Interactable** supplies its actions: what this object lets the player do.
5. **GestureResolver** decides whether the input sequence is a Press, Double Press, Hold, or release gesture.
6. **Interactor** checks availability and selects one matching action by priority, then list order.
7. **Executor and events** run the gameplay callbacks. Optional UI reads the state to display prompts.

The Interactor coordinates these parts. Gameplay such as doors and pickups lives in your components. There is no global player singleton; each interactor has its own focus and gesture state.

<a id="architecture-where-should-i-put-my-change"></a>
### Where should I put my change?

| Change | Extension point |
| --- | --- |
| Support another input source | IInteractionInputSource |
| Use proximity or a different targeting method | IInteractionDetector |
| Change how colliders map to targets | IInteractionTargetResolver |
| Supply a dynamic list of actions | IInteractable |
| Add a rule that permits or blocks use | IInteractionCondition |
| Implement the gameplay action | IInteractionExecutor or UnityEvents |
| Build a different prompt UI | Read interactor state and subscribe to its events |

For executable component examples, see [Custom actions](CreatingCustomActions.md). For button state details, see [Input integration](InputIntegration.md).

<a id="architecture-two-important-ownership-rules"></a>
### Two important ownership rules

- Reuse action instances while they remain available. Creating new instances each frame loses their cooldown identity and can cancel active holds.
- Give each interactor its own input source when that source consumes input state, such as Manual Input. Multiple actors can focus one target; exclusive use is a rule your gameplay code must implement.

The remaining sections describe the exact contracts, assemblies, events, and timing rules.

<a id="architecture-assemblies"></a>
### Assemblies

| Assembly | Role | References |
| --- | --- | --- |
| Phoretell.InteractionSystem | Core runtime, action model, conditions, raycast and baseline input adapters | Unity |
| Phoretell.InteractionSystem.UI | Optional IMGUI presenter | Core |
| Phoretell.InteractionSystem.Examples | Sample gameplay/controller | Core, UI |
| Phoretell.InteractionSystem.InputSystem | Optional package integration | Core, Unity.InputSystem |
| Phoretell.InteractionSystem.Editor | Window, inspectors, diagnostics, sample generation | Core, UI, Examples; Editor only |
| Phoretell.InteractionSystem.Tests | Edit Mode tests | Core, Editor, Examples |
| Phoretell.InteractionSystem.PlayTests | Play Mode tests | Core, Examples |
| Phoretell.InteractionSystem.InputTests | Optional Input System Play Mode tests | Core, integration, Unity.InputSystem |

The Input System assembly is constrained by a package version define. Runtime source has no UnityEditor reference. Tests are constrained by UNITY_INCLUDE_TESTS and TestAssemblies. The complete editor's demo command depends on the example assembly; keep the shipped editor and examples together. Core can be integrated separately without either.

<a id="architecture-contracts-and-lifecycle"></a>
### Contracts and lifecycle

- `IInteractionInputSource`: provides semantic ButtonState values once per interactor tick; hardware labels are presentation data.
- `IInteractionDetector`: returns a target plus hit data; a custom proximity or sphere detector can replace raycasting.
- `IInteractionTargetResolver`: resolves a hit collider to an interactable. Default lookup caches the last successful target.
- `IInteractable`: owns availability, display name, action enumeration, and focus callbacks. Append current actions to the provided list. Keep action instances stable while they remain active; constructing fresh actions every frame cancels holds and resets cooldowns.
- `IInteractionCondition`: evaluates context and supplies a failure reason. Prefer pure, non-allocating evaluation.
- `IInteractionExecutor`: Begin, Tick, Complete, Cancel with typed context.

Context is a readonly value type containing actor, target, action, hit object/point/normal/distance, camera, origin, input source, channel, gesture, monotonic time, and delta time. Use your interactor/game components for additional gameplay data; the framework does not impose an inventory or player model.

The `Interaction` event carries Started, Updated, Executed, Completed, Cancelled, and Failed phases. Executed and Completed are emitted on successful completion. FocusChanged carries Enter/Stay/Exit with context; TargetChanged provides old/new targets. Subscribe/unsubscribe in your own OnEnable/OnDisable. Avoid callbacks that throw or recursively tick the interactor.

<a id="architecture-state-machine"></a>
### State machine

Idle → Down → (Holding or WaitingForSecond or completion). WaitingForSecond → SecondDown → (Holding or DoublePress). Holding → HoldRelease → Idle. Consumed tracks immediate presses until release. Cancel resets timers and suppresses a held input until release.

Options are snapshotted when a sequence starts. The second-press window is measured from first release. On a second press, Hold can win before release; otherwise DoublePress wins. Gesture emission never directly executes gameplay: the interactor selects one available action by priority then list order.

<a id="architecture-performance-and-boundaries"></a>
### Performance and boundaries

Core steady-state uses reused lists, a 64-hit ray buffer, cached callbacks, and value-type context/events. There is no per-frame LINQ, scene-wide search, or reflection. First-use list growth and application callbacks can allocate. The optional prompt refreshes strings at 10 Hz; IMGUI itself allocates and is not an allocation-free production UI promise.

Detection returns no target on query saturation. Explicit invalidation is available for target component topology edits. Collider instance IDs only stabilize ties in the current session; this is not deterministic lockstep or a networking package. Cooldowns are per action instance and use the supplied clock, normally unscaled time.

Multiple interactors can focus the same target independently. Focus events occur per actor, so shared highlight code should count focus owners if necessary. Exclusivity/reservation belongs in a custom condition/executor. Input source instances with consumptive state, including Manual Input, must not be shared between interactors.

