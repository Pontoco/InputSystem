using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem
{
    internal unsafe partial class InputManager
    {
        internal struct DeviceSnapshot
        {
            public InputDevice Device;
            public byte[] PlayerState;
            public ulong MadeCurrentOrder;
        }

        internal struct DeviceLists
        {
            public DeviceSnapshot[] Devices;
            public AvailableDevice[] AvailableDevices;
            public InputDevice[] DisconnectedDevices;
        }

        internal bool IsInputUpdateRunning => m_CurrentUpdate != default;

        internal DeviceSnapshot[] CreateDeviceSnapshots()
        {
            return devices.ToArray().Select(device => new DeviceSnapshot
            {
                Device = device,
                PlayerState = CopyPlayerState(device),
                MadeCurrentOrder = device.m_MadeCurrentOrder,
            }).ToArray();
        }

        internal DeviceLists ReplaceRuntimeAndDevices(IInputRuntime runtime, DeviceLists deviceLists)
        {
            DeviceSnapshot[] previousDevices = CreateDeviceSnapshots();
            foreach (DeviceSnapshot snapshot in previousDevices)
            {
                RemoveDevice(snapshot.Device, keepOnListOfAvailableDevices: true);
            }

            DeviceLists previousDeviceLists = new()
            {
                Devices = previousDevices,
                AvailableDevices = m_AvailableDevices.AsSpan(0, m_AvailableDeviceCount).ToArray(),
                DisconnectedDevices = m_DisconnectedDevices.AsSpan(0, m_DisconnectedDevicesCount).ToArray(),
            };
            m_AvailableDevices = deviceLists.AvailableDevices;
            m_AvailableDeviceCount = deviceLists.AvailableDevices?.Length ?? 0;
            m_DisconnectedDevices = deviceLists.DisconnectedDevices;
            m_DisconnectedDevicesCount = deviceLists.DisconnectedDevices?.Length ?? 0;

            InstallRuntime(runtime);
            InputRuntime.s_Instance = runtime;
            UpdateEditorIsActive();

            foreach (DeviceSnapshot snapshot in deviceLists.Devices ?? Array.Empty<DeviceSnapshot>())
            {
                snapshot.Device.disabledWhileInBackground = false;
                AddDevice(snapshot.Device);
                SetPlayerState(snapshot.Device, snapshot.PlayerState);
            }
            RestoreCurrentDevices(deviceLists.Devices ?? Array.Empty<DeviceSnapshot>());

            m_CurrentUpdate = InputUpdate.GetUpdateTypeForPlayer(m_UpdateMask);
            SwitchToPlayerStateBuffers();
            foreach (DeviceSnapshot snapshot in deviceLists.Devices ?? Array.Empty<DeviceSnapshot>())
            {
                ResetDevice(snapshot.Device, alsoResetDontResetControls: true);
                snapshot.Device.RequestSync();
            }
            m_CurrentUpdate = default;
            return previousDeviceLists;
        }

        internal void RestoreCurrentDevices(IEnumerable<DeviceSnapshot> snapshots)
        {
            foreach (DeviceSnapshot snapshot in snapshots.Where(s => s.MadeCurrentOrder > 0).OrderBy(s => s.MadeCurrentOrder))
            {
                snapshot.Device.MakeCurrent();
            }
        }

        internal byte[] CopyPlayerState(InputDevice device)
        {
            byte* state = (byte*)m_StateBuffers.m_PlayerStateBuffers.GetFrontBuffer(device.m_DeviceIndex) + device.m_StateBlock.byteOffset;
            return new Span<byte>(state, (int)device.m_StateBlock.alignedSizeInBytes).ToArray();
        }

        internal void SetPlayerState(InputDevice device, byte[] playerState)
        {
            if (playerState.Length != device.m_StateBlock.alignedSizeInBytes)
            {
                throw new ArgumentException(
                    $"The state of a device must have the size of its layout [{device.m_StateBlock.alignedSizeInBytes}]. The state has [{playerState.Length}] bytes, for device [{device}].");
            }

            InputStateBuffers.DoubleBuffers buffers = m_StateBuffers.m_PlayerStateBuffers;
            playerState.CopyTo(new Span<byte>((byte*)buffers.GetFrontBuffer(device.m_DeviceIndex) + device.m_StateBlock.byteOffset, playerState.Length));
            playerState.CopyTo(new Span<byte>((byte*)buffers.GetBackBuffer(device.m_DeviceIndex) + device.m_StateBlock.byteOffset, playerState.Length));
        }

        internal bool IsEventDroppedAtPlayModeStart(InputEventPtr inputEvent, InputUpdateType updateType)
        {
#if UNITY_EDITOR
            return ShouldDiscardEditModeTransitionEvent(inputEvent.type, inputEvent.internalTime, updateType);
#else
            return false;
#endif
        }

        internal bool UpdateEditorIsActive()
        {
#if UNITY_EDITOR
            m_EditorIsActive = m_Runtime.isEditorActive;
            return m_EditorIsActive;
#else
            return true;
#endif
        }

        internal void SwitchToPlayerStateBuffers()
        {
            InputStateBuffers.SwitchTo(m_StateBuffers, InputUpdate.GetUpdateTypeForPlayer(m_UpdateMask));
        }
    }
}
