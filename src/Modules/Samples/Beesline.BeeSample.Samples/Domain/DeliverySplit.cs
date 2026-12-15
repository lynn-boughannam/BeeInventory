namespace Beesline.BeeSample.Samples.Domain;

/// <summary>
/// How a delivery is divided into pieces (receiving rules 1, 2 and 7). Quantities are grams to 0.01 g.
/// </summary>
public static class DeliverySplit
{
    public const int MaxPieces = 500;

    /// <summary>The smallest piece, 0.01 g.</summary>
    public const decimal Step = 0.01m;

    /// <summary>
    /// Equal pieces, rounded down to 0.01 g; the last piece takes the rounding, so the pieces add up exactly.
    /// 100 g in 3 pieces gives 33.33, 33.33 and 33.34.
    /// </summary>
    public static IReadOnlyList<decimal> Equal(decimal total, int pieceCount)
    {
        if (!IsValidQuantity(total))
        {
            throw new ArgumentOutOfRangeException(nameof(total), total, "A delivery is more than 0 g, to 0.01 g.");
        }

        if (pieceCount is < 1 or > MaxPieces)
        {
            throw new ArgumentOutOfRangeException(nameof(pieceCount), pieceCount, $"A delivery has 1 to {MaxPieces} pieces.");
        }

        var each = Math.Floor(total / pieceCount / Step) * Step;
        if (each < Step)
        {
            throw new ArgumentOutOfRangeException(nameof(pieceCount), pieceCount, "Each piece must weigh at least 0.01 g.");
        }

        var pieces = Enumerable.Repeat(each, pieceCount).ToList();
        pieces[^1] = total - (each * (pieceCount - 1));
        return pieces;
    }

    /// <summary>More than 0 and no finer than 0.01 g.</summary>
    public static bool IsValidQuantity(decimal grams) => grams > 0 && decimal.Round(grams, 2) == grams;

    /// <summary>Typed piece weights must add up exactly to the quantity received (rule 1).</summary>
    public static bool AddsUpTo(decimal total, IEnumerable<decimal> weights)
    {
        ArgumentNullException.ThrowIfNull(weights);
        return weights.Sum() == total;
    }
}
