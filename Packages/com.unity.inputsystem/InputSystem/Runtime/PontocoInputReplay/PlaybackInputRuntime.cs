using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEngineInternal.Input;

namespace UnityEngine.InputSystem.LowLevel
{
    public sealed unsafe class PlaybackInputRuntime : IInputRuntime, IDisposable
    {
        public readonly RecordedInputFrame Frame = new();

        private readonly NativeInputRuntime nativeRuntime = NativeInputRuntime.instance;
        private InputManager.DeviceLists realDevices;
        private readonly List<(int DeviceId, string Descriptor)> discoveredRealDevices = new();
        private readonly HashSet<int> removedRealDeviceIds = new();
        private InputSettings.EditorInputBehaviorInPlayMode realEditorInputBehavior;

        private readonly Dictionary<int, RecordedInputDevice> recordedDevices = new();
        private RecordedInputUpdate currentUpdate = new() { IsEditorActive = true };
        private int playedInputUpdateCount;
        private (Vector2Int Recorded, Vector2Int Real) reportedScreenSizes;

        public void StartPlayback()
        {
            realEditorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            realDevices = InputSystem.s_Manager.ReplaceRuntimeAndDevices(this, default);
            nativeRuntime.onUpdate = DiscardRealInput;
            nativeRuntime.onDeviceDiscovered = (deviceId, descriptor) => discoveredRealDevices.Add((deviceId, descriptor));
            UIInputReplay.ResetUIInputState?.Invoke();
        }

        public void ReadFrame(BinaryReader reader)
        {
            RunRecordedEditorUpdates();
            if (playedInputUpdateCount != Frame.InputUpdates.Count)
            {
                Debug.LogError(
                    $"A playback must run every recorded input update of a frame. The frame has [{Frame.InputUpdates.Count}] input updates, and [{playedInputUpdateCount}] ran.");
            }

            Vector2Int previousRecordedScreenSize = Frame.ScreenSizeInPixels;
            Frame.ReadFrom(reader);
            playedInputUpdateCount = 0;
            currentTime = Frame.CurrentTime;
#if UNITY_EDITOR
            InputSystem.s_Manager.m_ExitEditModeTime = 0;
            InputSystem.s_Manager.m_EnterPlayModeTime = 0;
#endif

            if (Frame.IsFirstFrameOfRecording)
            {
                StartRecordedSession();
            }

            Vector2Int screenSize = UIInputReplay.ReadScreenSizeInPixels();
            if (Frame.ScreenSizeInPixels == previousRecordedScreenSize && Frame.ScreenSizeInPixels != screenSize
                && (Frame.ScreenSizeInPixels, screenSize) != reportedScreenSizes)
            {
                reportedScreenSizes = (Frame.ScreenSizeInPixels, screenSize);
                Debug.LogWarning(
                    $"Recorded clicks hit the same UI elements only at the recorded screen size [{Frame.ScreenSizeInPixels}]. The screen size is [{screenSize}].");
            }

            if (Frame.ApplicationLostFocusBeforeInputUpdate)
            {
                UIInputReplay.ApplyFocusLoss?.Invoke();
            }
        }

        private void StartRecordedSession()
        {
            InputSystem.settings.editorInputBehaviorInPlayMode = Frame.RecordedInPlayer
                ? InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView
                : realEditorInputBehavior;

            recordedDevices.Clear();
            InputSystem.s_Manager.ReplaceRuntimeAndDevices(this, default);
            focusState = Frame.ApplicationHasFocus ? FocusFlags.ApplicationFocus : FocusFlags.None;
            currentUpdate = new RecordedInputUpdate { IsEditorActive = true };

            List<InputManager.DeviceSnapshot> snapshots = new();
            foreach (RecordedInputDevice device in Frame.DevicesAtStartOfRecording)
            {
                recordedDevices[device.DeviceId] = device;
                onDeviceDiscovered(device.DeviceId, device.DescriptionJson);
                InputDevice addedDevice = InputSystem.GetDeviceById(device.DeviceId);
                InputSystem.s_Manager.SetPlayerState(addedDevice, device.PlayerState);
                snapshots.Add(new InputManager.DeviceSnapshot { Device = addedDevice, MadeCurrentOrder = device.MadeCurrentOrder });
            }
            InputSystem.s_Manager.RestoreCurrentDevices(snapshots);
            InputSystem.s_Manager.SwitchToPlayerStateBuffers();
            UIInputReplay.ResetUIInputState?.Invoke();
        }

        public void Dispose()
        {
            if (InputRuntime.s_Instance != this)
            {
                return;
            }

            nativeRuntime.Update(InputUpdateType.Manual);

            InputSystem.settings.editorInputBehaviorInPlayMode = realEditorInputBehavior;
            InputManager.DeviceLists connectedDevices = realDevices;
            connectedDevices.Devices = realDevices.Devices.Where(snapshot => !removedRealDeviceIds.Contains(snapshot.Device.deviceId)).ToArray();
            connectedDevices.AvailableDevices = realDevices.AvailableDevices.Where(device => !removedRealDeviceIds.Contains(device.deviceId)).ToArray();
            InputSystem.s_Manager.ReplaceRuntimeAndDevices(nativeRuntime, connectedDevices);

            foreach ((int deviceId, string descriptor) in discoveredRealDevices)
            {
                if (!removedRealDeviceIds.Contains(deviceId) && InputSystem.GetDeviceById(deviceId) == null)
                {
                    nativeRuntime.onDeviceDiscovered(deviceId, descriptor);
                }
            }
            UIInputReplay.ResetUIInputState?.Invoke();
        }

