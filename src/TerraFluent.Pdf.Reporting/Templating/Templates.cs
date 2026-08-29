using TerraFluent.Pdf.Reporting.Core;
using TerraFluent.Pdf.Reporting.Helpers;
using TerraFluent.Pdf.Reporting.Infra;

namespace TerraFluent.Pdf.Reporting.Templating;

/// <summary>
/// A gallery of predefined, professionally-styled <see cref="PdfTemplate"/>s.
/// Apply one with <c>page.UseTemplate(Templates.Corporate, opts => ...)</c> to
/// instantly get a branded background, header, and footer — then add your own
/// content into <c>page.Content()</c> as usual. See <see cref="TemplateOptions"/>
/// for what each template can be customized with, and <see cref="PdfTemplate.Create"/>
/// to build a fully custom template.
/// </summary>
public static class Templates
{
    /// <summary>
    /// A light brand-tinted page (no plain-white gap anywhere) with a solid accent
    /// header band carrying the logo and title/subtitle, and a pair of ribbon
    /// sweeps bleeding off the bottom edge; footer with page numbers and optional
    /// footer text. General-purpose template for reports, invoices, and profiles.
    /// </summary>
    public static PdfTemplate Corporate { get; } = PdfTemplate.Create((page, o) =>
    {
        page.PageColor(LightenHex(o.AccentColor, 0.94));
        // Bottom margin lifts the footer clear of the ribbon sweep below it.
        page.Margin(0, 0, 54, 0);
        page.DefaultTextStyle(s => s.FontSize(11));

        page.DecoratePage(canvas =>
        {
            double w = canvas.AllocatedWidth, h = canvas.AllocatedHeight;
            // A pale sweep with the brand arc riding on top of it, bleeding off the
            // bottom edge below the footer — the page's one flourish, so the header
            // band stays the focal point.
            Ribbon(canvas, -40, h * 0.955, w * 0.34, h * 1.015, w * 0.66, h * 0.945, w + 40, h * 0.985,
                LightenHex(o.AccentColor, 0.74), 30);
            Ribbon(canvas, -40, h * 0.995, w * 0.30, h * 0.965, w * 0.70, h * 1.030, w + 40, h * 0.975,
                o.AccentColor, 12);
        });

        page.Header().Column(col =>
        {
            col.Item().Background(o.AccentColor).Padding(16).Row(row =>
            {
                AddLogo(row.ConstantItem(48).AlignMiddle(), o, 44);
                row.RelativeItem().PaddingLeft(12).AlignMiddle().Column(c =>
                {
                    c.Item().Text(o.Title ?? string.Empty).Bold().FontSize(20).FontColor(Color.White);
                    if (!string.IsNullOrWhiteSpace(o.Subtitle))
                        c.Item().PaddingTop(2).Text(o.Subtitle).FontSize(11).FontColor(Color.White);
                });
            });
            col.Item().LineHorizontal(3, o.AccentColor);
        });

        BuildStandardFooter(page, o);
    });

    /// <summary>
    /// A near-white page organized by a full-bleed, two-tone accent rail down the
    /// left edge (the page's one persistent structural element) with a quiet
    /// dot-grid texture in the bottom-right corner. Logo, title, subtitle, body,
    /// and footer all sit in one clean column to the rail's right. A restrained,
    /// editorial-tech look — the least ornamented of the decorative templates.
    /// </summary>
    public static PdfTemplate Modern { get; } = PdfTemplate.Create((page, o) =>
    {
        string secondary = o.SecondaryColor ?? DarkenHex(o.AccentColor, 0.35);
        page.PageColor(LightenHex(o.AccentColor, 0.97));
        page.DefaultTextStyle(s => s.FontSize(11));

        // The rail is `railW` wide; the left margin clears it with a clean gutter
        // so body content in Content() never sits on top of it.
        const double railW = 12, gutter = 46;
        page.Margin(60, railW + gutter, 60, 50);

        page.DecoratePage(canvas =>
        {
            double w = canvas.AllocatedWidth, h = canvas.AllocatedHeight;

            // Full-bleed, two-tone rail — the page's organizing element. The
            // color split sits roughly where the header ends, so the shift reads
            // as "identity block" (top) vs. "body" (bottom) rather than arbitrary.
            double split = h * 0.24;
            canvas.FillRect(-4, -4, railW + 4, split + 4, o.AccentColor);
            canvas.FillRect(-4, split, railW + 4, h - split + 8, secondary);

            // A quiet dot-grid anchored above the footer, near the bottom-right
            // corner — the only other ornament, so the rail stays the focal
            // point. Anchored well clear of the footer band so it never runs
            // into the page-number text.
            string dotColor = LightenHex(o.AccentColor, 0.62);
            const double spacing = 15, dotRadius = 1.6;
            const int cols = 6, rows = 5;
            double gridBottom = h - 96;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    canvas.FillCircle(w - 22 - c * spacing, gridBottom - r * spacing, dotRadius, dotColor);
        });

        page.Header().Column(col =>
        {
            col.Item().Row(row =>
            {
                AddLogo(row.ConstantItem(44).AlignMiddle(), o, 40);
                row.RelativeItem().PaddingLeft(16).AlignMiddle().Column(c =>
                {
                    c.Item().Text(o.Title ?? string.Empty).Bold().FontSize(25).FontColor(o.AccentColor);
                    if (!string.IsNullOrWhiteSpace(o.Subtitle))
                        c.Item().PaddingTop(3).Text(o.Subtitle).FontSize(11).FontColor(Color.Grey.Darken2);
                });
            });
            // A short accent tick under the title, not a full-width rule — the
            // rail already carries the page's continuous accent line.
            col.Item().PaddingTop(12).Row(row =>
            {
                row.ConstantItem(46).LineHorizontal(3, o.AccentColor);
                row.RelativeItem();
            });
        });

        BuildStandardFooter(page, o);
    });

