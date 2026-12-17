using Beesline.BeeSample.Samples.Domain;

namespace Beesline.BeeSample.Samples.Application.Samples;

/// <summary>
/// Stage A only: the shelf plan and colours drawn in the design's category legend. Stage B reads the plan the Admin
/// maintains in System Settings (MasterData), so it can change without a release.
/// </summary>
internal static class FakeShelfPlan
{
    public static ShelfPlan Plan { get; } = new(
    [
        new("Natural", ShelfZone.Band('C', 'E', 1, 5), Source: SampleSource.Natural, Colour: "#BDD7EE"),
        new("Organic", ShelfZone.Band('F', 'F', 1, 2), Source: SampleSource.Organic, Colour: "#375623"),
        new("Chemicals", ShelfZone.Band('A', 'B', 1, 5), Category: SampleCategory.Chemicals, Colour: "#FFE699"),
        new("Oils", ShelfZone.Band('F', 'F', 3, 3), Category: SampleCategory.Oils, Colour: "#FF6600"),
        new("Extract", ShelfZone.Band('G', 'G', 1, 1), Category: SampleCategory.Extract, Colour: "#66CCFF"),
        new("Herbs", ShelfZone.Band('G', 'G', 2, 2), Category: SampleCategory.Herbs, Colour: "#FF33CC"),
        new("Wax", ShelfZone.Band('G', 'G', 3, 3), Category: SampleCategory.Wax, Colour: "#66FFCC"),
        new("Colorant", ShelfZone.Band('G', 'G', 4, 5), Category: SampleCategory.Colorant, Colour: "#92D050"),
        Fragrance('H', 1, FragranceOrientation.Refreshing, "#C6E0B4"),
        Fragrance('H', 2, FragranceOrientation.Aquatic, "#F4B084"),
        Fragrance('H', 3, FragranceOrientation.Citrus, "#C65911"),
        Fragrance('H', 4, FragranceOrientation.Spicy, "#FEE2D6"),
        Fragrance('H', 5, FragranceOrientation.Floral, "#1CAA52"),
        Fragrance('I', 1, FragranceOrientation.Woody, "#00B0F0"),
        Fragrance('I', 2, FragranceOrientation.Fruity, "#FFFF00"),
        Fragrance('I', 3, FragranceOrientation.Sweet, "#FFF2CC"),
        Fragrance('I', 4, FragranceOrientation.Men, "#F3C5E0"),
        Fragrance('I', 5, FragranceOrientation.Herbal, "#FFC000"),
        Fragrance('J', 1, FragranceOrientation.Oriental, "#A96BED"),
        Fragrance('J', 2, FragranceOrientation.Nuts, "#FF0000"),
        Fragrance('J', 3, FragranceOrientation.Powdery, "#3366FF"),
        new("Essential Oils", ShelfZone.Band('J', 'J', 4, 4), Category: SampleCategory.EssentialOils, Colour: "#CCFF66"),
    ]);

    private static ShelfZone Fragrance(char letter, int level, FragranceOrientation orientation, string colour) =>
        new($"Fragrance · {orientation}", ShelfZone.Band(letter, letter, level, level), Category: SampleCategory.Fragrance, Orientation: orientation, Colour: colour);
}
