using System.Net;
using Beesline.BeeSample.MasterData.Application.ReferenceLists;
using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.SharedKernel.Results;
using Microsoft.Extensions.DependencyInjection;

namespace Beesline.BeeSample.Web.Tests;

/// <summary>
/// The Reference Lists screen: list switch, add, rename, deactivate, and Admin-only access. The service is an
/// in-memory stand-in; the database service is tested in IntegrationTests (ListEntryServiceTests).
/// </summary>
public sealed class ReferenceListsPagesTests
{
    private const string Page = "/MasterData/ReferenceLists";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Index_Admin_ShowsChemicalFamiliesByDefault()
    {
        await using var factory = CreateFactory("admin");
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync(Page, Ct);

        html.ShouldContain("<h1>Reference Lists</h1>");
        html.ShouldContain("Add chemical family");
        html.ShouldContain("Esters");
        html.ShouldNotContain("Emollient");
        html.ShouldContain("Showing 1–2 of 2 chemical families");
    }

    [Fact]
    public async Task Index_RegulatoryFunctions_ShowsThatList()
    {
        await using var factory = CreateFactory("admin");
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{Page}?List=RegulatoryFunctions", Ct);

        html.ShouldContain("Add regulatory function");
        html.ShouldContain("Emollient");
        html.ShouldNotContain("Esters");
    }

    [Fact]
    public async Task Index_ListFilter_OffersEveryList()
    {
        await using var factory = CreateFactory("admin");
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync(Page, Ct);

        foreach (var list in new[] { "RegulatoryFunctions", "Suppliers", "Functions", "PhysicalForms", "Projects" })
        {
            html.ShouldContain($"value=\"{list}\"");
        }
    }

    [Fact]
    public async Task Index_Suppliers_ShowsThatList()
    {
        await using var factory = CreateFactory("admin");
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{Page}?List=Suppliers", Ct);

        html.ShouldContain("Add supplier");
        html.ShouldContain("Invented Supplies");
        html.ShouldNotContain("Esters");
    }

    [Fact]
    public async Task Sidebar_Admin_ShowsReferenceListsUnderSystemSettings()
    {
        await using var factory = CreateFactory("admin");
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/", Ct);

        html.ShouldContain("System Settings");
        html.ShouldContain("Reference Lists");
    }

