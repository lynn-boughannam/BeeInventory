using System.Globalization;
using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.Web.Infrastructure;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Beesline.BeeSample.Web.TagHelpers;

/// <summary>
/// List table with sorting, paging and an empty state (LOOK_AND_FEEL §3–§4). Sort and page live in the query
/// string; header and pager links reload only the grid through htmx. Rows are written by the view:
/// <code>
/// &lt;bee-grid result="Model.Items" query="Model.Query" default-sort="code" noun="suppliers"&gt;
///   &lt;bee-column title="Code" sort="code" /&gt;
///   &lt;bee-column title="Balance" sort="balance" numeric="true" /&gt;
///   &lt;bee-rows&gt;@foreach (var row in Model.Items.Items) { &lt;tr&gt;…&lt;/tr&gt; }&lt;/bee-rows&gt;
/// &lt;/bee-grid&gt;
/// </code>
/// </summary>
[HtmlTargetElement("bee-grid")]
[RestrictChildren("bee-column", "bee-rows")]
public sealed class BeeGridTagHelper : TagHelper
{
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public IPagedResult Result { get; set; } = null!;

    public ListQuery? Query { get; set; }

    /// <summary>Sort key the screen uses when the URL has none, so its column shows as sorted.</summary>
    public string? DefaultSort { get; set; }

    public string Id { get; set; } = "grid";

    /// <summary>What the rows are, plural ("samples"), for "Showing 1–25 of 128 samples".</summary>
    public string Noun { get; set; } = "records";

