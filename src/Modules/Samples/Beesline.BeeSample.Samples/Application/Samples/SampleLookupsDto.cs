namespace Beesline.BeeSample.Samples.Application.Samples;

/// <summary>
/// Pick-list options for the sample form. Only active list entries and active ingredients can be chosen
/// (sample rule 3). In Stage B they come from the MasterData and Ingredients contracts.
/// </summary>
public sealed record SampleLookupsDto(
    IReadOnlyList<LookupItemDto> Suppliers,
    IReadOnlyList<LookupItemDto> Functions,
    IReadOnlyList<LookupItemDto> PhysicalForms,
    IReadOnlyList<LookupItemDto> Projects,
    IReadOnlyList<LookupItemDto> Ingredients);

public sealed record LookupItemDto(int Id, string Name);
