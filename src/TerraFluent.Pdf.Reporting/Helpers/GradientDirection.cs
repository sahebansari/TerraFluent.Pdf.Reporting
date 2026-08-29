namespace TerraFluent.Pdf.Reporting.Helpers;

/// <summary>Axis a gradient background transitions along.</summary>
public enum GradientDirection
{
    /// <summary>Start color at the top, end color at the bottom.</summary>
    TopToBottom,

    /// <summary>Start color at the left, end color at the right.</summary>
    LeftToRight,

    /// <summary>Start color at the top-left corner, end color at the bottom-right corner.</summary>
    DiagonalTopLeftToBottomRight,
}
