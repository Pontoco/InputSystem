using System;
using System.Collections.Generic;
using System.IO;

namespace UnityEngine.InputSystem.LowLevel
{
    public struct RecordedInputDevice
    {
        public int DeviceId;
        public string DescriptionJson;
        public bool CanRunInBackground;
        public bool SupportsRequestSync;
        public byte[] PlayerState;
        public ulong MadeCurrentOrder;

        public void WriteTo(BinaryWriter writer)
        {
            writer.Write(DeviceId);
            writer.Write(DescriptionJson);
            writer.Write(CanRunInBackground);
            writer.Write(SupportsRequestSync);
            writer.Write(PlayerState.Length);
            writer.Write(PlayerState);
            writer.Write(MadeCurrentOrder);
        }

        public static RecordedInputDevice ReadFrom(BinaryReader reader)
        {
            return new RecordedInputDevice
            {
                DeviceId = reader.ReadInt32(),
                DescriptionJson = reader.ReadString(),
                CanRunInBackground = reader.ReadBoolean(),
                SupportsRequestSync = reader.ReadBoolean(),
                PlayerState = reader.ReadBytes(reader.ReadInt32()),
                MadeCurrentOrder = reader.ReadUInt64(),
            };
        }
    }

    public sealed class RecordedInputUpdate
    {
        public InputUpdateType Type;
        public double CurrentTime;
        public bool IsEditorActive;
        public bool IsEditorPaused;
        public List<RecordedInputDevice> DiscoveredDevices = new();
        public int EventCount;
        public byte[] EventBuffer = Array.Empty<byte>();
    }

    public sealed class RecordedInputFrame
    {
        public const int FormatVersion = 1;

        public bool IsFirstFrameOfRecording;
        public bool RecordedInPlayer;
        public bool ApplicationHasFocus;
        public bool ApplicationLostFocusBeforeInputUpdate;
        public bool ApplicationLostFocusAfterInputUpdate;
        public bool RunInBackground;
        public Vector2Int ScreenSizeInPixels;
        public float ScrollWheelDeltaPerTick;
        public double CurrentTime;
        public double CurrentTimeOffsetToRealtimeSinceStartup;
        public readonly List<RecordedInputDevice> DevicesAtStartOfRecording = new();
        public readonly List<RecordedInputUpdate> InputUpdates = new();
        public readonly List<Event> GuiEvents = new();

        public void Clear()
        {
            IsFirstFrameOfRecording = false;
            ApplicationLostFocusBeforeInputUpdate = false;
            ApplicationLostFocusAfterInputUpdate = false;
            DevicesAtStartOfRecording.Clear();
            InputUpdates.Clear();
            GuiEvents.Clear();
        }

        public void WriteTo(BinaryWriter writer)
        {
            writer.Write(IsFirstFrameOfRecording);
            writer.Write(RecordedInPlayer);
            writer.Write(ApplicationHasFocus);
            writer.Write(ApplicationLostFocusBeforeInputUpdate);
            writer.Write(ApplicationLostFocusAfterInputUpdate);
            writer.Write(RunInBackground);
            writer.Write(ScreenSizeInPixels.x);
            writer.Write(ScreenSizeInPixels.y);
            writer.Write(ScrollWheelDeltaPerTick);
            writer.Write(CurrentTime);
            writer.Write(CurrentTimeOffsetToRealtimeSinceStartup);

            writer.Write(DevicesAtStartOfRecording.Count);
            foreach (RecordedInputDevice device in DevicesAtStartOfRecording)
            {
                device.WriteTo(writer);
            }

            writer.Write(InputUpdates.Count);
            foreach (RecordedInputUpdate update in InputUpdates)
            {
                writer.Write((int)update.Type);
                writer.Write(update.CurrentTime);
                writer.Write(update.IsEditorActive);
                writer.Write(update.IsEditorPaused);
                writer.Write(update.DiscoveredDevices.Count);
                foreach (RecordedInputDevice device in update.DiscoveredDevices)
                {
                    device.WriteTo(writer);
                }
                writer.Write(update.EventCount);
                writer.Write(update.EventBuffer.Length);
                writer.Write(update.EventBuffer);
            }

            writer.Write(GuiEvents.Count);
            foreach (Event guiEvent in GuiEvents)
            {
                writer.Write((int)guiEvent.rawType);
                writer.Write((int)guiEvent.keyCode);
                writer.Write((ushort)guiEvent.character);
                writer.Write((int)guiEvent.modifiers);
            }
        }

        public void ReadFrom(BinaryReader reader)
        {
            Clear();
            IsFirstFrameOfRecording = reader.ReadBoolean();
            RecordedInPlayer = reader.ReadBoolean();
            ApplicationHasFocus = reader.ReadBoolean();
            ApplicationLostFocusBeforeInputUpdate = reader.ReadBoolean();
            ApplicationLostFocusAfterInputUpdate = reader.ReadBoolean();
            RunInBackground = reader.ReadBoolean();
            ScreenSizeInPixels = new Vector2Int(reader.ReadInt32(), reader.ReadInt32());
            ScrollWheelDeltaPerTick = reader.ReadSingle();
            CurrentTime = reader.ReadDouble();
            CurrentTimeOffsetToRealtimeSinceStartup = reader.ReadDouble();

            for (int remainingDevices = reader.ReadInt32(); remainingDevices > 0; remainingDevices--)
            {
                DevicesAtStartOfRecording.Add(RecordedInputDevice.ReadFrom(reader));
            }

            for (int remainingUpdates = reader.ReadInt32(); remainingUpdates > 0; remainingUpdates--)
            {
                RecordedInputUpdate update = new()
                {
                    Type = (InputUpdateType)reader.ReadInt32(),
                    CurrentTime = reader.ReadDouble(),
                    IsEditorActive = reader.ReadBoolean(),
                    IsEditorPaused = reader.ReadBoolean(),
                };
                for (int remainingDevices = reader.ReadInt32(); remainingDevices > 0; remainingDevices--)
                {
                    update.DiscoveredDevices.Add(RecordedInputDevice.ReadFrom(reader));
                }
                update.EventCount = reader.ReadInt32();
                update.EventBuffer = reader.ReadBytes(reader.ReadInt32());
                InputUpdates.Add(update);
            }

            for (int remainingGuiEvents = reader.ReadInt32(); remainingGuiEvents > 0; remainingGuiEvents--)
            {
                GuiEvents.Add(new Event
                {
                    type = (EventType)reader.ReadInt32(),
                    keyCode = (KeyCode)reader.ReadInt32(),
                    character = (char)reader.ReadUInt16(),
                    modifiers = (EventModifiers)reader.ReadInt32(),
                });
            }
        }
    }
}
