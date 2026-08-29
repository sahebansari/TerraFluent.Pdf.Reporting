using TerraFluent.Pdf.Reporting.Core;
using TerraFluent.Pdf.Reporting.Helpers;

namespace TerraFluent.Pdf.Reporting.Sample.Samples;

// =============================================================================
//  17. TABLE COLSPAN / ROWSPAN SHOWCASE  (multi-page, category-grouped inventory)
//
//  A single inventory table demonstrating everything Table.AddCell's column-
//  span/row-span support does:
//   - rowSpan category cells that group several item rows under one label —
//     each row after the first only adds its own Item/Details/Price cells;
//     the column the rowSpan cell occupies is skipped automatically.
//   - a category with a long description forces GetRowHeights to grow every
//     row it spans so the tall cell's content isn't clipped.
//   - columnSpan "banner" rows that cut across all four columns.
//   - enough rows to force the table across a page break, with one rowSpan
//     category (Cables & Accessories, 9 rows) deliberately sized so the
//     natural per-row split falls inside it — the page-break splitter keeps
//     the whole group on one page instead of truncating it.
//
//  Shows: Table, TableDescriptor.HeaderRow/Row, TableRowDescriptor.Cell
//         (columnSpan, rowSpan), HeaderRowCount page-break repetition.
// =============================================================================
internal static class TableSpanShowcase
{
    private sealed record Item(string Name, string Details, string Price);

    private sealed record Category(string Name, string? Description, string Tint, Item[] Items);

    internal static void Generate(string path)
    {
        const string brand = "#0F5C4C";
        const string muted = "#6C757D";
        string       white = Color.White;

        Category[] categories =
        [
            new("Laptops", null, "#E8F5F0",
            [
                new("UltraBook Pro 14\"", "16GB RAM / 512GB SSD / Intel i7", "$1,299.00"),
                new("UltraBook Pro 16\"", "32GB RAM / 1TB SSD / Intel i9", "$1,799.00"),
                new("Everyday Slim 13\"", "8GB RAM / 256GB SSD / Intel i5", "$799.00"),
                new("Workstation X1", "64GB RAM / 2TB SSD / RTX 4070", "$2,499.00"),
            ]),
            new("Monitors", null, "#E8F5F0",
            [
                new("27\" QHD IPS", "2560x1440, 144Hz, USB-C", "$349.00"),
                new("32\" 4K UHD", "3840x2160, 60Hz, HDR400", "$549.00"),
                new("24\" FHD", "1920x1080, 75Hz, VESA mount", "$179.00"),
            ]),
            new("Keyboards", null, "#E8F5F0",
            [
                new("Mechanical Compact 75%", "Hot-swappable, RGB, USB-C", "$129.00"),
                new("Wireless Slim", "Bluetooth + 2.4GHz, low-profile", "$79.00"),
                new("Ergonomic Split", "Tented, tactile switches", "$159.00"),
                new("Membrane Standard", "Full-size, wired, spill-resistant", "$29.00"),
                new("Numpad Add-On", "Wireless, 22-key", "$24.00"),
            ]),
            new("Mice", null, "#E8F5F0",
            [
                new("Wireless Ergo", "6 buttons, adjustable DPI", "$49.00"),
                new("Ultralight Gaming", "58 g, 26000 DPI sensor", "$89.00"),
                new("Vertical Ergonomic", "Reduces wrist strain", "$39.00"),
            ]),
            new("Audio Accessories", "Headsets, speakers, and microphones for both " +
                "day-to-day meetings and dedicated recording setups — every item in " +
                "this group ships with a 2-year warranty and a padded carry case.",
                "#FDF3E7",
            [
                new("Noise-Cancelling Headset", "ANC, 30h battery, USB-C", "$199.00"),
                new("Desktop Condenser Mic", "Cardioid, USB, pop filter included", "$99.00"),
                new("Bluetooth Speaker", "360deg sound, IPX7 rated", "$69.00"),
                new("Conference Speakerphone", "360deg mic pickup, 10m range", "$149.00"),
            ]),
            new("Cables & Accessories", null, "#E8F5F0",
            [
                new("USB-C to USB-C 2m", "100W PD, 10Gbps data", "$14.00"),
                new("HDMI 2.1 1.8m", "8K@60Hz, ethernet channel", "$12.00"),
                new("USB-C Dock, 12-in-1", "Dual 4K, 100W PD passthrough", "$89.00"),
                new("Laptop Sleeve 14\"", "Water-resistant, padded", "$19.00"),
                new("Cable Organizer Kit", "12-piece clips and ties", "$9.00"),
                new("USB-C to Ethernet", "Gigabit, aluminium housing", "$17.00"),
                new("Surge-Protected Power Strip", "6 outlets, 2 USB-A, 1 USB-C", "$24.00"),
                new("Laptop Stand, Adjustable", "Aluminium, 6 height settings", "$34.00"),
                new("Webcam Privacy Cover", "3-pack, slim slide design", "$6.00"),
            ]),
            new("Storage", null, "#E8F5F0",
            [
                new("Portable SSD 1TB", "USB 3.2 Gen2, 1050MB/s", "$89.00"),
                new("microSD 256GB", "A2, V30, UHS-I", "$29.00"),
                new("NAS Enclosure, 2-Bay", "RAID 0/1, Gigabit LAN", "$179.00"),
            ]),
        ];

        PdfDocument.Create(doc =>
        {
            doc.MetadataTitle("TerraFluent.Pdf.Reporting – Table colSpan / rowSpan Showcase");
            doc.MetadataAuthor("TerraFluent.Pdf.Reporting Engineering Team");
            doc.MetadataSubject("Demonstrates Table columnSpan/rowSpan across a page break");

            doc.Page(page =>
            {
                page.Size(PageSize.A4);
                page.Margin(2, Unit.Centimetre);
                page.PageColor(white);
                page.DefaultTextStyle(s => s.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Spacing(3);
                    col.Item().Text("Warehouse Inventory — Category Breakdown").Bold().FontSize(18).FontColor(brand);
                    col.Item().Text(
                        "One category label spans several item rows (rowSpan), a long description " +
                        "widens its whole group (row heights grow to fit), and banner rows cut across " +
                        "every column (columnSpan). Watch \"Cables & Accessories\" continue unbroken " +
                        "across the page break below.")
                        .FontSize(9).FontColor(muted);
                    col.Item().PaddingTop(6).LineHorizontal(1.5, brand);
                });

                page.Content().PaddingTop(10).Column(col =>
                {
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(2.1); // Category
                            c.RelativeColumn(3.0); // Item
                            c.RelativeColumn(3.2); // Details
                            c.RelativeColumn(1.3); // Price
                        });

                        table.HeaderRow(row =>
                        {
                            row.Cell().Background(brand).Padding(7).Text("Category").Bold().FontColor(white);
                            row.Cell().Background(brand).Padding(7).Text("Item").Bold().FontColor(white);
                            row.Cell().Background(brand).Padding(7).Text("Details").Bold().FontColor(white);
                            row.Cell().Background(brand).Padding(7).AlignRight().Text("Price").Bold().FontColor(white);
                        });

                        foreach (var category in categories)
                        {
                            AddCategoryRows(table, category);

                            if (category.Name == "Monitors")
                                AddBanner(table, brand, "NEW ARRIVALS — Q3 2026 LINEUP");
                        }

                        AddBanner(table, "#8A4B08", "DISCONTINUED — WHILE SUPPLIES LAST");
                    });
                });

