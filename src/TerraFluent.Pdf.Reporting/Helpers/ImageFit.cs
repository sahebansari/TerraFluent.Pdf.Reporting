namespace TerraFluent.Pdf.Reporting.Helpers;

/// <summary>How an image is scaled to fill its box.</summary>
public enum ImageFit
{
    /// <summary>
    /// Scales the image down (preserving aspect ratio) so it fits entirely within the
    /// box, without cropping. The library's default for inline images
    /// (<c>.Image(...)</c>); may leave gaps on one axis.
    /// </summary>
    Contain,

    /// <summary>Stretches the image to exactly fill the box, ignoring aspect ratio.</summary>
    Stretch,

    /// <summary>
    /// Scales the image up uniformly (preserving aspect ratio) until both axes are
    /// covered, cropping any overflow. Overflow on a full-page background falls
    /// outside the page's MediaBox and is naturally invisible.
    /// </summary>
    Cover,
}
