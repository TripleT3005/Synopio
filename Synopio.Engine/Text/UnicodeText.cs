using System.Text;

namespace Synopio.Engine.Text;

// A surrogate is only a character together with its partner. Lone ones (from broken font
// mappings in a PDF or a UTF-16 file cut off in the middle) make string.Normalize and XmlWriter
// throw, so they are removed wherever text enters the engine.
internal static class UnicodeText
{
    // Methods
    public static string WithoutLoneSurrogates(string text)
    {
        if (!text.AsSpan().ContainsAnyInRange('\uD800', '\uDFFF'))
        {
            return text;
        }

        var builder = new StringBuilder(text.Length);
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (char.IsHighSurrogate(character) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1]))
            {
                builder.Append(character).Append(text[index + 1]);
                index++;
            }
            else if (!char.IsSurrogate(character))
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }
}
