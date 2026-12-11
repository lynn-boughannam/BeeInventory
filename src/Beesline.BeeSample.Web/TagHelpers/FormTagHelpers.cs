using Beesline.BeeSample.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Beesline.BeeSample.Web.TagHelpers;

/// <summary>
/// A titled card of form fields: two columns on desktop, one on mobile.
/// The first section on the page also shows the "fix N fields" summary after a failed save.
/// </summary>
[HtmlTargetElement("form-section")]
public sealed class FormSectionTagHelper : TagHelper
{
    private const string SummaryShownKey = "bee.form-summary-shown";

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public string Title { get; set; } = string.Empty;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        output.TagName = "section";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "card bee-page-narrow");
        output.PreContent.AppendHtml("<div class=\"card-body\"><h2 class=\"card-title\">").Append(Title).AppendHtml("</h2>");
        AppendErrorSummary(output.PreContent);
        output.PreContent.AppendHtml("<div class=\"row g-3\">");
        output.PostContent.AppendHtml("</div></div>");
    }

    private void AppendErrorSummary(TagHelperContent content)
    {
        var modelState = ViewContext.ModelState;
        if (modelState.IsValid || ViewContext.HttpContext.Items.ContainsKey(SummaryShownKey))
        {
            return;
        }

        ViewContext.HttpContext.Items[SummaryShownKey] = true;
        var fieldCount = modelState.Count(e => e.Key.Length > 0 && e.Value?.Errors.Count > 0);
        var formErrors = modelState.TryGetValue(string.Empty, out var entry) ? entry.Errors : [];

        content.AppendHtml("<div class=\"alert alert-danger py-2 bee-caption\" role=\"alert\">");
        foreach (var error in formErrors)
        {
            content.AppendHtml("<div>").Append(error.ErrorMessage).AppendHtml("</div>");
        }

        if (fieldCount > 0)
        {
            content.Append(fieldCount == 1
                ? "Fix the 1 field marked below, then save again."
                : $"Fix the {fieldCount} fields marked below, then save again.");
        }

        content.AppendHtml("</div>");
    }
}

/// <summary>
/// Save and Cancel. Save is disabled and reads "Saving…" while the form posts; leaving a changed form warns.
/// Extra buttons can go inside.
/// </summary>
[HtmlTargetElement("form-actions")]
public sealed class FormActionsTagHelper : TagHelper
{
    public string SaveText { get; set; } = "Save";

    public string PendingText { get; set; } = "Saving…";

    public string? CancelUrl { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        var extra = await output.GetChildContentAsync();
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "d-flex flex-wrap gap-2 bee-page-narrow");

        output.Content.AppendHtml("<button type=\"submit\" class=\"btn btn-primary\" data-bee-save data-pending-label=\"")
            .Append(PendingText).AppendHtml("\">").Append(SaveText).AppendHtml("</button>");
        if (CancelUrl is not null)
        {
            output.Content.AppendHtml("<a class=\"btn btn-outline-secondary\" href=\"").Append(CancelUrl).AppendHtml("\">Cancel</a>");
        }

        output.Content.AppendHtml(extra);
    }
}

/// <summary>
/// Search box plus filter fields above a grid. A GET form: values live in the URL, and htmx reloads only the grid
/// as the user types or changes a filter. Sort and page size are kept; the page goes back to 1.
/// </summary>
[HtmlTargetElement("filter-bar")]
public sealed class FilterBarTagHelper : TagHelper
{
    private static readonly string[] _keptKeys = [ListQueryKeys.Sort, ListQueryKeys.Desc, ListQueryKeys.PageSize];

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    /// <summary>CSS selector of the grid to reload.</summary>
    public string Target { get; set; } = "#grid";

    public string SearchPlaceholder { get; set; } = "Search";

    public string SearchLabel { get; set; } = "Search";

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        context.Items[typeof(FilterBarTagHelper)] = this;
        var filters = await output.GetChildContentAsync();
        var request = ViewContext.HttpContext.Request;
        var action = $"{request.PathBase}{request.Path}";

        output.TagName = "form";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("method", "get");
        output.Attributes.SetAttribute("action", action);
        output.Attributes.SetAttribute("role", "search");
        output.Attributes.SetAttribute("class", "bee-filter-bar");
        output.Attributes.SetAttribute("hx-get", action);
        output.Attributes.SetAttribute("hx-target", Target);
        output.Attributes.SetAttribute("hx-select", Target);
        output.Attributes.SetAttribute("hx-swap", "outerHTML");
        output.Attributes.SetAttribute("hx-push-url", "true");
        output.Attributes.SetAttribute("hx-trigger", "submit, input delay:400ms, change");

        var content = output.Content;
        content.AppendHtml("<div class=\"bee-filter-search\"><label class=\"visually-hidden\" for=\"bee-search\">")
            .Append(SearchLabel)
            .AppendHtml("</label><input class=\"form-control\" type=\"search\" id=\"bee-search\" name=\"")
            .Append(ListQueryKeys.Search)
            .AppendHtml("\" value=\"").Append(request.Query[ListQueryKeys.Search].ToString())
            .AppendHtml("\" placeholder=\"").Append(SearchPlaceholder)
            .AppendHtml("\" autocomplete=\"off\"></div>");
        content.AppendHtml(filters);

        foreach (var key in _keptKeys)
        {
            var value = request.Query[key].ToString();
            if (value.Length > 0)
            {
                content.AppendHtml("<input type=\"hidden\" name=\"").Append(key)
                    .AppendHtml("\" value=\"").Append(value).AppendHtml("\">");
            }
        }

        content.AppendHtml("<button type=\"submit\" class=\"btn btn-outline-secondary\">Search</button>");
    }
}
