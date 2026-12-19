namespace Duack.Sample.Core;

/// <summary>Which world a tile belongs to; a tile with neither world is never solid.</summary>
public enum TileWorld
{
    A,
    B,
}

/// <summary>
/// One two-worlds room: a tile grid where every tile belongs to world A, world B,
/// or neither. A tile is solid only while its world's half of the effective fade is
/// loud enough (A tiles at the fade's world-A end, B tiles toward world B) - the
/// crossfade is the floor, and a duck pulling the fade back mid-crossfade is felt
/// as the floor giving way. Out-of-bounds is always solid (the room's walls).
/// </summary>
public sealed class TwoWorldsRoom
{
    private readonly TileWorld?[] _tiles;

    private TwoWorldsRoom(TileWorld?[] tiles, int columns, int rows)
    {
        _tiles = tiles;
        Columns = columns;
        Rows = rows;
    }

    public int Columns { get; }

    public int Rows { get; }

    /// <summary>
    /// Parses a room from ASCII rows: <c>A</c> is a world-A tile, <c>B</c> a world-B
    /// tile, <c>.</c> empty. Rows must be equal length and non-empty.
    /// </summary>
    public static TwoWorldsRoom Parse(params string[] rows)
    {
        if (rows.Length == 0)
            throw new ArgumentException("a room needs at least one row", nameof(rows));
        var columns = rows[0].Length;
        if (columns == 0)
            throw new ArgumentException("a room needs non-empty rows", nameof(rows));

        var tiles = new TileWorld?[rows.Length * columns];
        for (var row = 0; row < rows.Length; row++)
        {
            if (rows[row].Length != columns)
                throw new ArgumentException($"row {row} is {rows[row].Length} wide, expected {columns}", nameof(rows));
            for (var col = 0; col < columns; col++)
            {
                tiles[row * columns + col] = rows[row][col] switch
                {
                    'A' => TileWorld.A,
                    'B' => TileWorld.B,
                    '.' => null,
                    var c => throw new ArgumentException($"row {row}, column {col}: unknown tile '{c}'", nameof(rows)),
                };
            }
        }

        return new TwoWorldsRoom(tiles, columns, rows.Length);
    }

    public TileWorld? WorldAt(int col, int row)
    {
        if (col < 0 || col >= Columns || row < 0 || row >= Rows)
            return null;
        return _tiles[row * Columns + col];
    }

    /// <summary>Whether the tile is solid at this frame's effective fade progress.</summary>
    public bool IsSolid(int col, int row, double effectiveProgress)
    {
        if (col < 0 || col >= Columns || row < 0 || row >= Rows)
            return true;
        return _tiles[row * Columns + col] switch
        {
            TileWorld.B => effectiveProgress >= TwoWorldsMix.SolidTowardB,
            TileWorld.A => effectiveProgress <= TwoWorldsMix.SolidTowardA,
            _ => false,
        };
    }
}
