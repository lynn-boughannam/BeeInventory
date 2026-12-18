using System.Globalization;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Beesline.BeeSample.Web.TagHelpers;

/// <summary>How a KPI value is coloured. Always paired with its label, never colour alone.</summary>
public enum KpiTone
{
    Neutral,
    Warning,
    Danger,
}

/// <summary>
/// One bar of a chart. <see cref="Share"/> is the entry's size (any scale); bars are drawn relative to the
/// largest one. <see cref="Value"/> is the text at the end, for example "4 (28.6%)". <see cref="Colour"/> is an
/// optional shelf-plan colour.
/// </summary>
public sealed record BarItem(string Label, string Value, double Share, string? Colour = null);

/// <summary>
/// A KPI tile (LOOK_AND_FEEL §3): label, big value and an optional caption. With <c>href</c> the whole tile is a
/// link, for example to the list filtered to what it counts.
/// <code>&lt;kpi-tile label="Expired" value="14" caption="10.9% of samples in scope" tone="Danger" /&gt;</code>
/// </summary>
[HtmlTargetElement("kpi-tile", Attributes = "label,value", TagStructure = TagStructure.WithoutEndTag)]
public sealed class KpiTileTagHelper : TagHelper
{
    public string Label { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public string? Caption { get; set; }

    public KpiTone Tone { get; set; }

    /// <summary>Where the tile leads. Build it with Url.Action, never by hand.</summary>
    public string? Href { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        output.TagName = "div";
        if (!string.IsNullOrEmpty(Href))
        {
            output.TagName = "a";
            output.Attributes.SetAttribute("href", Href);
        }

        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "bee-kpi");
        var tone = Tone switch { KpiTone.Danger => " is-danger", KpiTone.Warning => " is-warning", _ => string.Empty };
        var html = output.Content.AppendHtml("<div class=\"label\">").Append(Label)
            .AppendHtml($"</div><div class=\"value{tone}\">").Append(Value).AppendHtml("</div>");
        if (!string.IsNullOrEmpty(Caption))
        {
            html.AppendHtml("<div class=\"small text-muted mt-1\">").Append(Caption).AppendHtml("</div>");
        }
    }
}

/// <summary>
/// A horizontal bar chart in CSS (no chart library, LOOK_AND_FEEL §3). Shows <c>empty-text</c> when there is nothing.
/// <code>&lt;bar-chart items="Model.ExpiredByCategory" empty-text="Nothing has expired." /&gt;</code>
/// </summary>
[HtmlTargetElement("bar-chart", Attributes = "items", TagStructure = TagStructure.WithoutEndTag)]
public sealed class BarChartTagHelper : TagHelper
{
    public IReadOnlyList<BarItem> Items { get; set; } = [];

    public string EmptyText { get; set; } = "Nothing to show.";

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        if (Items.Count == 0)
        {
            output.TagName = "p";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Attributes.SetAttribute("class", "text-muted mb-0");
            output.Content.SetContent(EmptyText);
            return;
        }

        output.TagName = "ul";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "bee-bars");
        var largest = Items.Max(i => i.Share);
        foreach (var item in Items)
        {
            var width = largest <= 0 ? 0 : Math.Round(Math.Clamp(item.Share / largest, 0, 1) * 100, 1);
            var style = string.Create(CultureInfo.InvariantCulture, $"width:{width}%");
            if (ShelfColour.Safe(item.Colour) is { } colour)
            {
                style += $";background:{colour}";
            }

            output.Content.AppendHtml("<li><span class=\"lbl\" title=\"").Append(item.Label).AppendHtml("\">").Append(item.Label)
                .AppendHtml($"</span><span class=\"track\"><span class=\"fill\" style=\"{style}\"></span></span><span class=\"val\">")
                .Append(item.Value).AppendHtml("</span></li>");
        }
    }
}
