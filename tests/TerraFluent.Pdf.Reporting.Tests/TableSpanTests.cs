using System.Text.RegularExpressions;
using TerraFluent.Pdf.Reporting.Core;
using TerraFluent.Pdf.Reporting.Elements;
using TerraFluent.Pdf.Reporting.Helpers;
using TerraFluent.Pdf.Reporting.Infra;
using Xunit;

namespace TerraFluent.Pdf.Reporting.Tests;

/// <summary>
/// Covers three table bugs found in review:
///  1. TableRowDescriptor.Cell() didn't advance the column cursor past a
///     colSpan (or a rowSpan reaching down from a previous row), so a cell
///     placed after a span silently overlapped it.
///  2. Table.GetRowHeights() never grew rows to fit a rowSpan cell's content,
///     so tall spanning content could overflow/clip.
///  3. The page-break splitter in DocumentComposer batched rows purely by
///     height with no regard for rowSpan, so a span crossing a page boundary
///     was truncated on the first page and never continued on the next.
/// </summary>
public sealed class TableSpanTests
{
    private static byte[] Build(Action<IDocumentContainer> compose) =>
        PdfDocument.Create(compose).PublishPdf();

    private static int CountPages(byte[] pdf)
    {
        string text = System.Text.Encoding.Latin1.GetString(pdf);
        int count = 0, idx = 0;
        while ((idx = text.IndexOf("/Type /Page /", idx, StringComparison.Ordinal)) >= 0)
        {
            count++;
            idx++;
        }
        return count;
    }

    // ── Bug 1: column cursor vs. colSpan / rowSpan ─────────────────────────

    [Fact]
    public void CellAutoAdvancesPastColumnSpan()
    {
        var element    = new Table();
        var descriptor = new TableDescriptor(element);
        descriptor.ColumnsDefinition(c =>
        {
            c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn();
        });

        descriptor.Row(row =>
        {
            row.Cell(columnSpan: 2).Text("Merged 1-2");
            row.Cell().Text("Col 3");
            row.Cell().Text("Col 4");
        });

        var columns = element.Cells.OrderBy(c => c.Column).Select(c => c.Column).ToArray();
        Assert.Equal([1, 3, 4], columns);
    }

    [Fact]
    public void CellSkipsColumnsReservedByRowSpanFromPreviousRow()
    {
        var element    = new Table();
        var descriptor = new TableDescriptor(element);
        descriptor.ColumnsDefinition(c => { c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn(); });

        descriptor.Row(row =>
        {
            row.Cell(rowSpan: 2).Text("Spans rows 1-2, col 1");
            row.Cell().Text("R1C2");
            row.Cell().Text("R1C3");
        });
        descriptor.Row(row =>
        {
            // Column 1 is reserved by the rowSpan cell above; these two cells
            // must land in columns 2 and 3, not overlap column 1.
            row.Cell().Text("R2C2");
            row.Cell().Text("R2C3");
        });

        var row2Columns = element.Cells.Where(c => c.Row == 2).OrderBy(c => c.Column).Select(c => c.Column).ToArray();
        Assert.Equal([2, 3], row2Columns);
    }

    // ── Bug 2: row height must grow to fit rowSpan content ─────────────────

    [Fact]
    public void RowHeightsGrowToFitTallRowSpanContent()
    {
        var element    = new Table();
        var descriptor = new TableDescriptor(element);
        descriptor.ColumnsDefinition(c => { c.RelativeColumn(); c.RelativeColumn(); });

        string tallText = string.Join(" ", Enumerable.Repeat("word", 200));

        descriptor.Row(row =>
        {
            row.Cell(rowSpan: 2).Text(tallText);
            row.Cell().Text("short");
        });
        descriptor.Row(row =>
        {
            row.Cell().Text("short");
        });

        var colWidths = element.GetColumnWidths(200);
        var heights   = element.GetRowHeights(colWidths);

        var spanCell      = element.Cells.Single(c => c.RowSpan == 2);
        double spanWidth  = colWidths[spanCell.Column - 1];
        double spanHeight = spanCell.Slot.Measure(spanWidth, double.MaxValue).Height;

        Assert.True(heights[0] + heights[1] >= spanHeight - 0.5,
            $"Spanned rows ({heights[0] + heights[1]}) should be tall enough for the rowSpan content ({spanHeight}).");
    }

    // ── Bug 3: row-span groups must not be split across a page break ───────

    [Fact]
    public void GetRowGroupEndsKeepsSpanningRowsTogether()
    {
        var element    = new Table();
        var descriptor = new TableDescriptor(element);
        descriptor.ColumnsDefinition(c => { c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn(); });

        // Row 1: plain. Row 2: a cell spanning rows 2-4. Row 3: a cell in another
        // column spanning rows 3-6 (extends further than row 2's span). Row 5-7: plain.
        descriptor.Row(row => { row.Cell().Text("r1c1"); row.Cell().Text("r1c2"); row.Cell().Text("r1c3"); });
        descriptor.Row(row => { row.Cell(rowSpan: 3).Text("r2c1 span 2-4"); row.Cell().Text("r2c2"); row.Cell().Text("r2c3"); });
        descriptor.Row(row => { row.Cell(rowSpan: 4).Text("r3c2 span 3-6"); row.Cell().Text("r3c3"); });
        descriptor.Row(row => { row.Cell().Text("r4c3"); });
        descriptor.Row(row => { row.Cell().Text("r5c1"); row.Cell().Text("r5c3"); });
        descriptor.Row(row => { row.Cell().Text("r6c1"); row.Cell().Text("r6c3"); });
        descriptor.Row(row => { row.Cell().Text("r7c1"); row.Cell().Text("r7c2"); row.Cell().Text("r7c3"); });

        var groupEnds = element.GetRowGroupEnds();

        Assert.Equal(0, groupEnds[0]);                       // row 1: no span, maps to itself
        // Row 2's own span reaches row 4 (0-based idx 3), but row 3 (0-based idx 2)
        // starts a span reaching row 6 (0-based idx 5) — the group starting at row 2
        // must transitively extend to cover that too.
        Assert.Equal(5, groupEnds[1]);
        Assert.Equal(5, groupEnds[2]);                        // row 3's own group end
        Assert.Equal(6, groupEnds[6]);                        // row 7: no span, maps to itself
    }

