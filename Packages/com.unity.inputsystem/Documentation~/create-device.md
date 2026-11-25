---
uid: input-system-create-device
---

# Create a device

Once the system has chosen a [layout](Layouts.md) for a device, it instantiates an [`InputDevice`](xref:UnityEngine.InputSystem.InputDevice) and populates it with [`InputControls`](xref:UnityEngine.InputSystem.InputControl) as the layout dictates. This process is internal and happens automatically.

> [!NOTE]
> You can't create valid [`InputDevices`](xref:UnityEngine.InputSystem.InputDevice) and [`InputControls`](xref:UnityEngine.InputSystem.InputControl) by manually instantiating them with `new`. To guide the creation process, you must use [layouts](Layouts.md).

After the Input System assembles the [`InputDevice`](xref:UnityEngine.InputSystem.InputDevice), it calls [`FinishSetup`](xref:UnityEngine.InputSystem.InputControl) on each control of the device and on the device itself. Use this to complete the setup of the controls.

After an [`InputDevice`](xref:UnityEngine.InputSystem.InputDevice) is fully assembled, the Input System adds it to the system. As part of this process, the Input System performs the following actions, in order:

1. Calls [`InputDevice.OnAdded`](xref:UnityEngine.InputSystem.InputDevice).
1. Calls [`MakeCurrent`](xref:UnityEngine.InputSystem.InputDevice) on the device. If all the device's controls are noisy and another device of its type is already current, the Input System skips this step. For more information, refer to [Noisy controls](noisy-controls.md).
1. Signals [`InputDeviceChange.Added`](xref:UnityEngine.InputSystem.InputDeviceChange) on [`InputSystem.onDeviceChange`](xref:UnityEngine.InputSystem.InputSystem).

After the Input System adds the device, the [`InputDevice.added`](xref:UnityEngine.InputSystem.InputDevice) property changes to `true`.

## Add devices manually

To add devices manually, you can call one of the `InputSystem.AddDevice` methods such as [`InputSystem.AddDevice(layout)`](xref:UnityEngine.InputSystem.InputSystem).

[!code-cs[addDevice](../DocCodeSamples.Tests/CreateDevice.cs#addDevice)]

When you add a device, the Input System automatically issues a [sync request](xref:UnityEngine.InputSystem.LowLevel.RequestSyncCommand) on the device. This instructs the device to send an event representing its current state. Whether this request succeeds depends on whether the given device supports the sync command.
