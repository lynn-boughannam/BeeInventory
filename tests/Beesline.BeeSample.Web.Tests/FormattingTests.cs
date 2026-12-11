using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.Web.Infrastructure;
using Beesline.BeeSample.Web.TagHelpers;
using Microsoft.Extensions.Primitives;

namespace Beesline.BeeSample.Web.Tests;

public class FormattingTests
{
    [Fact]
    public void Date_DateOnly_UsesDayMonthNameYear() =>
        BeeFormat.Date(new DateOnly(2026, 10, 28)).ShouldBe("28-Oct-2026");

    [Fact]
    public void Date_Null_ShowsDash() =>
        BeeFormat.Date((DateOnly?)null).ShouldBe(BeeFormat.Missing);

    [Theory]
    [InlineData(75, "75.00")]
    [InlineData(1250.5, "1,250.50")]
    [InlineData(0, "0.00")]
    public void Weight_AlwaysTwoDecimals(decimal grams, string expected) =>
        BeeFormat.Weight(grams).ShouldBe(expected);

    [Fact]
    public void Weight_Null_ShowsDash() => BeeFormat.Weight(null).ShouldBe(BeeFormat.Missing);
}

public class PagingTests
{
    [Theory]
    [InlineData(1, 1, new[] { 1 })]
    [InlineData(1, 3, new[] { 1, 2, 3 })]
    [InlineData(5, 10, new[] { 1, 0, 3, 4, 5, 6, 7, 0, 10 })]
    [InlineData(1, 10, new[] { 1, 2, 3, 0, 10 })]
    public void Window_ShowsEndsAndNeighbours_ZeroIsGap(int current, int pageCount, int[] expected) =>
        Pager.Window(current, pageCount).Select(p => p ?? 0).ShouldBe(expected);

    [Fact]
    public void PagedResult_SecondPage_ReportsItemRange()
    {
        var result = new PagedResult<int>([26, 27, 28], totalCount: 28, page: 2, pageSize: 25);

        result.PageCount.ShouldBe(2);
        result.FirstItem.ShouldBe(26);
        result.LastItem.ShouldBe(28);
        result.HasPrevious.ShouldBeTrue();
        result.HasNext.ShouldBeFalse();
    }

    [Fact]
    public void PagedResult_Empty_HasNoRange()
    {
        var result = new PagedResult<int>([], totalCount: 0, page: 1, pageSize: 25);

        result.PageCount.ShouldBe(0);
        result.FirstItem.ShouldBe(0);
        result.LastItem.ShouldBe(0);
    }

    [Theory]
    [InlineData(0, 0, 1, ListQuery.DefaultPageSize)]
    [InlineData(-3, 500, 1, ListQuery.DefaultPageSize)]
    [InlineData(4, 50, 4, 50)]
    public void ListQuery_OutOfRangeValues_AreMadeSafe(int page, int pageSize, int safePage, int safePageSize)
    {
        var query = new ListQuery { Page = page, PageSize = pageSize };

        query.SafePage.ShouldBe(safePage);
        query.SafePageSize.ShouldBe(safePageSize);
    }

    [Fact]
    public void QueryStrings_Build_ReplacesKeysCaseInsensitivelyAndKeepsOthers()
    {
        var query = new Dictionary<string, StringValues> { ["sort"] = "code", ["Page"] = "3", ["search"] = "oil" };

        var url = QueryStrings.Build("/Dev/UiKit", query, new Dictionary<string, string?> { ["page"] = "4", ["search"] = null });

        url.ShouldBe("/Dev/UiKit?sort=code&page=4");
    }

    [Fact]
    public void PageHeader_SecondPrimaryActionInDevelopment_Throws()
    {
        var state = new PageHeaderState(strict: true);
        state.AddPrimary();

        Should.Throw<InvalidOperationException>(state.AddPrimary);
    }

    [Fact]
    public void PageHeader_SecondPrimaryActionOutsideDevelopment_IsAllowed()
    {
        var state = new PageHeaderState(strict: false);
        state.AddPrimary();

        Should.NotThrow(state.AddPrimary);
    }
}
