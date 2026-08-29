using TerraFluent.Pdf.Reporting.Core;
using TerraFluent.Pdf.Reporting.Helpers;
using TerraFluent.Pdf.Reporting.Templating;

namespace TerraFluent.Pdf.Reporting.Sample.Samples;

// =============================================================================
//  16. TEMPLATE SHOWCASE
//
//  Generates one PDF per predefined template (Corporate, Modern, Minimal,
//  Elegant, Cover) plus a combined "Cover + Corporate" multi-page example
//  showing how two templates compose across two doc.Page(...) calls.
//
//  Shows: Templates.*, TemplateOptions, PageDescriptor.UseTemplate,
//         PageBackgroundGradient, BackgroundGradient, PageBackgroundImage.
// =============================================================================
internal static class TemplateShowcase
{
    internal static void Generate(string path, string logoPath)
    {
        string dir = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(dir);

        GenerateSingleTemplatePage(Path.Combine(dir, "16a_template_corporate.pdf"), Templates.Corporate, logoPath,
            "Corporate", "Quarterly Business Review", "Prepared for the Board of Directors", Color.Blue.Darken2);

        GenerateSingleTemplatePage(Path.Combine(dir, "16b_template_modern.pdf"), Templates.Modern, logoPath,
            "Modern", "Product Launch Brief", "Q3 2026 Go-To-Market Plan", Color.Purple.Medium);

        GenerateSingleTemplatePage(Path.Combine(dir, "16c_template_minimal.pdf"), Templates.Minimal, logoPath,
            "Minimal", "Research Notes", "Internal draft — not for distribution", Color.BlueGrey.Darken2);

        GenerateSingleTemplatePage(Path.Combine(dir, "16d_template_elegant.pdf"), Templates.Elegant, logoPath,
            "Elegant", "Certificate of Completion", "Awarded for outstanding contribution", Color.Amber.Darken2);

        GenerateSingleTemplatePage(Path.Combine(dir, "16e_template_cover.pdf"), Templates.Cover, logoPath,
            "Cover", "Annual Report 2026", "Building for the next decade", Color.Teal.Darken2);

        GenerateCombinedCoverAndBody(path, logoPath);

        Console.WriteLine($"  [16] Template showcase     -> {dir}\\16a-f_template_*.pdf");
    }

    private static void GenerateSingleTemplatePage(string path, PdfTemplate template, string logoPath,
        string label, string title, string subtitle, string accent)
    {
        PdfDocument.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSize.A4);
                page.UseTemplate(template, o =>
                {
                    o.Title          = title;
                    o.Subtitle       = subtitle;
                    o.AccentColor    = accent;
                    o.LogoPath       = logoPath;
                    o.FooterText     = $"{label} template — TerraFluent.Pdf.Reporting";
                });

                page.Content().Padding(30).Column(col =>
                {
                    col.Spacing(10);
                    col.Item().Text($"This page was generated with Templates.{label}.").Bold();
                    col.Item().Text(
                        "Everything above and below this paragraph — background, header band, " +
                        "accent rule, and footer — came from a single UseTemplate(...) call. " +
                        "Only this content block was written by hand.").Justify();
                });
            });
        }).PublishPdf(path);
    }

    private static void GenerateCombinedCoverAndBody(string path, string logoPath)
    {
        PdfDocument.Create(doc =>
        {
            // Page 1: a Cover-templated title page.
            doc.Page(page =>
            {
                page.Size(PageSize.A4);
                page.UseTemplate(Templates.Cover, o =>
                {
                    o.Title       = "Annual Report 2026";
                    o.Subtitle    = "Building for the next decade";
                    o.AccentColor = Color.Indigo.Medium;
                });
            });

            // Page 2+: a Corporate-templated body, continuing in the same document.
            doc.Page(page =>
            {
                page.Size(PageSize.A4);
                page.UseTemplate(Templates.Corporate, o =>
                {
                    o.Title       = "Annual Report 2026";
                    o.Subtitle    = "Financial & Operational Summary";
                    o.AccentColor = Color.Indigo.Medium;
                    o.LogoPath    = logoPath;
                    o.FooterText  = "Combined cover + body example";
                });

                page.Content().Padding(30).Column(col =>
                {
                    col.Spacing(10);
                    col.Item().Text("A cover template and a body template composed in one document.").Bold();
                    col.Item().Text(
                        "Each call to doc.Page(...) gets its own template, so a full-bleed gradient " +
                        "cover page and a plain, readable report body can live side by side in the " +
                        "same PDF.").Justify();
                });
            });
        }).PublishPdf(path);
    }
}