    /// <summary>
    /// No header band — a small title over a thin top rule, generous margins, a
    /// single pale arc grazing the bottom-right corner, and a page-number-only
    /// footer. An editorial/whitepaper look.
    /// </summary>
    public static PdfTemplate Minimal { get; } = PdfTemplate.Create((page, o) =>
    {
        page.PageColor(Color.White);
        page.Margin(3, Unit.Centimetre);
        page.DefaultTextStyle(s => s.FontSize(11).FontColor(Color.Grey.Darken3));

        page.DecoratePage(canvas =>
        {
            double w = canvas.AllocatedWidth, h = canvas.AllocatedHeight;
            // A single pale arc grazing the bottom-right corner — the only ornament,
            // so the deliberately austere look stays intact.
            Ribbon(canvas, w * 0.58, h + 24, w * 0.92, h * 0.985, w * 1.02, h * 0.93, w + 24, h * 0.82,
                LightenHex(o.AccentColor, 0.74), 12);
        });

        page.Header().Column(col =>
        {
            col.Item().LineHorizontal(1.5, o.AccentColor);
            if (!string.IsNullOrWhiteSpace(o.Title))
                col.Item().PaddingTop(8).Text(o.Title).Bold().FontSize(13).FontColor(Color.Grey.Darken4);
            if (!string.IsNullOrWhiteSpace(o.Subtitle))
                col.Item().PaddingTop(2).Text(o.Subtitle).FontSize(9).FontColor(Color.Grey.Medium);
        });

        if (o.ShowPageNumbers)
        {
            page.Footer().AlignCenter().Text(t =>
            {
                t.CurrentPageNumber().FontSize(9).FontColor(Color.Grey.Medium);
            });
        }
    });

    /// <summary>
    /// A soft page-wide tint of the accent color inside a classic double-rule
    /// frame, with a serif title framed by its own horizontal rules and a refined
    /// footer. A formal proposal/certificate look.
    /// </summary>
    public static PdfTemplate Elegant { get; } = PdfTemplate.Create((page, o) =>
    {
        page.PageColor(LightenHex(o.AccentColor, 0.9));
        // Margins keep the header rules and footer clear of the frame drawn below;
        // without them both would run straight through it at the page edges.
        page.Margin(52);
        page.DefaultTextStyle(s => s.FontFamily("Times").FontSize(11));

        page.DecoratePage(canvas =>
        {
            double w = canvas.AllocatedWidth, h = canvas.AllocatedHeight;
            // Classic double rule: a heavier outer frame with a hairline companion
            // set just inside it — the standard certificate/diploma treatment.
            canvas.StrokeRoundedRect(20, 20, w - 40, h - 40, 4, o.AccentColor, 2.5);
            canvas.StrokeRoundedRect(28, 28, w - 56, h - 56, 3,
                LightenHex(o.AccentColor, 0.45), 0.75);
        });

        page.Header().PaddingBottom(14).Column(col =>
        {
            col.Item().LineHorizontal(0.75, o.AccentColor);
            col.Item().PaddingVertical(10).AlignCenter()
               .Text(o.Title ?? string.Empty).Bold().FontSize(22).FontColor(o.AccentColor);
            if (!string.IsNullOrWhiteSpace(o.Subtitle))
                col.Item().AlignCenter().Text(o.Subtitle).Italic().FontSize(11).FontColor(Color.Grey.Darken2);
            col.Item().PaddingTop(10).LineHorizontal(0.75, o.AccentColor);
        });

        BuildStandardFooter(page, o);
    });

