# Phoretell Interaction System

**1.0.0 · Phoretell Development**

Let players look at an object and press, double-press, or hold a button to use it. The system handles detection and gesture timing; your game supplies the behaviour, such as opening a door or collecting an item.

## Start here

Install through **Window → Package Manager → + → Install package from git URL** using `https://github.com/isjesse1984/InteractionSystem.git`, or import the complete folder with its metadata.

1. **Try the demo:** open `Examples/InteractionDemo.unity`, enter Play Mode, and click the Game view. Use WASD to move, right-mouse drag to look, E to interact, and Q to inspect where supported.
2. **Build your first interaction:** follow the [step-by-step User Guide](Documentation/UserGuide.md). It walks through pressing E to toggle a light, including the script and every event connection.
3. **Add features:** once a simple press works, add conditions, cooldowns, alternate actions, or holds.

Open the tool at **Tools → Phoretell → Interaction System**. Setup adds interaction components to your player; it does not create a character controller.

## Which document do I need?

| Document | Read it when… |
| --- | --- |
| [User Guide](Documentation/UserGuide.md) | You are starting, configuring objects, or troubleshooting. |
| [Input integration](Documentation/InputIntegration.md) | You want to choose an input backend or change controls. |
| [Custom actions](Documentation/CreatingCustomActions.md) | You want to connect your own scripts or write a hold behaviour. |

## Support

See [Support and compatibility](Documentation/Support.md) for contact details and supported configurations.

## Included

- Primary and secondary actions with Press, Double Press, Hold, Hold Release, and Release gestures.
- Conditions, priorities, cooldowns, and safe cancellation.
- Raycast detection, Inspector action cards, setup tools, and a live debugger.
- Optional prompt UI and optional Unity Input System adapter.
- Door, pickup, button, drawer, and locked terminal examples.

Supports Unity 2022.3 LTS and Unity 6. No other Phoretell product is required. The core uses Unity Physics; the optional prompt and sample controls use IMGUI. Input System integration is optional. Your game supplies movement, inventory, networking, and object behaviour.
