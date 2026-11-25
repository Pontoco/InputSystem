---
uid: input-system-step-5-optional
---

# Step 5 current and all (optional)

For convenience, you can quickly access the last used device of a given type, or list all devices of a specific type. To do this, add support for a `current` and for an `all` getter to the API of `MyDevice`.

[!code-cs[currentAndAll](../DocCodeSamples.Tests/CreateCustomDevice.cs#currentAndAll)]

Call `base.MakeCurrent()` in your `MakeCurrent` override, as the sample does. Built-in `current` getters, such as `Gyroscope.current` when `MyDevice` derives from `Gyroscope`, depend on that call. For the rules that decide when a device becomes current, refer to [`InputDevice.MakeCurrent`](xref:UnityEngine.InputSystem.InputDevice).

If you derive several classes from each other, each with its own `current`, your `MakeCurrent` overrides decide which device each `current` getter returns.
