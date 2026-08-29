using TerraFluent.Pdf.Reporting.Elements;
using TerraFluent.Pdf.Reporting.Infra;

namespace TerraFluent.Pdf.Reporting.Core;

/// <summary>
/// Fluent API for adding cells within a table row.
/// Returned by <c>TableDescriptor.Row(â€¦)</c>.
/// </summary>
public sealed class TableRowDescriptor
{
    private readonly Table _element;
    private readonly int _row;
    private readonly HashSet<int> _occupiedColumns;
    private int _nextCol = 1;

    internal TableRowDescriptor(Table element, int row)
    {
        _element         = element;
        _row             = row;
        _occupiedColumns = element.GetColumnsOccupiedByRowSpan(row);
    }

    /// <summary>
    /// Adds the next cell in this row and returns its container for content composition.
    /// The container supports all decoration methods: <c>Background</c>, <c>Padding</c>,
    /// <c>AlignCenter</c>, <c>AlignRight</c>, <c>Border</c>, <c>Text</c>, etc.
    /// Columns already occupied by an earlier cell's <paramref name="columnSpan"/> in this
    /// row, or by a <c>rowSpan</c> reaching down from a previous row, are skipped automatically.
    /// </summary>
    public IContainer Cell(int columnSpan = 1, int rowSpan = 1)
    {
        while (_occupiedColumns.Contains(_nextCol))
            _nextCol++;

        int startCol = _nextCol;
        for (int c = startCol; c < startCol + columnSpan; c++)
            _occupiedColumns.Add(c);
        _nextCol = startCol + columnSpan;

        return _element.AddCell(startCol, _row, columnSpan, rowSpan).Slot;
    }
}
