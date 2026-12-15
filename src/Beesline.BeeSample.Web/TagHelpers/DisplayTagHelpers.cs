using Beesline.BeeSample.SharedKernel.Auditing;
using Beesline.BeeSample.Web.Infrastructure;
using Beesline.BeeSample.Web.Infrastructure.Navigation;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Beesline.BeeSample.Web.TagHelpers;

public enum BadgeTone
{
    Neutral,
    Success,
    Info,
    Warning,
    Danger,
    Lilac,
}

/// <summary>
/// Status pill. Always carries text, never colour alone (LOOK_AND_FEEL §5).
/// <code>&lt;status-badge status="Zero stock" tone="BadgeTone.Danger" /&gt;</code>
/// </summary>
[HtmlTargetElement("status-badge", TagStructure = TagStructure.WithoutEndTag)]
public sealed class StatusBadgeTagHelper : TagHelper
{
    public string Status { get; set; } = string.Empty;

    public BadgeTone Tone { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        var colour = Tone switch
        {
            BadgeTone.Success => "success",
            BadgeTone.Info => "info",
            BadgeTone.Warning => "warning",
            BadgeTone.Danger => "danger",
            BadgeTone.Lilac => "lilac",
            _ => "light",
        };
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "badge text-bg-" + colour);
        output.Content.SetContent(Status);
    }
}

/// <summary>
/// A record code that opens the record's Details page (FEATURE_STANDARD §6: every code is a link).
/// The URL comes from the owning module's registration, so no screen builds another module's URL.
/// <code>&lt;record-link type="Supplier" id="@row.Id" text="@row.Code" /&gt;</code>
/// </summary>
[HtmlTargetElement("record-link", Attributes = "type,id,text", TagStructure = TagStructure.WithoutEndTag)]
public sealed class RecordLinkTagHelper(
    NavigationService navigation,
    IUrlHelperFactory urlHelperFactory,
    IWebHostEnvironment environment,
    ILogger<RecordLinkTagHelper> logger) : TagHelper
{
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public string Type { get; set; } = string.Empty;

    [HtmlAttributeName("id")]
    public object? RecordId { get; set; }

    public string Text { get; set; } = string.Empty;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        var route = navigation.FindRecordLink(Type);
        if (route is null)
        {
            if (environment.IsDevelopment())
            {
                throw new InvalidOperationException(
                    $"No Details page is registered for record type '{Type}'. Register it in the owning module's menu.");
            }

            logger.LogWarning("No Details page is registered for record type {RecordType}", Type);
            output.TagName = "span";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Content.SetContent(Text);
            return;
        }

        var url = urlHelperFactory.GetUrlHelper(ViewContext).Action(
            route.Action,
            route.Controller,
            new RouteValueDictionary { ["area"] = route.Area ?? string.Empty, ["id"] = RecordId });

        output.TagName = "a";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("href", url ?? "#");
        output.Attributes.SetAttribute("class", "bee-record-link");
        output.Attributes.SetAttribute("hx-boost", "false");
        output.Content.SetHtmlContent(new HtmlContentBuilder().AppendHtml("<strong>").Append(Text).AppendHtml("</strong>"));
    }
}

/// <summary>
/// Tabs on a Details page. The open tab is in the query string (?tab=stock) so it can be shared.
/// <code>&lt;detail-tabs&gt;&lt;detail-tab title="General"&gt;…&lt;/detail-tab&gt;&lt;/detail-tabs&gt;</code>
/// </summary>
[HtmlTargetElement("detail-tabs")]
[RestrictChildren("detail-tab")]
public sealed class DetailTabsTagHelper : TagHelper
{
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    /// <summary>Element id to scroll back to after switching tab.</summary>
    public string? Anchor { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        var tabs = new List<DetailTab>();
        context.Items[typeof(DetailTab)] = tabs;
        await output.GetChildContentAsync();
        if (tabs.Count == 0)
        {
            output.SuppressOutput();
            return;
        }

        var request = ViewContext.HttpContext.Request;
        var requested = request.Query[ListQueryKeys.Tab].ToString();
        var active = Math.Max(0, tabs.FindIndex(t => string.Equals(t.Key, requested, StringComparison.OrdinalIgnoreCase)));

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "bee-detail-tabs");

        var html = output.Content;
        html.AppendHtml("<ul class=\"nav nav-underline mb-3\">");
        for (var i = 0; i < tabs.Count; i++)
        {
            var url = request.WithQuery(new Dictionary<string, string?> { [ListQueryKeys.Tab] = i == 0 ? null : tabs[i].Key });
            if (Anchor is not null)
            {
                url += "#" + Anchor;
            }

            html.AppendHtml(i == active
                    ? "<li class=\"nav-item\"><a class=\"nav-link active\" aria-current=\"page\" href=\""
                    : "<li class=\"nav-item\"><a class=\"nav-link\" href=\"")
                .Append(url).AppendHtml("\">").Append(tabs[i].Title).AppendHtml("</a></li>");
        }

        html.AppendHtml("</ul><div class=\"bee-tab-panel\">").AppendHtml(tabs[active].Content).AppendHtml("</div>");
    }
}

[HtmlTargetElement("detail-tab", ParentTag = "detail-tabs")]
public sealed class DetailTabTagHelper : TagHelper
{
    public string Title { get; set; } = string.Empty;

    /// <summary>Value in ?tab=. Default: the title in lower case without spaces.</summary>
    public string? Key { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        var content = await output.GetChildContentAsync();
        if (context.Items.TryGetValue(typeof(DetailTab), out var tabs))
        {
            var key = Key ?? string.Concat(Title.ToLowerInvariant().Where(char.IsLetterOrDigit));
            ((List<DetailTab>)tabs).Add(new DetailTab(key, Title, new HtmlString(content.GetContent())));
        }

        output.SuppressOutput();
    }
}