    private const string SpanColor = "#FF00FF"; // distinctive, unused elsewhere in the document

    /// <summary>
    /// Builds a table with <paramref name="dataRowCount"/> short data rows under a
    /// header, with a 5-row rowSpan cell starting at <paramref name="spanStartRow"/>
    /// (0-based, into the data rows; out-of-range means no rowSpan cell at all).
    /// Returns the rendered PDF bytes plus the underlying <see cref="Table"/> so the
    /// test can compute the expected un-truncated span height independently.
    /// </summary>
    private static (byte[] Bytes, Table Table) BuildTableWithSpan(int spanStartRow, int dataRowCount = 40)
    {
        Table? capturedTable = null;

        byte[] bytes = Build(c => c.Page(p =>
        {
            p.Size(PageSize.A4);
            p.Margin(1, Unit.Centimetre);
            // The page-break splitter only kicks in for a table placed inside a
            // Column item (see DocumentComposer.LayoutDescriptor's "Non-Column
            // content: single page" branch) — a bare Table directly under
            // Content() never splits at all.
            p.Content().Column(col => col.Item().Table(t =>
            {
                capturedTable = t.Element;
                t.ColumnsDefinition(cd => { cd.RelativeColumn(); cd.RelativeColumn(); });
                t.HeaderRow(row =>
                {
                    row.Cell().Text("Col A");
                    row.Cell().Text("Col B");
                });

                for (int r = 0; r < dataRowCount; r++)
                {
                    t.Row(row =>
                    {
                        if (r == spanStartRow)
                            row.Cell(rowSpan: 5).Background(SpanColor).Text("Span");
                        else if (r > spanStartRow && r < spanStartRow + 5)
                        {
                            // column A reserved by the rowSpan cell above
                        }
                        else
                        {
                            row.Cell().Text($"Row {r} Col A");
                        }

                        row.Cell().Text($"Row {r} Col B");
                    });
                }
            }));
        }));

        return (bytes, capturedTable!);
    }

    [Fact]
    public void TableSplitAcrossPagesKeepsRowSpanContentFullHeight()
    {
        // With 16.8pt-tall single-line rows, 46 data rows (+ 1 header row) is the
        // measured tipping point from one page to two (45 fits, 46 doesn't) — see
        // the boundary probe this test's regression run was based on.
        const int dataRowCount = 60;

        Assert.True(CountPages(BuildTableWithSpan(0, dataRowCount).Bytes) > 1,
            "Sanity check: this many rows should already force a page split.");

        // Sweep the rowSpan's start position across a window straddling the known
        // ~44-45 row page boundary. Wherever the page-break splitter's natural
        // per-row boundary falls, one of these positions puts the span directly
        // across it — proving the group is never split regardless of exactly
        // where that boundary lands.
        for (int spanStartRow = 30; spanStartRow <= 50; spanStartRow++)
        {
            var (bytes, table) = BuildTableWithSpan(spanStartRow, dataRowCount);

            double contentWidth = PageSize.A4.Width - 2 * UnitConversion.ToPoints(1, Unit.Centimetre);
            var colWidths  = table.GetColumnWidths(contentWidth);
            var rowHeights = table.GetRowHeights(colWidths);

            var    spanCell           = table.Cells.Single(cell => cell.RowSpan == 5);
            int    startRow           = spanCell.Row - 1;
            double expectedFullHeight = Enumerable.Range(startRow, spanCell.RowSpan).Sum(r => rowHeights[r]);

            // "1.0000 0.0000 1.0000 rg" is the magenta fill op; the following "re" line
            // carries the drawn rectangle's height as its 4th number. If the rowSpan
            // group had been split across the page break, this would be far smaller
            // than the full un-truncated span height.
            string text  = PdfTestUtils.InflatedText(bytes);
            var    match = Regex.Match(text,
                @"1\.0000 0\.0000 1\.0000 rg\n[\d.\-]+ [\d.\-]+ [\d.\-]+ ([\d.\-]+) re");

            Assert.True(match.Success,
                $"[spanStartRow={spanStartRow}] Expected the rowSpan cell's magenta background fill in the content stream.");
            double actualHeight = double.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);

            Assert.True(actualHeight >= expectedFullHeight - 1.0,
                $"[spanStartRow={spanStartRow}] RowSpan background was drawn at height {actualHeight}, " +
                $"expected the full un-truncated span height {expectedFullHeight}.");
        }
    }
}
