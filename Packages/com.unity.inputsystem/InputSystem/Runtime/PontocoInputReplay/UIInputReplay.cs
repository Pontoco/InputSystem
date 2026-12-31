using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace UnityEngine.InputSystem.LowLevel
{
    internal static class UIInputReplay
    {
        public static Action ResetUIInputState;
        public static Action ApplyFocusLoss;
        public static Action UpdateInputForUI;

        private static readonly List<Event> guiEventsCollectedSinceLastInputUpdate = new();

        public static void CollectGuiEventsOfRenderFrame()
        {
            if (InputRuntime.s_Instance is PlaybackInputRuntime)
            {
                guiEventsCollectedSinceLastInputUpdate.Clear();
                return;
            }

            for (int i = 0; i < Event.GetEventCount(); i++)
            {
                Event guiEvent = new();
                GetEventAtIndex(null, i, guiEvent);
                guiEventsCollectedSinceLastInputUpdate.Add(guiEvent);
            }
        }

        public static void DiscardCollectedGuiEvents()
        {
            guiEventsCollectedSinceLastInputUpdate.Clear();
        }

        public static void QueueGuiEventsOfInputUpdate()
        {
            ClearEvents(null);
            if (InputRuntime.s_Instance is PlaybackInputRuntime playback)
            {
                if (playback.Frame.ApplicationLostFocusAfterInputUpdate)
                {
                    ApplyFocusLoss?.Invoke();
                }

                foreach (Event guiEvent in playback.Frame.GuiEvents)
                {
                    QueueEvent(null, guiEvent);
                }

                return;
            }

            foreach (Event guiEvent in guiEventsCollectedSinceLastInputUpdate)
            {
                QueueEvent(null, guiEvent);
            }

            if (NativeInputRuntime.instance.m_Recorder is { } recorder)
            {
                foreach (Event guiEvent in guiEventsCollectedSinceLastInputUpdate)
                {
                    if (guiEvent.rawType is EventType.KeyDown or EventType.KeyUp || guiEvent.modifiers != recorder.LastGuiModifiers)
                    {
                        recorder.LastGuiModifiers = guiEvent.modifiers;
                        recorder.Frame.GuiEvents.Add(guiEvent);
                    }
                }

                recorder.GuiEventsRecorded = true;
            }

            guiEventsCollectedSinceLastInputUpdate.Clear();
        }

        public static void ClearGuiEventQueue()
        {
            ClearEvents(null);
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
