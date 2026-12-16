using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Beesline.BeeSample.Web.TagHelpers;

/// <summary>
/// One form field: label (with required marker), the right input for the property type, help text from
/// [Display(Description)] and the validation message (FEATURE_STANDARD §5).
/// <code>&lt;bee-field asp-for="Code" /&gt;  &lt;bee-field asp-for="CategoryId" asp-items="Model.Categories" /&gt;</code>
/// </summary>
[HtmlTargetElement("bee-field", Attributes = "asp-for", TagStructure = TagStructure.WithoutEndTag)]
public sealed class BeeFieldTagHelper(IHtmlGenerator generator) : TagHelper
{
    private enum FieldKind
    {
        Text,
        TextArea,
        Select,
        CheckBox,
    }

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    [HtmlAttributeName("asp-for")]
    public ModelExpression For { get; set; } = null!;

    /// <summary>Options for a select. Enums get their options automatically; a list property gets a multi-select.</summary>
    [HtmlAttributeName("asp-items")]
    public IEnumerable<SelectListItem>? Items { get; set; }

    /// <summary>Overrides the input type: "textarea", "email", "password", "tel"…</summary>
    public string? Type { get; set; }

    public string? Placeholder { get; set; }

    /// <summary>First, empty option of a select.</summary>
    public string? OptionLabel { get; set; }

    /// <summary>Wrapper column class. Default: half width on desktop, full width for text areas.</summary>
    public string? Col { get; set; }

    public int Rows { get; set; } = 3;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        var explorer = For.ModelExplorer;
        var metadata = For.Metadata;
        var expression = For.Name;
        var fullName = ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(expression);
        var id = TagBuilder.CreateSanitizedId(fullName, generator.IdAttributeDotReplacement);
        var helpId = id + "-help";
        var help = metadata.Description;

        var type = Nullable.GetUnderlyingType(metadata.ModelType) ?? metadata.ModelType;
        var items = Items ?? (type.IsEnum ? EnumItems(metadata) : null);
        var kind = ResolveKind(metadata, type, items);

        var attributes = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
        {
            ["class"] = kind switch
            {
                FieldKind.Select => "form-select",
                FieldKind.CheckBox => "form-check-input",
                _ => "form-control",
            },
        };
        if (help is not null)
        {
            attributes["aria-describedby"] = helpId;
        }

        if (Placeholder is not null)
        {
            attributes["placeholder"] = Placeholder;
        }

        // A list property (for example IngredientIds) picks several options from a searchable checklist.
        var multiple = kind == FieldKind.Select && metadata.IsEnumerableType && type != typeof(string);

        IHtmlContent input = kind switch
        {
            FieldKind.Select when multiple => Checklist(explorer, fullName, id, help is null ? null : helpId, items!),
            FieldKind.Select => generator.GenerateSelect(
                ViewContext, explorer, OptionLabel ?? "Choose…", expression, items, allowMultiple: false, attributes),
            FieldKind.TextArea => generator.GenerateTextArea(ViewContext, explorer, expression, Rows, 0, attributes),
            FieldKind.CheckBox => generator.GenerateCheckBox(ViewContext, explorer, expression, isChecked: null, attributes),
            _ => GenerateTextBox(explorer, metadata, expression, type, attributes),
        };

        var labelClass = kind == FieldKind.CheckBox ? "form-check-label" : "form-label";
        if (metadata.IsRequired && kind != FieldKind.CheckBox)
        {
            labelClass += " bee-required";
        }

        var label = generator.GenerateLabel(
            ViewContext, explorer, expression, labelText: null, htmlAttributes: new Dictionary<string, object> { ["class"] = labelClass });
        var validation = generator.GenerateValidationMessage(
            ViewContext, explorer, expression, message: null, tag: "div", htmlAttributes: null);

        var inFilterBar = context.Items.ContainsKey(typeof(FilterBarTagHelper));
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute(
            "class",
            Col ?? (inFilterBar ? "bee-filter-field" : kind == FieldKind.TextArea ? "col-12" : "col-md-6"));

        var content = output.Content;
        if (kind == FieldKind.CheckBox)
        {
            content.AppendHtml("<div class=\"form-check\">")
                .AppendHtml(input)
                .AppendHtml(generator.GenerateHiddenForCheckbox(ViewContext, explorer, expression))
                .AppendHtml(label)
                .AppendHtml("</div>");
        }
        else
        {
            content.AppendHtml(label).AppendHtml(input);
        }

        if (help is not null)
        {
            content.AppendHtml($"<div class=\"form-text\" id=\"{helpId}\">").Append(help).AppendHtml("</div>");
        }

