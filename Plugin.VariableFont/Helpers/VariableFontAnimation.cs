using System.Runtime.CompilerServices;

namespace Plugin.VariableFont;

/// <summary>
/// Animates a VariableFont axis property (Weight, Width, Grade, ...) with MAUI's animation system.
/// </summary>
/// <example>
/// <code>
/// await label.AnimateVariableFontAsync(VariableFont.WeightProperty, 100, 900, 600, Easing.CubicInOut);
/// await page.AnimateVariableFontAsync(icon, VariableFont.FillProperty, 0, 1); // a FontImageSource
/// </code>
/// </example>
public static class VariableFontAnimationExtensions
{
   /// <summary>Animates <paramref name="property"/> on <paramref name="view"/> from one value to another.</summary>
   /// <returns><c>true</c> if the animation was cancelled, like MAUI's view animations (FadeTo, ScaleTo, ...).</returns>
   public static Task<bool> AnimateVariableFontAsync(
      this VisualElement view,
      BindableProperty property,
      double from,
      double to,
      uint length = 250,
      Easing? easing = null) =>
      AnimateVariableFontAsync(view, view, property, from, to, length, easing);

   /// <summary>
   /// Animates <paramref name="property"/> on any element (for example a <see cref="FontImageSource"/>
   /// or a <see cref="Span"/>), driven by <paramref name="owner"/>'s animation clock.
   /// </summary>
   public static Task<bool> AnimateVariableFontAsync(
      this IAnimatable owner,
      BindableObject target,
      BindableProperty property,
      double from,
      double to,
      uint length = 250,
      Easing? easing = null)
   {
      ArgumentNullException.ThrowIfNull(owner);
      ArgumentNullException.ThrowIfNull(target);
      var convert = Converter(property);

      var completion = new TaskCompletionSource<bool>();
      var animation = new Animation(v => target.SetValue(property, convert(v)), from, to, easing);
      animation.Commit(owner, AnimationName(target, property), 16, length,
         finished: (_, cancelled) => completion.TrySetResult(cancelled));
      return completion.Task;
   }

   /// <summary>Stops an animation started by <c>AnimateVariableFontAsync</c>, keeping the current value.</summary>
   public static void CancelVariableFontAnimation(this IAnimatable owner, BindableObject target, BindableProperty property) =>
      owner.AbortAnimation(AnimationName(target, property));

   /// <inheritdoc cref="CancelVariableFontAnimation(IAnimatable, BindableObject, BindableProperty)"/>
   public static void CancelVariableFontAnimation(this VisualElement view, BindableProperty property) =>
      CancelVariableFontAnimation(view, view, property);

   internal static string AnimationName(BindableObject target, BindableProperty property) =>
      $"VariableFont.{property.PropertyName}.{RuntimeHelpers.GetHashCode(target)}";

   // Converts the animated double to the property's own type (axes are float?, int?, bool?, double?,
   // or object for Weight / Width).
   internal static Func<double, object?> Converter(BindableProperty property)
   {
      if (property.DeclaringType != typeof(VariableFont))
         throw new ArgumentException("Only VariableFont properties can be animated with this method.", nameof(property));

      var type = Nullable.GetUnderlyingType(property.ReturnType) ?? property.ReturnType;
      if (type == typeof(object) || type == typeof(float)) return v => (float)v;
      if (type == typeof(int)) return v => (int)Math.Round(v);
      if (type == typeof(double)) return v => v;
      if (type == typeof(bool)) return v => v >= 0.5;
      throw new ArgumentException($"VariableFont.{property.PropertyName} is not a numeric axis.", nameof(property));
   }
}
