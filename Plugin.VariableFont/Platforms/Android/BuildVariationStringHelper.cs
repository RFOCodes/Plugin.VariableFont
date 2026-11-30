#if ANDROID
namespace Plugin.VariableFont.Helpers;

public static class BuildVariationStringHelper<T> where T : BindableObject
{
   public static string Build(T source, string? fallbackFontFamily = null)
   {
      // Snap each float axis to its declared step so near-identical animation frames share one
      // TypefaceCache key (int and bool axes are already discrete).
      return VariationAxisStringBuilder.Build(Quantize(VariationAxes.Collect(source)));
   }

   private static IEnumerable<KeyValuePair<string, object?>> Quantize(KeyValuePair<string, object?>[] axes)
   {
      foreach (var axis in axes)
         yield return axis.Value is float f
            ? new KeyValuePair<string, object?>(axis.Key, AxisInfo.Quantize(axis.Key, f))
            : axis;
   }
}
#endif
