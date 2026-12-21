using System;
using Il2CppAlim;
using Il2CppUIFramework;
using UnityEngine;
using VoiceOfCards.Core;
namespace VoiceOfCards.Game;

/// <summary>The gamepad, read apart from the keyboard. The right stick only moves the camera, so it reads the review buffers instead;
/// pressing it repeats the last line, the left trigger is the help, and on the map the shoulder buttons go through the places.</summary>
internal static class Pad
{
    [Flags] public enum Key { None = 0, A = 1, B = 2, Up = 4, Down = 8, Left = 16, Right = 32, LB = 64, RB = 128, LT = 256, RStick = 512, LStick = 1024, RUp = 2048, RDown = 4096, RLeft = 8192, RRight = 16384 }
    private static Key _now, _before; private static string _lastError = "";
    /// <summary>Which button confirms depends on the device and on an option of the game: the hook on the input passes on how it was asked.</summary>
    public static ControlStatus.CommonAllocation Allocation;
    /// <summary>The device used last.</summary>
    public static bool InUse { get; private set; }
    public static bool Down(Key k) => (_now & ~_before & k) != 0;
    /// <summary>The buttons that close a list of the mod: the game must not see them until they are let go.</summary>
    public static bool Closing => (_now & (Key.A | Key.B | Key.LT)) != 0;
#if DEV
    public static Key Fake; public static int FakeUntilFrame;
#endif

    /// <summary>Once per frame, before anything asks.</summary>
    public static void Update()
    {
        _before = _now; _now = Key.None;
#if DEV
        if (Time.frameCount <= FakeUntilFrame) _now = Fake;
#endif
        try { Read(); } catch (Exception e) { if (e.Message != _lastError) Log.Error("Gamepad: " + e); _lastError = e.Message; }
        if (_now != Key.None) InUse = true; else if (Input.anyKeyDown) InUse = false;
    }

    private static void Read()
    {
        if (InputManager.Devices is not { Count: > 0 } || ControlStatus.GetInputDevice() is not { } d) return;
        var b = ControlStatus.GetInputDeviceButtons(ControlStatus.CommonButton.None, Allocation);
        void Add(Key k, bool on) { if (on) _now |= k; }
        Add(Key.A, (b & ControlStatus.CommonButton.A) != 0); Add(Key.B, (b & ControlStatus.CommonButton.B) != 0);
        Add(Key.Up, d.DPadUp.IsPressed || d.LeftStickUp.IsPressed); Add(Key.Down, d.DPadDown.IsPressed || d.LeftStickDown.IsPressed);
        Add(Key.Left, d.DPadLeft.IsPressed || d.LeftStickLeft.IsPressed); Add(Key.Right, d.DPadRight.IsPressed || d.LeftStickRight.IsPressed);
        Add(Key.LB, d.LeftBumper.IsPressed); Add(Key.RB, d.RightBumper.IsPressed); Add(Key.LT, d.LeftTrigger.IsPressed);
        Add(Key.RStick, d.RightStickButton.IsPressed); Add(Key.LStick, d.LeftStickButton.IsPressed);
        // a stick pushed at an angle counts for the way it points to most
        float x = d.RightStickX.Value, y = d.RightStickY.Value; const float far = .6f, home = .35f;
        var held = _before & (Key.RUp | Key.RDown | Key.RLeft | Key.RRight);
        if (held != 0 && Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) > home) _now |= held; // one push is one step, until the stick comes back
        else if (Mathf.Abs(y) >= Mathf.Abs(x)) { Add(Key.RUp, y > far); Add(Key.RDown, y < -far); }
        else { Add(Key.RRight, x > far); Add(Key.RLeft, x < -far); }
    }

    private const ControlStatus.CommonButton Camera = ControlStatus.CommonButton.StickRUp | ControlStatus.CommonButton.StickRDown | ControlStatus.CommonButton.StickRLeft | ControlStatus.CommonButton.StickRRight | ControlStatus.CommonButton.StickRSlope;
    /// <summary>Takes away from the game what the mod uses.</summary>
    public static void Hide(ControlStatus.InputInfo input)
    {
        if (_now == Key.None) return; ControlStatus.CommonButton gone = 0;
        if ((_now & (Key.RUp | Key.RDown | Key.RLeft | Key.RRight)) != 0) { gone |= Camera; input.stickSlopeR = Vector2.zero; }
        if ((_now & Key.RStick) != 0) gone |= ControlStatus.CommonButton.StickR; if ((_now & Key.LT) != 0) gone |= ControlStatus.CommonButton.ZL;
        if ((_now & (Key.LB | Key.RB)) != 0 && MapCursor.CanOpenNow) gone |= ControlStatus.CommonButton.L | ControlStatus.CommonButton.R;
        input.button &= ~gone;
    }
}
