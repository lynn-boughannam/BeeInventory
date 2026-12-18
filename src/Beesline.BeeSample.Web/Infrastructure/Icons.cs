using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;

namespace Beesline.BeeSample.Web.Infrastructure;

/// <summary>
/// The inline SVG icon set from the design export (LOOK_AND_FEEL §6). Add new icons here, not in views.
/// </summary>
public static class Icons
{
    private static readonly Dictionary<string, string> _paths = new(StringComparer.OrdinalIgnoreCase)
    {
        ["dashboard"] = "<rect x=\"3.5\" y=\"3.5\" width=\"7\" height=\"7\" rx=\"1.5\"/><rect x=\"13.5\" y=\"3.5\" width=\"7\" height=\"7\" rx=\"1.5\"/><rect x=\"3.5\" y=\"13.5\" width=\"7\" height=\"7\" rx=\"1.5\"/><rect x=\"13.5\" y=\"13.5\" width=\"7\" height=\"7\" rx=\"1.5\"/>",
        ["sample"] = "<path d=\"M9.5 3v5.2L4.9 16.3A2.4 2.4 0 0 0 7 20h10a2.4 2.4 0 0 0 2.1-3.7L14.5 8.2V3\"/><path d=\"M8 3h8\"/><path d=\"M7.3 14.6h9.4\"/>",
        ["add"] = "<circle cx=\"12\" cy=\"12\" r=\"8.5\"/><path d=\"M12 8.4v7.2M8.4 12h7.2\"/>",
        ["ingredient"] = "<path d=\"M12 3.4c0 0 6 5.9 6 9.6a6 6 0 0 1-12 0c0-3.7 6-9.6 6-9.6Z\"/>",
        ["inventory"] = "<path d=\"M3.5 20.5V5.5M20.5 20.5V5.5M3.5 12.5h17M3.5 20.5h17\"/><rect x=\"6.5\" y=\"7.5\" width=\"4\" height=\"5\" rx=\".8\"/><rect x=\"12\" y=\"15\" width=\"5\" height=\"5.5\" rx=\".8\"/>",
        ["requests"] = "<path d=\"M9 4.5H7A1.5 1.5 0 0 0 5.5 6v13.5A1.5 1.5 0 0 0 7 21h10a1.5 1.5 0 0 0 1.5-1.5V6A1.5 1.5 0 0 0 17 4.5h-2\"/><rect x=\"9\" y=\"2.5\" width=\"6\" height=\"4\" rx=\"1.2\"/>",
        ["locations"] = "<rect x=\"3.5\" y=\"4.5\" width=\"17\" height=\"15\" rx=\"1.5\"/><path d=\"M3.5 9.5h17M3.5 14.5h17\"/>",
        ["reports"] = "<path d=\"M3.5 3.5v17h17\"/><path d=\"M8 16v-4M12 16V8M16 16v-6\"/>",
        ["settings"] = "<circle cx=\"12\" cy=\"12\" r=\"3\"/><path d=\"M19.4 15a1.7 1.7 0 0 0 .3 1.8l.1.1a2 2 0 1 1-2.8 2.8l-.1-.1a1.7 1.7 0 0 0-1.8-.3 1.7 1.7 0 0 0-1 1.5V21a2 2 0 1 1-4 0v-.1a1.7 1.7 0 0 0-1.1-1.5 1.7 1.7 0 0 0-1.8.3l-.1.1a2 2 0 1 1-2.8-2.8l.1-.1a1.7 1.7 0 0 0 .3-1.8 1.7 1.7 0 0 0-1.5-1H3a2 2 0 1 1 0-4h.1a1.7 1.7 0 0 0 1.5-1.1 1.7 1.7 0 0 0-.3-1.8l-.1-.1a2 2 0 1 1 2.8-2.8l.1.1a1.7 1.7 0 0 0 1.8.3H9a1.7 1.7 0 0 0 1-1.5V3a2 2 0 1 1 4 0v.1a1.7 1.7 0 0 0 1 1.5 1.7 1.7 0 0 0 1.8-.3l.1-.1a2 2 0 1 1 2.8 2.8l-.1.1a1.7 1.7 0 0 0-.3 1.8V9a1.7 1.7 0 0 0 1.5 1H21a2 2 0 1 1 0 4h-.1a1.7 1.7 0 0 0-1.5 1Z\"/>",
        ["bell"] = "<path d=\"M6 16.5V11a6 6 0 1 1 12 0v5.5l1.5 2H4.5Z\"/><path d=\"M10 21a2.2 2.2 0 0 0 4 0\"/>",
        ["signout"] = "<path d=\"M15 4.5h3.5A1.5 1.5 0 0 1 20 6v12a1.5 1.5 0 0 1-1.5 1.5H15\"/><path d=\"M10.5 8.2 6.7 12l3.8 3.8\"/><path d=\"M6.7 12H16\"/>",
        ["collapse"] = "<path d=\"m11 17-5-5 5-5M18 17l-5-5 5-5\"/>",
        ["chevron"] = "<path d=\"m6 9 6 6 6-6\"/>",
        ["code"] = "<path d=\"m8 8-4 4 4 4M16 8l4 4-4 4M13.5 5l-3 14\"/>",
        ["kit"] = "<rect x=\"3.5\" y=\"3.5\" width=\"17\" height=\"17\" rx=\"2\"/><path d=\"M3.5 9.5h17M9.5 9.5v11\"/>",
    };

    public static IHtmlContent Render(string name, string? cssClass = null)
    {
        if (!_paths.TryGetValue(name, out var paths))
        {
            throw new ArgumentException($"Unknown icon '{name}'. Add it to {nameof(Icons)}.", nameof(name));
        }

        var classAttribute = cssClass is null ? string.Empty : $" class=\"{HtmlEncoder.Default.Encode(cssClass)}\"";
        return new HtmlString(
            $"<svg{classAttribute} viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" " +
            $"stroke-linecap=\"round\" stroke-linejoin=\"round\" aria-hidden=\"true\">{paths}</svg>");
    }
}
