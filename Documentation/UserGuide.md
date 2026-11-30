# Interaction System: start here

Phoretell Interaction System 1.0.0 · Phoretell Development

## What does it do?

**Look at an object → press a button → run an action on that object.**

The system finds the object, checks whether interaction is allowed, and decides whether you pressed, double-pressed, or held the button. Your gameplay component supplies the result: opening a door, collecting an item, switching a light, or something else.

| Part | Where it goes | What it does |
| --- | --- | --- |
| Interactor | On the player | Manages that player's interactions. |
| Input component | Usually on the player | Tells the interactor when a button is pressed or released. |
| Raycast Detector | Usually on the player | Looks forward from the camera to find an object within reach. |
| Interactable | On an object | Lists the actions available on that object. |
| Action | Inside the Interactable Inspector | Describes the button gesture and the behaviour to run. |
| Interaction Prompt | Optional, on the player | Shows the target, available actions, and hold progress. |

**Primary** and **Secondary** are names for two controls. The default keyboard bindings are **E** and **Q**. You can change them.

## Choose where to start

- **See it working first:** try the demo below.
- **Use it in your scene:** follow “Your first interaction.”
- **Change keyboard/controller bindings:** read [Input integration](InputIntegration.md).
- **Write your own behaviour:** read [Custom actions](CreatingCustomActions.md).
- **Understand the internals:** read [Architecture](CreatingCustomActions.md#architecture).

You do not need to read the technical reference to create your first interaction.

## Try the demo first

1. Save any scene changes you want to keep.
2. Open `Assets/Phoretell/InteractionSystem/Examples/InteractionDemo.unity`. Alternatively, open **Tools → Phoretell → Interaction System → Setup** and choose **Create demo scene…** to make a demo scene.
3. Enter Play Mode and click inside the Game view.
4. Use **WASD** to move and **right-mouse drag** to look around.
5. Look at an object and try **E**. Use **Q** to inspect where supported.

| Object | Try this | Expected result |
| --- | --- | --- |
| Button | Press E | Activates, then waits two seconds before it can activate again. |
| Pickup | Tap E, or hold E | A tap removes it; a hold inspects it. |
| Door | Tap, double-press, or hold E | Toggles, knocks, or moves gradually. Q inspects it. |
| Drawer | Hold E | Slides; its direction depends on which side of the midpoint it starts. |
| Locked terminal | Try Use | Shows why it is unavailable. Inspect still works. Enable its Boolean Condition to allow Use. |

Start with the button. Then select it in the Hierarchy and look at its action in the Inspector. The demo camera is a simple free-moving example, so it can pass through objects.

## Your first interaction: press E to toggle a light

**Result:** looking at a cube and pressing E turns a Light on or off. This example uses one Press action, so there is no hold or double-press delay.

### 1. Import and prepare

Import the package into Unity 2022.3 LTS or Unity 6. Keep it under `Assets/Phoretell/InteractionSystem`. Other Phoretell products are not required.

Use a scene with a player and camera. The setup button adds interaction components; it does not add movement controls. For a stationary test, an empty GameObject named `Player` and an assigned scene Camera are enough.

### 2. Set up the player

1. Open **Tools → Phoretell → Interaction System**.
2. Select **Setup**.
3. Drag your player GameObject into the player field and your camera into the camera field.
4. Click **Set Up Player**.
5. Click **Add prompt UI to player** so you can see which object is detected.

Setup adds missing components and preserves existing assignments. Select the player and check its Interactor has an input component and detector assigned.

**Check the input component before continuing:**

- **Legacy Interaction Input:** defaults to E/Q; the legacy Input Manager must be enabled.
- **Input System Interaction Input:** defaults to E/Q when no action references are assigned; the new Input System must be enabled.
- **Manual Interaction Input:** needs input from your own controller. It does not read E/Q automatically. Follow [Input integration](InputIntegration.md) to choose an input source.

### 3. Create an object to look at

1. Create a Cube and name it `Light Switch`.
2. Position it directly in front of the camera, inside the Raycast Detector's **Distance**.
3. Keep its Box Collider enabled.
4. Select the cube, then click **Create Interactable** in the Interaction System window.

The camera must have a clear view of the cube. A nearer collider can block it, including the player's own collider. Use the detector's layer filtering or position its ray origin outside the player collider if needed.

### 4. Give the cube something to do

Create a script named `InteractionLightSwitch.cs` in your own game scripts folder and paste this code:

```csharp
using UnityEngine;

public sealed class InteractionLightSwitch : MonoBehaviour
{
    [SerializeField] private Light targetLight;

    public void ToggleLight()
    {
        if (targetLight != null)
            targetLight.enabled = !targetLight.enabled;
    }
}
```

Wait for Unity to compile. Add this component to the cube, then drag a scene Light into its **Target Light** field. You can create a Point Light for this test. To verify the result even in a bright scene, watch the Light component's enabled checkbox during Play Mode.

### 5. Connect the action

Select the cube and find its **Interactable** component. Click **+ Add Action** and set:

| Field | Value for this example |
| --- | --- |
| Id | `light.toggle` |
| Display Name | `Toggle Light` |
| Prompt | `Toggle light` |
| Channel | Primary |
| Gesture | Press |
| Enabled | On |
| Cooldown | 0 |
| Conditions | Leave empty |
| Executor | Leave empty; this example uses On Begin |

Expand the action's execution callbacks:

1. Under **On Begin**, click **+**.
2. Drag the `Light Switch` cube from the Hierarchy into the event's object field.
3. Open the function dropdown.
4. Choose **InteractionLightSwitch → ToggleLight()**.
5. Leave **On Update**, **On Complete**, and **On Cancel** empty.

**This connection is what makes the light change.** An action's name and prompt are labels; they do not implement gameplay. Connect this toggle once, under On Begin, so it does not run twice.

If ToggleLight does not appear, check the script has compiled, the component is attached to the cube, and the method is public.

### 6. Test it

1. Enter Play Mode and click the Game view.
2. Look at the cube. The prompt should identify the target and its action.
3. Press E. The assigned Light should switch off or on.
4. Press E again. It should switch back.

You now have a working interaction. Replace `ToggleLight()` with your own public method to open a door, start a conversation, or run another behaviour.

## Add features one at a time

| You want to… | Change this |
| --- | --- |
| Prevent rapid repeated use | Set the action's **Cooldown** to a number of seconds, such as 2. |
| Add an alternate action | Add another action with a unique Id and **Secondary / Press**. Default key: Q. |
| Require a hold | Use **Hold**, set **Hold Threshold**, and connect the callbacks described below. |
| Lock an action | Add a Boolean Condition component and assign it to that action's **Conditions** list. Set Allowed off and enter a failure reason. |
| Show why an action is locked | Enable **Show When Unavailable** and use the optional prompt. |
| Disable every action on an object | Turn off the interactable's **Interaction Enabled**. |
| Stop a player interacting during a menu | Set that player's `Interactor.Locked` property to true from your menu code; set it false when the menu closes. |

A condition is a rule that must pass before an action can run. For example, your game could require a key or power. The included Boolean Condition gives you a simple allowed/not-allowed switch; an inventory or key system is something you connect from your game.

## Understand the four callbacks

| Callback | When to use it |
| --- | --- |
| On Begin | Start an action. Use this for a simple button press or toggle. For Hold, it runs when the hold threshold is reached. |
| On Update | Continue an active hold, such as turning a valve. |
| On Complete | Finish successfully. An active hold completes when the button is released. |
| On Cancel | Clean up when interrupted, such as looking away or losing access. |

For smooth movement during a hold, use the C# executor example in [Custom actions](CreatingCustomActions.md), which supplies delta time. Do not move a fixed distance on each update, because that makes speed depend on frame rate.

## Why does a tap sometimes wait?

If an object offers both Press and Double Press on the same channel, the system waits briefly after your first release to see whether another press follows. If it offers Press and Hold, it waits to see whether you release quickly or reach the hold threshold.

A winning hold or double-press does not also run the single-press action. Start with Press only if you want an immediate response.

## If something does not work

Check these in order:

1. **Does the player detect a target?** In Play Mode, open **Debugger** and select your interactor. If there is no target, check the camera/origin, collider, distance, layers, and any nearer blocking collider.
2. **Does input change in Debugger?** If not, click the Game view and check the input component/backend. Manual Input needs calls from your controller.
3. **Is the action available?** Check Enabled, conditions, cooldown, and its unique Id. The prompt or Debugger can show the failure reason.
4. **Is gameplay connected?** Check On Begin has an object and function selected, or that a valid Executor is assigned. For this tutorial, also check Target Light is assigned.
5. **Are there configuration warnings?** Run **Validate Scene** and inspect Unity's Console.

For a hold that stops early, check whether you looked away, moved out of range, disabled the target, or failed a condition. That cancels the action intentionally.

---

# Reference: detailed behaviour

The sections below explain timing, extension rules, and edge cases. Return here when you need a specific detail; they are not additional setup steps.

## Interactor and detector

An Interactor belongs to a player, NPC, or other actor. Assign its input source, detector, and optional camera. Its `Locked` property immediately cancels ongoing interactions and clears focus. Unlocking requires a fresh input sequence.

The Raycast Detector uses its explicit Ray Origin, or its Camera transform when no origin is assigned. Local Direction is relative to that transform. Configure Distance, Layers, and Triggers. Missing origins or zero directions safely produce no target. The nearest collider blocks interaction, including colliders without interactables; filter the player's own collider out of the layer mask or keep the ray origin outside it.

Resolution checks the hit object then its parents. A Target Reference overrides lookup at its position in the hierarchy. Assign a component implementing `IInteractable`. The cached target is checked for destruction and availability. Call `InvalidateCache()` after dynamically adding or replacing target components/references on an already cached hierarchy.

The detector uses a fixed buffer of 64 ray hits. If the buffer fills, it returns no target rather than risking interaction through an unreported blocker. `QuerySaturated` exposes this case. Narrow Layers or reduce overlapping colliders. Equidistant hits use collider instance ID as a stable tie break within the running scene, not as a network identity.

## Actions and gesture timing

Each action has a unique ID within its interactable, display name, prompt, channel, gesture, priority, enabled state, visibility policy, hold threshold, cooldown, conditions, and execution callbacks.

| Configuration | Decision |
| --- | --- |
| Press only | Runs on button down. |
| Press + Hold | A short release runs Press. Reaching the hold threshold runs Hold and consumes the press. |
| Press + Double Press | First release starts the double window. A second press inside the window runs Double Press; otherwise Press runs when the window expires. |
| Press + Double Press + Hold | First release starts the double window. A second press inside it can become Hold if held to threshold; otherwise its release runs Double Press. |
| Hold release | Completes the active hold, then resolves a separate Hold Release action if configured. |
| Release | Runs after any physical release associated with the sequence, including after a hold. |

The double window begins on the first release. This avoids penalizing a slow first press. A second press at the deadline is accepted; a frame after it is a new sequence. The hold threshold is measured separately for each press. Timing uses unscaled time, so pause menus should lock the interactor explicitly.

Press never precedes a winning Hold or Double Press from the same sequence. Release actions are independent: do not map Release to the same toggle as Press unless you intend two distinct actions. A delayed single may execute after Release, because the double decision is still pending.

Each channel uses its own state machine. Thresholds and competing gesture availability are captured on first press. Action conditions are checked again at execution. The highest-priority available Hold determines the threshold for the sequence. Avoid multiple holds with different thresholds on one channel; use conditions to select the intended action before input begins.

## Continuous interactions

For Hold, **On Begin** runs once, **On Update** runs each interactor update, and **On Complete** runs on release. **On Cancel** runs on target loss/change, unavailability, locking, disabling, or input loss. Use the C# executor context for delta time and actor information. Runtime callbacks may disable their own target or interactor; cleanup clears the active action.

Looking away, exceeding detection range, disabling or destroying the target, removing the action, failing its conditions, and scene unload cancel active holds. A button still held cannot transfer its interaction to a new target. Release it before starting again.

## Conditions, priorities, and cooldowns

Conditions are components implementing `IInteractionCondition`. All assigned conditions must pass. Missing or invalid condition references fail closed. The included Boolean Condition exposes Allowed and Failure Reason, useful for wiring events and demonstrating locked objects. Connect your own key, inventory, power, or dialogue systems through this API; none are bundled.

Unavailable actions can remain visible with a failure reason or be hidden. Enabled is an action-level switch; Interaction Enabled disables the whole interactable. Lock an interactor through its property for menus/cutscenes.

One action wins each channel/gesture: highest priority, then first in list order. Duplicate IDs after the first occurrence never execute. Diagnostics flag duplicate IDs and equal-priority conflicts.

Cooldown starts on successful completion. It is shared by all interactors using the same action instance on that object, not globally across other objects. Cancellation does not start cooldown. Ongoing holds ignore their own cooldown but still recheck conditions. For exclusive object use, supply a gameplay condition/executor that owns and releases a reservation.

## Prompt UI

Add Interaction Prompt and assign an Interactor. It displays target name, binding label, prompts, configured unavailable reasons, and live hold progress. Turn off Show All Actions for the first visible action. Order actions deliberately when using this mode.

The prompt is a small IMGUI example; it refreshes text at 10 Hz and allocates strings for display. Gameplay detection and gesture timing do not depend on it. For UI Toolkit, uGUI, TMP, accessibility, or localization, consume `Interactor.Actions`, `GetAvailability`, focus events, and gesture progress in your own presenter.

## Debugging and validation

Overview shows counts across loaded scenes, input components, and configuration diagnostics. Select a diagnostic to navigate to its object. Validate Scene refreshes the report. A configured status means no detected configuration error, not proof of gameplay correctness.

Debugger displays a selected interactor's live target, hit distance, input state, gesture state, double timer, hold progress, active actions, last completion, cancellation, failure, and lock state. Select a Raycast Detector in Scene view to see its ray and hit marker. No gizmos are rendered into player builds.

## Examples

Open the included demo scene or create a copy from Setup. Click the Game view, use WASD, right-mouse drag, E, and Q. The sample is a simple free-moving camera, not a collision-aware character controller.

- Door: single toggles, double knocks, hold moves gradually, release stops, Q inspects.
- Pickup: short tap removes it; hold inspects it.
- Button: activates with a two-second cooldown.
- Drawer: hold slides in the opposite direction after crossing the midpoint.
- Locked terminal: unavailable Use prompt explains the condition; Inspect remains available. Enable its Boolean Condition to unlock it.

Examples contain gameplay code in a separate assembly. The framework does not know what a door or pickup is.

## Serialization and Undo

Actions and callbacks are scene/prefab data. Inspector edits use serialized properties; adding, duplicating, removing, and reordering actions support Undo. Duplicating generates a new ID. Runtime cooldowns, gesture state, input buffers, and current focus are not serialized. C# CustomExecutor and CustomCondition must be assigned by your code each session.

## Troubleshooting

- **No target:** check camera/origin, forward direction, distance, collider, layer mask, trigger policy, and any nearer blocker.
- **No action fires:** check the input adapter/backend, Enabled, conditions, cooldown, unique ID, and executor/callback.
- **Tap feels delayed:** delay is intentional when Double Press competes; reduce the interactor's double window or remove that gesture.
- **Hold cancels early:** inspect target loss, range, conditions, and lock state in Debugger.
- **New Input System input does not work:** use Button actions without Tap/Hold interactions; see InputIntegration.md.
- **Manual Input does not work:** call SetPrimary/SetSecondary from your controller; it does not poll hardware.
- **A custom extension threw:** fix the reported exception, then disable/re-enable the interactor or call ResumeAfterFailure. The interactor stops processing after its first failure to avoid repeated errors.
- **Material appearance differs:** runtime interaction is pipeline independent. Use materials appropriate to your render pipeline for your own objects.

See [Custom actions and extension reference](CreatingCustomActions.md) for extension APIs and lifetime rules.

