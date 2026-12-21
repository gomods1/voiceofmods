using System;
using Il2CppAlim;
using Il2CppCardAnalogica;
using Il2CppUIFramework;
using UnityEngine;
namespace VoiceOfCards.Game.Hooks;

/// <summary>The games read the keyboard in ControlStatus.ImportKeyboard, which turns keys into pad buttons. Only their PlayMaker
/// screens (the result of a fight) have key bindings of their own, where any arrow moves on: CAInputActions, CAInputAction.</summary>
internal static class InputHooks
{
    /// <summary>While true the game sees no button at all (a mod list is open, or Ctrl is held).</summary>
    public static Func<bool> Claimed = () => false;
    /// <summary>The buttons that reach the game all the same.</summary>
    public static Func<ControlStatus.CommonButton> Allowed = () => ControlStatus.CommonButton.None;
#if DEV
    public static ControlStatus.CommonButton Injected;
    public static int InjectedUntilFrame;
    /// <summary>Test stand-in for a held arrow key, with the same effect the game gives the real one.</summary>
    public static KeyCode FakeArrow;
    public static int FakeUntilFrame;
    public static bool ArrowsOff;
    /// <summary>The key the games bind to a button on the screens that read keys themselves.</summary>
    private static KeyCode KeyOf(ControlStatus.CommonButton b) => b switch { ControlStatus.CommonButton.A => KeyCode.Return, ControlStatus.CommonButton.B => KeyCode.Backspace, ControlStatus.CommonButton.X => KeyCode.E,
        ControlStatus.CommonButton.Up => KeyCode.W, ControlStatus.CommonButton.Down => KeyCode.S, ControlStatus.CommonButton.Left => KeyCode.A, ControlStatus.CommonButton.Right => KeyCode.D,
        ControlStatus.CommonButton.L => KeyCode.N, ControlStatus.CommonButton.R => KeyCode.M, ControlStatus.CommonButton.Plus => KeyCode.C, _ => KeyCode.None };
    private static bool Held(KeyCode k) => Input.GetKey(k) || (k == FakeArrow && Time.frameCount <= FakeUntilFrame);
#else
    private static bool Held(KeyCode k) => Input.GetKey(k);
#endif
    public static void Install(HarmonyLib.Harmony h)
    {
        Patcher.Try(h, typeof(ControlStatus), nameof(ControlStatus.ImportKeyboard), postfix: AfterImport);
        Patcher.Try(h, typeof(CAInputActions), nameof(CAInputActions.SendActionEvent), prefix: BeforeSend);
        Patcher.Try(h, typeof(CAInputAction), nameof(CAInputAction.OnUpdate), prefix: BeforeAction);
        Patcher.Try(h, typeof(KeyBindingSource), nameof(KeyBindingSource.GetState), postfix: AfterKeyState);
        Patcher.Try(h, typeof(KeyBindingSource), nameof(KeyBindingSource.GetValue), postfix: AfterKeyValue);
    }

    /// <summary>The card game's table has bindings of its own, where only W, A, S and D move and the arrows count as "any key":
    /// there the arrows act as those letters too, and claimed keys stay unseen.</summary>
    private static void AfterKeyState(KeyBindingSource __instance, ref bool __result) => __result = Down(__instance.keyCode, __result);
    private static void AfterKeyValue(KeyBindingSource __instance, ref float __result) => __result = Down(__instance.keyCode, __result > 0) ? 1 : 0;
    private static bool Down(KeyCode k, bool really)
    {
        if (Claimed()) return false; if (really) return true;
#if DEV
        if ((Time.frameCount <= FakeUntilFrame && k == FakeArrow) || (Time.frameCount <= InjectedUntilFrame && k == KeyOf(Injected))) return true;
#endif
        var arrow = k switch { KeyCode.W => KeyCode.UpArrow, KeyCode.S => KeyCode.DownArrow, KeyCode.A => KeyCode.LeftArrow, KeyCode.D => KeyCode.RightArrow, _ => KeyCode.None };
        return arrow != KeyCode.None && CardTable.TableReader.AtTable && Held(arrow);
    }

