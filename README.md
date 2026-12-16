<p align="center"><img src="docs/banner.png" alt="LightWinUI3" width="720"></p>

# LightWinUI3

LightWinUI3 gives Windows Forms apps the look of Windows 11: rounded corners, soft colors, smooth animations and light, dark and black themes. Your app keeps working on older systems too, from Windows 7 to Windows 11, and even under Wine on Linux.

## Getting started

1. Add the LightWinUI3 project to your solution and reference it.
2. Make your windows inherit from `LightForm` instead of `Form`.
3. Pick the Light controls from the toolbox, for example `LightButton` instead of `Button`.

That's it. To choose the theme yourself, set `Theme.Mode` to `Light`, `Dark` or `Black` (dark on pure black, for OLED screens).

The included Gallery app shows every control and lets you try every theme.

## Controls

Every control in every state, shown in the light theme. The dark and black themes are linked below each picture.

### Buttons

Regular, accent, subtle and link buttons.

<img src="docs/buttons-light.png" alt="Buttons in every state">

[Light](docs/buttons-light.png) · [Dark](docs/buttons-dark.png) · [Black](docs/buttons-black.png)

### Toggles

Check boxes, radio buttons and toggle switches.

<img src="docs/toggles-light.png" alt="Toggles in every state">

[Light](docs/toggles-light.png) · [Dark](docs/toggles-dark.png) · [Black](docs/toggles-black.png)

### Text input

Text, password, number and multi-line boxes.

<img src="docs/text-input-light.png" alt="Text input in every state">

[Light](docs/text-input-light.png) · [Dark](docs/text-input-dark.png) · [Black](docs/text-input-black.png)

### Selection

Combo boxes, lists, date and time pickers and a calendar. A combo box can also hold lines with a shown text and a typed value: fill `ValueItems` in the designer, pick a `ValueType` such as `Int32` or `Double`, and read the chosen line with `SelectedValue` or `GetSelectedValue<T>()`.

<img src="docs/selection-light.png" alt="Selection in every state">

[Light](docs/selection-light.png) · [Dark](docs/selection-dark.png) · [Black](docs/selection-black.png)

### Ranges

Sliders, track bars, progress bars, progress rings and scroll bars. `LightSlider` is the WinUI slider, where a click moves the thumb straight to the pointer. Like WinUI it has decimal values, `StepFrequency`, `TickPlacement`, a value bubble while dragging, a `Header` and `IsDirectionReversed`; beyond WinUI it can label its ticks, draw minor ticks and color the ticks the thumb has passed. `LightTrackBar` works like the WinForms TrackBar: ticks at every step, a click beside the thumb moves it by `LargeChange`, and its thumb is an upright bar.

<img src="docs/ranges-light.png" alt="Ranges in every state">

[Light](docs/ranges-light.png) · [Dark](docs/ranges-dark.png) · [Black](docs/ranges-black.png)

The native scroll bars of text boxes, list boxes, tree views, list views and auto scrolling panels are covered with the same WinUI scroll bar, on Windows and under Wine alike. This happens by itself for LightWinUI3 controls and for every control in a `LightForm`. `NativeScrollBars.Attach(control)` does it for any other control, and `NativeScrollBars.Enabled = false` keeps the system's bars. A LightListBox with **HorizontalScrollbar** measures its widest item by itself, so long items get a horizontal bar instead of being cut short; setting **HorizontalExtent** fixes the width.

### Pictures

`LightPictureBox` is a PictureBox that also plays animated GIF and APNG files, with `Play`, `Pause`, `Stop`, `RepeatCount` and frame control. GDI+ reads only the first frame of an APNG, so an APNG is set through `ImageLocation` or one of the `Load` methods, which read the file itself.

### Containers

Cards, expanders, message bars, tabs and split views.

<img src="docs/containers-light.png" alt="Containers in every state">

[Light](docs/containers-light.png) · [Dark](docs/containers-dark.png) · [Black](docs/containers-black.png)

### Text

Headings and text in the Windows 11 type styles.

<img src="docs/text-light.png" alt="Text in every state">

[Light](docs/text-light.png) · [Dark](docs/text-dark.png) · [Black](docs/text-black.png)

### Data

List views, tree views and data grids.

<img src="docs/data-light.png" alt="Data in every state">

[Light](docs/data-light.png) · [Dark](docs/data-dark.png) · [Black](docs/data-black.png)

### Menus

Menu bars, tool bars, context menus and tool tips.

<img src="docs/menus-light.png" alt="Menus in every state">

[Light](docs/menus-light.png) · [Dark](docs/menus-dark.png) · [Black](docs/menus-black.png)

### Custom colors

Every control has a **Colors** property, in the Properties window or in code. Each part of the control (its fill, border, text and so on) has one color per state: at rest, hovered, pressed, disabled, and checked or focused where that applies. Leave a color empty and that state keeps the theme's color.

```csharp
button.Colors.Fill.Default = Color.MediumPurple;
button.Colors.Fill.Hovered = Color.Plum;
```

<img src="docs/custom-colors-light.png" alt="Controls with their own colors">

[Light](docs/custom-colors-light.png) · [Dark](docs/custom-colors-dark.png) · [Black](docs/custom-colors-black.png)

### Fonts

Drop a **LightFontManager** on a form. Like a Timer, it has no window. Its **Font** picks an installed font for every LightWinUI3 control in the program, menus and tool tips included. Its **ResourceFont** picks a font built into the program instead, and **ApplicationWide** set to false limits it to that one form. Body text takes the font's size, and the other type styles keep their WinUI proportions to it.

A font is built in when its .ttf, .otf or .ttc file is in the project with the Build Action "Embedded resource", is added on the Resources page of the project properties, or is in a `Fonts` folder next to the program. These files are loaded for the program alone and are never installed. A family's Semibold file, such as "Inter SemiBold" for "Inter", is used for strong text and headings. Without one, the bold face is used.

Every LightWinUI3 control with text has a **ResourceFont** property of its own: a built-in font for that control alone, picked from a list of the project's font families in the Properties window. The control's Font still sets the size and style, and an empty ResourceFont leaves Font as it is. A control whose size comes from its form keeps following the form's size, and the designer doesn't write the built-in font into the form's code: ResourceFont puts it back when the form loads, in the Visual Studio designer as well. Text a control draws in one of the WinUI text styles, such as a card's header or a label's TextStyle, uses the family too. The manager gives other controls, such as the WinForms ones, a **ResourceFont on lightFontManager1** property that works the same way.

LightMessageBox takes built-in fonts as well: `LightMessageBox.ResourceFont` for the message and the buttons, and `LightMessageBox.TitleResourceFont` for the title, which uses ResourceFont when it's empty.

In code, `LightFonts` loads font files and creates fonts from them, and `Typography.FontFamily` and `Typography.BodySize` set the program's font:

```csharp
LightFonts.AddFile("Inter-Regular.ttf");
Typography.SetFont("Inter", 10.5f);
textBox.Font = LightFonts.CreateFont("JetBrains Mono", 10f, FontStyle.Regular);
codeBox.ResourceFont = "JetBrains Mono";
LightMessageBox.ResourceFont = "Inter";
```
