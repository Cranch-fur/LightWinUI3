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
