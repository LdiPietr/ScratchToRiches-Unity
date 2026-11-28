#if UNITY_EDITOR
// Shared guard retained for autoplay compatibility; no legacy transition test.
internal static class ScratchTransitionQA
{
    public static bool Busy => ScratchGameFeelPrefs.Active;
}
#endif
