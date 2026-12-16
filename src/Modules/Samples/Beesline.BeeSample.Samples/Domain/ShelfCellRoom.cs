namespace Beesline.BeeSample.Samples.Domain;

/// <summary>A rack cell that still has room: how many of its 6 places are used and where the next sample goes.</summary>
public readonly record struct ShelfCellRoom(ShelfAddress Cell, int Used, ShelfAddress Next)
{
    public const int Capacity = ShelfAddress.MaxSublevel + 1;
}