        private void DiscardRealInput(InputUpdateType updateType, ref InputEventBuffer buffer)
        {
            foreach (InputEventPtr inputEvent in buffer)
            {
                if (inputEvent.type == DeviceRemoveEvent.Type)
                {
                    removedRealDeviceIds.Add(inputEvent.deviceId);
                }
            }
            buffer.Reset();
        }

        public void Update(InputUpdateType type)
        {
            nativeRuntime.Update(type);

            RunRecordedEditorUpdates();
            if (playedInputUpdateCount == Frame.InputUpdates.Count)
            {
                Debug.LogError(
                    $"A playback may run only recorded input updates. All [{playedInputUpdateCount}] input updates of the frame ran already.");
                return;
            }

            RunNextRecordedUpdate();
        }

        private void RunRecordedEditorUpdates()
        {
            while (playedInputUpdateCount < Frame.InputUpdates.Count
                   && Frame.InputUpdates[playedInputUpdateCount].Type == InputUpdateType.Editor)
            {
                RunNextRecordedUpdate();
#if UNITY_EDITOR
                onPlayerLoopInitialization?.Invoke();
#endif
            }
        }

        private void RunNextRecordedUpdate()
        {
            currentUpdate = Frame.InputUpdates[playedInputUpdateCount];
            playedInputUpdateCount++;
            currentTime = currentUpdate.CurrentTime;

            foreach (RecordedInputDevice device in currentUpdate.DiscoveredDevices)
            {
                recordedDevices[device.DeviceId] = device;
                onDeviceDiscovered(device.DeviceId, device.DescriptionJson);
            }

            if (onShouldRunUpdate(currentUpdate.Type))
            {
                onBeforeUpdate?.Invoke(currentUpdate.Type);
                using NativeArray<byte> events = new(currentUpdate.EventBuffer, Allocator.Persistent);
                InputEventBuffer buffer = new(events, currentUpdate.EventCount, currentUpdate.EventBuffer.Length);
                onUpdate(currentUpdate.Type, ref buffer);
            }

            currentTime = Frame.CurrentTime;
        }

        public long DeviceCommand(int deviceId, InputDeviceCommand* commandPtr)
        {
            if (deviceId == NativeInputCapabilities.systemDeviceId)
            {
                return nativeRuntime.DeviceCommand(deviceId, commandPtr);
            }

            recordedDevices.TryGetValue(deviceId, out RecordedInputDevice device);
            if (commandPtr->type == QueryCanRunInBackground.Type)
            {
                ((QueryCanRunInBackground*)commandPtr)->canRunInBackground = device.CanRunInBackground;
                return InputDeviceCommand.GenericSuccess;
            }

            return commandPtr->type == RequestSyncCommand.Type && device.SupportsRequestSync
                ? InputDeviceCommand.GenericSuccess
                : InputDeviceCommand.GenericFailure;
        }

        public int AllocateDeviceId() => nativeRuntime.AllocateDeviceId();
        public void QueueEvent(InputEvent* ptr) { }
        public void InitializeFocusState() { }

        InputUpdateDelegate IInputRuntime.onUpdate { get => onUpdate; set => onUpdate = value; }
        FocusFlags IInputRuntime.focusState { get => focusState; set => focusState = value; }

        private InputUpdateDelegate onUpdate;
        private FocusFlags focusState;

        public Action<InputUpdateType> onBeforeUpdate { get; set; }
        public Func<InputUpdateType, bool> onShouldRunUpdate { get; set; }
        public Action<int, string> onDeviceDiscovered { get; set; }
        public bool isPlayerFocused => (focusState & FocusFlags.ApplicationFocus) != 0;
        public Action onShutdown { get; set; }
        public float pollingFrequency { get; set; }
        public double currentTime { get; private set; }
        public double currentTimeForFixedUpdate => Time.fixedUnscaledTime + currentTimeOffsetToRealtimeSinceStartup;
        public float unscaledGameTime => Time.unscaledTime;
        public double currentTimeOffsetToRealtimeSinceStartup => Frame.CurrentTimeOffsetToRealtimeSinceStartup;
        public bool runInBackground { get => Frame.RunInBackground; set { } }
        public Vector2 screenSize => nativeRuntime.screenSize;
        public ScreenOrientation screenOrientation => nativeRuntime.screenOrientation;
        public bool normalizeScrollWheelDelta { get => nativeRuntime.normalizeScrollWheelDelta; set { } }
        public float scrollWheelDeltaPerTick => Frame.ScrollWheelDeltaPerTick;

#if UNITY_ANALYTICS || UNITY_EDITOR
        void IInputRuntime.SendAnalytic(InputAnalytics.IInputAnalytic analytic) { }
#endif
#if UNITY_EDITOR
        Action<InputPlayModeChange> IInputRuntime.onPlayModeChanged { get; set; }
        public Action onPlayerLoopInitialization { get; set; }
        public Action onProjectChange { get; set; }
        public bool isInPlayMode => true;
        public bool isEditorActive => currentUpdate.IsEditorActive;
        public bool isEditorPaused => currentUpdate.IsEditorPaused;
#endif
    }
}
