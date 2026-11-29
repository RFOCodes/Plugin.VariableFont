namespace Plugin.VariableFont;

/// <summary>
/// Options for <c>UseVariableFont(options => …)</c>.
/// </summary>
public sealed class VariableFontOptions
{
   /// <summary>Default value of <see cref="MaxVariationsPerFont"/>.</summary>
   public const int DefaultMaxVariationsPerFont = 256;

   private int _maxVariationsPerFont = DefaultMaxVariationsPerFont;

   /// <summary>
   /// <b>Android only</b> (ignored on other platforms). Maximum number of distinct axis combinations built per
   /// font and axis set. Android keeps native memory pinned for every variation that has been rendered, so this
   /// caps the memory an animation can use. Once the limit is reached, new values reuse the nearest variation
   /// already built — animations keep running, in slightly larger steps.
   /// <para>Lower it if memory grows too much; raise it if a wide-range animation looks stepped.</para>
   /// Default: 256. Must be at least 1.
   /// </summary>
   public int MaxVariationsPerFont
   {
      get => _maxVariationsPerFont;
      set
      {
         if (value < 1)
            throw new ArgumentOutOfRangeException(nameof(value), value, "MaxVariationsPerFont must be at least 1.");
         _maxVariationsPerFont = value;
      }
   }
}
