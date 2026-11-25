namespace DocCodeSamples.Tests
{
    using UnityEngine;
    using UnityEngine.InputSystem.LowLevel;

    internal class RecordEvents
    {
        void RecordAndReadEvents()
        {
            #region recordEvents
            var trace = new InputEventTrace(); // Can also give a device to only
                                               // trace events for a specific device.

            trace.Enable();

            //... run stuff

            var current = new InputEventPtr();
            while (trace.GetNextEvent(ref current))
            {
                Debug.Log("Got some event: " + current);
            }

            // Also supports IEnumerable.
            foreach (var eventPtr in trace)
                Debug.Log("Got some event: " + eventPtr);

            // Trace consumes unmanaged resources. Make sure to dispose.
            trace.Dispose();
            #endregion
        }

        void WriteAndLoadTrace()
        {
            #region writeAndLoadTrace
            // Set up a trace with such that it automatically grows in size as needed.
            var trace = new InputEventTrace(growBuffer: true);
            trace.Enable();

            // ... capture some input ...

            // Write trace to file.
            trace.WriteTo("mytrace.inputtrace");

            // Load trace from same file.
            var loadedTrace = InputEventTrace.LoadFrom("mytrace.inputtrace");
            #endregion
        }

        void ReplayTrace(InputEventTrace trace)
        {
            #region replayTrace
            // The Replay method returns a ReplayController that can be used to
            // configure and control playback.
            var controller = trace.Replay();

            // For example, to not replay the events as is but rather create new devices and send
            // the events to them, call WithAllDevicesMappedToNewInstances.
            controller.WithAllDevicesMappedToNewInstances();

            // Replay all frames one by one.
            controller.PlayAllFramesOneByOne();

            // Replay events in a way that tries to simulate original event timing.
            controller.PlayAllEventsAccordingToTimestamps();
            #endregion
        }
    }
}
