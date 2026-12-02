#if IOS || MACCATALYST
using System;
using System.Runtime.InteropServices;
using CoreGraphics;
using Foundation;
using Microsoft.Maui.Controls;
using Plugin.VariableFont.Helpers;
using UIKit;

namespace Plugin.VariableFont;

public static class GlyphHelper
{
    public static UIImage? RenderVariableGlyph(
        string glyph,
        string? fontFamily,
        UIColor color,
        NFloat scale,
        FontImageSource source,
        double? sizeOverride = null,
        bool useVariableFontSize = true)
    {
        var vfSize = VariableFont.GetFontSize(source);
        var effectiveSize = sizeOverride is > 0
            ? sizeOverride.Value
            : useVariableFontSize && vfSize is > 0 ? vfSize.Value : source.Size > 0 ? source.Size : 14;
        var size = (NFloat)effectiveSize;

        var fontName = ResolvePostScriptName(fontFamily) ?? "-apple-system";
        var descriptor = UIFontDescriptor
            .FromName(fontName, size)
            .CreateWithAttributes(new NSDictionary(BuildVariationHelper<FontImageSource>.VariationKey, BuildVariationHelper<FontImageSource>.BuildVariationSettings(source)));

        // A descriptor UIKit cannot resolve gives no font: draw the glyph without the variations rather than fail.
        var font = UIFont.FromDescriptor(descriptor, size)
            ?? UIFont.FromName(fontName, size)
            ?? UIFont.SystemFontOfSize(size);

        return RenderGlyph(glyph, font, color, size, scale);
    }

    private static UIImage? RenderGlyph(string glyph, UIFont font, UIColor color, NFloat size, NFloat scale)
    {
        if (string.IsNullOrEmpty(glyph))
            return null;
        
        var imageSize = new CGSize(size, size);

        var format = new UIGraphicsImageRendererFormat { Scale = scale, Opaque = false };
        var renderer = new UIGraphicsImageRenderer(imageSize, format);

        var attributes = new UIStringAttributes
        {
            Font = font,
            ForegroundColor = color
        };

        var nsGlyph = (NSString)glyph;
        var textSize = nsGlyph.GetSizeUsingAttributes(attributes);

        var point = new CGPoint(
            (imageSize.Width - textSize.Width) / 2,
            (imageSize.Height - textSize.Height) / 2);

        return renderer.CreateImage(_ => nsGlyph.DrawString(point, attributes));
    }

    // Same resolution as every other control (CTFont.GetUIFont), instead of a loose substring match
    // over every installed face, which could pick an unrelated font whose name contains the alias.
    private static string? ResolvePostScriptName(string? alias)
    {
        if (string.IsNullOrEmpty(alias)) return null;
        return CTFont.GetUIFont(alias, 16)?.Name ?? alias;
    }
}
#endif
