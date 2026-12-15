namespace Beesline.BeeSample.Web.Areas.MasterData.Models.ReferenceLists;

/// <summary>One row of a reference list.</summary>
public sealed record ListEntryRowViewModel(int Id, string Name, bool IsActive);
