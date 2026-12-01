#if ANDROID
using System.Reflection;
using System.Runtime.CompilerServices;
using Android.Widget;
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static partial class CustomPickerHandler
{
   private static readonly Action<IPickerHandler, Picker> _apply =
      HandlerMapper.Register<IPicker, IPickerHandler, Picker>(
         Microsoft.Maui.Handlers.PickerHandler.Mapper,
         "VariablePickerSettings",
         h =>
         {
            HookDialog(h);
            return h.PlatformView as TextView;
         });

   private static readonly ConditionalWeakTable<Android.Views.View, object> _hooked = new();
   private static FieldInfo? _dialogField;

   // Explicit static constructor: without it the class is beforefieldinit and the runtime may defer the
   // field initializer until the field is read (CoreCLR on .NET 11 Android does), so Settings() would
   // return without registering the mapping.
   static CustomPickerHandler() { }

   public static void Settings() { }
   public static void Apply(IPickerHandler handler, Picker view) => _apply(handler, view);

   // MAUI opens the item list in an AlertDialog built on click, with its title and rows in the default
   // font. This click handler runs after MAUI's (it is added later), finds that dialog and gives its
   // title and rows the field's variable typeface, including rows the list creates while scrolling.
   private static void HookDialog(IPickerHandler handler)
   {
      if (handler.PlatformView is not Android.Views.View view || _hooked.TryGetValue(view, out _)) return;
      _hooked.Add(view, new object());

      var weakHandler = new WeakReference<IPickerHandler>(handler);
      view.Click += (_, _) =>
      {
         if (!weakHandler.TryGetTarget(out var h)) return;
         if (h.VirtualView is not Picker picker || !VariableFont.HasAnyProperty(picker)) return;
         if (h.PlatformView is not TextView field || field.Typeface is not { } typeface) return;
         if (FindDialog(h) is not AndroidX.AppCompat.App.AlertDialog dialog) return;
         StyleDialog(dialog, typeface);
      };
   }

   private static Android.App.Dialog? FindDialog(IPickerHandler handler)
   {
      // PickerHandler keeps the open dialog in a private field.
      _dialogField ??= typeof(PickerHandler).GetField("_dialog", BindingFlags.Instance | BindingFlags.NonPublic);
      return _dialogField?.GetValue(handler) as Android.App.Dialog;
   }

   private static void StyleDialog(AndroidX.AppCompat.App.AlertDialog dialog, Android.Graphics.Typeface typeface)
   {
      if (dialog.Window?.DecorView is { } decor)
      {
         var titleId = decor.Resources?.GetIdentifier("alertTitle", "id", decor.Context?.PackageName);
         if (titleId is > 0 && decor.FindViewById<TextView>(titleId.Value) is { } title) title.Typeface = typeface;
      }

      if (dialog.ListView is not { } list) return;
      for (var i = 0; i < list.ChildCount; i++)
         if (list.GetChildAt(i) is TextView row) row.Typeface = typeface;
      list.SetOnHierarchyChangeListener(new RowStyler(typeface));
   }

   private sealed class RowStyler(Android.Graphics.Typeface typeface)
      : Java.Lang.Object, Android.Views.ViewGroup.IOnHierarchyChangeListener
   {
      public void OnChildViewAdded(Android.Views.View? parent, Android.Views.View? child)
      {
         if (child is TextView row) row.Typeface = typeface;
      }

      public void OnChildViewRemoved(Android.Views.View? parent, Android.Views.View? child) { }
   }
}
#endif
