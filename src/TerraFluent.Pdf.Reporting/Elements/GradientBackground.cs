using TerraFluent.Pdf.Reporting.Core;
using TerraFluent.Pdf.Reporting.Helpers;

namespace TerraFluent.Pdf.Reporting.Elements;

/// <summary>Fills its bounds with a banded linear gradient before rendering its child.</summary>
internal sealed class GradientBackground : Element
{
    internal PdfColor Start { get; set; }
    internal PdfColor End   { get; set; }
    internal GradientDirection Direction { get; set; } = GradientDirection.TopToBottom;

    /// <summary>The inner container slot - attach child content here.</summary>
    internal Container Inner { get; } = new();

    // -- Measure ---------------------------------------------------

    internal override ElementSize Measure(double w, double h, TextStyle? defaultStyle = null,
        int totalPagesHint = DefaultTotalPagesHint) =>
        Inner.Measure(w, h, defaultStyle, totalPagesHint);

    // -- Draw ------------------------------------------------------

    internal override void DrawDecoration(DrawingContext ctx) =>
        PageBackgroundRenderer.DrawGradient(ctx.Page, ctx.X, ctx.Y, ctx.Width, ctx.Height, Start, End, Direction);

    internal override void Draw(DrawingContext ctx)
    {
        DrawDecoration(ctx);
        Inner.Draw(ctx);
    }

    internal override Element? PassthroughChild => Inner;
    internal override bool HasDecoration => true;
}
