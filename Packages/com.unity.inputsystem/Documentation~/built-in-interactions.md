---
uid: input-system-built-in-interactions
---

# Built-in interactions

The Input System package comes with a set of built-in interactions, which you can use on actions and bindings:

* [`PressInteraction`](xref:UnityEngine.InputSystem.Interactions.PressInteraction)
* [`HoldInteraction`](xref:UnityEngine.InputSystem.Interactions.HoldInteraction)
* [`TapInteraction`](xref:UnityEngine.InputSystem.Interactions.TapInteraction)
* [`SlowTapInteraction`](xref:UnityEngine.InputSystem.Interactions.SlowTapInteraction)
* [`MultiTapInteraction`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction)

Each built-in Interaction has its own parameters, and responds differently to Interaction callbacks.

Many parameters default to a value in the Input settings. In the Inspector, a parameter that uses its default value has **Default** enabled. To set your own value for a binding or action, disable **Default** and enter the value. To change the default for all bindings and actions, change the setting in **Edit** > **Project Settings** > **Input System Package**. For more information, refer to [Default value properties](default-value-properties.md).

> [!NOTE]
> The built-in Interactions operate on Control actuation and don't use Control values directly. The Input System evaluates the `pressPoint` parameters against the magnitude of the Control actuation. This means you can use these Interactions on any Control which has a magnitude, such as sticks, and not just on buttons.

If an action or binding has no interaction set, the system uses its [default Interaction](default-interactions.md).

## Press

You can use a [`PressInteraction`](xref:UnityEngine.InputSystem.Interactions.PressInteraction) to explicitly force button-like interactions. Use the [`behavior`](xref:UnityEngine.InputSystem.Interactions.PressInteraction) parameter to select if the Interaction should trigger on button press, release, or both.

|__Parameter__|Inspector label|Type|Description|Default value|
|---|---|---|---|---|
|[`pressPoint`](xref:UnityEngine.InputSystem.Interactions.PressInteraction)|**Press Point**|`float`|The amount of actuation a control requires before the Input System considers it pressed.|The **Default Button Press Point** setting|
|[`behavior`](xref:UnityEngine.InputSystem.Interactions.PressInteraction)|**Trigger Behavior**|[`PressBehavior`](xref:UnityEngine.InputSystem.Interactions.PressBehavior)|Whether the interaction triggers on press, on release, or on both.|`PressOnly`|


|__Callbacks__/[`behavior`](xref:UnityEngine.InputSystem.Interactions.PressInteraction)|`PressOnly`|`ReleaseOnly`|`PressAndRelease`|
|---|-----------|-------------|-----------------|
|[`started`](xref:UnityEngine.InputSystem.InputAction)|Control magnitude crosses [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.PressInteraction)|Control magnitude crosses [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.PressInteraction)|Control magnitude crosses [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.PressInteraction)|
|[`performed`](xref:UnityEngine.InputSystem.InputAction)|Control magnitude crosses [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.PressInteraction)|Control magnitude goes back below [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.PressInteraction)|- Control magnitude crosses [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.PressInteraction)<br>or<br>- Control magnitude goes back below [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.PressInteraction)|
|[`canceled`](xref:UnityEngine.InputSystem.InputAction)|not used|not used|not used|

## Hold

A [`HoldInteraction`](xref:UnityEngine.InputSystem.Interactions.HoldInteraction) requires the user to hold a Control for [`duration`](xref:UnityEngine.InputSystem.Interactions.HoldInteraction) seconds before the Input System triggers the Action.

|__Parameter__|Inspector label|Type|Description|Default value|
|---|---|---|---|---|
|[`duration`](xref:UnityEngine.InputSystem.Interactions.HoldInteraction)|**Hold Time**|`float`|The time, in seconds, that the user must hold the control for the interaction to register a hold.|The **Default Hold Time** setting|
|[`pressPoint`](xref:UnityEngine.InputSystem.Interactions.HoldInteraction)|**Press Point**|`float`|The amount of actuation a control requires before the Input System considers it pressed.|The **Default Button Press Point** setting|


To display UI feedback when a button starts being held, use the [`started`](xref:UnityEngine.InputSystem.InputAction) callback.

