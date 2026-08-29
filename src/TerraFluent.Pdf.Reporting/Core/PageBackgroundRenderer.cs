using TerraFluent.Pdf.Reporting.Drawing;
using TerraFluent.Pdf.Reporting.Elements;
using TerraFluent.Pdf.Reporting.Helpers;

namespace TerraFluent.Pdf.Reporting.Core;

/// <summary>
/// Renders a page or container's background: solid fill, a banded gradient
/// (no native PDF shading support exists in this library, so a linear gradient
/// is approximated with many thin filled slices), or a full-box image.
/// </summary>
internal static class PageBackgroundRenderer
{
    private const int GradientBands = 48;

    /// <summary>Draws the page-level background (image, gradient, or solid — mutually exclusive on <see cref="PageDescriptor"/>).</summary>
    internal static void Draw(PdfPage page, PageDescriptor d)
    {
        if (d.BackgroundImageData is not null)
        {
            var image = new ImageElement(d.BackgroundImageData, fit: d.BackgroundImageFit);
            var ctx = new DrawingContext { Page = page, X = 0, Y = 0, Width = d.PageWidth, Height = d.PageHeight };
            image.Draw(ctx);
        }
        else if (d.GradientStart.HasValue && d.GradientEnd.HasValue)
        {
            DrawGradient(page, 0, 0, d.PageWidth, d.PageHeight, d.GradientStart.Value, d.GradientEnd.Value, d.GradientDir);
        }
        else if (d.BackgroundColor.HasValue)
        {
            page.AddFilledRect(0, 0, d.PageWidth, d.PageHeight, d.BackgroundColor.Value);
        }

        if (d.PageDecoration is not null)
        {
            var canvas = new VectorCanvas { AllocatedWidth = d.PageWidth, AllocatedHeight = d.PageHeight };
            d.PageDecoration(canvas);
            var ctx = new DrawingContext { Page = page, X = 0, Y = 0, Width = d.PageWidth, Height = d.PageHeight };
            new CanvasElement(canvas, d.PageHeight).Draw(ctx);
        }
    }

    /// <summary>
    /// Fills the box (x, y, w, h) with a linear gradient from <paramref name="start"/> to
    /// <paramref name="end"/> along <paramref name="direction"/>, approximated as
    /// <see cref="GradientBands"/> solid-color slices perpendicular to the gradient axis.
    /// </summary>
    internal static void DrawGradient(PdfPage page, double x, double y, double w, double h,
        PdfColor start, PdfColor end, GradientDirection direction)
    {
        if (w <= 0 || h <= 0)
            return;

        // The direction vector must be scaled to the box's own dimensions, not a
        // unit vector: t(point) = (dx*px + dy*py) / (dx²+dy²) needs to reach exactly
        // 1.0 at the box's far corner. A unit vector like (0,1) only does that for a
        // 1×1 box — for a real page/header box it collapses every band into a sliver
        // near the origin, leaving the rest of the box completely unpainted.
        var (dx, dy) = direction switch
        {
            GradientDirection.LeftToRight => (w, 0.0),
            GradientDirection.DiagonalTopLeftToBottomRight => (w, h),
            _ /* TopToBottom */ => (0.0, h),
        };
        double len2 = dx * dx + dy * dy;

        // Local box corners (relative to x, y).
        var box = new List<(double X, double Y)> { (0, 0), (w, 0), (w, h), (0, h) };

        for (int i = 0; i < GradientBands; i++)
        {
            double t0 = (double)i / GradientBands;
            double t1 = (double)(i + 1) / GradientBands;

            // Keep points where t0*len2 <= dx*px+dy*py <= t1*len2, via two half-plane clips.
            var slice = ClipHalfPlane(box, -dx, -dy, -t0 * len2);
            slice = ClipHalfPlane(slice, dx, dy, t1 * len2);
            if (slice.Count < 3)
                continue;

            var color = Lerp(start, end, (t0 + t1) / 2);
            FillPolygon(page, slice, x, y, color);
        }
    }

    // Sutherland-Hodgman single-edge clip: keeps points satisfying a*px + b*py <= c.
    private static List<(double X, double Y)> ClipHalfPlane(
        List<(double X, double Y)> poly, double a, double b, double c)
    {
        var result = new List<(double X, double Y)>(poly.Count + 1);
        for (int i = 0; i < poly.Count; i++)
        {
            var cur  = poly[i];
            var prev = poly[(i - 1 + poly.Count) % poly.Count];
            double curVal  = a * cur.X  + b * cur.Y  - c;
            double prevVal = a * prev.X + b * prev.Y - c;
            bool curIn  = curVal  <= 0;
            bool prevIn = prevVal <= 0;

            if (curIn != prevIn)
            {
                double t = prevVal / (prevVal - curVal);
                result.Add((prev.X + t * (cur.X - prev.X), prev.Y + t * (cur.Y - prev.Y)));
            }
            if (curIn)
                result.Add(cur);
        }
        return result;
    }

    private static void FillPolygon(PdfPage page, List<(double X, double Y)> points, double offsetX, double offsetY, PdfColor color)
    {
        page.BeginPath(fillColor: color, strokeColor: null, lineWidth: 0, evenOdd: false);
        page.PathMoveTo(points[0].X + offsetX, points[0].Y + offsetY);
        for (int i = 1; i < points.Count; i++)
            page.PathLineTo(points[i].X + offsetX, points[i].Y + offsetY);
        page.PathClose();
        page.EndPath(fillColor: color, strokeColor: null, evenOdd: false);
    }

    private static PdfColor Lerp(PdfColor a, PdfColor b, double t) => new()
    {
        R = a.R + (b.R - a.R) * t,
        G = a.G + (b.G - a.G) * t,
        B = a.B + (b.B - a.B) * t,
    };
}