    public string EmptyText { get; set; } = "Nothing matches. Clear the search or filters to see everything.";

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);
        if (Result is null)
        {
            throw new InvalidOperationException("<bee-grid> needs a result.");
        }

        var grid = new GridContext();
        context.Items[typeof(GridContext)] = grid;
        await output.GetChildContentAsync();

        var target = "#" + Id;
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("id", Id);
        output.Attributes.SetAttribute("hx-target", target);
        output.Attributes.SetAttribute("hx-select", target);
        output.Attributes.SetAttribute("hx-swap", "outerHTML");

        var html = output.Content;
        html.AppendHtml("<div class=\"bee-table\"><table class=\"table\"><thead hx-boost=\"true\"><tr>");
        foreach (var column in grid.Columns)
        {
            AppendHeader(html, column);
        }

        html.AppendHtml("</tr></thead><tbody>");
        if (Result.PageItemCount == 0 || grid.Rows is null)
        {
            html.AppendHtml("<tr class=\"bee-empty\"><td colspan=\"")
                .Append(Math.Max(1, grid.Columns.Count).ToString(CultureInfo.InvariantCulture))
                .AppendHtml("\">").Append(EmptyText).AppendHtml("</td></tr>");
        }
        else
        {
            html.AppendHtml(grid.Rows);
        }

        html.AppendHtml("</tbody></table></div>");
        AppendFooter(html);
    }

    private void AppendHeader(TagHelperContent html, GridColumn column)
    {
        var activeKey = Query?.Sort ?? DefaultSort;
        var descending = Query?.Sort is not null && Query.Desc;
        var isActive = column.SortKey is not null
            && string.Equals(column.SortKey, activeKey, StringComparison.OrdinalIgnoreCase);

        html.AppendHtml(column.Numeric ? "<th scope=\"col\" class=\"bee-num\"" : "<th scope=\"col\"");
        if (isActive)
        {
            html.AppendHtml(descending ? " aria-sort=\"descending\"" : " aria-sort=\"ascending\"");
        }

        html.AppendHtml(">");
        if (column.SortKey is null)
        {
            html.Append(column.Title);
        }
        else
        {
            var url = ViewContext.HttpContext.Request.WithQuery(new Dictionary<string, string?>
            {
                [ListQueryKeys.Sort] = column.SortKey,
                [ListQueryKeys.Desc] = isActive && !descending ? "true" : null,
                [ListQueryKeys.Page] = null,
            });
            html.AppendHtml(isActive ? "<a class=\"bee-sort is-active\" href=\"" : "<a class=\"bee-sort\" href=\"")
                .Append(url).AppendHtml("\">").Append(column.Title)
                .AppendHtml(isActive && descending
                    ? " <span class=\"arrow\" aria-hidden=\"true\">▼</span></a>"
                    : " <span class=\"arrow\" aria-hidden=\"true\">▲</span></a>");
        }

        html.AppendHtml("</th>");
    }

    private void AppendFooter(TagHelperContent html)
    {
        html.AppendHtml("<div class=\"bee-grid-footer\"><span class=\"bee-caption\">");
        html.Append(Result.TotalCount == 0
            ? $"0 {Noun}"
            : $"Showing {BeeFormat.Count(Result.FirstItem)}–{BeeFormat.Count(Result.LastItem)} of {BeeFormat.Count(Result.TotalCount)} {Noun}");
        html.AppendHtml("</span>");

        if (Result.PageCount > 1)
        {
            html.AppendHtml("<nav aria-label=\"Pages\" hx-boost=\"true\"><ul class=\"pagination pagination-sm\">");
            AppendPageLink(html, "Previous", Result.HasPrevious ? Result.Page - 1 : null);
            foreach (var page in Pager.Window(Result.Page, Result.PageCount))
            {
                if (page is null)
                {
                    html.AppendHtml("<li class=\"page-item disabled\"><span class=\"page-link\">…</span></li>");
                }
                else if (page == Result.Page)
                {
                    html.AppendHtml("<li class=\"page-item active\" aria-current=\"page\"><span class=\"page-link\">")
                        .Append(BeeFormat.Count(page.Value)).AppendHtml("</span></li>");
                }
                else
                {
                    AppendPageLink(html, BeeFormat.Count(page.Value), page);
                }
            }

            AppendPageLink(html, "Next", Result.HasNext ? Result.Page + 1 : null);
            html.AppendHtml("</ul></nav>");
        }

        html.AppendHtml("</div>");
    }

    private void AppendPageLink(TagHelperContent html, string text, int? page)
    {
        if (page is null)
        {
            html.AppendHtml("<li class=\"page-item disabled\"><span class=\"page-link\">").Append(text).AppendHtml("</span></li>");
            return;
        }

        var url = ViewContext.HttpContext.Request.WithQuery(new Dictionary<string, string?>
        {
            [ListQueryKeys.Page] = page == 1 ? null : page.Value.ToString(CultureInfo.InvariantCulture),
        });
        html.AppendHtml("<li class=\"page-item\"><a class=\"page-link\" href=\"").Append(url).AppendHtml("\">")
            .Append(text).AppendHtml("</a></li>");
    }
}

/// <summary>A grid column header. <c>sort</c> makes it sortable; <c>numeric</c> right-aligns it.</summary>
[HtmlTargetElement("bee-column", ParentTag = "bee-grid", TagStructure = TagStructure.WithoutEndTag)]
public sealed class BeeColumnTagHelper : TagHelper
{
    public string Title { get; set; } = string.Empty;

    public string? Sort { get; set; }

    public bool Numeric { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        if (context.Items.TryGetValue(typeof(GridContext), out var grid))
        {
            ((GridContext)grid).Columns.Add(new GridColumn(Title, Sort, Numeric));
        }

        output.SuppressOutput();
    }
}

/// <summary>The grid's &lt;tr&gt; rows, written by the view.</summary>
[HtmlTargetElement("bee-rows", ParentTag = "bee-grid")]
public sealed class BeeRowsTagHelper : TagHelper
{
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        var rows = await output.GetChildContentAsync();
        if (context.Items.TryGetValue(typeof(GridContext), out var grid))
        {
            ((GridContext)grid).Rows = new HtmlString(rows.GetContent());
        }

        output.SuppressOutput();
    }
}

internal sealed class GridContext
{
    public List<GridColumn> Columns { get; } = [];

    public IHtmlContent? Rows { get; set; }
}

internal sealed record GridColumn(string Title, string? SortKey, bool Numeric);