[!code-cs[holdFeedback](../DocCodeSamples.Tests/BuiltInInteractions.cs#holdFeedback)]

|__Callbacks__||
|---|---|
|[`started`](xref:UnityEngine.InputSystem.InputAction)|Control magnitude crosses [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.HoldInteraction).|
|[`performed`](xref:UnityEngine.InputSystem.InputAction)|Control magnitude held above [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.HoldInteraction) for >= [`duration`](xref:UnityEngine.InputSystem.Interactions.HoldInteraction).|
|[`canceled`](xref:UnityEngine.InputSystem.InputAction)|Control magnitude goes back below [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.HoldInteraction) before [`duration`](xref:UnityEngine.InputSystem.Interactions.HoldInteraction) (that is, the button was not held long enough).|

## Tap

A [`TapInteraction`](xref:UnityEngine.InputSystem.Interactions.TapInteraction) requires the user to press and release a Control within [`duration`](xref:UnityEngine.InputSystem.Interactions.TapInteraction) seconds to trigger the Action.

|__Parameter__|Inspector label|Type|Description|Default value|
|---|---|---|---|---|
|[`duration`](xref:UnityEngine.InputSystem.Interactions.TapInteraction)|**Max Tap Duration**|`float`|The maximum time, in seconds, between when the user presses and releases the control for the interaction to register a tap. If the user holds the control longer, the tap is canceled.|The **Default Tap Time** setting|
|[`pressPoint`](xref:UnityEngine.InputSystem.Interactions.TapInteraction)|**Press Point**|`float`|The amount of actuation a control requires before the Input System considers it pressed.|The **Default Button Press Point** setting|

|__Callbacks__||
|---|---|
|[`started`](xref:UnityEngine.InputSystem.InputAction)|Control magnitude crosses [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.TapInteraction).|
|[`performed`](xref:UnityEngine.InputSystem.InputAction)|Control magnitude goes back below [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.TapInteraction) before [`duration`](xref:UnityEngine.InputSystem.Interactions.TapInteraction).|
|[`canceled`](xref:UnityEngine.InputSystem.InputAction)|Control magnitude held above [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.TapInteraction) for >= [`duration`](xref:UnityEngine.InputSystem.Interactions.TapInteraction) (that is, the tap was too slow).|

## SlowTap

A [`SlowTapInteraction`](xref:UnityEngine.InputSystem.Interactions.SlowTapInteraction) requires the user to press and hold a Control for a minimum duration of [`duration`](xref:UnityEngine.InputSystem.Interactions.SlowTapInteraction) seconds, and then release it, to trigger the Action.

|__Parameter__|Inspector label|Type|Description|Default value|
|---|---|---|---|---|
|[`duration`](xref:UnityEngine.InputSystem.Interactions.SlowTapInteraction)|**Min Tap Duration**|`float`|The minimum time, in seconds, that the user must hold the control for the interaction to register a slow tap. If the user releases the control sooner, the slow tap is canceled.|The **Default Slow Tap Time** setting|
|[`pressPoint`](xref:UnityEngine.InputSystem.Interactions.SlowTapInteraction)|**Press Point**|`float`|The amount of actuation a control requires before the Input System considers it pressed.|The **Default Button Press Point** setting|

|__Callbacks__||
|---|---|
|[`started`](xref:UnityEngine.InputSystem.InputAction)|Control magnitude crosses [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.SlowTapInteraction).|
|[`performed`](xref:UnityEngine.InputSystem.InputAction)|Control magnitude goes back below [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.SlowTapInteraction) after [`duration`](xref:UnityEngine.InputSystem.Interactions.SlowTapInteraction).|
|[`canceled`](xref:UnityEngine.InputSystem.InputAction)|Control magnitude goes back below [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.SlowTapInteraction) before [`duration`](xref:UnityEngine.InputSystem.Interactions.SlowTapInteraction) (that is, the tap was too fast).|

## MultiTap

You can use `MultiTap` to detect double-click or multi-click gestures. For a [`MultiTapInteraction`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction) to trigger, the user must press a control and release it within [`tapTime`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction) seconds, repeating the press-and-release process [`tapCount`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction) times. There can't be more than [`tapDelay`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction) seconds between taps.

|__Parameter__|Inspector label|Type|Description|Default value|
|---|---|---|---|---|
|[`tapTime`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction)|**Max Tap Duration**|`float`|The maximum time, in seconds, that the user can hold the control for each tap. If the user holds the control longer, the multi-tap is canceled.|The **Default Tap Time** setting|
|[`tapDelay`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction)|**Max Tap Spacing**|`float`|The maximum time, in seconds, between taps. If the next tap takes longer, the multi-tap is canceled.|The **MultiTap Delay Time** setting|
|[`tapCount`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction)|**Tap Count**|`int`|The number of taps the user must make in a row. For example, `2` is a double tap.|`2`|
|[`pressPoint`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction)|**Press Point**|`float`|The amount of actuation a control requires before the Input System considers it pressed.|The **Default Button Press Point** setting|

|__Callbacks__||
|---|---|
|[`started`](xref:UnityEngine.InputSystem.InputAction)|Control magnitude crosses [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction).|
|[`performed`](xref:UnityEngine.InputSystem.InputAction)|Control magnitude went back below [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction) and back up above it repeatedly for [`tapCount`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction) times.|
|[`canceled`](xref:UnityEngine.InputSystem.InputAction)|- After going back below [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction), Control magnitude did not go back above [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction) within [`tapDelay`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction) time (that is, taps were spaced out too far apart).<br>or<br>- After going back above [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction), Control magnitude did not go back below [`pressPoint`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction) within [`tapTime`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction) time (that is, taps were too long).|
