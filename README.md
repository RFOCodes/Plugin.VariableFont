# Plugin.VariableFont

A .NET MAUI plugin that brings **variable font** support to your app. Set any OpenType variation axis — weight, width, roundness, optical size, and dozens more — directly from XAML or C# on any supported control, on iOS, macOS, Android and Windows.

---

## Installation

```
dotnet add package Plugin.VariableFont
```

Supports .NET MAUI 8, 9, 10 and 11. See [Requirements](#requirements).

---

## Setup

Call `.UseVariableFont()` in your `MauiProgram.cs`:

```csharp
builder
    .UseMauiApp<App>()
    .UseVariableFont()
    .ConfigureFonts(fonts =>
    {
        fonts.AddFont("GoogleSansFlex.ttf", "GoogleSansFlex");
        fonts.AddFont("Fraunces.ttf", "Fraunces");
    });
```

> **Note:** Nothing is altered at runtime unless `.UseVariableFont()` is called. You can safely reference the `vf:` namespace in XAML without the plugin being active.

### Options

`.UseVariableFont()` optionally takes a configuration callback:

```csharp
builder
    .UseMauiApp<App>()
    .UseVariableFont(options =>
    {
        options.MaxVariationsPerFont = 128;
    });
```

| Option | Default | Platforms | Description |
|---|---|---|---|
| `MaxVariationsPerFont` | `256` | Android (ignored elsewhere) | Maximum number of distinct axis combinations built per font and axis set. See [Memory on Android](#memory-on-android). |

---

## Usage

Add the namespace to your XAML file:

```xml
xmlns:vf="clr-namespace:Plugin.VariableFont;assembly=Plugin.VariableFont"
```

Then apply variation axes to any supported control:

```xml
<Label Text="Hello, World!"
       FontFamily="GoogleSansFlex"
       FontSize="48"
       vf:VariableFont.Weight="900"
       vf:VariableFont.Width="25"
       vf:VariableFont.Roundness="100" />
```

Override font family and size independently from the standard MAUI properties:

```xml
<Entry vf:VariableFont.FontFamily="Fraunces"
       vf:VariableFont.FontSize="32"
       vf:VariableFont.Weight="100" />
```

Apply variations to individual `Span` elements inside a `FormattedString`:

```xml
<Label>
    <Label.FormattedText>
        <FormattedString>
            <Span Text="Light "  vf:VariableFont.FontFamily="Fraunces" vf:VariableFont.Weight="100" />
            <Span Text="Bold"    vf:VariableFont.FontFamily="Fraunces" vf:VariableFont.Weight="900" />
        </FormattedString>
    </Label.FormattedText>
</Label>
```

Customize the Shell navigation bar title:

```xml
<Shell vf:VariableFont.FontFamily="GoogleSansFlex"
       vf:VariableFont.FontSize="20"
       vf:VariableFont.Weight="700">
    ...
</Shell>
```

> **Note:** On Windows, Shell text supports the same Weight / Width / Italic / Slant axes as other text; Shell icons support every axis. See [Platform Support](#platform-support) for details.

### Shell Flyout menu items, tab sections and bottom tab bar

Apply variable fonts to flyout menu items (`FlyoutItem`, `Tab`, `MenuItem`) and to `ShellContent` items that appear as top tabs inside a `Tab` section:

```xml
<FlyoutItem FlyoutDisplayOptions="AsMultipleItems">

    <!-- Tab appears in the flyout menu — FontFamily/FontSize control its label there -->
    <Tab Title="Domestic"
         vf:VariableFont.FontFamily="Nabla"
         vf:VariableFont.FontSize="14">

        <!-- ShellContent items appear as top tabs inside the section page -->
        <ShellContent Title="Cats"
                      vf:VariableFont.FontFamily="Danfo"
                      vf:VariableFont.FontSize="15"
                      vf:VariableFont.Weight="300" />
        <ShellContent Title="Dogs"
                      vf:VariableFont.FontFamily="Doto"
                      vf:VariableFont.FontSize="15"
                      vf:VariableFont.Weight="900" />
    </Tab>

    <!-- ShellContent items appear both in the flyout AND in the bottom tab bar -->
    <ShellContent Title="Monkeys"
                  vf:VariableFont.FontFamily="Sixtyfour"
                  vf:VariableFont.FontSize="14"
                  vf:VariableFont.FontSizeTabBar="10"
                  vf:VariableFont.Weight="700" />
</FlyoutItem>
```

#### `FontSizeTabBar`

When a `FlyoutItem` renders its children in **both** the flyout menu and the **bottom tab bar** simultaneously, the same item label appears in two places that typically require different sizes. Use `vf:VariableFont.FontSizeTabBar` to set the font size **exclusively** for the bottom tab bar label, while `vf:VariableFont.FontSize` continues to control the flyout menu label:

| Property | Controls |
|---|---|
| `FontSize` | Flyout menu label, top tab section label |
| `FontSizeTabBar` | Bottom tab bar label only |

If `FontSizeTabBar` is not set, the bottom tab bar falls back to `FontSize`.

> **⚠️ iOS — Long-press on bottom tab bar items:** When the user presses and holds a bottom tab bar item on iOS, the system briefly re-renders the item from its `UITabBarAppearance` (configured by MAUI), which resets the label to the system font for the duration of the press. Releasing the item immediately re-applies the custom font. This is a UIKit limitation: `UITabBar` in iOS 13+ uses `UITabBarAppearance` for all state rendering, and there is no public API to set per-item fonts for individual control states via that system. The only viable approach for per-item font customisation is direct `UILabel` manipulation, which does not survive state transitions triggered by the platform.

### ShellContent icons with `FontImageSource`

You can also apply variable font axes directly to `ShellContent.Icon`:

```xml
<ShellContent Route="monkeys"
              Title="Monkeys"
              ContentTemplate="{DataTemplate views:MainPage}"
              vf:VariableFont.FontFamily="Sixtyfour"
              vf:VariableFont.FontSize="40"
              vf:VariableFont.FontSizeTabBar="8"
              vf:VariableFont.Weight="700">
    <ShellContent.Icon>
        <FontImageSource FontFamily="MaterialSymbols"
                         Glyph="&#xf0fd;"
                         Size="24"
                         vf:VariableFont.Fill="True"
                         vf:VariableFont.FontSize="65"
                         vf:VariableFont.FontSizeTabBar="8"/>
    </ShellContent.Icon>
</ShellContent>
```

When a `ShellContent` item is shown in both the flyout menu and the bottom tab bar, icon sizing follows these rules on supported platforms:

| Property | Controls |
|---|---|
| `Size` | Base icon size for regular rendering |
| `FontSize` | Variable-font icon size in the flyout menu and other regular `FontImageSource` rendering |
| `FontSizeTabBar` | Bottom tab bar icon size only |

Rules:

- `FontSize` on `FontImageSource` does **not** change the bottom tab bar icon size.
- `FontSizeTabBar` changes only the configured bottom tab bar icon.
- If `FontSizeTabBar` is not set, the bottom tab bar keeps the platform default icon size.
- The flyout icon continues to use `FontSize` when set, otherwise `Size`.

Support:

- iOS: supported
- macCatalyst: supported
- Android: supported
- Windows: supported (MAUI shows the `ShellItem` sections as a navigation strip at the top of the window: that strip is the tab bar for `FontSizeTabBar`)

### NavigationPage, TabbedPage and toolbar items

Apps that do not use Shell get the same chrome styling:

```xml
<!-- Title bar of every page in this navigation stack -->
<NavigationPage vf:VariableFont.FontFamily="Fraunces"
                vf:VariableFont.FontSize="22"
                vf:VariableFont.Weight="800" />

<!-- Every tab label; a child page's own properties override it for its tab -->
<TabbedPage vf:VariableFont.FontFamily="Fraunces" vf:VariableFont.Weight="700">
    <ContentPage Title="Home" vf:VariableFont.FontFamily="Workbench">
        <ContentPage.IconImageSource>
            <FontImageSource FontFamily="MaterialSymbols" Glyph="&#xe88a;" vf:VariableFont.Fill="True" />
        </ContentPage.IconImageSource>
    </ContentPage>
</TabbedPage>

<!-- Toolbar items: text and FontImageSource icons -->
<ContentPage.ToolbarItems>
    <ToolbarItem Text="Save" vf:VariableFont.FontFamily="GoogleSansFlex" vf:VariableFont.Weight="700" />
    <ToolbarItem Text="Favorite">
        <ToolbarItem.IconImageSource>
            <FontImageSource FontFamily="MaterialSymbols" Glyph="&#xe87d;" vf:VariableFont.Fill="True" />
        </ToolbarItem.IconImageSource>
    </ToolbarItem>
</ContentPage.ToolbarItems>
```

- The title uses the innermost `NavigationPage` with VariableFont properties on the visible page chain (a Shell title keeps the Shell's properties).
- Tab icons use `FontSizeTabBar` when set. On iOS they keep the tab bar's selected / unselected tint.
- Text styling needs `VariableFont.FontFamily` on iOS, macCatalyst and Android (the platform title / tab fonts are not resolvable as variable fonts otherwise).
- Secondary (overflow menu) toolbar items keep the platform font.

### Shell flyout icon and search box

```xml
<Shell>
    <Shell.FlyoutIcon>
        <FontImageSource FontFamily="MaterialSymbols" Glyph="&#xe5d2;" vf:VariableFont.Weight="300" />
    </Shell.FlyoutIcon>
</Shell>

<ContentPage>
    <Shell.SearchHandler>
        <SearchHandler Placeholder="Search" vf:VariableFont.FontFamily="Fraunces" vf:VariableFont.Weight="600" />
    </Shell.SearchHandler>
</ContentPage>
```

### Shell back button

The `BackButtonBehavior` of a page takes the properties for its `TextOverride`, and its `IconOverride` can be a variable `FontImageSource`:

```xml
<ContentPage>
    <Shell.BackButtonBehavior>
        <BackButtonBehavior TextOverride="Back" vf:VariableFont.FontFamily="Fraunces" vf:VariableFont.Weight="700" />
    </Shell.BackButtonBehavior>
</ContentPage>

<ContentPage>
    <Shell.BackButtonBehavior>
        <BackButtonBehavior>
            <BackButtonBehavior.IconOverride>
                <FontImageSource FontFamily="MaterialSymbols" Glyph="&#xe5c4;" vf:VariableFont.Weight="600" />
            </BackButtonBehavior.IconOverride>
        </BackButtonBehavior>
    </Shell.BackButtonBehavior>
</ContentPage>
```

- The plugin styles what MAUI shows. On Android MAUI draws the `TextOverride` only when the Shell has no `FlyoutIcon` (otherwise it shows that icon); on iOS and macCatalyst the text is the back button title of a pushed page.
- `Shell.FlyoutIcon` keeps its axes where MAUI shows it in place of the back arrow (pushed pages without a back button behavior).
- Windows: MAUI ignores `TextOverride` and `IconOverride` (the back button is the navigation view's own glyph).

### Swipe items

```xml
<SwipeView>
    <SwipeView.LeftItems>
        <SwipeItem Text="Archive" vf:VariableFont.FontFamily="Fraunces" vf:VariableFont.Weight="700">
            <SwipeItem.IconImageSource>
                <FontImageSource FontFamily="MaterialSymbols" Glyph="&#xe149;" vf:VariableFont.Fill="True" />
            </SwipeItem.IconImageSource>
        </SwipeItem>
    </SwipeView.LeftItems>
</SwipeView>
```

On Windows the icon is applied; the text goes to the buttons WinUI builds when the item is revealed, which happens only by touch (WinUI's SwipeControl has no API and no mouse support to open it), so the text styling there has not been checked automatically.

### Menus

Menu bar titles (`MenuBarItem`) and menu items (`MenuFlyoutItem`, `MenuFlyoutSubItem`), in the window menu bar and in context menus (`FlyoutBase.ContextFlyout`):

```xml
<ContentPage.MenuBarItems>
    <MenuBarItem Text="File" vf:VariableFont.FontFamily="Fraunces" vf:VariableFont.Weight="700">
        <MenuFlyoutItem Text="Open" vf:VariableFont.FontFamily="Fraunces" vf:VariableFont.Weight="700">
            <MenuFlyoutItem.IconImageSource>
                <FontImageSource FontFamily="MaterialSymbols" Glyph="&#xe2c8;" vf:VariableFont.Fill="True" />
            </MenuFlyoutItem.IconImageSource>
        </MenuFlyoutItem>
    </MenuBarItem>
</ContentPage.MenuBarItems>
```

- Windows: text (Weight, Width, Italic, Slant, like all WinUI text) and icons with every axis.
- macCatalyst: icons with every axis. UIKit draws menu text itself and has no font API for it.
- iOS and Android: MAUI has no menu bar or context menus there.

### Automatic optical size

Fonts with an optical size axis (`opsz`) have designs drawn for small and large text. `AutoOpticalSize` sets `opsz` to the font size, so it follows `FontSize` (or `VariableFont.FontSize`, or a `FontImageSource`'s `Size`) without repeating the value. An explicit `OpticalSize` still wins.

```xml
<Label Text="Display" FontSize="72" vf:VariableFont.FontFamily="Fraunces" vf:VariableFont.AutoOpticalSize="True" />
```

On Windows text controls cannot take `opsz` (see [Platform Support](#platform-support)); it applies to `FontImageSource` icons there.

### Animating axes

```csharp
// 100 -> 900 over 600 ms; returns true if it was cancelled
await label.AnimateVariableFontAsync(VariableFont.WeightProperty, 100, 900, 600, Easing.CubicInOut);

// Elements that are not views (a FontImageSource, a Span) animate on a view's clock
await page.AnimateVariableFontAsync(icon, VariableFont.FillProperty, 0, 1, 300);

label.CancelVariableFontAnimation(VariableFont.WeightProperty);
```

The value is converted to the property's type (whole numbers for integer axes, `true` from 0.5 for on/off axes). On Android each distinct value is a separate typeface; see [Memory on Android](#memory-on-android) for how animated axes are bounded.

---

## Platform Support

### Controls

| Control | iOS | macCatalyst | Android (API 26+) | Windows |
|---|:---:|:---:|:---:|:---:|
| `Label` | ✅ | ✅ | ✅ | ✅ |
| `Span` (inside `Label`) | ✅ | ✅ | ✅ | ✅ |
| `Entry` | ✅ | ✅ | ✅ | ✅ |
| `Editor` | ✅ | ✅ | ✅ | ✅ |
| `Button` | ✅ | ✅ | ✅ | ✅ |
| `RadioButton` | ✅ | ✅ | ✅ | ✅ |
| `SearchBar` | ✅ | ✅ | ✅ | ✅ |
| `Picker` | ✅ | ✅ | ✅ | ✅ |
| `DatePicker` | ✅ | ⚠️ | ✅ | ✅ |
| `TimePicker` | ✅ | ⚠️ | ✅ | ✅ |
| `Shell` (nav bar title) | ✅ | ✅ | ✅ | ✅ |
| `Shell` flyout / tab labels | ✅ | ✅ | ✅ | ✅ |
| `ShellContent.Icon` with `FontImageSource` | ✅ | ✅ | ✅ | ✅ |
| `FontImageSource` (`Image`, `ImageButton`, `Button`) | ✅ | ✅ | ✅ | ✅ |
| `NavigationPage` title | ✅ | ✅ | ✅ | ✅ |
| `TabbedPage` tab labels and `FontImageSource` icons | ✅ | ✅ | ✅ | ✅ |
| `ToolbarItem` text and `FontImageSource` icon | ✅ | ✅ | ✅ | ✅ |
| `Shell.FlyoutIcon` with `FontImageSource` | ✅ | ✅ | ✅ | ✅ |
| `SearchHandler` (Shell search box) | ✅ | ✅ | ✅ | ✅ |
| `Label` with `TextType="Html"` | ✅ | ✅ | ✅ | ✅ |
| Shell back button (`BackButtonBehavior` text and `IconOverride`) | ✅ | ✅ | ✅ | ➖ ¹ |
| `SwipeItem` text and `FontImageSource` icon | ✅ | ✅ | ✅ | ✅ ² |
| Menus: `MenuBarItem`, `MenuFlyoutItem` text | ➖ ³ | ❌ ⁴ | ➖ ³ | ✅ |
| Menus: `MenuFlyoutItem` `FontImageSource` icon | ➖ ³ | ✅ | ➖ ³ | ✅ |

`ListView` / `TableView` cells (`TextCell`, `EntryCell`, …) are not supported: MAUI marks them obsolete in favour of `CollectionView`, whose `Label`s and other controls take the properties as usual.

➖ not available in MAUI on that platform. ¹ MAUI ignores `TextOverride` and `IconOverride` on Windows. ² Icon checked automatically; the text appears only when the item is revealed by touch. ³ No menu bar or context menus in MAUI on iOS and Android. ⁴ UIKit has no font API for menu text.

> **⚠️ macCatalyst — DatePicker / TimePicker:** The `UIDatePicker` and `UITimePicker` controls on macCatalyst use a fixed-width internal column layout. There is no public `.Font` API and subview traversal breaks the layout. Custom fonts are **not applied** on this platform; a one-time warning is emitted to the debug output.

> **Picker item lists:** the list a `Picker` opens uses the Picker's variable font too — the wheel on iOS and the dialog (title and rows) on Android. macCatalyst shows its own alert with the system font. The date and time dialogs of `DatePicker` / `TimePicker` on Android and the iOS date wheels are drawn by the system and keep the system font; the field itself uses the variable font.

> **Android:** Variable font support requires **API level 26 (Android 8.0 Oreo)** or higher. On lower API levels the plugin no-ops silently. Memory use of animated axes is capped — see [Memory on Android](#memory-on-android).

> **Windows:** WinUI 3 renders text through DirectWrite, which interpolates a variable font only along the standard `wght` (**Weight**), `wdth` (**Width**), `ital` (**Italic**) and `slnt` (**Slant**) axes — plus the `FontFamily` / `FontSize` overrides. In text controls (Shell text included) every other custom axis (Grade, Roundness, Monospace, …) cannot be set through the WinUI text stack and is **ignored**, with a one-time warning emitted per axis to the debug output. `FontImageSource` glyphs (in `Image`, `ImageButton`, `Button` and Shell icons) are rendered by the plugin with **every** axis applied. Shell support covers the title, the flyout items and the navigation strips MAUI uses as tabs. A variable Shell tab icon is shown as an image in the icon's `Color` (white or black for the app theme when unset), so it does not follow WinUI's selected / pointer-over icon colours.

### Memory on Android

On Android, every distinct combination of axis values becomes its own `Typeface`, and the system keeps native memory pinned for each `Typeface` that has been drawn — garbage collection does not release it. Animating an axis would otherwise allocate a new one on almost every frame.

To keep memory bounded, the plugin:

1. Snaps each axis value to the step declared by its property (e.g. `Weight` to whole numbers, `Width` / `OpticalSize` to 0.1).
2. Builds at most **`MaxVariationsPerFont` (default 256)** distinct combinations per font and set of axes. Once that limit is reached, new values reuse the **nearest** combination already built, and a one-time warning is written to the debug output. Animations keep running — just in slightly larger steps.

Measured cost per combination ranges from about **30 KB** (small text) to **200 KB** (very large text, e.g. 80 sp), so the default caps an animated font at roughly **8–50 MB**.

Tuning `MaxVariationsPerFont` (see [Options](#options)):

- **Memory growing too much?** Lower it (e.g. `64` or `128`). Less memory, coarser animation steps.
- **Wide-range animation looks stepped?** Raise it (e.g. `512`). Smoother animation, more memory.

---

## Available Axes

The plugin exposes all registered OpenType variation axes as attached properties. Each axis is validated at the `BindableProperty` level — an `ArgumentOutOfRangeException` is thrown immediately if a value is out of range, making misconfiguration easy to catch during development.

| Property | Tag | Default | Range | Step |
|---|---|---|---|---|
| `Weight` | `wght` | 400 | 1 – 1000 | 1 |
| `Width` | `wdth` | 100 | 25 – 200 | 0.1 |
| `Italic` | `ital` | — | 0 / 1 | — |
| `Slant` | `slnt` | 0 | -90 – 90 | 1 |
| `OpticalSize` | `opsz` | 14 | 5 – 1200 | 0.1 |
| `Grade` | `GRAD` | 0 | -1000 – 1000 | 1 |
| `Roundness` | `ROND` | 0 | 0 – 100 | 1 |
| `Casual` | `CASL` | 0 | 0 – 1 | 0.01 |
| `Cursive` | `CRSV` | 0.5 | 0 – 1 | 0.1 |
| `Softness` | `SOFT` | 0 | 0 – 100 | 0.1 |
| `Sharpness` | `SHRP` | 0 | 0 – 100 | 1 |
| `Flare` | `FLRE` | 0 | 0 – 100 | 1 |
| `Wonky` | `WONK` | — | 0 / 1 | — |
| `Year` | `YEAR` | 2000 | -4000 – 4000 | 1 |
| `Morph` | `MORF` | 0 | 0 – 60 | 1 |
| `Informality` | `INFM` | 0 | 0 – 100 | 1 |
| `Monospace` | `MONO` | 0 | 0 – 1 | 0.01 |
| `Spacing` | `SPAC` | 0 | -100 – 100 | 0.1 |
| `Contrast` | `CONT` | 0 | -100 – 100 | 1 |
| `Bounce` | `BNCE` | 0 | -100 – 100 | 1 |
| `Fill` | `FILL` | — | 0 / 1 | — |
| `Bleed` | `BLED` | 0 | 0 – 100 | 1 |
| `Scanlines` | `SCAN` | 0 | -100 – 100 | 1 |
| `Volume` | `VOLM` | 0 | 0 – 100 | 1 |
| `ElementShape` | `ELSH` | 0 | 0 – 100 | 0.1 |
| `ElementExpansion` | `ELXP` | 0 | 0 – 100 | 1 |
| `ElementGrid` | `ELGR` | 1 | 1 – 2 | 0.1 |
| `HyperExpansion` | `HEXP` | 0 | 0 – 100 | 0.1 |
| `VerticalExtension` | `VEXT` | 0 | 0 – 100 | 1 |
| `AscenderHeight` | `ASCD` | 750 | 0 – 1000 | 1 |
| `DescenderDepth` | `DSCD` | -250 | -1000 – 0 | 1 |
| `LowercaseHeight` | `LCSZ` | 500 | 0 – 1000 | 1 |
| `UppercaseHeight` | `UCSZ` | 725 | 0 – 1000 | 1 |
| `FigureHeight` | `FGSZ` | 600 | -1000 – 2000 | 1 |
| `ThickStroke` | `XTRA` | 88 | -1000 – 2000 | 1 |
| `ThinStroke` | `YTRA` | 116 | -1000 – 2000 | 1 |
| `CounterWidth` | `XOPQ` | 400 | -1000 – 2000 | 1 |
| `ShadowLength` | `SHDL` | 50 | 0 – 100 | 0.1 |
| `EdgeHighlight` ⚠️ | `EHLT` | 12 | 0 – 1000 | 1 |
| `ExtrusionDepth` ⚠️ | `EDPT` | 100 | 0 – 1000 | 1 |
| `HorizontalElementAlignment` | `HELA` | 0 | -100 – 100 | 1 |
| `VerticalElementAlignment` | `VELA` | 0 | -100 – 100 | 1 |
| `RotationInX` | `ROTX` | 0 | -180 – 180 | 1 |
| `RotationInY` | `ROTY` | 0 | -180 – 180 | 1 |
| `RotationInZ` | `ROTZ` | 0 | -180 – 180 | 1 |
| `ARRetinalResolution` | `ARRR` | 10 | 10 – 60 | 1 |
| `SizeOfPaint1` | `sze1` | 0 | -100 – 100 | 1 |
| `SizeOfPaint2` | `sze2` | 0 | -100 – 100 | 1 |
| `HorizontalPositionOfPaint1` | `pos1` | 0 | -100 – 100 | 1 |
| `HorizontalPositionOfPaint2` | `pos2` | 0 | -100 – 100 | 1 |
| `VerticalPositionOfPaint1` | `vps1` | 0 | -100 – 100 | 1 |
| `VerticalPositionOfPaint2` | `vps2` | 0 | -100 – 100 | 1 |

> **⚠️ `EdgeHighlight`:** Has no visible effect on iOS (checked on iOS 18 and iOS 26): the axis value reaches the font, but iOS draws the colour layers of fonts such as Nabla without it. It works on macCatalyst, Android and Windows.
> **⚠️ `ExtrusionDepth`:** Has no visible effect on iOS (checked on iOS 18 and iOS 26), for the same reason as `EdgeHighlight`. It works on macCatalyst, Android and Windows.

Not all axes are available in all fonts. The plugin passes only the axes that the font actually supports — unsupported axes are silently ignored at the platform level.

---

## FontImageSource

Variable font icons work on `ImageButton`, `Image`, and `Button` (as icon):

```xml
<ImageButton>
    <ImageButton.Source>
        <FontImageSource FontFamily="MaterialSymbols"
                         Glyph="&#xeadb;"
                         Size="48"
                         Color="White"
                         vf:VariableFont.Weight="700"
                         vf:VariableFont.Fill="True" />
    </ImageButton.Source>
</ImageButton>
```

`FontImageSource` also works in `ShellContent.Icon` on iOS, macCatalyst, Android and Windows. In that Shell-specific case:

- `FontSize` controls the flyout icon size
- `FontSizeTabBar` controls the bottom tab bar icon size
- without `FontSizeTabBar`, the tab bar icon stays at the platform default size

On Windows, `FontImageSource` icons support **every** axis (including `Fill`, `Grade` and `OpticalSize`), not only the four text axes: the plugin renders the glyph with DirectWrite's explicit axis values (Windows 10 1903+; on older builds only Weight / Width / Italic / Slant apply).

---

## Requirements

- .NET MAUI 8, 9, 10 or 11. The package has a build for each of them (`net8.0`, `net9.0`, `net10.0` and `net11.0`, for Android, iOS, macCatalyst and Windows). The `net11.0` build ships from version 1.0.12; versions 1.0.11 and earlier run on .NET 11 through their .NET 10 build, and versions before 1.0.11 leave Entry, Editor, Button, RadioButton and the pickers without the variable font there.
- iOS 16.0+
- macCatalyst 16.0+
- Android API 26+ (Android 8.0 Oreo) for variable font rendering
- Windows 10 build 19041+ (Windows App SDK / WinUI 3) — text: Weight, Width, Italic, Slant; `FontImageSource` icons: all axes


### Tested versions

Checked for this version with the on-device / in-app self-tests run against the packed library (see `tests/README.md`):

| | .NET 8 | .NET 9 | .NET 10 | .NET 11 |
|---|:---:|:---:|:---:|:---:|
| Android (Galaxy S23) | ✅ | ✅ | ✅ | ✅ |
| iOS (iPhone XS, iOS 18 / simulator, iOS 26) | ✅ | ✅ | ✅ | ✅ |
| macCatalyst (macOS 26) | ✅ | ✅ ¹ | ✅ | ✅ |
| Windows 11 | ⚠️ ² | ✅ | ✅ | ✅ |

¹ MAUI 9 itself throws while creating a `TabbedPage` on macCatalyst (inside its `TabbedRenderer`), so tab styling cannot be exercised there; everything else passes.
² On .NET 8 (Windows App SDK 1.5) WinUI does not interpolate variable fonts in text: `Weight` snaps to the font's named instances and `Width` has no effect. `FontImageSource` icons get every axis on all versions.

> .NET 11 apps on iOS / macCatalyst need the UIKit scene lifecycle (`UIApplicationSceneManifest` + a `MauiUISceneDelegate`) and macCatalyst 17+ — requirements of the iOS / Mac Catalyst 27 SDK, not of this package.

---

## License

MIT. See [LICENSE](LICENSE).

The fonts bundled with the sample app and UI tests are third-party works under their own licenses (SIL OFL 1.1 and Apache 2.0) and are not part of the NuGet package. See [Plugin.VariableFont.Sample/Resources/FontLicenses](Plugin.VariableFont.Sample/Resources/FontLicenses/README.md).
