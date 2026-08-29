using TerraFluent.Pdf.Reporting.Core;

namespace TerraFluent.Pdf.Reporting.Templating;

/// <summary>Applies a <see cref="PdfTemplate"/> to a <see cref="PageDescriptor"/>.</summary>
public static class PageDescriptorTemplateExtensions
{
    /// <summary>
    /// Configures this page's background, header, footer, margins, and default text
    /// style from <paramref name="template"/>. Call before adding your own content via
    /// <c>page.Content()</c> — a template never touches the content slot.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="template"/> is <c>null</c>.</exception>
    public static PageDescriptor UseTemplate(this PageDescriptor page, PdfTemplate template,
        Action<TemplateOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(template);
        var options = new TemplateOptions();
        configure?.Invoke(options);
        template.Apply(page, options);
        return page;
    }
}