        if (validation is not null)
        {
            content.AppendHtml(validation);
        }
    }

    /// <summary>
    /// A search box over a scrollable list of checkboxes with a "n selected" count (design: INCI ingredients).
    /// The checkboxes post the same field name, so a List&lt;int&gt; binds as it did from a multi-select.
    /// </summary>
    private HtmlContentBuilder Checklist(ModelExplorer explorer, string fullName, string id, string? helpId, IEnumerable<SelectListItem> items)
    {
        var selected = SelectedValues(explorer, fullName);
        var listId = id + "-list";
        var html = new HtmlContentBuilder();

        var search = new TagBuilder("input") { TagRenderMode = TagRenderMode.SelfClosing };
        search.Attributes["type"] = "search";
        search.Attributes["id"] = id;
        search.Attributes["class"] = "form-control";
        search.Attributes["placeholder"] = Placeholder ?? "Search";
        search.Attributes["autocomplete"] = "off";
        search.Attributes["data-bee-filter"] = listId;
        if (helpId is not null)
        {
            search.Attributes["aria-describedby"] = helpId;
        }

        html.AppendHtml(search);

        var count = new TagBuilder("div");
        count.AddCssClass("form-text");
        count.Attributes["data-bee-count"] = listId;
        count.Attributes["aria-live"] = "polite";
        count.InnerHtml.Append(string.Create(CultureInfo.InvariantCulture, $"{selected.Count} selected"));
        html.AppendHtml(count);

        var list = new TagBuilder("ul");
        list.AddCssClass("bee-checklist");
        list.Attributes["id"] = listId;
        var index = 0;
        foreach (var item in items)
        {
            var box = new TagBuilder("input") { TagRenderMode = TagRenderMode.SelfClosing };
            box.Attributes["type"] = "checkbox";
            box.Attributes["class"] = "form-check-input";
            box.Attributes["id"] = string.Create(CultureInfo.InvariantCulture, $"{id}-{index++}");
            box.Attributes["name"] = fullName;
            box.Attributes["value"] = item.Value;
            if (selected.Contains(item.Value) || item.Selected)
            {
                box.Attributes["checked"] = "checked";
            }

            var text = new TagBuilder("span");
            text.InnerHtml.Append(item.Text);
            var label = new TagBuilder("label");
            label.InnerHtml.AppendHtml(box).AppendHtml(text);
            var row = new TagBuilder("li");
            row.InnerHtml.AppendHtml(label);
            list.InnerHtml.AppendHtml(row);
        }

        html.AppendHtml(list);
        return html;
    }

    /// <summary>The values to tick: what was posted when the form is shown again, otherwise the model's list.</summary>
    private HashSet<string> SelectedValues(ModelExplorer explorer, string fullName)
    {
        if (ViewContext.ViewData.ModelState.TryGetValue(fullName, out var entry) && entry.RawValue is not null)
        {
            return entry.RawValue switch
            {
                string one => [one],
                IEnumerable<string> many => [.. many],
                _ => [],
            };
        }

        return explorer.Model is System.Collections.IEnumerable values and not string
            ? [.. values.Cast<object>().Select(v => Convert.ToString(v, CultureInfo.InvariantCulture) ?? string.Empty)]
            : [];
    }

    private FieldKind ResolveKind(ModelMetadata metadata, Type type, IEnumerable<SelectListItem>? items)
    {
        if (items is not null)
        {
            return FieldKind.Select;
        }

        if (string.Equals(Type, "textarea", StringComparison.OrdinalIgnoreCase)
            || metadata.DataTypeName == nameof(DataType.MultilineText))
        {
            return FieldKind.TextArea;
        }

        return type == typeof(bool) ? FieldKind.CheckBox : FieldKind.Text;
    }

    private TagBuilder GenerateTextBox(
        ModelExplorer explorer, ModelMetadata metadata, string expression, Type type, Dictionary<string, object> attributes)
    {
        string? format = null;
        if (Type is not null)
        {
            attributes["type"] = Type;
        }
        else if (type == typeof(DateOnly) || type == typeof(DateTime) || type == typeof(DateTimeOffset))
        {
            attributes["type"] = "date";
            format = "{0:yyyy-MM-dd}";
        }
        else if (IsInteger(type) || type == typeof(decimal) || type == typeof(double) || type == typeof(float))
        {
            attributes["type"] = "number";
            attributes["step"] = IsInteger(type) ? "1" : "any";
            attributes["inputmode"] = IsInteger(type) ? "numeric" : "decimal";
        }
        else if (metadata.DataTypeName == nameof(DataType.EmailAddress))
        {
            attributes["type"] = "email";
        }

        return generator.GenerateTextBox(ViewContext, explorer, expression, explorer.Model, format, attributes);
    }

    /// <summary>Options for an enum property, using each member's [Display(Name)].</summary>
    private static List<SelectListItem> EnumItems(ModelMetadata metadata) =>
        (metadata.EnumGroupedDisplayNamesAndValues ?? [])
            .Select(pair => new SelectListItem(pair.Key.Name, pair.Value))
            .ToList();

    private static bool IsInteger(Type type) =>
        type == typeof(int) || type == typeof(long) || type == typeof(short) || type == typeof(byte);
}
