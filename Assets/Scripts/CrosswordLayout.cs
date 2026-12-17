using System;
using System.Collections.Generic;

/// <summary>One word's hand-authored spot on the crossword grid. Row 0 is the top.</summary>
[Serializable]
public class WordPlacement
{
    public string word;
    public int row;
    public int col;
    public bool across = true;
}

/// <summary>
/// Pure C# (no Unity types). Turns word placements into grid cells. Words that cross
/// share a cell, and must agree on its letter. Cells are shifted so the top-left is (0, 0).
/// </summary>
public class CrosswordLayout
{
    public struct Cell
    {
        public int Row;
        public int Col;
        public char Letter;
    }

    private readonly List<Cell> cells = new List<Cell>();
    private readonly List<int[]> wordCells = new List<int[]>();

    public int Rows { get; }
    public int Cols { get; }
    public IReadOnlyList<Cell> Cells => cells;

    /// <summary>Indices into Cells for each letter of the word, in spelling order.</summary>
    public IReadOnlyList<int> CellsOf(int wordIndex) => wordCells[wordIndex];

    public CrosswordLayout(IReadOnlyList<WordPlacement> placements)
    {
        var lookup = new Dictionary<(int, int), int>();
        int minRow = int.MaxValue, minCol = int.MaxValue;
        int maxRow = int.MinValue, maxCol = int.MinValue;

        foreach (WordPlacement p in placements)
        {
            string word = (p.word ?? "").Trim().ToUpperInvariant();
            var indices = new int[word.Length];

            for (int i = 0; i < word.Length; i++)
            {
                int r = p.row + (p.across ? 0 : i);
                int c = p.col + (p.across ? i : 0);

                if (lookup.TryGetValue((r, c), out int existing))
                {
                    if (cells[existing].Letter != word[i])
                        throw new ArgumentException(
                            $"'{word}' puts {word[i]} at row {r}, col {c}, but another word has {cells[existing].Letter} there.");
                    indices[i] = existing;
                }
                else
                {
                    lookup[(r, c)] = cells.Count;
                    indices[i] = cells.Count;
                    cells.Add(new Cell { Row = r, Col = c, Letter = word[i] });
                }

                minRow = Math.Min(minRow, r);
                minCol = Math.Min(minCol, c);
                maxRow = Math.Max(maxRow, r);
                maxCol = Math.Max(maxCol, c);
            }
            wordCells.Add(indices);
        }

        if (cells.Count == 0) return;

        for (int i = 0; i < cells.Count; i++)
        {
            Cell cell = cells[i];
            cell.Row -= minRow;
            cell.Col -= minCol;
            cells[i] = cell;
        }
        Rows = maxRow - minRow + 1;
        Cols = maxCol - minCol + 1;
    }
}
