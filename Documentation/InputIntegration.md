# Input: choose your controls

[Back to the User Guide](UserGuide.md)

The Interactor needs an input component to tell it when a button goes down, stays held, and comes up. **Primary** and **Secondary** are the two action channels. Their default keyboard bindings are **E** and **Q**.

## Which option should I use?

| Your project | Choose |
| --- | --- |
| Uses Unity's old Input Manager | Legacy Interaction Input |
| Uses the newer Unity Input System package | Input System Interaction Input |
| Already has a controller that reads input, or uses AI | Manual Interaction Input |
| You only want to try the shipped demo | Use its existing setup; its sample controls work with either backend. |

You only need one input source assigned to each Interactor.

## Option A: old Input Manager

1. Select your player and check for **Legacy Interaction Input**. Setup normally adds this when the legacy backend is enabled.
2. Assign that component to the Interactor's **Input Component** field if it is not already assigned.
3. Set its primary and secondary keys. Leave E/Q for your first test.
4. Enter Play Mode, click the Game view, look at an interactable, and press E.

If input stays inactive, check **Player Settings → Other Settings → Active Input Handling** uses **Input Manager (Old)** or **Both**. Follow Unity's restart prompt if you change it.

## Option B: new Input System

1. Install the **Input System** package through Unity's Package Manager, using a version compatible with your editor. The adapter requires package 1.4 or newer.
2. In **Player Settings → Other Settings → Active Input Handling**, select **Input System Package (New)** or **Both**. Restart if Unity requests it.
3. Add **Input System Interaction Input** to your player and assign it to the Interactor's **Input Component**.
4. For a quick keyboard test, leave its Primary and Secondary action references empty. It creates local E/Q actions.
5. For your game's bindings, assign your own Primary and Secondary **InputActionReferences**. Configure both actions as **Button** actions and add the keyboard or controller bindings you want.
6. Leave **Tap**, **MultiTap**, and **Hold** interactions off in those Input Actions. Configure those gestures on the Interactable action instead, so the two systems do not compete.

**Enable Assigned Actions:** leave this enabled if the adapter should enable the actions. Turn it off when your own controller or PlayerInput lifecycle manages their enable/disable state.

Installing the package alone does not switch the project's active input backend.

## Option C: your existing controller or AI

Add **Manual Interaction Input** and assign it to the Interactor. Your controller must call:

```csharp
// Call when your controller detects a press:
manualInput.SetPrimary(true);

// Call when it detects the release:
manualInput.SetPrimary(false);
```

Here `manualInput` means your reference to the player's `ManualInteractionInput` component. Use `SetSecondary` for the second channel.

These are calls to add to your existing input code, not a complete controller script. Send both press and release, including for short taps. Do not share a Manual Input component between players: each interactor needs its own input state.

**Manual Input does not poll E/Q or any other hardware by itself.**

## Check the connection

In Play Mode, open **Tools → Phoretell → Interaction System → Debugger** and choose your interactor. Press and release your binding.

- If the displayed input does not change, fix the adapter, binding, backend, or Game view focus.
- If input changes but there is no target, check detection in the [User Guide](UserGuide.md).
- If input and target both work, check the action's availability and callback.

## Pause menus and cutscenes

Set `Interactor.Locked = true` when interactions should stop, and set it false when they can resume. Locking cancels the current action and clears focus. The player must begin a fresh button sequence after unlocking.

Gesture timing uses unscaled time. Setting `Time.timeScale` to zero alone does not disable interactions.

---

# Reference: adapter behaviour and custom input

The details below are useful when integrating your own player lifecycle or writing an adapter.

## Legacy Input

Add Legacy Interaction Input and assign it to the interactor. Defaults: E primary, Q secondary. Change the KeyCode fields as needed. Unity's legacy backend must be enabled in Player Settings (Input Manager or Both). When it is disabled, this adapter compiles but returns no input; scene validation explains the configuration problem.

## Unity Input System (optional)

Install `com.unity.inputsystem` 1.4 or newer through Package Manager (use a version compatible with your Unity editor). This enables the isolated `Phoretell.InteractionSystem.InputSystem` assembly via version define. Add Input System Interaction Input and assign Primary/Secondary InputActionReferences, using **Button** actions. Leave Tap, MultiTap, and Hold interactions off: those would compete with this framework's gesture timing.

Without references, the adapter creates local E/Q keyboard Button actions. This is a quick-start default. Production player-specific actions should come from your own action asset or PlayerInput instance. Choose suitable control schemes and rebinding UI in your game.

In **Player Settings > Other Settings > Active Input Handling**, select **Input System Package (New)** or **Both**, then restart the editor when Unity requests it. Installing the package alone does not enable native device input in projects configured for the old Input Manager only.

Enable Assigned Actions makes the adapter acquire a shared enable lease. Actions that were already enabled externally remain enabled when it releases them; actions it enabled are disabled after the final adapter lease ends. Turn the option off when your own player lifecycle exclusively manages action-map enablement. Re-enable the adapter after changing action references at runtime.

The package is optional. Removing it excludes its integration assembly. Remove Input System adapter components from your scenes before uninstalling the package, as Unity cannot retain scripts whose assembly is absent. Core, Legacy Input, Manual Input, and the demo remain available.

## Manual/AI/controller input

Manual Interaction Input accepts `SetPrimary(bool)` and `SetSecondary(bool)`. Call true on press and false on release; ReadInput consumes pending edges. Give each interactor its own instance. The demo feeds these methods from IMGUI events so it works with either backend or no Input System package.

For another adapter implement `IInteractionInputSource`:

```csharp
InteractionInput ReadInput();
string GetBindingLabel(InteractionChannel channel);
```

ReadInput is called once per interactor update. Return ButtonState(pressedThisTick, heldNow, releasedThisTick) for both semantic channels. Do not generate a pressed edge repeatedly while held. An adapter must retain short taps until the next read. Label queries should return user-facing binding names.

Use Interactor.Locked during a pause menu, dialogue, cutscene, or stun. Input timing uses unscaled time; setting Time.timeScale to zero alone does not lock interactions.