    /// <summary>
    /// Full-bleed diagonal gradient page background with ribbon sweeps framing the
    /// top and bottom edges and a large centered title and
    /// subtitle, styled for cover pages and section dividers rather than body-heavy
    /// content — text sits directly on the gradient, so pair this with a plain-body
    /// template on a following page for the rest of the document (call
    /// <c>doc.Page(...)</c> once per template).
    /// </summary>
    public static PdfTemplate Cover { get; } = PdfTemplate.Create((page, o) =>
    {
        string secondary = o.SecondaryColor ?? DarkenHex(o.AccentColor, 0.4);
        page.PageBackgroundGradient(o.AccentColor, secondary, GradientDirection.DiagonalTopLeftToBottomRight);
        page.Margin(3, Unit.Centimetre);
        page.DefaultTextStyle(s => s.FontColor(Color.White));

        page.DecoratePage(canvas =>
        {
            double w = canvas.AllocatedWidth, h = canvas.AllocatedHeight;
            // Ribbons frame the title from above and below without crossing it:
            // the top pair stays inside the first 16% of the page, the bottom pair
            // below 78%, leaving the centre band clear for large white type.
            Ribbon(canvas, -40, h * 0.155, w * 0.26, h * 0.010, w * 0.60, h * -0.055, w + 40, h * 0.050,
                LightenHex(o.AccentColor, 0.52), 30);
            Ribbon(canvas, -40, h * 0.055, w * 0.22, h * -0.030, w * 0.62, h * -0.090, w + 40, h * -0.010,
                DarkenHex(secondary, 0.30), 18);

            Ribbon(canvas, -40, h * 0.870, w * 0.30, h * 0.980, w * 0.66, h * 1.020, w + 40, h * 0.900,
                DarkenHex(secondary, 0.28), 34);
            Ribbon(canvas, -40, h * 0.965, w * 0.34, h * 1.045, w * 0.70, h * 0.985, w + 40, h * 1.010,
                LightenHex(o.AccentColor, 0.45), 16);
        });

        page.Header().Padding(40).AlignCenter().Column(col =>
        {
            col.Spacing(10);
            if (!string.IsNullOrWhiteSpace(o.Title))
                col.Item().AlignCenter().Text(o.Title).Bold().FontSize(36).FontColor(Color.White);
            if (!string.IsNullOrWhiteSpace(o.Subtitle))
                col.Item().AlignCenter().Text(o.Subtitle).FontSize(16).FontColor(Color.White);
        });

        if (o.ShowPageNumbers)
        {
            page.Footer().AlignCenter().Text(t =>
            {
                t.CurrentPageNumber().FontSize(9).FontColor(Color.White);
            });
        }
    });

    // -- Shared building blocks --------------------------------------

    /// <summary>
    /// Draws one sweeping decorative ribbon: a single cubic Bézier stroked at
    /// <paramref name="thickness"/>.
    /// <para>
    /// A wide stroke along a curve is what gives the ribbon its shape — the two
    /// edges of the band are the stroke's own offsets, so no offset-curve geometry
    /// has to be computed. Callers push the end points past the page edges so the
    /// band always bleeds off cleanly instead of showing PDF's default flat cap.
    /// </para>
    /// </summary>
    private static void Ribbon(VectorCanvas canvas,
        double x0, double y0, double cx1, double cy1, double cx2, double cy2, double x1, double y1,
        string hexColor, double thickness) =>
        canvas.Path(p => p
            .MoveTo(x0, y0)
            .CurveTo(cx1, cy1, cx2, cy2, x1, y1)
            .Stroke(hexColor, thickness));

    private static void BuildStandardFooter(PageDescriptor page, TemplateOptions o)
    {
        page.Footer().Padding(16).Row(row =>
        {
            row.RelativeItem().Text(o.FooterText ?? string.Empty).FontSize(9).FontColor(Color.Grey.Darken1);

            if (o.ShowPageNumbers)
            {
                row.RelativeItem().AlignRight().Text(t =>
                {
                    t.Span("Page ").FontSize(9).FontColor(Color.Grey.Darken1);
                    t.CurrentPageNumber().FontSize(9).FontColor(Color.Grey.Darken1);
                    t.Span(" / ").FontSize(9).FontColor(Color.Grey.Darken1);
                    t.TotalPages().FontSize(9).FontColor(Color.Grey.Darken1);
                });
            }
        });
    }

    private static void AddLogo(IContainer container, TemplateOptions o, double width)
    {
        if (!string.IsNullOrWhiteSpace(o.LogoPath) && File.Exists(o.LogoPath))
            container.Image(o.LogoPath, width);
        else if (o.LogoBytes is { Length: > 0 })
            container.Image(o.LogoBytes, width);
    }

    /// <summary>Blends a hex color toward white by <paramref name="factor"/> (0-1) — a lighter tint.</summary>
    private static string LightenHex(string hex, double factor) => MixHex(hex, Color.White, factor);

    /// <summary>Blends a hex color toward black by <paramref name="factor"/> (0-1) — a darker shade.</summary>
    private static string DarkenHex(string hex, double factor) => MixHex(hex, Color.Black, factor);

    private static string MixHex(string hex, string towardHex, double factor)
    {
        var a = PdfColor.FromHex(hex);
        var b = PdfColor.FromHex(towardHex);
        byte r = (byte)Math.Round((a.R + (b.R - a.R) * factor) * 255);
        byte g = (byte)Math.Round((a.G + (b.G - a.G) * factor) * 255);
        byte bl = (byte)Math.Round((a.B + (b.B - a.B) * factor) * 255);
        return $"#{r:X2}{g:X2}{bl:X2}";
    }
}
