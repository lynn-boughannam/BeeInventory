using Beesline.BeeSample.SharedKernel.Persistence;

namespace Beesline.BeeSample.Ingredients.Infrastructure.References;

/// <summary>Read-only view of <c>masterdata.RegulatoryFunctions</c>, owned by MasterData (ARCHITECTURE §5).</summary>
internal sealed class RegulatoryFunctionRef : IReadOnlyReference
{
    public int Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }
}