                page.Footer().Row(row =>
                {
                    row.RelativeItem().Text("Generated by TerraFluent.Pdf.Reporting").FontSize(9).FontColor(muted);
                    row.RelativeItem().AlignRight().Text(t =>
                    {
                        t.Span("Page ").FontSize(9).FontColor(muted);
                        t.CurrentPageNumber().FontSize(9).FontColor(muted);
                        t.Span(" / ").FontSize(9).FontColor(muted);
                        t.TotalPages().FontSize(9).FontColor(muted);
                    });
                });
            });
        }).PublishPdf(path);

        Console.WriteLine($"  [17] Table colSpan/rowSpan showcase -> {path}");
    }

    /// <summary>
    /// Adds one category's rows: the first row plants the rowSpan cell (column 1);
    /// every following row only adds its Item/Details/Price cells — the column the
    /// rowSpan cell occupies is skipped automatically by <c>TableRowDescriptor</c>.
    /// </summary>
    private static void AddCategoryRows(TableDescriptor table, Category category)
    {
        const string muted = "#6C757D";

        bool first = true;
        foreach (var item in category.Items)
        {
            table.Row(row =>
            {
                if (first)
                {
                    row.Cell(rowSpan: category.Items.Length).Background(category.Tint).Padding(8).AlignMiddle()
                       .Column(c =>
                       {
                           c.Item().Text(category.Name).Bold();
                           if (category.Description is not null)
                               c.Item().PaddingTop(4).Text(category.Description).FontSize(8.3).FontColor(muted);
                       });
                    first = false;
                }

                row.Cell().Padding(7).Text(item.Name);
                row.Cell().Padding(7).Text(item.Details).FontSize(9).FontColor(muted);
                row.Cell().Padding(7).AlignRight().Text(item.Price);
            });
        }
    }

    /// <summary>A columnSpan row cutting across all four columns.</summary>
    private static void AddBanner(TableDescriptor table, string color, string text) =>
        table.Row(row =>
            row.Cell(columnSpan: 4).Background(color).Padding(6).AlignCenter()
               .Text(text).Bold().FontSize(10).FontColor(Color.White));
}
