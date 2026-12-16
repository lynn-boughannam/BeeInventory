using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Beesline.BeeSample.Web.TagHelpers;

/// <summary>The stock dot: shape as well as colour (LOOK_AND_FEEL §3).</summary>
public enum HealthDot
{
    Healthy,
    Zero,
    Discarded,
}

/// <summary>
/// One drawer of the rack. <see cref="Colour"/> is the shelf-plan colour (null outside the plan); <see cref="Url"/>
/// opens the drawer's list; <see cref="Count"/> is the caption under the dots, for example "3 samples".
/// </summary>
public sealed record RackDrawer(
    string Cell, char Letter, int Level, string? Colour, IReadOnlyList<HealthDot> Dots, string Count, bool HasZero, string? Url);

/// <summary>
/// Shelf colours are data (the shelf plan), so they are written as an inline style. Only #rgb, #rrggbb and
/// #rrggbbaa are let through, so a colour typed in System Settings can never carry anything else into the page.
/// </summary>
public static partial class ShelfColour
{
    public static string? Safe(string? colour) => colour is not null && Hex().IsMatch(colour) ? colour : null;

    [GeneratedRegex("^#(?:[0-9A-Fa-f]{3}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})$")]
    private static partial Regex Hex();
}

/// <summary>
/// The raw-material rack: letters across, levels down, each drawer tinted with its shelf-plan colour, with a
/// stock dot per sample. A drawer's tag turns red when a sample in it has zero stock.
/// <code>&lt;rack drawers="Model.Drawers" /&gt;</code>
/// </summary>
[HtmlTargetElement("rack", TagStructure = TagStructure.WithoutEndTag)]
public sealed class RackTagHelper : TagHelper
{
    public IReadOnlyList<RackDrawer> Drawers { get; set; } = [];

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "bee-rack");
        var html = output.Content.AppendHtml("<div class=\"bee-rack-grid\"><span></span>");
        var letters = Drawers.Select(d => d.Letter).Distinct().Order().ToList();
        foreach (var letter in letters)
        {
            html.AppendHtml("<span class=\"bee-rack-head\">").Append(letter.ToString()).AppendHtml("</span>");
        }

        foreach (var level in Drawers.Select(d => d.Level).Distinct().Order())
        {
            html.AppendHtml("<span class=\"bee-rack-level\">").Append(level.ToString(System.Globalization.CultureInfo.InvariantCulture)).AppendHtml("</span>");
            foreach (var letter in letters)
            {
                var drawer = Drawers.FirstOrDefault(d => d.Letter == letter && d.Level == level);
                if (drawer is not null)
                {
                    AppendDrawer(html, drawer);
                }
                else
                {
                    html.AppendHtml("<span></span>");
                }
            }
        }

        html.AppendHtml("</div>");
    }

    private static void AppendDrawer(TagHelperContent html, RackDrawer drawer)
    {
        var empty = drawer.Dots.Count == 0;
        var tag = empty || drawer.Url is null ? "div" : "a";
        var classes = "bee-drawer" + (empty ? " is-empty" : string.Empty) + (drawer.HasZero ? " has-zero" : string.Empty);
        html.AppendHtml($"<{tag} class=\"{classes}\"");
        if (tag == "a")
        {
            html.AppendHtml(" href=\"").Append(drawer.Url!).AppendHtml("\"");
        }

        html.AppendHtml(" aria-label=\"").Append($"Shelf {drawer.Cell}, {drawer.Count}").AppendHtml("\"><span class=\"tag\"");
        if (ShelfColour.Safe(drawer.Colour) is { } colour)
        {
            html.AppendHtml($" style=\"background:{colour}\"");
        }

        html.AppendHtml("></span><span class=\"body\"><span class=\"cell\">").Append(drawer.Cell).AppendHtml("</span>");
        if (!empty)
        {
            html.AppendHtml("<span class=\"dots\">");
            foreach (var dot in drawer.Dots)
            {
                html.AppendHtml(HealthDotTagHelper.Html(dot));
            }

            html.AppendHtml("</span>");
        }

        html.AppendHtml("<span class=\"count\">").Append(drawer.Count).AppendHtml($"</span></span></{tag}>");
    }
}

/// <summary>
/// A stock dot with a text alternative for screen readers.
/// <code>&lt;health-dot state="Zero" /&gt;</code>
/// </summary>
[HtmlTargetElement("health-dot", TagStructure = TagStructure.WithoutEndTag)]
public sealed class HealthDotTagHelper : TagHelper
{
    public HealthDot State { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        output.TagName = null;
        output.Content.SetHtmlContent(Html(State));
    }

    internal static string Html(HealthDot dot) => dot switch
    {
        HealthDot.Zero => "<span class=\"bee-dot bee-dot-zero\" title=\"Zero stock\"></span>",
        HealthDot.Discarded => "<span class=\"bee-dot bee-dot-discarded\" title=\"Discarded\"></span>",
        _ => "<span class=\"bee-dot bee-dot-healthy\" title=\"Has stock\"></span>",
    };
}

/// <summary>
/// A shelf address or zone name on a chip tinted with its shelf-plan colour (grey outside the plan).
/// <code>&lt;shelf-swatch colour="@zone.Colour" text="Organic (1–2)" /&gt;</code>
/// </summary>
[HtmlTargetElement("shelf-swatch", Attributes = "text", TagStructure = TagStructure.WithoutEndTag)]
public sealed class ShelfSwatchTagHelper : TagHelper
{
    public string? Colour { get; set; }

    public string Text { get; set; } = string.Empty;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "bee-swatch");
        output.Content.AppendHtml(ShelfColour.Safe(Colour) is { } colour
                ? $"<span class=\"dot\" style=\"background:{colour}\"></span>"
                : "<span class=\"dot\"></span>")
            .Append(Text);
    }
}
