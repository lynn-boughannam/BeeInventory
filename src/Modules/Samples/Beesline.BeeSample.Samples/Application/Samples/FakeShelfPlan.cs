using Beesline.BeeSample.Samples.Domain;

namespace Beesline.BeeSample.Samples.Application.Samples;

/// <summary>
/// Stage A only: the shelf plan drawn in the design's category legend. Stage B reads the plan the Admin
/// maintains in System Settings (MasterData), so it can change without a release.
/// </summary>
internal static class FakeShelfPlan
{
    public static ShelfPlan Plan { get; } = new(
    [
        new("Natural", ShelfZone.Band('C', 'E', 1, 5), Source: SampleSource.Natural),
        new("Organic", ShelfZone.Band('F', 'F', 1, 2), Source: SampleSource.Organic),
        new("Chemicals", ShelfZone.Band('A', 'B', 1, 5), Category: SampleCategory.Chemicals),
        new("Oils", ShelfZone.Band('F', 'F', 3, 3), Category: SampleCategory.Oils),
        new("Extract", ShelfZone.Band('G', 'G', 1, 1), Category: SampleCategory.Extract),
        new("Herbs", ShelfZone.Band('G', 'G', 2, 2), Category: SampleCategory.Herbs),
        new("Wax", ShelfZone.Band('G', 'G', 3, 3), Category: SampleCategory.Wax),
        new("Colorant", ShelfZone.Band('G', 'G', 4, 5), Category: SampleCategory.Colorant),
        Fragrance('H', 1, FragranceOrientation.Refreshing),
        Fragrance('H', 2, FragranceOrientation.Aquatic),
        Fragrance('H', 3, FragranceOrientation.Citrus),
        Fragrance('H', 4, FragranceOrientation.Spicy),
        Fragrance('H', 5, FragranceOrientation.Floral),
        Fragrance('I', 1, FragranceOrientation.Woody),
        Fragrance('I', 2, FragranceOrientation.Fruity),
        Fragrance('I', 3, FragranceOrientation.Sweet),
        Fragrance('I', 4, FragranceOrientation.Men),
        Fragrance('I', 5, FragranceOrientation.Herbal),
        Fragrance('J', 1, FragranceOrientation.Oriental),
        Fragrance('J', 2, FragranceOrientation.Nuts),
        Fragrance('J', 3, FragranceOrientation.Powdery),
        new("Essential Oils", ShelfZone.Band('J', 'J', 4, 4), Category: SampleCategory.EssentialOils),
    ]);

    private static ShelfZone Fragrance(char letter, int level, FragranceOrientation orientation) =>
        new($"Fragrance · {orientation}", ShelfZone.Band(letter, letter, level, level), Category: SampleCategory.Fragrance, Orientation: orientation);
}
