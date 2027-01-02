using System;
using System.Runtime.CompilerServices;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem
{
    public static partial class InputSystem
    {
        internal static uint? s_LastPollUpdateCount;

        public static uint playerUpdateCount => InputUpdate.s_PlayerUpdateStepCount.value;

        public static void SetLastPollUpdateCount(uint updateCount)
        {
            if (s_LastPollUpdateCount is uint existingUpdateCount)
            {
                throw new InvalidOperationException(
                    $"Only one last poll update count may be set at a time. Last poll update count [{existingUpdateCount}] is set and update count [{updateCount}] was requested.");
            }

            s_LastPollUpdateCount = updateCount;
        }

        public static void ClearLastPollUpdateCount()
        {
            s_LastPollUpdateCount = null;
        }

        internal static bool IsAfterLastPoll(uint updateStamp)
        {
            if (s_LastPollUpdateCount is uint lastPollUpdateCount)
            {
                return lastPollUpdateCount < updateStamp && updateStamp <= playerUpdateCount;
            }

            uint currentUpdateCount = InputUpdate.s_UpdateStepCount;
            return updateStamp == currentUpdateCount && currentUpdateCount != default;
        }

        internal static void ThrowIfLastPollUpdateCountIsSet([CallerMemberName] string memberName = null)
        {
            if (s_LastPollUpdateCount is uint lastPollUpdateCount && !s_Manager.IsInputUpdateRunning)
            {
                throw new InvalidOperationException(
                    $"Members that cover one input update may not be polled while a last poll update count is set. Member [{memberName}] was polled with last poll update count [{lastPollUpdateCount}].");
            }
        }

        internal static void ThrowIfPolledInFixedUpdate([CallerMemberName] string memberName = null)
        {
            if (s_LastPollUpdateCount is uint lastPollUpdateCount && Time.inFixedTimeStep)
            {
                throw new InvalidOperationException(
                    $"Members that cover one frame may not be polled in FixedUpdate while a last poll update count is set. Member [{memberName}] was polled with last poll update count [{lastPollUpdateCount}].");
            }
        }

        internal static void ThrowIfDeltaIsPolledWithLastPollUpdateCount(InputControl control)
        {
            if (s_LastPollUpdateCount is uint lastPollUpdateCount && !s_Manager.IsInputUpdateRunning
                && (control is DeltaControl || control.parent is DeltaControl))
            {
                throw new InvalidOperationException(
                    $"Delta controls hold the movement of one input update and may not be polled while a last poll update count is set. Control [{control.path}] was polled with last poll update count [{lastPollUpdateCount}].");
            }
        }

    }
}
