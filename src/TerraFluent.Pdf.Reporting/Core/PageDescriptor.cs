using TerraFluent.Pdf.Reporting.Elements;
using TerraFluent.Pdf.Reporting.Infra;
using TerraFluent.Pdf.Reporting.Helpers;

namespace TerraFluent.Pdf.Reporting.Core;

/// <summary>
/// Configures a single page: its size, margins, background, and the three layout slots
/// (Header, Content, Footer).
/// </summary>
public sealed class PageDescriptor
{
    // -- Internal state --------------------------------------------

    internal double PageWidth  { get; private set; } = 595.28;   // A4 default
    internal double PageHeight { get; private set; } = 841.89;

    internal double MarginTop    { get; private set; }
    internal double MarginRight  { get; private set; }
    internal double MarginBottom { get; private set; }
    internal double MarginLeft   { get; private set; }

    internal PdfColor?   BackgroundColor    { get; private set; }
    internal PdfColor?   GradientStart      { get; private set; }
    internal PdfColor?   GradientEnd        { get; private set; }
    internal GradientDirection GradientDir  { get; private set; }
    internal byte[]?     BackgroundImageData { get; private set; }
    internal ImageFit    BackgroundImageFit  { get; private set; }
    internal Action<VectorCanvas>? PageDecoration { get; private set; }
    internal TextStyle   DefaultStyle   { get; private set; } = TextStyle.Default;

    // The three slots
    internal Container HeaderSlot  { get; } = new();
    internal Container ContentSlot { get; } = new();
    internal Container FooterSlot  { get; } = new();

    /// <summary>
    /// When <c>true</c> the header is drawn only on the first PDF page produced by
    /// this descriptor; continuation pages leave the header area blank and use the
    /// extra vertical space for content.
    /// </summary>
    internal bool HeaderFirstPageOnly { get; private set; }

    internal bool IsTableOfContents { get; set; }

    // -- Page size -------------------------------------------------

