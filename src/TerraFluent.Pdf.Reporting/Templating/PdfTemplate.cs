using TerraFluent.Pdf.Reporting.Core;

namespace TerraFluent.Pdf.Reporting.Templating;

/// <summary>
/// A reusable page template: given a <see cref="PageDescriptor"/> and
/// <see cref="TemplateOptions"/>, configures the page's background, header,
/// footer, margins, and default text style. Apply one of the predefined
/// templates in <see cref="Templates"/>, or build a fully custom one with
/// <see cref="Create"/> using the same public fluent API a hand-written page
/// already uses.
/// </summary>
/// <example>
/// <code>
/// var brandTemplate = PdfTemplate.Create((page, opts) =>
/// {
///     page.PageColor(Color.White);
///     page.Header().Background(opts.AccentColor).Padding(16)
///         .Text(opts.Title ?? "").Bold().FontSize(20).FontColor(Color.White);
///     page.Footer().AlignCenter().Text(t => t.CurrentPageNumber());
/// });
///
/// page.UseTemplate(brandTemplate, opts => opts.Title = "Custom Report");
/// </code>
/// </example>
public sealed class PdfTemplate
{
    private readonly Action<PageDescriptor, TemplateOptions> _apply;

    private PdfTemplate(Action<PageDescriptor, TemplateOptions> apply) => _apply = apply;

    /// <summary>Defines a template from a page-configuration callback.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="apply"/> is <c>null</c>.</exception>
    public static PdfTemplate Create(Action<PageDescriptor, TemplateOptions> apply)
    {
        ArgumentNullException.ThrowIfNull(apply);
        return new PdfTemplate(apply);
    }

    internal void Apply(PageDescriptor page, TemplateOptions options) => _apply(page, options);
}
