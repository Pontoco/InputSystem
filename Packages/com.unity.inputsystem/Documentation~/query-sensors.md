---
uid: input-system-query-sensors
---

# Query sensors in code

To determine whether a particular sensor is present, you can use its `.current` getter.

[!code-cs[sensorPresent](../DocCodeSamples.Tests/QuerySensors.cs#sensorPresent)]

If several sensors of the same type are present, `.current` usually stays with the first sensor that became current until you remove that sensor. Most sensor controls are [noisy](noisy-controls.md), so adding a sensor or receiving sensor input doesn't change `.current`.

Unlike other devices, sensors are disabled by default. To enable a sensor, call [`InputSystem.EnableDevice`](xref:UnityEngine.InputSystem.InputSystem.EnableDevice*).

[!code-cs[enableSensor](../DocCodeSamples.Tests/QuerySensors.cs#enableSensor)]

To disable a sensor, call [`InputSystem.DisableDevice`](xref:UnityEngine.InputSystem.InputSystem.DisableDevice*).

[!code-cs[disableSensor](../DocCodeSamples.Tests/QuerySensors.cs#disableSensor)]

To check whether a sensor is currently enabled, use [`InputDevice.enabled`](xref:UnityEngine.InputSystem.InputDevice.enabled).

[!code-cs[sensorEnabled](../DocCodeSamples.Tests/QuerySensors.cs#sensorEnabled)]

## Read the sensors of a gamepad

A gamepad can have its own motion sensors. Each sensor is a separate device. Use [`Gamepad.gyroscope`](xref:UnityEngine.InputSystem.Gamepad.gyroscope) and [`Gamepad.accelerometer`](xref:UnityEngine.InputSystem.Gamepad.accelerometer) to get the sensors of one gamepad. Don't use `Gyroscope.current` or `Accelerometer.current` for this. Each returns a single sensor for the whole system, so it can't tell you which gamepad a sensor belongs to.

[!code-cs[gamepadSensors](../DocCodeSamples.Tests/QuerySensors.cs#gamepadSensors)]

Keep these points in mind:

* Each property returns `null` if the gamepad has no such sensor, for example on a platform that doesn't report gamepad sensors.
* If a gamepad has more than one sensor of a type, the property returns the first one in [`InputSystem.devices`](xref:UnityEngine.InputSystem.InputSystem.devices) order.
* Like other sensors, a gamepad's sensors are disabled by default. Call [`InputSystem.EnableDevice`](xref:UnityEngine.InputSystem.InputSystem.EnableDevice*) before you read them.
* The property looks the sensor up each time you read it. After a sensor or a gamepad is added or removed, read the property again. To get notified when a device is added or removed, subscribe to [`InputSystem.onDeviceChange`](xref:UnityEngine.InputSystem.InputSystem.onDeviceChange).

## Sample sensor frequency

Sensors sample continuously at a set interval. You can set or query the sampling frequency for each sensor using the [`samplingFrequency`](xref:UnityEngine.InputSystem.Sensor.samplingFrequency) property. The frequency is expressed in Hertz (number of samples per second).

[!code-cs[samplingFrequency](../DocCodeSamples.Tests/QuerySensors.cs#samplingFrequency)]

## Measure a device's acceleration

Use the accelerometer to measure the acceleration of a device. This is useful to control content by moving a device around. It reports the acceleration measured on a device both due to moving the device around, and due to gravity pulling the device down. You can use GravitySensor and LinearAccelerationSensor to get separate values for these. Values are affected by the [Compensate Orientation](compensate-orientation.md) setting.

The following code traces all input events on the [`Accelerometer.current`](xref:UnityEngine.InputSystem.Accelerometer) device.

[!code-cs[accelerometerTrace](../DocCodeSamples.Tests/QuerySensors.cs#accelerometerTrace)]

To subscribe directly to each acceleration reading as it arrives, without buffering a trace, enable the device and filter [`InputSystem.onEvent`](xref:UnityEngine.InputSystem.InputSystem) for events from [`Accelerometer.current`](xref:UnityEngine.InputSystem.Accelerometer):

[!code-cs[accelerometerEvents](../DocCodeSamples.Tests/QuerySensors.cs#accelerometerEvents)]

## Determine the orientation of a device

Use the attitude sensor to determine the orientation of a device. This is useful to control content by rotating a device. Values are affected by the [Compensate Orientation](compensate-orientation.md) setting.

To detect only whether the device is upright in portrait or landscape, or lying flat, refer to [Get the physical orientation of a device](get-device-orientation.md).

On Android devices, there are two types of attitude sensors: [`RotationVector`](https://developer.android.com/reference/android/hardware/Sensor#TYPE_ROTATION_VECTOR) and [`GameRotationVector`](https://developer.android.com/reference/android/hardware/Sensor#TYPE_GAME_ROTATION_VECTOR).

Some Android devices have both types of sensor, while other devices may only have one or the other type available. These two types of attitude sensor behave slightly differently to each other. You can [read about the differences between them here](https://developer.android.com/guide/topics/sensors/sensors_position#sensors-pos-gamerot).

Because of this variety in what type of rotation sensors are available across devices, when you require input from a rotation sensor on Android devices, you should include code that checks for your preferred type of rotation sensor with a fallback to the alternative type of rotation sensor if it is not present. For example:

[!code-cs[androidAttitudeSensor](../DocCodeSamples.Tests/QuerySensors.cs#androidAttitudeSensor)]
