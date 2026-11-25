namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem;

    internal class InteractiveRebinding
    {
        #region remapButtonClicked
        void RemapButtonClicked(InputAction actionToRebind)
        {
            var rebindOperation = actionToRebind
                .PerformInteractiveRebinding()
                // Dispose of the operation when it finishes, so that it doesn't leak memory.
                .OnComplete(operation => operation.Dispose())
                .OnCancel(operation => operation.Dispose())
                .Start();
        }
        #endregion
    }
}
