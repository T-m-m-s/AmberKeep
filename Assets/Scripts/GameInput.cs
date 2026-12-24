using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

// Gameplay actions are read from the player's input asset.
public static class GameInput
{
    static bool pausedAtInput;

    public static bool UsingGamepad { get; private set; }

    // Also true for the frame in which a menu closes, so the closing press does nothing else.
    public static bool Paused => pausedAtInput || Time.timeScale == 0f;

    public static InputAction Find(string name) =>
        PlayerInput.all.Count > 0 ? PlayerInput.all[0].actions[name] : null;

    public static bool Pressed(string name) => !Paused && (Find(name)?.WasPressedThisFrame() ?? false);

    public static bool Held(string name) => !Paused && (Find(name)?.IsPressed() ?? false);

    // The menus' Cancel action: East on a pad, Escape on a keyboard.
    public static bool CancelPressed =>
        EventSystem.current != null && EventSystem.current.currentInputModule is InputSystemUIInputModule ui &&
        ui.cancel != null && ui.cancel.action.WasPressedThisFrame();

    // Prompts and tutorial texts are written for keyboard and mouse. Longer names come first.
    static readonly (string keys, string pad)[] PadNames =
    {
        ("[E]", "[X]"), ("[R]", "[Y]"),
        ("WASD to move and the mouse to look around", "the left stick to move and the right stick to look around"),
        ("LSHIFT + Mouse1", "RT"), ("Mouse1", "RB"), ("Mouse2", "LB"), ("the scroll wheel", "R3"),
        ("LSHIFT", "LT or L3"), ("LALT", "B"), ("SpaceBar", "A"), ("TAB", "Select")
    };

    public static string Localize(string text)
    {
        if (!UsingGamepad || text == null)
            return text;

        foreach (var (keys, pad) in PadNames)
            text = text.Replace(keys, pad);
        return text;
    }

    [RuntimeInitializeOnLoadMethod]
    static void Init()
    {
        UsingGamepad = Keyboard.current == null && Mouse.current == null;
        InputSystem.onAfterUpdate -= Track;
        InputSystem.onAfterUpdate += Track;
    }

    static void Track()
    {
        pausedAtInput = Time.timeScale == 0f;

        var pad = Gamepad.current;
        if (pad != null && (Used(pad) || (Keyboard.current == null && Mouse.current == null)))
            UsingGamepad = true;
        else if (Keyboard.current != null && Keyboard.current.anyKey.isPressed)
            UsingGamepad = false;
        else if (Mouse.current != null && (Mouse.current.delta.ReadValue() != Vector2.zero ||
                 Mouse.current.leftButton.isPressed || Mouse.current.rightButton.isPressed))
            UsingGamepad = false;
    }

    static bool Used(Gamepad pad)
    {
        if (pad.leftStick.ReadValue().sqrMagnitude > 0.1f || pad.rightStick.ReadValue().sqrMagnitude > 0.1f)
            return true;

        foreach (var control in pad.allControls)
            if (control is UnityEngine.InputSystem.Controls.ButtonControl button && !button.synthetic && button.isPressed)
                return true;
        return false;
    }
}
