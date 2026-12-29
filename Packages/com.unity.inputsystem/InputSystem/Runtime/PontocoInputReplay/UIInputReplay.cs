using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace UnityEngine.InputSystem.LowLevel
{
    internal static class UIInputReplay
    {
        public static Action ResetUIInputState;
        public static Action ApplyFocusLoss;

        public static void RecordOrReplaceGuiEvents()
        {
            if (InputRuntime.s_Instance is PlaybackInputRuntime playback)
            {
                if (playback.Frame.ApplicationLostFocusAfterInputUpdate)
                {
                    ApplyFocusLoss?.Invoke();
                }

                ClearEvents(null);
                foreach (Event guiEvent in playback.Frame.GuiEvents)
                {
                    QueueEvent(null, guiEvent);
                }
            }
            else if (NativeInputRuntime.instance.m_Recorder is { } recorder)
            {
                CopyKeyAndModifierEvents(recorder.Frame.GuiEvents, ref recorder.LastGuiModifiers);
                recorder.GuiEventsRecorded = true;
            }
        }

        private static void CopyKeyAndModifierEvents(List<Event> destination, ref EventModifiers lastModifiers)
        {
            for (int i = 0; i < Event.GetEventCount(); i++)
            {
                Event guiEvent = new();
                GetEventAtIndex(null, i, guiEvent);
                if (guiEvent.rawType is EventType.KeyDown or EventType.KeyUp || guiEvent.modifiers != lastModifiers)
                {
                    lastModifiers = guiEvent.modifiers;
                    destination.Add(guiEvent);
                }
            }
        }

        public static Vector2Int ReadScreenSizeInPixels()
        {
#if UNITY_EDITOR
            return Vector2Int.RoundToInt(UnityEditor.Handles.GetMainGameViewSize());
#else
            return new Vector2Int(Screen.width, Screen.height);
#endif
        }

        [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "GetEventAtIndex")]
        private static extern void GetEventAtIndex(Event declaringType, int index, Event guiEvent);

        [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "QueueEvent")]
        private static extern void QueueEvent(Event declaringType, Event guiEvent);

        [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "ClearEvents")]
        private static extern void ClearEvents(Event declaringType);
    }
}
