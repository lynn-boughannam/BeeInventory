using Beesline.BeeSample.Web.Infrastructure.Navigation;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Beesline.BeeSample.Web.TagHelpers;

/// <summary>
/// Breadcrumb, title, subtitle and action buttons (LOOK_AND_FEEL §1).
/// <code>&lt;page-header title="Suppliers"&gt;&lt;page-action asp-action="Create" primary="true"&gt;New supplier&lt;/page-action&gt;&lt;/page-header&gt;</code>
/// The breadcrumb comes from the menu entry of the current page, never written by hand.
/// </summary>
[HtmlTargetElement("page-header")]
public sealed class PageHeaderTagHelper(
    NavigationService navigation,
    IUrlHelperFactory urlHelperFactory,
    IWebHostEnvironment environment) : TagHelper
{
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public string Title { get; set; } = string.Empty;

    public string? Subtitle { get; set; }

    /// <summary>Record code shown as the last breadcrumb on detail and edit pages.</summary>
    public string? Record { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        context.Items[typeof(PageHeaderState)] = new PageHeaderState(environment.IsDevelopment());
        var actions = await output.GetChildContentAsync();
        ViewContext.ViewData["Title"] ??= Title;

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "bee-page-header");

        var html = new HtmlContentBuilder();
        AppendBreadcrumb(html);
        html.AppendHtml("<div class=\"bee-page-head\"><div><h1>").Append(Title).AppendHtml("</h1>");
        if (!string.IsNullOrWhiteSpace(Subtitle))
        {
            html.AppendHtml("<p class=\"bee-page-sub mb-0\">").Append(Subtitle).AppendHtml("</p>");
        }

        html.AppendHtml("</div>");
        if (!actions.IsEmptyOrWhiteSpace)
        {
            html.AppendHtml("<div class=\"bee-page-actions\">").AppendHtml(actions).AppendHtml("</div>");
        }

        html.AppendHtml("</div>");
        output.Content.SetHtmlContent(html);
    }

    private void AppendBreadcrumb(HtmlContentBuilder html)
    {
        var current = navigation.FindCurrent(ViewContext.RouteData);
        if (current is null)
        {
            return;
        }

        // Last crumb: the record code, or the page title when it differs from the menu entry (e.g. "New supplier").
        var last = Record ?? (string.Equals(Title, current.Title, StringComparison.Ordinal) ? null : Title);
        var currentUrl = urlHelperFactory.GetUrlHelper(ViewContext)
            .Action(current.Action, current.Controller, new { area = current.Area ?? string.Empty });

        var crumbs = new List<(string Text, string? Url)>();
        if (current.Group is not null)
        {
            crumbs.Add((current.Group, null));
        }

        crumbs.Add((current.Title, last is null ? null : currentUrl));
        if (last is not null)
        {
            crumbs.Add((last, null));
        }

        if (crumbs.Count < 2)
        {
            return;
        }

        html.AppendHtml("<nav aria-label=\"breadcrumb\"><ol class=\"breadcrumb\">");
        for (var i = 0; i < crumbs.Count; i++)
        {
            var (text, url) = crumbs[i];
            if (i == crumbs.Count - 1)
            {
                html.AppendHtml("<li class=\"breadcrumb-item active\" aria-current=\"page\">").Append(text).AppendHtml("</li>");
            }
            else if (url is not null)
            {
                html.AppendHtml("<li class=\"breadcrumb-item\"><a href=\"").Append(url).AppendHtml("\">")
                    .Append(text).AppendHtml("</a></li>");
            }
            else
            {
                html.AppendHtml("<li class=\"breadcrumb-item\">").Append(text).AppendHtml("</li>");
            }
        }

        html.AppendHtml("</ol></nav>");
    }
}

/// <summary>Shared between &lt;page-header&gt; and its &lt;page-action&gt; children.</summary>
internal sealed class PageHeaderState(bool strict)
{
    public int PrimaryCount { get; private set; }

    /// <summary>One primary (lime) button per page (LOOK_AND_FEEL §1). In Development a second one is an error.</summary>
    public void AddPrimary()
    {
        PrimaryCount++;
        if (strict && PrimaryCount > 1)
        {
            throw new InvalidOperationException(
                "A page has at most one primary (lime) action (LOOK_AND_FEEL §1). Make the other actions secondary.");
        }
    }
}
