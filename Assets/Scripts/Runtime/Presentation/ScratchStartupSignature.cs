using System;
using System.Collections;
using UnityEngine.Rendering;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class ScratchStartupSignature : MonoBehaviour
{
    [SerializeField] private RawImage signature;
    [SerializeField] private int columns = 10, rows = 9, frameCount = 80;
    private const float FrameRate = 30f;
    private const string NextScene = "MainMenuPrototype";
    private double elapsed;
    private bool playing;
    private int shown = -1;
    private bool movingOn;

    private void Awake()
    {
#if UNITY_STANDALONE && !UNITY_EDITOR
        // Start at the monitor's desktop mode, regardless of earlier in-game settings.
        // An explicitly windowed QA/recording launch remains available.
        string[] args = Environment.GetCommandLineArgs();
        int flag = Array.IndexOf(args, "-screen-fullscreen");
        if (flag >= 0 && flag + 1 < args.Length && args[flag + 1] == "0")
            return;

        Resolution desktop = Screen.currentResolution;
        Vector2Int native = ScratchOptionsMenu.ResolveNativeResolution(desktop.width, desktop.height);
        if (Screen.width != native.x || Screen.height != native.y ||
            Screen.fullScreenMode != FullScreenMode.FullScreenWindow)
            Screen.SetResolution(native.x, native.y, FullScreenMode.FullScreenWindow);
#endif
    }

    private IEnumerator Start()
    {
        if (signature == null || signature.texture == null || frameCount < 1)
        {
            ContinueToGame();
            yield break;
        }

        // Unity loads the first scene behind its splash. Do not spend the
        // signature's playback time while the native splash covers the canvas.
        signature.enabled = false;
#if !UNITY_EDITOR
        while (!SplashScreen.isFinished)
            yield return null;
#endif
        Show(0);
        signature.enabled = true;
        yield return null;
        playing = true;
    }

    private void Update()
    {
        if (!playing || movingOn) return;
        elapsed += Math.Min(Time.unscaledDeltaTime, 2f / FrameRate);
        int frame = (int)(elapsed * FrameRate);
        if (frame >= frameCount)
        {
            ContinueToGame();
            return;
        }
        if (frame != shown) Show(frame);
    }

    private void Show(int frame)
    {
        shown = frame;
        signature.uvRect = new Rect((float)(frame % columns) / columns,
            1f - (float)(frame / columns + 1) / rows, 1f / columns, 1f / rows);
    }

    private void ContinueToGame()
    {
        movingOn = true;
        SceneManager.LoadSceneAsync(NextScene, LoadSceneMode.Single);
    }
}
