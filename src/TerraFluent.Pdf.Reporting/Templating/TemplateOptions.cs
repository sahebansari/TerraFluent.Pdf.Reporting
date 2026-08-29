using TerraFluent.Pdf.Reporting.Helpers;

namespace TerraFluent.Pdf.Reporting.Templating;

/// <summary>
/// Branding and content values a <see cref="PdfTemplate"/> uses to build its
/// header, footer, and background. Pass a configuration callback to
/// <c>PageDescriptor.UseTemplate(...)</c> to set these for a single page.
/// </summary>
/// <example>
/// <code>
/// page.UseTemplate(Templates.Corporate, opts =>
/// {
///     opts.Title         = "Q3 Financial Report";
///     opts.Subtitle       = "Prepared for the Board of Directors";
///     opts.AccentColor    = Color.Teal.Darken2;
///     opts.LogoPath        = "logo.png";
///     opts.FooterText     = "Confidential — Acme Inc.";
/// });
/// </code>
/// </example>
public sealed class TemplateOptions
{
    /// <summary>Main title shown in the template's header (or, for cover-style templates, centered on the page).</summary>
    public string? Title { get; set; }

    /// <summary>Secondary line shown under <see cref="Title"/>.</summary>
    public string? Subtitle { get; set; }

    /// <summary>Primary brand color (hex), used for header bands, accent rules, and gradients. Defaults to a neutral blue.</summary>
    public string AccentColor { get; set; } = Color.Blue.Darken2;

    /// <summary>
    /// Secondary color (hex) used by gradient-based templates as the gradient's end color.
    /// Defaults to a darker shade of <see cref="AccentColor"/> when not set.
    /// </summary>
    public string? SecondaryColor { get; set; }

    /// <summary>Path to a logo image (PNG/JPEG) shown in the header. Ignored when the file does not exist.</summary>
    public string? LogoPath { get; set; }

    /// <summary>Raw logo image bytes (PNG/JPEG), used instead of <see cref="LogoPath"/> when set.</summary>
    public byte[]? LogoBytes { get; set; }

    /// <summary>Whether the footer shows "Page X of Y". Defaults to <c>true</c>.</summary>
    public bool ShowPageNumbers { get; set; } = true;

    /// <summary>Optional extra text shown in the footer alongside the page number.</summary>
    public string? FooterText { get; set; }
}
