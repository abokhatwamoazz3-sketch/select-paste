namespace SelectPaste.Core;

/// <summary>One keystroke for typing text: a Unicode character, or Enter for a line break.</summary>
public readonly record struct TypedKey(char Character, bool IsEnter);

public static class TextStrokes
{
    /// <summary>Splits text into keystrokes. "\r\n", "\n" and "\r" each become one Enter; other control characters except tab are dropped.</summary>
    public static IReadOnlyList<TypedKey> From(string text)
    {
        var list = new List<TypedKey>(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '\r')
            {
                list.Add(new TypedKey('\0', true));
                if (i + 1 < text.Length && text[i + 1] == '\n') i++;
            }
            else if (c == '\n') list.Add(new TypedKey('\0', true));
            else if (c == '\t' || !char.IsControl(c)) list.Add(new TypedKey(c, false));
        }
        return list;
    }
}
