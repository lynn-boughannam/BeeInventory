using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Beesline.BeeSample.Web.TagHelpers;

/// <summary>
/// A button in the page header. Hidden when the user fails <see cref="Policy"/>.
/// <code>&lt;page-action asp-action="Create" primary="true" policy="MasterData.EditSuppliers"&gt;New supplier&lt;/page-action&gt;</code>
/// </summary>
[HtmlTargetElement("page-action", ParentTag = "page-header")]
public sealed class PageActionTagHelper(IUrlHelperFactory urlHelperFactory, IAuthorizationService authorization) : TagHelper
{
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    [HtmlAttributeName("asp-action")]
    public string? Action { get; set; }

    [HtmlAttributeName("asp-controller")]
    public string? Controller { get; set; }

    [HtmlAttributeName("asp-area")]
    public string? Area { get; set; }

    [HtmlAttributeName("asp-all-route-data", DictionaryAttributePrefix = "asp-route-")]
    public IDictionary<string, string> RouteValues { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Explicit URL, instead of asp-action.</summary>
    public string? Href { get; set; }

    public bool Primary { get; set; }

    public string? Policy { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        if (Policy is not null
            && !(await authorization.AuthorizeAsync(ViewContext.HttpContext.User, Policy)).Succeeded)
        {
            output.SuppressOutput();
            return;
        }

        if (Primary && context.Items.TryGetValue(typeof(PageHeaderState), out var state))
        {
            ((PageHeaderState)state).AddPrimary();
        }

        output.TagName = "a";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", Primary ? "btn btn-primary" : "btn btn-outline-secondary");
        output.Attributes.SetAttribute("href", ResolveUrl());
    }

    private string ResolveUrl()
    {
        if (Href is not null)
        {
            return Href;
        }

        if (Action is null)
        {
            throw new InvalidOperationException("<page-action> needs asp-action or href.");
        }

        var values = new RouteValueDictionary();
        foreach (var (key, value) in RouteValues)
        {
            values[key] = value;
        }

        if (Area is not null)
        {
            values["area"] = Area;
        }

        return urlHelperFactory.GetUrlHelper(ViewContext).Action(Action, Controller, values) ?? "#";
    }
}
