using System.IO.Compression;
using TerraFluent.Pdf.Reporting.Core;
using TerraFluent.Pdf.Reporting.Helpers;
using TerraFluent.Pdf.Reporting.Infra;
using TerraFluent.Pdf.Reporting.Templating;
using Xunit;

namespace TerraFluent.Pdf.Reporting.Tests;

/// <summary>
/// Tests for the predefined template system: <see cref="Templates"/>,
/// <see cref="PdfTemplate.Create"/>, and the gradient/image page-background
/// primitives templates are built from.
/// </summary>
public sealed class TemplateTests
{
    private static byte[] Build(Action<IDocumentContainer> compose) =>
        PdfDocument.Create(compose).PublishPdf();

    private static string InflatedText(byte[] pdf) => PdfTestUtils.InflatedText(pdf);

    private static int CountOccurrences(string text, string token)
    {
        int count = 0, idx = 0;
        while ((idx = text.IndexOf(token, idx, StringComparison.Ordinal)) >= 0) { count++; idx += token.Length; }
        return count;
    }

    // ── Minimal in-memory opaque PNG builder (CRCs zeroed; decoder skips them) ──
    private static byte[] MakePng(int width, int height)
    {
        using var ms = new MemoryStream();
        void WriteBE(int v) { ms.WriteByte((byte)(v >> 24)); ms.WriteByte((byte)(v >> 16)); ms.WriteByte((byte)(v >> 8)); ms.WriteByte((byte)v); }
        void Chunk(string type, byte[] data)
        {
            WriteBE(data.Length);
            ms.Write(System.Text.Encoding.ASCII.GetBytes(type));
            ms.Write(data);
            WriteBE(0);
        }

        ms.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });

        var ihdr = new byte[13];
        ihdr[0] = (byte)(width >> 24);  ihdr[1] = (byte)(width >> 16);  ihdr[2] = (byte)(width >> 8);  ihdr[3] = (byte)width;
        ihdr[4] = (byte)(height >> 24); ihdr[5] = (byte)(height >> 16); ihdr[6] = (byte)(height >> 8); ihdr[7] = (byte)height;
        ihdr[8] = 8; ihdr[9] = 2; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
        Chunk("IHDR", ihdr);

        var scanlines = new byte[height * (1 + width * 3)];
        int p = 0;
        for (int y = 0; y < height; y++)
        {
            scanlines[p++] = 0;
            for (int x = 0; x < width; x++)
            {
                scanlines[p++] = 10; scanlines[p++] = 20; scanlines[p++] = 30;
            }
        }
        using var idat = new MemoryStream();
        using (var z = new ZLibStream(idat, CompressionLevel.Fastest, leaveOpen: true))
            z.Write(scanlines);
        Chunk("IDAT", idat.ToArray());
        Chunk("IEND", []);
        return ms.ToArray();
    }

    // ── Predefined templates ─────────────────────────────────────────────────

    public static IEnumerable<object[]> AllTemplates =>
    [
        [Templates.Corporate, nameof(Templates.Corporate)],
        [Templates.Modern, nameof(Templates.Modern)],
        [Templates.Minimal, nameof(Templates.Minimal)],
        [Templates.Elegant, nameof(Templates.Elegant)],
        [Templates.Cover, nameof(Templates.Cover)],
    ];

    [Theory]
    [MemberData(nameof(AllTemplates))]
    public void PredefinedTemplateProducesValidPdf(PdfTemplate template, string _)
    {
        byte[] pdf = Build(c => c.Page(p =>
        {
            p.Size(PageSize.A4);
            p.UseTemplate(template, o =>
            {
                o.Title = "Quarterly Report";
                o.Subtitle = "Prepared for stakeholders";
                o.FooterText = "Confidential";
            });
            p.Content().Text("Body content.");
        }));

        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(pdf, 0, 5));
    }

    [Theory]
    [MemberData(nameof(AllTemplates))]
    public void PredefinedTemplateRendersTitleText(PdfTemplate template, string _)
    {
        // Single-word title: TextBlock draws each whitespace-separated token via its
        // own Tj operator, so a multi-word phrase never appears as one contiguous
        // substring in the content stream — only single tokens can be asserted this way.
        byte[] pdf = Build(c => c.Page(p =>
        {
            p.Size(PageSize.A4);
            p.UseTemplate(template, o => o.Title = "QuarterlyReport");
            p.Content().Text("Body content.");
        }));

        string text = InflatedText(pdf);
        Assert.Contains("QuarterlyReport", text);
    }

    [Fact]
    public void UseTemplateReturnsPageDescriptorForContinuedChaining()
    {
        byte[] pdf = Build(c => c.Page(p =>
        {
            p.Size(PageSize.A4);
            p.UseTemplate(Templates.Corporate, o => o.Title = "T").Margin(2, Unit.Centimetre);
            p.Content().Text("Body content.");
        }));

        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(pdf, 0, 5));
    }

    // ── PdfTemplate.Create (custom templates) ────────────────────────────────

    [Fact]
    public void CustomTemplateAppliesHeaderAndFooter()
    {
        var custom = PdfTemplate.Create((page, o) =>
        {
            page.PageColor(Color.White);
            page.Header().Background(o.AccentColor).Padding(10)
                .Text(o.Title ?? string.Empty).Bold().FontColor(Color.White);
            page.Footer().AlignCenter().Text("CustomFooterText");
        });

        byte[] pdf = Build(c => c.Page(p =>
        {
            p.Size(PageSize.A4);
            p.UseTemplate(custom, o => o.Title = "CustomTitleText");
            p.Content().Text("Body content.");
        }));

        string text = InflatedText(pdf);
        Assert.Contains("CustomTitleText", text);
        Assert.Contains("CustomFooterText", text);
    }

    [Fact]
    public void UseTemplateThrowsOnNullTemplate()
    {
        Assert.Throws<ArgumentNullException>(() =>
            Build(c => c.Page(p =>
            {
                p.UseTemplate(null!);
            })));
    }

    // ── Full-page background: solid / gradient / image mutual exclusion ─────

    [Fact]
    public void PageBackgroundGradientClearsSolidColor()
    {
        var page = new PageDescriptor();
        page.PageColor(Color.Red.Medium);
        page.PageBackgroundGradient(Color.Blue.Medium, Color.Blue.Darken4);

        Assert.Null(page.BackgroundColor);
        Assert.NotNull(page.GradientStart);
        Assert.NotNull(page.GradientEnd);
    }

    [Fact]
    public void PageBackgroundImageClearsGradientAndSolidColor()
    {
        var page = new PageDescriptor();
        page.PageBackgroundGradient(Color.Blue.Medium, Color.Blue.Darken4);
        page.PageBackgroundImage(MakePng(2, 2));

        Assert.Null(page.GradientStart);
        Assert.Null(page.GradientEnd);
        Assert.Null(page.BackgroundColor);
        Assert.NotNull(page.BackgroundImageData);
    }

    [Fact]
    public void PageColorClearsGradientAndImage()
    {
        var page = new PageDescriptor();
        page.PageBackgroundImage(MakePng(2, 2));
        page.PageColor(Color.White);

        Assert.Null(page.BackgroundImageData);
        Assert.Null(page.GradientStart);
        Assert.NotNull(page.BackgroundColor);
    }

    [Fact]
    public void PageBackgroundImageProducesImageXObject()
    {
        byte[] pdf = Build(c => c.Page(p =>
        {
            p.Size(PageSize.A4);
            p.PageBackgroundImage(MakePng(4, 4));
            p.Content().Text("Body");
        }));

        string text = InflatedText(pdf);
        Assert.Contains("/Subtype /Image", text);
    }

    // ── Gradient banding ──────────────────────────────────────────────────────

    [Fact]
    public void PageBackgroundGradientEmitsMultipleColorBands()
    {
        byte[] pdf = Build(c => c.Page(p =>
        {
            p.Size(PageSize.A4);
            p.PageBackgroundGradient(Color.Blue.Lighten5, Color.Blue.Darken4);
            p.Content().Text("Body");
        }));

        string text = InflatedText(pdf);
        // Each band sets its own "r g b rg" color operator before filling — a flat
        // fill would emit exactly one "rg", banding emits many distinct ones.
        Assert.True(CountOccurrences(text, " rg\n") > 10,
            "Expected many distinct fill-color operators from gradient banding.");
    }

    [Fact]
    public void BackgroundGradientContainerDecoratorEmitsMultipleColorBands()
    {
        byte[] pdf = Build(c => c.Page(p =>
        {
            p.Size(PageSize.A4);
            p.Content().BackgroundGradient(Color.Green.Lighten5, Color.Green.Darken4).Padding(10).Text("Body");
        }));

        string text = InflatedText(pdf);
        Assert.True(CountOccurrences(text, " rg\n") > 10,
            "Expected many distinct fill-color operators from gradient banding.");
    }

    [Fact]
    public void DiagonalGradientDoesNotThrow()
    {
        byte[] pdf = Build(c => c.Page(p =>
        {
            p.Size(PageSize.A4);
            p.PageBackgroundGradient(Color.Purple.Medium, Color.Indigo.Medium,
                GradientDirection.DiagonalTopLeftToBottomRight);
            p.Content().Text("Body");
        }));

        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(pdf, 0, 5));
    }

    // ── Gradient spatial coverage (regression: bands must span the whole box) ──
    //
    // A gradient whose direction vector isn't scaled to the box collapses every
    // band into a razor-thin sliver near one corner instead of covering the full
    // box — this is silent (still emits many "rg" operators, still "succeeds"),
    // so it can only be caught by checking the actual coordinates the fill
    // polygons were drawn at, not just that banding happened at all.

    private static readonly System.Text.RegularExpressions.Regex PathPointRegex =
        new(@"^(-?[\d.]+) (-?[\d.]+) [ml]$", System.Text.RegularExpressions.RegexOptions.Multiline);

    private static (double MinX, double MaxX, double MinY, double MaxY) PathPointBounds(string inflatedText)
    {
        double minX = double.MaxValue, maxX = double.MinValue, minY = double.MaxValue, maxY = double.MinValue;
        foreach (System.Text.RegularExpressions.Match m in PathPointRegex.Matches(inflatedText))
        {
            double x = double.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            double y = double.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
            if (x < minX) minX = x; if (x > maxX) maxX = x;
            if (y < minY) minY = y; if (y > maxY) maxY = y;
        }
        return (minX, maxX, minY, maxY);
    }

    [Fact]
    public void LeftToRightGradientBandsSpanTheFullWidth()
    {
        const double width = 500, height = 50;
        byte[] pdf = Build(c => c.Page(p =>
        {
            p.Size(width, height + 20);
            p.PageBackgroundGradient(Color.Blue.Lighten5, Color.Blue.Darken4, GradientDirection.LeftToRight);
            p.Content().Text("Body");
        }));

        var (minX, maxX, _, _) = PathPointBounds(InflatedText(pdf));
        Assert.True(maxX - minX > width * 0.9,
            $"Expected gradient fill polygons to span most of the {width}pt width, but X ranged {minX:F1}..{maxX:F1}.");
    }

    [Fact]
    public void TopToBottomGradientBandsSpanTheFullHeight()
    {
        const double width = 200, height = 400;
        byte[] pdf = Build(c => c.Page(p =>
        {
            p.Size(width, height);
            p.PageBackgroundGradient(Color.Blue.Lighten5, Color.Blue.Darken4, GradientDirection.TopToBottom);
            p.Content().Text("Body");
        }));

        var (_, _, minY, maxY) = PathPointBounds(InflatedText(pdf));
        Assert.True(maxY - minY > height * 0.9,
            $"Expected gradient fill polygons to span most of the {height}pt height, but Y ranged {minY:F1}..{maxY:F1}.");
    }

    [Fact]
    public void DiagonalGradientBandsSpanBothAxes()
    {
        const double width = 300, height = 200;
        byte[] pdf = Build(c => c.Page(p =>
        {
            p.Size(width, height);
            p.PageBackgroundGradient(Color.Blue.Lighten5, Color.Blue.Darken4,
                GradientDirection.DiagonalTopLeftToBottomRight);
            p.Content().Text("Body");
        }));

        var (minX, maxX, minY, maxY) = PathPointBounds(InflatedText(pdf));
        Assert.True(maxX - minX > width * 0.9, $"X ranged {minX:F1}..{maxX:F1}, expected close to 0..{width}.");
        Assert.True(maxY - minY > height * 0.9, $"Y ranged {minY:F1}..{maxY:F1}, expected close to 0..{height}.");
    }

    [Fact]
    public void BackgroundGradientContainerDecoratorSpansItsFullBox()
    {
        // The header-band use case: a wide, short container gradient (this is the
        // exact shape that exposed the direction-vector scaling bug in Templates.Modern).
        const double pageWidth = 500;
        byte[] pdf = Build(c => c.Page(p =>
        {
            p.Size(pageWidth, 200);
            p.Margin(0);
            p.Header().BackgroundGradient(Color.Purple.Medium, Color.Indigo.Darken2, GradientDirection.LeftToRight)
                .Padding(10).Text("Banner");
            p.Content().Text("Body");
        }));

        var (minX, maxX, _, _) = PathPointBounds(InflatedText(pdf));
        Assert.True(maxX - minX > pageWidth * 0.9,
            $"Expected the header's gradient fill to span most of the {pageWidth}pt page width, but X ranged {minX:F1}..{maxX:F1}.");
    }

    // ── DecoratePage (page-level decorative artwork) ─────────────────────────

    [Fact]
    public void DecoratePageInvokesCallbackWithFinalPageDimensions()
    {
        double? seenWidth = null, seenHeight = null;
        Build(c => c.Page(p =>
        {
            p.Size(300, 500);
            p.DecoratePage(canvas =>
            {
                seenWidth  = canvas.AllocatedWidth;
                seenHeight = canvas.AllocatedHeight;
            });
            p.Content().Text("Body");
        }));

        Assert.Equal(300, seenWidth);
        Assert.Equal(500, seenHeight);
    }

    [Fact]
    public void DecoratePageThrowsOnNullCallback()
    {
        Assert.Throws<ArgumentNullException>(() =>
            Build(c => c.Page(p => p.DecoratePage(null!))));
    }

    [Fact]
    public void DecoratePageShapesAppearInContentStream()
    {
        byte[] pdf = Build(c => c.Page(p =>
        {
            p.Size(PageSize.A4);
            p.DecoratePage(canvas =>
            {
                canvas.FillCircle(50, 50, 30, Color.Blue.Medium);
                canvas.FillRoundedRect(10, 10, 100, 60, 8, Color.Grey.Lighten4);
            });
            p.Content().Text("Body");
        }));

        string text = InflatedText(pdf);
        // Both circle and rounded-rect are built from cubic Bézier arcs (PathDescriptor's
        // quarter-circle approximation / AppendRoundedRectPath) — the "c" curveto operator
        // is the structural signature that decorative artwork, not just flat rects, was drawn.
        Assert.Contains(" c\n", text);
    }

    [Fact]
    public void DecoratePageRunsBetweenBaseBackgroundAndHeader()
    {
        // The decoration must draw after the base fill (so it isn't overwritten) and
        // before the header (so header text isn't hidden underneath it).
        byte[] pdf = Build(c => c.Page(p =>
        {
            p.Size(PageSize.A4);
            p.PageColor(Color.White);
            p.DecoratePage(canvas => canvas.FillCircle(0, 0, 40, Color.Blue.Medium));
            p.Header().Text("HeaderTitleText");
            p.Content().Text("Body");
        }));

        string text = InflatedText(pdf);
        int baseFillIdx  = text.IndexOf("1.0000 1.0000 1.0000 rg", StringComparison.Ordinal); // white page fill
        int decorIdx     = text.IndexOf(" c\n", StringComparison.Ordinal);     // circle's Bézier curves
        int headerTextIdx = text.IndexOf("HeaderTitleText", StringComparison.Ordinal);

        Assert.True(baseFillIdx >= 0 && decorIdx >= 0 && headerTextIdx >= 0,
            "Expected to find the base fill, decoration curves, and header text all in the content stream.");
        Assert.True(baseFillIdx < decorIdx, "Decoration should draw after the base background fill.");
        Assert.True(decorIdx < headerTextIdx, "Header text should draw after (on top of) the page decoration.");
    }

    // ── Predefined templates still produce valid, decorated PDFs ─────────────

    [Theory]
    [MemberData(nameof(AllTemplates))]
    public void PredefinedTemplateDrawsDecorativeArtwork(PdfTemplate template, string _)
    {
        // Every predefined template now paints a full-page background and adds at
        // least one decorative shape (circle, rounded panel, frame, or accent bar).
        byte[] pdf = Build(c => c.Page(p =>
        {
            p.Size(PageSize.A4);
            p.UseTemplate(template, o => o.Title = "Title");
            p.Content().Text("Body");
        }));

        string text = InflatedText(pdf);
        Assert.True(CountOccurrences(text, " rg\n") > 1 || text.Contains(" c\n"),
            "Expected the template to paint more than a single flat color (full background + decoration).");
    }
}