    private static bool BeforeSend(ref bool __result) { if (!Claimed()) return true; __result = false; return false; }
    private static bool BeforeAction() => !Claimed();

    private static readonly (KeyCode Key, ControlStatus.CommonButton Camera, ControlStatus.CommonButton Walk)[] Arrows =
    {
        (KeyCode.UpArrow, ControlStatus.CommonButton.StickRUp, ControlStatus.CommonButton.Up), (KeyCode.DownArrow, ControlStatus.CommonButton.StickRDown, ControlStatus.CommonButton.Down),
        (KeyCode.LeftArrow, ControlStatus.CommonButton.StickRLeft, ControlStatus.CommonButton.Left), (KeyCode.RightArrow, ControlStatus.CommonButton.StickRRight, ControlStatus.CommonButton.Right),
    };

    /// <summary>The games give the arrow keys to the camera and only WASD to movement and menus. A screen reader user
    /// expects the arrows there, so they act as WASD; Shift with an arrow still turns the camera.</summary>
    private static void ArrowsWalk(ControlStatus.InputInfo input)
    {
        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) return;
        foreach (var (key, camera, walk) in Arrows)
        {
            if (!Held(key)) continue;
            // the game also turns the arrow into a right stick slope, and the map moves the camera on any slope
            input.button = (input.button & ~(camera | ControlStatus.CommonButton.StickRSlope)) | walk;
            input.stickSlopeR = Vector2.zero;
        }
    }

    /// <summary>When an arrow (or WASD, or the pad) last went down, in unscaled seconds, and how much had been said by then.</summary>
    public static float ArrowAt { get; private set; } = -1;
    public static int SaidAtArrow { get; private set; }
    public static float ConfirmAt { get; private set; } = -1;
    public static int SaidAtConfirm { get; private set; }
    private static ControlStatus.CommonButton _was;
    private const ControlStatus.CommonButton Ways = ControlStatus.CommonButton.Up | ControlStatus.CommonButton.Down | ControlStatus.CommonButton.Left | ControlStatus.CommonButton.Right;
    private static void NoteKey(ControlStatus.CommonButton now)
    {
        now &= Ways | ControlStatus.CommonButton.A; var fresh = now & ~_was;
        if ((fresh & Ways) != 0) { ArrowAt = Time.unscaledTime; SaidAtArrow = ModEntry.Speech.Count; }
        if ((fresh & ControlStatus.CommonButton.A) != 0) { ConfirmAt = Time.unscaledTime; SaidAtConfirm = ModEntry.Speech.Count; }
        _was = now;
    }

    private static void AfterImport(ControlStatus.InputInfo __result, ControlStatus.CommonAllocation allocation) => Patcher.Guard("input", () =>
    {
        if (__result == null) return; Pad.Allocation = allocation;
        if (!CardTable.TableReader.Online) Pad.Hide(__result);
        if (Claimed())
        {
#if DEV
            if (Time.frameCount <= InjectedUntilFrame) __result.button |= Injected;
#endif
            __result.button &= Allowed(); return;
        }
#if DEV
        if (Time.frameCount <= FakeUntilFrame)
            foreach (var (key, camera, _) in Arrows)
                if (key == FakeArrow)
                {
                    __result.button |= camera | ControlStatus.CommonButton.StickRSlope;
                    __result.stickSlopeR = key switch { KeyCode.UpArrow => Vector2.up, KeyCode.DownArrow => Vector2.down, KeyCode.LeftArrow => Vector2.left, _ => Vector2.right };
                }
        if (!ArrowsOff)
#endif
        ArrowsWalk(__result);
#if DEV
        if (Time.frameCount <= InjectedUntilFrame) __result.button |= Injected;
#endif
        NoteKey(__result.button);
    });
}