internal sealed record DetailTab(string Key, string Title, IHtmlContent Content);

/// <summary>"Created by … on … · Last modified by … on …" under a Details page.</summary>
[HtmlTargetElement("audit-footer", TagStructure = TagStructure.WithoutEndTag)]
public sealed class AuditFooterTagHelper : TagHelper
{
    public AuditInfo? Model { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        if (Model is null)
        {
            output.SuppressOutput();
            return;
        }

        var text = $"Created by {Model.CreatedBy} on {BeeFormat.DateFromUtc(Model.CreatedAtUtc)}";
        if (Model.ModifiedAtUtc is not null)
        {
            text += $" · Last modified by {Model.ModifiedBy ?? "an unknown user"} on {BeeFormat.DateFromUtc(Model.ModifiedAtUtc)}";
        }

        output.TagName = "p";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "bee-audit mt-4 mb-0");
        output.Content.SetContent(text);
    }
}

/// <summary>
/// A button that asks for confirmation in the shared dialog, then posts (with the antiforgery token) to
/// <see cref="Url"/>. Use it for every destructive or irreversible action (FEATURE_STANDARD §5).
/// With <see cref="ReasonLabel"/> the dialog also asks for a required reason, posted as "reason".
/// </summary>
[HtmlTargetElement("confirm-button", Attributes = "url")]
public sealed class ConfirmButtonTagHelper : TagHelper
{
    public string? Url { get; set; }

    public string ConfirmTitle { get; set; } = "Are you sure?";

    public string? ConfirmMessage { get; set; }

    /// <summary>Text of the dialog's confirm button, saying what will happen ("Delete permanently").</summary>
    public string ConfirmText { get; set; } = "Confirm";

    public string? ReasonLabel { get; set; }

    public string? ReasonHelp { get; set; }

    /// <summary>Red buttons for destructive actions (default).</summary>
    public bool Danger { get; set; } = true;

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (string.IsNullOrEmpty(Url))
        {
            throw new InvalidOperationException("<confirm-button> needs the URL to post to.");
        }

        var label = await output.GetChildContentAsync();
        output.TagName = "button";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("type", "button");
        output.Attributes.SetAttribute("class", Danger ? "btn btn-outline-danger" : "btn btn-outline-secondary");
        output.Attributes.SetAttribute("data-bs-toggle", "modal");
        output.Attributes.SetAttribute("data-bs-target", "#bee-confirm");
        output.Attributes.SetAttribute("data-confirm-url", Url);
        output.Attributes.SetAttribute("data-confirm-title", ConfirmTitle);
        output.Attributes.SetAttribute("data-confirm-text", ConfirmText);
        output.Attributes.SetAttribute("data-confirm-danger", Danger ? "true" : "false");
        SetIfPresent(output, "data-confirm-message", ConfirmMessage);
        SetIfPresent(output, "data-confirm-reason", ReasonLabel);
        SetIfPresent(output, "data-confirm-reason-help", ReasonHelp);

        if (label.IsEmptyOrWhiteSpace)
        {
            output.Content.SetContent(ConfirmText);
        }
    }

    private static void SetIfPresent(TagHelperOutput output, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            output.Attributes.SetAttribute(name, value);
        }
    }
}

/// <summary>
/// A 1–5 rating as coloured pips plus the number (LOOK_AND_FEEL §3). Empty shows "Not rated".
/// <code>&lt;rating-pips value="@Model.YukaRating" /&gt;</code>
/// </summary>
[HtmlTargetElement("rating-pips", TagStructure = TagStructure.WithoutEndTag)]
public sealed class RatingPipsTagHelper : TagHelper
{
    public const int Max = 5;

    public int? Value { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        if (Value is not (>= 1 and <= Max) || Value is not { } value)
        {
            output.Attributes.SetAttribute("class", "bee-not-recorded");
            output.Content.SetContent("Not rated");
            return;
        }

        var text = $"{value}/{Max}";
        output.Attributes.SetAttribute("class", "bee-pips");
        output.Attributes.SetAttribute("title", text);
        var html = output.Content.AppendHtml("<span class=\"pips\" aria-hidden=\"true\">");
        for (var pip = 1; pip <= Max; pip++)
        {
            html.AppendHtml(pip <= value ? $"<span class=\"pip r{value}\"></span>" : "<span class=\"pip\"></span>");
        }

        html.AppendHtml("</span><span class=\"value\">").Append(text).AppendHtml("</span>");
    }
}

/// <summary>
/// One labelled value in a details list (&lt;dl class="bee-dl"&gt;). Shows "Not recorded" when the value
/// is empty, so missing data never looks like a blank. Child content, when given, replaces the value.
/// <code>&lt;detail-item label="EU Annex" value="@Model.EuAnnex" /&gt;</code>
/// </summary>
[HtmlTargetElement("detail-item")]
public sealed class DetailItemTagHelper : TagHelper
{
    public string Label { get; set; } = string.Empty;

    public string? Value { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        var child = await output.GetChildContentAsync();
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        var html = output.Content.AppendHtml("<dt>").Append(Label).AppendHtml("</dt>");
        if (!child.IsEmptyOrWhiteSpace)
        {
            html.AppendHtml("<dd>").AppendHtml(child).AppendHtml("</dd>");
        }
        else if (string.IsNullOrWhiteSpace(Value))
        {
            html.AppendHtml("<dd class=\"bee-not-recorded\">Not recorded</dd>");
        }
        else
        {
            html.AppendHtml("<dd>").Append(Value).AppendHtml("</dd>");
        }
    }
}
