using System;
using System.Collections.Generic;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.Utilities;
using UnityEngineInternal.Input;

namespace UnityEngine.InputSystem.LowLevel
{
    public sealed unsafe class InputFrameRecorder : IDisposable
    {
        public readonly RecordedInputFrame Frame = new();
        internal EventModifiers LastGuiModifiers;
        internal bool GuiEventsRecorded;

        private readonly NativeInputRuntime runtime = NativeInputRuntime.instance;
        private InputUpdateDelegate managerOnUpdate;
        private Action<int, string> managerOnDeviceDiscovered;
        private List<RecordedInputDevice> discoveredDevices = new();
        private bool wasEditorActive;
        private bool gameInputUpdateCompleted;
        private bool applicationLostFocusAfterGuiEvents;

        public void StartRecording()
        {
            wasEditorActive = InputSystem.s_Manager.UpdateEditorIsActive();
            InputSystem.s_Manager.FlushDisconnectedDevices();
            InputSystem.s_Manager.SwitchToPlayerStateBuffers();
            RecordRuntimeProperties();
            Frame.IsFirstFrameOfRecording = true;
            foreach (InputManager.DeviceSnapshot snapshot in InputSystem.s_Manager.CreateDeviceSnapshots())
            {
                RecordedInputDevice device = CreateRecordedDevice(snapshot.Device);
                device.PlayerState = snapshot.PlayerState;
                device.MadeCurrentOrder = snapshot.MadeCurrentOrder;
                Frame.DevicesAtStartOfRecording.Add(device);
            }

            managerOnUpdate = runtime.onUpdate;
            managerOnDeviceDiscovered = runtime.onDeviceDiscovered;
            runtime.onUpdate = OnUpdate;
            runtime.onDeviceDiscovered = OnDeviceDiscovered;
            runtime.m_Recorder = this;
            Application.focusChanged += OnApplicationFocusChanged;
            InputSystem.onDeviceChange += OnDeviceChange;
            UIInputReplay.ResetUIInputState?.Invoke();
        }

        public void Dispose()
        {
            if (runtime.m_Recorder != this)
            {
                return;
            }

            runtime.onUpdate = managerOnUpdate;
            runtime.onDeviceDiscovered = managerOnDeviceDiscovered;
            runtime.m_Recorder = null;
            Application.focusChanged -= OnApplicationFocusChanged;
            InputSystem.onDeviceChange -= OnDeviceChange;
        }

        public void RecordRuntimeProperties()
        {
            gameInputUpdateCompleted = false;
            GuiEventsRecorded = false;
            Frame.ApplicationLostFocusBeforeInputUpdate |= applicationLostFocusAfterGuiEvents;
            applicationLostFocusAfterGuiEvents = false;

            Frame.CurrentTime = NativeInputSystem.currentTime;
            Frame.CurrentTimeOffsetToRealtimeSinceStartup = NativeInputSystem.currentTimeOffsetToRealtimeSinceStartup;
            Frame.ScrollWheelDeltaPerTick = runtime.scrollWheelDeltaPerTick;
            Frame.RunInBackground = runtime.runInBackground;
            Frame.ApplicationHasFocus = runtime.isPlayerFocused;
            Frame.RecordedInPlayer = !Application.isEditor;
            Frame.ScreenSizeInPixels = UIInputReplay.ReadScreenSizeInPixels();
        }

        private void OnApplicationFocusChanged(bool hasFocus)
        {
            if (hasFocus)
            {
                return;
            }

            if (GuiEventsRecorded)
            {
                applicationLostFocusAfterGuiEvents = true;
            }
            else if (gameInputUpdateCompleted)
            {
                Frame.ApplicationLostFocusAfterInputUpdate = true;
            }
            else
            {
                Frame.ApplicationLostFocusBeforeInputUpdate = true;
            }
        }

        private static void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change == InputDeviceChange.Added && !device.native)
            {
                Debug.LogError(
                    $"Only devices that the engine discovers may be added during an input recording. Device [{device}] was added by code.");
            }
        }

        private void OnDeviceDiscovered(int deviceId, string descriptor)
        {
            managerOnDeviceDiscovered(deviceId, descriptor);
            if (InputSystem.GetDeviceById(deviceId) is { } device)
            {
                discoveredDevices.Add(CreateRecordedDevice(device));
            }
        }

        private static RecordedInputDevice CreateRecordedDevice(InputDevice device)
        {
            InputDeviceDescription description = device.description;
            if (description.empty)
            {
                description.deviceClass = device.layout;
            }

            QueryCanRunInBackground query = QueryCanRunInBackground.Create();
            RequestSyncCommand sync = RequestSyncCommand.Create();
            return new RecordedInputDevice
            {
                DeviceId = device.deviceId,
                DescriptionJson = description.ToJson(),
                CanRunInBackground = device.ExecuteCommand(ref query) >= 0 && query.canRunInBackground,
                SupportsRequestSync = device.ExecuteCommand(ref sync) >= 0,
                PlayerState = Array.Empty<byte>(),
            };
        }

        private void OnUpdate(InputUpdateType updateType, ref InputEventBuffer buffer)
        {
            RecordedInputUpdate update = new()
            {
                Type = updateType,
                CurrentTime = Frame.CurrentTime,
                IsEditorActive = true,
            };
#if UNITY_EDITOR
            update.IsEditorActive = runtime.isEditorActive;
            update.IsEditorPaused = runtime.isEditorPaused;
#endif
            int eventCountBeforeUpdate = buffer.eventCount;
            if (eventCountBeforeUpdate > 0)
            {
                byte* bufferEnd = (byte*)buffer.bufferPtr.data + buffer.sizeInBytes;
                update.EventBuffer = new byte[buffer.sizeInBytes];
                int recordedSizeInBytes = 0;
                foreach (InputEventPtr inputEvent in buffer)
                {
                    if (InputSystem.s_Manager.IsEventDroppedAtPlayModeStart(inputEvent, updateType))
                    {
                        continue;
                    }

                    byte* eventStart = (byte*)inputEvent.data;
                    int sizeInBuffer = (int)Math.Min(inputEvent.sizeInBytes.AlignToMultipleOf(InputEvent.kAlignment), bufferEnd - eventStart);
                    new ReadOnlySpan<byte>(eventStart, sizeInBuffer).CopyTo(update.EventBuffer.AsSpan(recordedSizeInBytes));
                    recordedSizeInBytes += sizeInBuffer;
                    update.EventCount++;
                }
                Array.Resize(ref update.EventBuffer, recordedSizeInBytes);
            }

            managerOnUpdate(updateType, ref buffer);
            gameInputUpdateCompleted |= updateType != InputUpdateType.Editor;

            bool hasEffect = updateType != InputUpdateType.Editor
                             || buffer.eventCount != eventCountBeforeUpdate
                             || discoveredDevices.Count > 0
                             || update.IsEditorActive != wasEditorActive;
            if (hasEffect)
            {
                update.DiscoveredDevices = discoveredDevices;
                discoveredDevices = new List<RecordedInputDevice>();
                wasEditorActive = update.IsEditorActive;
                Frame.InputUpdates.Add(update);
            }
        }
    }
}