    [Fact]
    public async Task Index_Formulator_IsForbiddenAndHiddenFromTheSidebar()
    {
        await using var factory = CreateFactory("formulator");
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync(Page, Ct);
        var home = await client.GetStringAsync("/", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        home.ShouldNotContain("Reference Lists");
    }

    [Fact]
    public async Task Create_FormulatorPost_IsForbidden()
    {
        await using var factory = CreateFactory("formulator");
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.PostAsync(
            $"{Page}/Create", new FormUrlEncodedContent(new Dictionary<string, string> { ["Name"] = "Humectant" }), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Create_NewName_GoesBackToTheListWithAToast()
    {
        await using var factory = CreateFactory("admin");
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(
            client, $"{Page}/Create", new() { ["List"] = "RegulatoryFunctions", ["Name"] = "Humectant" }, $"{Page}/Create?list=RegulatoryFunctions");

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.ShouldBe($"{Page}?list=RegulatoryFunctions");
        var list = await client.GetStringAsync(response.Headers.Location.OriginalString, Ct);
        list.ShouldContain("Humectant added to regulatory functions.");
        list.ShouldContain("Humectant");
    }

    [Fact]
    public async Task Create_DuplicateName_StaysOnTheFormWithTheReason()
    {
        await using var factory = CreateFactory("admin");
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(client, $"{Page}/Create", new() { ["List"] = "ChemicalFamilies", ["Name"] = "esters" });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var html = await response.Content.ReadAsStringAsync(Ct);
        html.ShouldContain("Esters is already in chemical families.");
    }

    [Fact]
    public async Task Edit_UnknownEntry_IsNotFound()
    {
        await using var factory = CreateFactory("admin");
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync($"{Page}/Edit/999?list=ChemicalFamilies", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Edit_NewName_RenamesAndGoesBackToTheList()
    {
        await using var factory = CreateFactory("admin");
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(
            client,
            $"{Page}/Edit/1",
            new() { ["List"] = "ChemicalFamilies", ["Name"] = "Fatty esters", ["RowVersion"] = "AQ==" },
            $"{Page}/Edit/1?list=ChemicalFamilies");

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var list = await client.GetStringAsync(Page, Ct);
        list.ShouldContain("Fatty esters");
    }

    [Fact]
    public async Task Deactivate_Admin_MovesTheEntryToInactive()
    {
        await using var factory = CreateFactory("admin");
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(client, $"{Page}/Deactivate/1?list=ChemicalFamilies", [], Page);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        (await client.GetStringAsync($"{Page}?Status=Inactive", Ct)).ShouldContain("Esters");
    }

    private static WebFactory CreateFactory(string user) => new()
    {
        SignedInAs = user,
        TestServices = services => services.AddSingleton<IListEntryService, InMemoryListEntryService>(),
    };

    /// <summary>Posts a form with the antiforgery token (and its cookie) taken from <paramref name="tokenPage"/>.</summary>
    private static async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client, string url, Dictionary<string, string> fields, string? tokenPage = null)
    {
        var page = await client.GetStringAsync(tokenPage ?? url, Ct);
        fields["__RequestVerificationToken"] = WebFactory.AntiforgeryToken(page);
        return await client.PostAsync(url, new FormUrlEncodedContent(fields), Ct);
    }

    /// <summary>Just enough list behaviour for the pages: invented entries, filters, duplicate names, status.</summary>
    private sealed class InMemoryListEntryService : IListEntryService
    {
        private readonly List<(ReferenceList List, int Id, string Name, bool IsActive)> _entries =
        [
            (ReferenceList.ChemicalFamilies, 1, "Esters", true),
            (ReferenceList.ChemicalFamilies, 2, "Glycols", true),
            (ReferenceList.RegulatoryFunctions, 3, "Emollient", true),
            (ReferenceList.Suppliers, 4, "Invented Supplies", true),
        ];

        public Task<PagedResult<ListEntryListItemDto>> ListAsync(ListEntryListQuery query, CancellationToken ct)
        {
            var rows = _entries
                .Where(e => e.List == query.SafeList)
                .Where(e => query.Status switch
                {
                    ListEntryStatusFilter.Inactive => !e.IsActive,
                    ListEntryStatusFilter.All => true,
                    _ => e.IsActive,
                })
                .OrderBy(e => e.Name, StringComparer.Ordinal)
                .Select(e => new ListEntryListItemDto(e.Id, e.Name, e.IsActive))
                .ToList();
            return Task.FromResult(new PagedResult<ListEntryListItemDto>(rows, rows.Count, 1, ListQuery.DefaultPageSize));
        }

        public Task<Result<ListEntryDetailsDto>> GetAsync(ReferenceList list, int id, CancellationToken ct) =>
            Task.FromResult(Find(list, id) is { } i
                ? Result<ListEntryDetailsDto>.Success(new ListEntryDetailsDto(list, id, _entries[i].Name, _entries[i].IsActive, [1]))
                : Result<ListEntryDetailsDto>.Failure(Error.NotFound("MasterData.NotFound", "Not found.")));

        public Task<Result<int>> CreateAsync(CreateListEntryCommand command, CancellationToken ct)
        {
            var duplicate = _entries.Find(e => e.List == command.List && string.Equals(e.Name, command.Name.Trim(), StringComparison.OrdinalIgnoreCase));
            if (duplicate.Name is not null)
            {
                return Task.FromResult(Result<int>.Failure(Error.Validation(
                    "MasterData.DuplicateName", $"{duplicate.Name} is already in {command.List.Title().ToLowerInvariant()}.", "Name")));
            }

            var id = _entries.Max(e => e.Id) + 1;
            _entries.Add((command.List, id, command.Name.Trim(), true));
            return Task.FromResult(Result<int>.Success(id));
        }

        public Task<Result> UpdateAsync(UpdateListEntryCommand command, CancellationToken ct)
        {
            if (Find(command.List, command.Id) is not { } i)
            {
                return Task.FromResult(Result.Failure(Error.NotFound("MasterData.NotFound", "Not found.")));
            }

            _entries[i] = _entries[i] with { Name = command.Name.Trim() };
            return Task.FromResult(Result.Success());
        }

        public Task<Result> DeactivateAsync(ReferenceList list, int id, CancellationToken ct) => SetActive(list, id, false);

        public Task<Result> ReactivateAsync(ReferenceList list, int id, CancellationToken ct) => SetActive(list, id, true);

        private Task<Result> SetActive(ReferenceList list, int id, bool isActive)
        {
            if (Find(list, id) is not { } i)
            {
                return Task.FromResult(Result.Failure(Error.NotFound("MasterData.NotFound", "Not found.")));
            }

            _entries[i] = _entries[i] with { IsActive = isActive };
            return Task.FromResult(Result.Success());
        }

        private int? Find(ReferenceList list, int id)
        {
            var index = _entries.FindIndex(e => e.List == list && e.Id == id);
            return index < 0 ? null : index;
        }
    }
}
