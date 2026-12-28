using System.Runtime.InteropServices;
using SelectPaste.Core;

namespace SelectPaste.App;

/// <summary>Sends keys and clicks with SendInput, each action as one batch.</summary>
internal static class InputSender
{
    private static readonly int Size = Marshal.SizeOf<Native.INPUT>();

    private static Native.INPUT Key(int vk, bool up) => new()
    {
        type = Native.INPUT_KEYBOARD,
        u = new Native.InputUnion { ki = new Native.KEYBDINPUT { wVk = (ushort)vk, dwFlags = up ? Native.KEYEVENTF_KEYUP : 0 } },
    };

    private static Native.INPUT Unicode(char c, bool up) => new()
    {
        type = Native.INPUT_KEYBOARD,
        u = new Native.InputUnion { ki = new Native.KEYBDINPUT { wScan = c, dwFlags = Native.KEYEVENTF_UNICODE | (up ? Native.KEYEVENTF_KEYUP : 0) } },
    };

    private static bool Send(Native.INPUT[] inputs) => Native.SendInput((uint)inputs.Length, inputs, Size) == inputs.Length;

    /// <summary>Ctrl plus one letter: Ctrl+C or Ctrl+V.</summary>
    public static bool CtrlPlus(char letter) => Send(new[]
    {
        Key(Native.VK_CONTROL, false), Key(letter, false), Key(letter, true), Key(Native.VK_CONTROL, true),
    });

    /// <summary>A left click where the mouse is now, to put the text cursor there.</summary>
    public static bool LeftClickHere() => Send(new[]
    {
        new Native.INPUT { type = Native.INPUT_MOUSE, u = new Native.InputUnion { mi = new Native.MOUSEINPUT { dwFlags = Native.MOUSEEVENTF_LEFTDOWN } } },
        new Native.INPUT { type = Native.INPUT_MOUSE, u = new Native.InputUnion { mi = new Native.MOUSEINPUT { dwFlags = Native.MOUSEEVENTF_LEFTUP } } },
    });

    /// <summary>Types text as Unicode keystrokes; line breaks are sent as Enter.</summary>
    public static bool Type(string text)
    {
        var list = new List<Native.INPUT>();
        foreach (var k in TextStrokes.From(text))
        {
            if (k.IsEnter) { list.Add(Key(Native.VK_RETURN, false)); list.Add(Key(Native.VK_RETURN, true)); }
            else { list.Add(Unicode(k.Character, false)); list.Add(Unicode(k.Character, true)); }
        }
        return list.Count == 0 || Send(list.ToArray());
    }
}