    /// <summary>Sets the page dimensions using a standard size tuple (e.g. <c>PageSize.A4</c>).</summary>
    /// <exception cref="ArgumentOutOfRangeException">Width or height is zero or negative.</exception>
    public PageDescriptor Size((double Width, double Height) size)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size.Width,  nameof(size));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size.Height, nameof(size));
        PageWidth  = size.Width;
        PageHeight = size.Height;
        return this;
    }

    /// <summary>Sets the page dimensions explicitly in PDF points.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Width or height is zero or negative.</exception>
    public PageDescriptor Size(double widthPt, double heightPt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(widthPt,  nameof(widthPt));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(heightPt, nameof(heightPt));
        PageWidth  = widthPt;
        PageHeight = heightPt;
        return this;
    }

    /// <summary>Sets the page dimensions with an explicit unit.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Width or height is zero or negative.</exception>
    public PageDescriptor Size(double width, double height, Unit unit)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width,  nameof(width));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height, nameof(height));
        PageWidth  = UnitConversion.ToPoints(width,  unit);
        PageHeight = UnitConversion.ToPoints(height, unit);
        return this;
    }

    // -- Margins ---------------------------------------------------

    /// <summary>Sets equal margins on all four sides (in PDF points).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative.</exception>
    public PageDescriptor Margin(double value) =>
        Margin(value, value, value, value);

    /// <summary>Sets margins using the specified unit.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative.</exception>
    public PageDescriptor Margin(double value, Unit unit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        double pt = UnitConversion.ToPoints(value, unit);
        return Margin(pt, pt, pt, pt);
    }

    /// <summary>Sets vertical (top + bottom) and horizontal (left + right) margins in PDF points.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Any value is negative.</exception>
    public PageDescriptor MarginVertical(double vertical)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(vertical);
        return Margin(vertical, MarginRight, vertical, MarginLeft);
    }

    /// <exception cref="ArgumentOutOfRangeException">Any value is negative.</exception>
    public PageDescriptor MarginHorizontal(double horizontal)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(horizontal);
        return Margin(MarginTop, horizontal, MarginBottom, horizontal);
    }

    /// <summary>Sets all four margins individually in PDF points.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Any margin value is negative.</exception>
    public PageDescriptor Margin(double top, double right, double bottom, double left)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(top,    nameof(top));
        ArgumentOutOfRangeException.ThrowIfNegative(right,  nameof(right));
        ArgumentOutOfRangeException.ThrowIfNegative(bottom, nameof(bottom));
        ArgumentOutOfRangeException.ThrowIfNegative(left,   nameof(left));
        MarginTop    = top;
        MarginRight  = right;
        MarginBottom = bottom;
        MarginLeft   = left;
        return this;
    }

    // -- Page colour / gradient / image background ------------------
    //
    // The three background modes (solid, gradient, image) are mutually
    // exclusive: whichever is set last wins, and clears the other two —
    // the same last-call-wins semantics every other single-value setter
    // on this class already has.

    /// <summary>Fills the page background with the given hex colour.</summary>
    /// <exception cref="ArgumentException"><paramref name="hexColor"/> is null or whitespace.</exception>
    public PageDescriptor PageColor(string hexColor)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hexColor);
        BackgroundColor     = PdfColor.FromHex(hexColor);
        GradientStart       = null;
        GradientEnd         = null;
        BackgroundImageData = null;
        return this;
    }

    /// <summary>
    /// Fills the page background with a linear gradient, approximated as many thin
    /// solid-color bands (this library has no native PDF shading support).
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="startHexColor"/> or <paramref name="endHexColor"/> is null or whitespace.</exception>
    public PageDescriptor PageBackgroundGradient(string startHexColor, string endHexColor,
        GradientDirection direction = GradientDirection.TopToBottom)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(startHexColor);
        ArgumentException.ThrowIfNullOrWhiteSpace(endHexColor);
        GradientStart       = PdfColor.FromHex(startHexColor);
        GradientEnd         = PdfColor.FromHex(endHexColor);
        GradientDir         = direction;
        BackgroundColor     = null;
        BackgroundImageData = null;
        return this;
    }

    /// <summary>Fills the page background edge-to-edge with an image loaded from a file.</summary>
    /// <exception cref="ArgumentException"><paramref name="filePath"/> is null or whitespace.</exception>
    /// <exception cref="NotSupportedException">The data is neither PNG nor JPEG.</exception>
    public PageDescriptor PageBackgroundImage(string filePath, ImageFit fit = ImageFit.Cover)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        return PageBackgroundImage(File.ReadAllBytes(filePath), fit);
    }

    /// <summary>Fills the page background edge-to-edge with raw PNG or JPEG image bytes.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="imageData"/> is <c>null</c>.</exception>
    /// <exception cref="NotSupportedException">The data is neither PNG nor JPEG.</exception>
    public PageDescriptor PageBackgroundImage(byte[] imageData, ImageFit fit = ImageFit.Cover)
    {
        ArgumentNullException.ThrowIfNull(imageData);
        BackgroundImageData = imageData;
        BackgroundImageFit  = fit;
        BackgroundColor     = null;
        GradientStart       = null;
        GradientEnd         = null;
        return this;
    }

    // -- Page decoration ---------------------------------------------

    /// <summary>
    /// Draws arbitrary vector artwork (shapes, curves, panels) as a layer over the
    /// page's solid/gradient/image background and under the header/content/footer
    /// slots — the mechanism the predefined templates use for wave banners,
    /// content panels, and accent shapes. Coordinates are page-relative,
    /// top-left origin, spanning the full page regardless of margins.
    /// <para>
    /// The callback runs when the page is rendered, so it always sees the page's
    /// final dimensions — but geometry you compute elsewhere in the same
    /// configuration call (e.g. matching <see cref="Margin(double, double, double, double)"/>
    /// to a panel this draws) needs <see cref="Size(double, double)"/> called first,
    /// same as any other size-dependent page configuration.
    /// </para>
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="draw"/> is <c>null</c>.</exception>
    public PageDescriptor DecoratePage(Action<VectorCanvas> draw)
    {
        ArgumentNullException.ThrowIfNull(draw);
        PageDecoration = draw;
        return this;
    }

    // -- Default text style ----------------------------------------

    /// <summary>Applies a transformation to the page-wide default text style.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="configure"/> is <c>null</c>.</exception>
    public PageDescriptor DefaultTextStyle(Func<TextStyle, TextStyle> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        DefaultStyle = configure(DefaultStyle);
        return this;
    }

    // -- Layout slots ----------------------------------------------

    /// <summary>Returns the header container slot.</summary>
    public IContainer Header()  => HeaderSlot;

    /// <summary>Returns the main content container slot.</summary>
    public IContainer Content() => ContentSlot;

    /// <summary>Returns the footer container slot.</summary>
    public IContainer Footer()  => FooterSlot;

    /// <summary>
    /// Restricts the header to the first PDF page of this descriptor only.
    /// Continuation pages produced by content overflow or explicit page-breaks
    /// will not draw the header, and the space it would have occupied becomes
    /// available for content.
    /// </summary>
    public PageDescriptor HeaderOnFirstPageOnly()
    {
        HeaderFirstPageOnly = true;
        return this;
    }
}
