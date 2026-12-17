using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;






namespace LightWinUI3.Gallery
{
    internal sealed class PreviewState
    {
        public readonly string name;
        public readonly Action<Control> apply;


        public PreviewState(string name, Action<Control> apply)
        {
            this.name = name;
            this.apply = apply;
        }
    }


    internal sealed class PreviewRow
    {
        public readonly string group;
        public readonly string name;
        public readonly Size cellSize;
        public readonly Func<Control> create;
        public readonly PreviewState[] states;
        public readonly Func<Control, Bitmap> renderImage;


        public PreviewRow(string group, string name, Size cellSize, Func<Control> create, params PreviewState[] states)
        {
            this.group = group;
            this.name = name;
            this.cellSize = cellSize;
            this.create = create;
            this.states = states;
        }


        /* Popups are separate windows that DrawToBitmap can't capture, they render themselves instead. */
        public PreviewRow(string group, string name, Size cellSize, string stateName, Func<Control, Bitmap> renderImage)
            : this(group, name, cellSize, stateName, renderImage, () => new LightPanel())
        {
        }


        /* The same, with a working control for the gallery window, e.g. a button that opens the popup. */
        public PreviewRow(string group, string name, Size cellSize, string stateName, Func<Control, Bitmap> renderImage, Func<Control> create)
        {
            this.group = group;
            this.name = name;
            this.cellSize = cellSize;
            this.create = create;
            this.states = new PreviewState[] { new PreviewState(stateName, control => { }) };
            this.renderImage = renderImage;
        }
    }






    /*
        * Renders every control in every state into one picture per theme.
        * Each control is created on a hidden window, put into the requested state and captured with DrawToBitmap, so the sheet shows the real drawing code.
    */
    internal static class PreviewSheet
    {
        private const int labelWidth = 230;
        private const int gap = 16;
        private const int stateHeaderHeight = 22;
        private const int groupHeaderHeight = 48;

        private static readonly DateTime sampleDate = new DateTime(2026, 12, 10);






        private static void Force(Control control, VisualState state)
        {
            LightControl light = control as LightControl;
            if (light != null)
                light.ForcedState = state;
        }


        private static readonly PreviewState rest = new PreviewState("Rest", control => Force(control, VisualState.Rest));
        private static readonly PreviewState pointerOver = new PreviewState("Pointer over", control => Force(control, VisualState.PointerOver));
        private static readonly PreviewState pressed = new PreviewState("Pressed", control => Force(control, VisualState.Pressed));
        private static readonly PreviewState focused = new PreviewState("Keyboard focus", control => { Force(control, VisualState.Rest); ((LightControl)control).ForceFocusVisual = true; });
        private static readonly PreviewState disabled = new PreviewState("Disabled", control => { Force(control, VisualState.Rest); control.Enabled = false; });

        private static readonly PreviewState[] interactiveStates = new PreviewState[] { rest, pointerOver, pressed, focused, disabled };


        private static PreviewState State(string name, Action<Control> apply)
        {
            return new PreviewState(name, apply);
        }


        private static T With<T>(T control, Action<T> setup) where T : Control
        {
            setup(control);
            return control;
        }


        private static Control CreatePurpleButton()
        {
            LightButton button = new LightButton();
            button.Text = "Purple";
            button.Size = new Size(120, 32);
            button.Colors.Fill.Default = Color.FromArgb(0x7A, 0x3E, 0xDB);
            button.Colors.Fill.Hovered = Color.FromArgb(0x8E, 0x55, 0xE6);
            button.Colors.Fill.Pressed = Color.FromArgb(0x65, 0x2F, 0xC0);
            button.Colors.Fill.Disabled = Color.FromArgb(0x40, 0x7A, 0x3E, 0xDB);
            button.Colors.Border.Default = Color.FromArgb(0x65, 0x2F, 0xC0);
            button.Colors.Text.Default = Color.White;
            button.Colors.Text.Hovered = Color.White;
            button.Colors.Text.Pressed = Color.FromArgb(0xE6, 0xFF, 0xFF, 0xFF);
            return button;
        }


        private static readonly double[] sampleValues = new double[] { 12, 14, 13, 17, 21, 19, 24, 28, 26, 22, 25, 31, 35, 33, 29, 34, 38, 41, 37, 40, 44, 42, 47, 45 };


        private static LightTabView CreateTabView(int tabCount, Size size)
        {
            string[] names = new string[] { "Home", "Documents", "Settings", "Downloads", "Pictures", "Music", "Videos", "Projects", "Archive" };
            LightTabView tabView = new LightTabView { Size = size };

            for (int i = 0; i < tabCount; i++)
            {
                LightTabViewItem item = tabView.TabItems.Add(names[i % names.Length]);
                item.IsClosable = i != 0;
                item.Controls.Add(new LightLabel { Text = names[i % names.Length] + " page content", Location = new Point(16, 16), AutoSize = true });
            }

            return tabView;
        }


        /* A panel with a question and a button, shown in a flyout opened from a button. */
        private static LightFlyout CreateFlyout(out Control content)
        {
            Panel panel = new Panel { Size = new Size(240, 88) };
            panel.Controls.Add(new LightLabel { Text = "All items will be removed. Do you want to continue?", Location = new Point(0, 0), MaximumSize = new Size(240, 0), AutoSize = true });
            panel.Controls.Add(new LightButton { Text = "Yes, empty my cart", Style = ButtonStyle.Accent, Location = new Point(0, 56), Size = new Size(160, 32) });

            LightFlyout flyout = new LightFlyout();
            flyout.Content = panel;
            content = panel;
            return flyout;
        }


        private static Control CreateFlyoutButton()
        {
            Control content;
            LightFlyout flyout = CreateFlyout(out content);
            LightButton button = new LightButton { Text = "Empty cart", Size = new Size(140, 32) };
            button.Controls.Add(content);
            flyout.SetShowsFlyout(button, true);
            button.Disposed += (sender, e) => flyout.Dispose();
            return button;
        }


        private static void ColorToggle(LightToggleBase toggle)
        {
            toggle.Colors.Fill.CheckedDefault = Color.FromArgb(0xC4, 0x2B, 0x1C);
            toggle.Colors.Fill.CheckedHovered = Color.FromArgb(0xD6, 0x3F, 0x30);
            toggle.Colors.Fill.CheckedPressed = Color.FromArgb(0xA8, 0x20, 0x14);
            toggle.Colors.Glyph.CheckedDefault = Color.White;
            toggle.Colors.Glyph.CheckedHovered = Color.White;
        }






        public static List<PreviewRow> CreateRows()
        {
            List<PreviewRow> rows = new List<PreviewRow>();
            Size small = new Size(170, 56);
            Size wide = new Size(270, 56);


            /* Buttons. */
            rows.Add(new PreviewRow("Buttons", "Button", small, () => new LightButton { Text = "Button", Size = new Size(120, 32) }, interactiveStates));
            rows.Add(new PreviewRow("Buttons", "Accent button", small, () => new LightButton { Text = "Accent", Style = ButtonStyle.Accent, Size = new Size(120, 32) }, interactiveStates));
            rows.Add(new PreviewRow("Buttons", "Subtle button", small, () => new LightButton { Text = "Subtle", Style = ButtonStyle.Subtle, Size = new Size(120, 32) }, interactiveStates));
            rows.Add(new PreviewRow("Buttons", "Hyperlink button", small, () => new LightHyperlinkButton { Text = "Hyperlink", Size = new Size(120, 32) }, interactiveStates));


            /* Toggles. */
            rows.Add(new PreviewRow("Toggles", "Check box", small, () => new LightCheckBox { Text = "Unchecked", Size = new Size(150, 32) }, interactiveStates));
            rows.Add(new PreviewRow("Toggles", "Check box, checked", small, () => new LightCheckBox { Text = "Checked", Checked = true, Size = new Size(150, 32) }, interactiveStates));
            rows.Add(new PreviewRow("Toggles", "Check box, indeterminate", small, () => new LightCheckBox { Text = "Partly", ThreeState = true, CheckState = CheckState.Indeterminate, Size = new Size(150, 32) }, interactiveStates));
            rows.Add(new PreviewRow("Toggles", "Radio button", small, () => new LightRadioButton { Text = "Option", Size = new Size(150, 32) }, interactiveStates));
            rows.Add(new PreviewRow("Toggles", "Radio button, selected", small, () => new LightRadioButton { Text = "Selected", Checked = true, Size = new Size(150, 32) }, interactiveStates));
            rows.Add(new PreviewRow("Toggles", "Toggle switch", small, () => new LightToggleSwitch { Size = new Size(150, 32) }, interactiveStates));
            rows.Add(new PreviewRow("Toggles", "Toggle switch, on", small, () => new LightToggleSwitch { IsOn = true, Size = new Size(150, 32) }, interactiveStates));


            /* Text input. */
            rows.Add(new PreviewRow("Text input", "Text box", wide, () => new LightTextBox { PlaceholderText = "Placeholder", Size = new Size(240, 32) },
                rest,
                pointerOver,
                State("Focused", control => ((LightControl)control).ForceFocusVisual = true),
                State("With text", control => control.Text = "Typed text"),
                disabled));

            rows.Add(new PreviewRow("Text input", "Password box", wide, () => new LightTextBox { UseSystemPasswordChar = true, Text = "password", Size = new Size(240, 32) },
                rest,
                State("Focused", control => ((LightControl)control).ForceFocusVisual = true),
                disabled));

            rows.Add(new PreviewRow("Text input", "Number box", wide, () => new LightNumberBox { Value = 42, Size = new Size(240, 32) },
                rest,
                pointerOver,
                State("Focused", control => ((LightControl)control).ForceFocusVisual = true),
                disabled));

            rows.Add(new PreviewRow("Text input", "Masked text box", wide, () => new LightMaskedTextBox { Mask = "00/00/0000", Size = new Size(240, 32) },
                rest,
                State("Focused", control => ((LightControl)control).ForceFocusVisual = true),
                disabled));

            rows.Add(new PreviewRow("Text input", "Multiline text box", new Size(270, 120), () => new LightTextBox { Multiline = true, Text = "First line\r\nSecond line", Size = new Size(240, 96) },
                rest,
                State("Focused", control => ((LightControl)control).ForceFocusVisual = true),
                disabled));

            rows.Add(new PreviewRow("Text input", "Rich text box", new Size(270, 120), () => new LightRichTextBox { Text = "Rich text", Size = new Size(240, 96) },
                rest,
                State("Focused", control => ((LightControl)control).ForceFocusVisual = true),
                disabled));


            rows.Add(new PreviewRow("Text input", "Number box, draggable, no spin buttons", wide, () => new LightNumberBox { Value = 42, IsDraggable = true, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Hidden, Size = new Size(240, 32) },
                rest,
                pointerOver,
                State("Focused", control => ((LightControl)control).ForceFocusVisual = true),
                disabled));

            rows.Add(new PreviewRow("Text input", "Vector box", new Size(390, 56), () => new LightVectorBox { Sizing = ControlSizing.Modern, X = 1.25m, Y = -0.5m, Z = 3m, Size = new Size(360, 32) },
                rest,
                State("Second box focused", control => ((LightVectorBox)control).GetBox(1).ForceFocusVisual = true),
                disabled));

            rows.Add(new PreviewRow("Text input", "Vector box, color", new Size(390, 56), () => new LightVectorBox { Sizing = ControlSizing.Modern, Components = 4, ComponentNames = new string[] { "R", "G", "B", "A" }, Minimum = 0, Maximum = 255, DecimalPlaces = 0, DragSpeed = 1, X = 255, Y = 128, Z = 64, W = 255, Size = new Size(360, 32) },
                rest,
                State("No axis colors", control => ((LightVectorBox)control).ShowAxisColors = false),
                disabled));


            /* Selection. */
            Func<Control> createComboBox = () =>
            {
                LightComboBox comboBox = new LightComboBox { PlaceholderText = "Pick an option", Size = new Size(220, 32) };
                comboBox.Items.Add("Red");
                comboBox.Items.Add("Green");
                comboBox.Items.Add("Blue");
                return comboBox;
            };

            rows.Add(new PreviewRow("Selection", "Combo box", new Size(250, 56), createComboBox,
                State("Placeholder", control => Force(control, VisualState.Rest)),
                State("Selected", control => { Force(control, VisualState.Rest); ((LightComboBox)control).SelectedIndex = 1; }),
                State("Pointer over", control => { Force(control, VisualState.PointerOver); ((LightComboBox)control).SelectedIndex = 1; }),
                State("Pressed", control => { Force(control, VisualState.Pressed); ((LightComboBox)control).SelectedIndex = 1; }),
                State("Keyboard focus", control => { Force(control, VisualState.Rest); ((LightComboBox)control).SelectedIndex = 1; ((LightControl)control).ForceFocusVisual = true; }),
                State("Disabled", control => { Force(control, VisualState.Rest); ((LightComboBox)control).SelectedIndex = 1; control.Enabled = false; })));

            rows.Add(new PreviewRow("Selection", "Combo box, open list", new Size(260, 190), "Open, second item pointed at", owner =>
            {
                LightComboBox comboBox = (LightComboBox)createComboBox();
                comboBox.Items.Add("Yellow");
                owner.Controls.Add(comboBox);
                comboBox.SelectedIndex = 1;
                Bitmap image = comboBox.RenderDropDownPreview(2);
                owner.Controls.Remove(comboBox);
                comboBox.Dispose();
                return image;
            }));

            Func<Control> createEditableComboBox = () =>
            {
                LightComboBox comboBox = (LightComboBox)createComboBox();
                comboBox.IsEditable = true;
                comboBox.PlaceholderText = "Type or pick a color";
                return comboBox;
            };

            rows.Add(new PreviewRow("Selection", "Editable combo box", new Size(250, 56), createEditableComboBox,
                State("Placeholder", control => Force(control, VisualState.Rest)),
                State("Pointer over", control => Force(control, VisualState.PointerOver)),
                State("Focused", control => ((LightControl)control).ForceFocusVisual = true),
                State("With text", control => control.Text = "Turquoise"),
                State("Disabled", control => { control.Text = "Green"; control.Enabled = false; })));

            rows.Add(new PreviewRow("Selection", "System combo box", new Size(250, 56), () =>
            {
                LightSystemComboBox comboBox = new LightSystemComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Size = new Size(220, 32) };
                comboBox.Items.AddRange(new object[] { "Red", "Green", "Blue" });
                comboBox.SelectedIndex = 1;
                return comboBox;
            }, rest, disabled));

            rows.Add(new PreviewRow("Selection", "List box", new Size(270, 200), () =>
            {
                LightListBox list = new LightListBox { Size = new Size(240, 36 * 5) };
                list.Items.AddRange(new object[] { "Home", "Documents", "Pictures", "Music", "Videos" });
                return list;
            },
                State("Selected and pointer over", control => { LightListBox list = (LightListBox)control; list.SelectedIndex = 1; list.ForcedHotIndex = 3; }),
                State("Check boxes", control => { LightListBox list = (LightListBox)control; list.CheckBoxes = true; list.SetItemChecked(0, true); list.SetItemChecked(2, true); list.SelectedIndex = 2; }),
                State("Disabled", control => { LightListBox list = (LightListBox)control; list.SelectedIndex = 1; list.Enabled = false; })));

            rows.Add(new PreviewRow("Selection", "Date picker", new Size(230, 56), () => new LightDatePicker { Value = sampleDate, Size = new Size(200, 32) }, interactiveStates));
            rows.Add(new PreviewRow("Selection", "Time picker", new Size(270, 56), () => new LightTimePicker { Time = new TimeSpan(14, 30, 0), Size = new Size(240, 32) }, interactiveStates));
            rows.Add(new PreviewRow("Selection", "Calendar", new Size(320, 352), () => new LightCalendar { SelectedDate = sampleDate.AddDays(3), Size = new Size(296, 328) },
                State("Selected and pointer over", control => ((LightCalendar)control).ForcedHotDate = sampleDate.AddDays(8)),
                disabled));


            /* Ranges. */
            rows.Add(new PreviewRow("Ranges", "Slider", new Size(230, 56), () => new LightSlider { Value = 40, Size = new Size(200, 32) }, interactiveStates));
            rows.Add(new PreviewRow("Ranges", "Slider with ticks", new Size(230, 56), () => new LightSlider { Value = 70, TickFrequency = 10, Size = new Size(200, 32) }, rest, disabled));
            rows.Add(new PreviewRow("Ranges", "Slider with header and labels", new Size(230, 84), () => new LightSlider { Header = "Volume", Value = 50, TickFrequency = 10, MinorTickFrequency = 2, TickPlacement = TickPlacement.Inline, ShowTickLabels = true, Size = new Size(200, 72) }, rest, disabled));
            rows.Add(new PreviewRow("Ranges", "Slider with passed ticks highlighted", new Size(230, 64), () => new LightSlider { Value = 50, TickFrequency = 10, MinorTickFrequency = 2, ShowTickLabels = true, HighlightPassedTicks = true, Size = new Size(200, 52) }, rest, disabled));
            rows.Add(new PreviewRow("Ranges", "Track bar", new Size(230, 56), () => new LightTrackBar { Value = 6, Size = new Size(200, 32) }, interactiveStates));
            rows.Add(new PreviewRow("Ranges", "Track bar, ticks on both sides", new Size(230, 56), () => new LightTrackBar { Value = 3, TickStyle = TickStyle.Both, Size = new Size(200, 32) }, rest, disabled));
            rows.Add(new PreviewRow("Ranges", "Progress bar", new Size(230, 40), () => new LightProgressBar { Size = new Size(200, 4) },
                State("Empty", control => { }),
                State("40%", control => ((LightProgressBar)control).Value = 40),
                State("Paused", control => { ((LightProgressBar)control).Value = 60; ((LightProgressBar)control).State = ProgressState.Paused; }),
                State("Error", control => { ((LightProgressBar)control).Value = 80; ((LightProgressBar)control).State = ProgressState.Error; }),
                State("Indeterminate", control => { ((LightProgressBar)control).ForcedPhase = 0.35f; ((LightProgressBar)control).IsIndeterminate = true; }),
                State("Disabled", control => { ((LightProgressBar)control).Value = 40; control.Enabled = false; })));
            rows.Add(new PreviewRow("Ranges", "Progress ring", new Size(80, 64), () => new LightProgressRing { Size = new Size(32, 32) },
                State("Indeterminate", control => ((LightProgressRing)control).ForcedPhase = 0.3f),
                State("65%", control => { ((LightProgressRing)control).IsIndeterminate = false; ((LightProgressRing)control).Value = 65; }),
                State("Disabled", control => { ((LightProgressRing)control).ForcedPhase = 0.3f; control.Enabled = false; })));
            rows.Add(new PreviewRow("Ranges", "Scroll bar", new Size(200, 184), () => new LightScrollBar { Size = new Size(16, 160), Value = 30 },
                State("Rest", control => Force(control, VisualState.Rest)),
                State("Pointer over", control => Force(control, VisualState.PointerOver)),
                State("Horizontal", control => { LightScrollBar scrollBar = (LightScrollBar)control; scrollBar.Orientation = Orientation.Horizontal; scrollBar.Size = new Size(160, 16); Force(control, VisualState.Rest); }),
                State("Horizontal, pointer over", control => { LightScrollBar scrollBar = (LightScrollBar)control; scrollBar.Orientation = Orientation.Horizontal; scrollBar.Size = new Size(160, 16); Force(control, VisualState.PointerOver); })));


            rows.Add(new PreviewRow("Ranges", "Range slider", new Size(230, 56), () => new LightRangeSlider { RangeStart = 25, RangeEnd = 70, Size = new Size(200, 32) }, interactiveStates));
            rows.Add(new PreviewRow("Ranges", "Range slider with header", new Size(230, 76), () => new LightRangeSlider { Header = "Price", Maximum = 500, StepFrequency = 10, RangeStart = 120, RangeEnd = 380, Size = new Size(200, 56) }, rest, disabled));


            /* Color picker. */
            rows.Add(new PreviewRow("Color picker", "Color picker button", new Size(110, 56), () => new LightColorPickerButton { Color = Color.FromArgb(0x00, 0x78, 0xD4), Size = new Size(72, 32) }, interactiveStates));
            rows.Add(new PreviewRow("Color picker", "Color picker button with hex code", new Size(180, 56), () => new LightColorPickerButton { Color = Color.FromArgb(0xE7, 0x48, 0x56), ShowColorText = true, Size = new Size(150, 32) }, rest, pointerOver, disabled));

            rows.Add(new PreviewRow("Color picker", "Color picker", new Size(340, 590), () => new LightColorPicker { Width = 312, Color = Color.FromArgb(0xE7, 0x48, 0x56) },
                State("Default", control => Force(control, VisualState.Rest)),
                State("Opacity and previous color", control => { LightColorPicker picker = (LightColorPicker)control; picker.IsAlphaEnabled = true; picker.Color = Color.FromArgb(0xB0, 0x2D, 0x9C, 0xDB); picker.PreviousColor = Color.FromArgb(0xFF, 0x60, 0xCD, 0xFF); Force(control, VisualState.Rest); }),
                State("HSV channels", control => { ((LightColorPicker)control).ChannelMode = ColorChannelMode.Hsv; Force(control, VisualState.Rest); }),
                State("Disabled", control => { Force(control, VisualState.Rest); control.Enabled = false; })));

            rows.Add(new PreviewRow("Color picker", "Color picker button, open", new Size(380, 520), "Open", owner =>
            {
                using (LightColorPickerButton button = new LightColorPickerButton { Color = Color.FromArgb(0x6C, 0xCB, 0x5F) })
                {
                    button.ColorPicker.IsColorChannelTextInputVisible = false;
                    owner.Controls.Add(button);
                    try
                    {
                        return button.RenderDropDownPreview(owner);
                    }
                    finally
                    {
                        owner.Controls.Remove(button);
                    }
                }
            }, () => new LightColorPickerButton { Color = Color.FromArgb(0x6C, 0xCB, 0x5F), Size = new Size(72, 32) }));


            /* Containers. */
            rows.Add(new PreviewRow("Containers", "Card", new Size(360, 170), () =>
            {
                LightCard card = new LightCard { Header = "General", Size = new Size(320, 140) };
                card.Controls.Add(new LightLabel { Text = "Cards group related settings.", Location = new Point(16, 56) });
                card.Controls.Add(new LightToggleSwitch { IsOn = true, Location = new Point(16, 84), Size = new Size(150, 32) });
                return card;
            }, rest, disabled));

            rows.Add(new PreviewRow("Containers", "Expander", new Size(360, 170), () =>
            {
                LightExpander expander = new LightExpander { Header = "Advanced options", Size = new Size(320, 140) };
                expander.Controls.Add(new LightCheckBox { Text = "Show hidden files", Location = new Point(16, 64), Size = new Size(200, 32) });
                return expander;
            },
                State("Expanded", control => { }),
                State("Collapsed", control => ((LightExpander)control).IsExpanded = false)));

            rows.Add(new PreviewRow("Containers", "Info bar", new Size(500, 72), () => new LightInfoBar { Title = "Title", Message = "A short message about something.", Size = new Size(470, 48) },
                State("Informational", control => { }),
                State("Success", control => ((LightInfoBar)control).Severity = InfoBarSeverity.Success),
                State("Warning", control => ((LightInfoBar)control).Severity = InfoBarSeverity.Warning),
                State("Error", control => ((LightInfoBar)control).Severity = InfoBarSeverity.Error)));

            rows.Add(new PreviewRow("Containers", "Tab control", new Size(380, 170), () =>
            {
                LightTabControl tabs = new LightTabControl { Size = new Size(350, 140) };
                tabs.TabPages.Add("General");
                tabs.TabPages.Add("Display");
                tabs.TabPages.Add("About");
                tabs.TabPages[0].Controls.Add(new LightLabel { Text = "Page content", Location = new Point(12, 12) });
                return tabs;
            }, rest));

            rows.Add(new PreviewRow("Containers", "Split container", new Size(380, 150), () =>
            {
                LightSplitContainer split = new LightSplitContainer { Size = new Size(350, 120), SplitterDistance = 140 };
                split.Panel1.Controls.Add(new LightLabel { Text = "Left", Location = new Point(12, 12) });
                split.Panel2.Controls.Add(new LightLabel { Text = "Right", Location = new Point(12, 12) });
                return split;
            }, rest));


            rows.Add(new PreviewRow("Containers", "Tab view", new Size(450, 200), () => CreateTabView(3, new Size(420, 170)),
                rest,
                State("Third tab pointed at", control => { LightTabView tabView = (LightTabView)control; tabView.ForcedHotItem = tabView.TabItems[2]; }),
                State("Close buttons on pointer over", control => { LightTabView tabView = (LightTabView)control; tabView.CloseButtonOverlayMode = TabViewCloseButtonOverlayMode.OnPointerOver; tabView.SelectedIndex = 1; }),
                disabled));

            rows.Add(new PreviewRow("Containers", "Tab view, more tabs than room", new Size(450, 200), () => CreateTabView(8, new Size(420, 170)),
                rest,
                State("Last tab selected", control => ((LightTabView)control).SelectedIndex = 7)));

            rows.Add(new PreviewRow("Containers", "Flyout", new Size(320, 160), "Open", owner =>
            {
                Control content;
                using (LightFlyout flyout = CreateFlyout(out content))
                {
                    owner.Controls.Add(content);
                    try
                    {
                        return flyout.RenderPreview(owner);
                    }
                    finally
                    {
                        owner.Controls.Remove(content);
                        content.Dispose();
                    }
                }
            }, CreateFlyoutButton));

            rows.Add(new PreviewRow("Containers", "Separator", new Size(270, 40), () => new LightSeparator { Size = new Size(240, 16) }, rest, disabled));
            rows.Add(new PreviewRow("Containers", "Separator with header", new Size(270, 40), () => new LightSeparator { Header = "Advanced", Size = new Size(240, 20) },
                State("Left", control => { }),
                State("Center", control => ((LightSeparator)control).HeaderAlignment = HorizontalAlignment.Center),
                State("Right", control => ((LightSeparator)control).HeaderAlignment = HorizontalAlignment.Right),
                disabled));


            /* Text. */
            rows.Add(new PreviewRow("Text", "Type ramp", new Size(560, 300), () =>
            {
                FlowLayoutPanel stack = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, Size = new Size(540, 280), BackColor = Color.Transparent };
                foreach (TextStyle style in new TextStyle[] { TextStyle.Caption, TextStyle.Body, TextStyle.BodyStrong, TextStyle.BodyLarge, TextStyle.Subtitle, TextStyle.Title })
                    stack.Controls.Add(new LightLabel { Text = style.ToString(), TextStyle = style });

                return stack;
            }, rest));

            rows.Add(new PreviewRow("Text", "Text colors", new Size(560, 60), () =>
            {
                FlowLayoutPanel line = new FlowLayoutPanel { Size = new Size(540, 32), BackColor = Color.Transparent };
                foreach (TextLevel level in new TextLevel[] { TextLevel.Primary, TextLevel.Secondary, TextLevel.Tertiary, TextLevel.Disabled, TextLevel.Accent })
                    line.Controls.Add(new LightLabel { Text = level.ToString(), TextLevel = level, Margin = new Padding(0, 0, 24, 0) });

                return line;
            }, rest));


            /* Data. */
            rows.Add(new PreviewRow("Data", "List view", new Size(460, 190), () =>
            {
                LightListView list = new LightListView { Size = new Size(430, 160) };
                list.Columns.Add("Name", 160);
                list.Columns.Add("Type", 120);
                list.Columns.Add("Size", 100, HorizontalAlignment.Right);
                list.Items.Add(new ListViewItem(new string[] { "Report.docx", "Document", "24 KB" }));
                list.Items.Add(new ListViewItem(new string[] { "Photo.png", "Image", "2.1 MB" }));
                list.Items.Add(new ListViewItem(new string[] { "Notes.txt", "Text", "3 KB" }));
                list.Items[1].Selected = true;
                return list;
            }, rest, disabled));

            rows.Add(new PreviewRow("Data", "Tree view", new Size(300, 210), () =>
            {
                LightTreeView tree = new LightTreeView { Size = new Size(270, 180) };
                TreeNode root = tree.Nodes.Add("Project");
                root.Nodes.Add("Source");
                TreeNode assets = root.Nodes.Add("Assets");
                assets.Nodes.Add("Icons");
                tree.Nodes.Add("Settings").Nodes.Add("Hidden");
                root.Expand();
                tree.SelectedNode = assets;
                return tree;
            }, rest, disabled));

            rows.Add(new PreviewRow("Data", "Data grid view", new Size(460, 190), () =>
            {
                LightDataGridView grid = new LightDataGridView { Size = new Size(430, 160), AllowUserToAddRows = false };
                grid.Columns.Add("Name", "Name");
                grid.Columns.Add("Type", "Type");
                grid.Columns.Add("Size", "Size");
                grid.Rows.Add("Budget.xlsx", "Spreadsheet", "48 KB");
                grid.Rows.Add("Holiday.jpg", "Image", "3.4 MB");
                grid.Rows.Add("Notes.txt", "Text", "2 KB");
                return grid;
            }, rest));


            rows.Add(new PreviewRow("Data", "Sparkline", new Size(230, 72), () => { LightSparkline sparkline = new LightSparkline { Size = new Size(200, 48), ValueFormat = "F0" }; sparkline.SetValues(sampleValues); return sparkline; },
                State("Line", control => { }),
                State("Area", control => ((LightSparkline)control).ChartStyle = SparklineStyle.Area),
                State("Bars", control => ((LightSparkline)control).ChartStyle = SparklineStyle.Bars),
                State("Overlay text", control => { ((LightSparkline)control).ChartStyle = SparklineStyle.Area; ((LightSparkline)control).OverlayText = "Frame time 16.4 ms"; control.Height = 56; }),
                disabled));


            /* Menus. */
            rows.Add(new PreviewRow("Menus", "Menu strip", new Size(380, 56), () =>
            {
                LightMenuStrip menu = new LightMenuStrip { Dock = DockStyle.None, Size = new Size(350, 32) };
                menu.Items.Add("File");
                menu.Items.Add("Edit");
                menu.Items.Add("View");
                return menu;
            }, rest));

            rows.Add(new PreviewRow("Menus", "Tool strip", new Size(380, 56), () =>
            {
                LightToolStrip toolStrip = new LightToolStrip { Dock = DockStyle.None, Size = new Size(350, 32) };
                toolStrip.Items.Add(new ToolStripButton("Open"));
                toolStrip.Items.Add(new ToolStripButton("Save") { Checked = true });
                toolStrip.Items.Add(new ToolStripSeparator());
                toolStrip.Items.Add(new ToolStripDropDownButton("More"));
                return toolStrip;
            }, rest));

            rows.Add(new PreviewRow("Menus", "Status strip", new Size(380, 56), () =>
            {
                LightStatusStrip statusStrip = new LightStatusStrip { Dock = DockStyle.None, Size = new Size(350, 26) };
                statusStrip.Items.Add(new ToolStripStatusLabel("Ready"));
                statusStrip.Items.Add(new ToolStripStatusLabel("12 items"));
                return statusStrip;
            }, rest));

            rows.Add(new PreviewRow("Menus", "Context menu", new Size(300, 300), "Open, second item pointed at", owner =>
            {
                using (LightContextMenu menu = new LightContextMenu())
                {
                    menu.Items.Add("Cut").ShortcutText = "Ctrl+X";
                    menu.Items.Add("Copy").ShortcutText = "Ctrl+C";
                    menu.Items.Add("Paste").ShortcutText = "Ctrl+V";
                    menu.Items.AddSeparator();
                    menu.Items.Add("Word wrap").Checked = true;

                    LightMenuItem sort = menu.Items.Add("Sort by");
                    sort.Items.Add("Name");
                    sort.Items.Add("Date");

                    LightMenuItem disabledItem = menu.Items.Add("Properties");
                    disabledItem.Enabled = false;
                    return menu.RenderPreview(owner, 1);
                }
            }));

            rows.Add(new PreviewRow("Menus", "Tool tip", new Size(380, 80), "Shown", owner => LightToolTip.RenderPreview(owner, "Renders every control in every state.")));


            /* Custom colors: the same controls with some of their state colors replaced, the rest still follows the theme. */
            rows.Add(new PreviewRow("Custom colors", "Button, purple", small, CreatePurpleButton, interactiveStates));
            rows.Add(new PreviewRow("Custom colors", "Check box, red when checked", small, () => With(new LightCheckBox { Text = "Checked", Checked = true, Size = new Size(150, 32) }, toggle => ColorToggle(toggle)), interactiveStates));
            rows.Add(new PreviewRow("Custom colors", "Toggle switch, red when on", small, () => With(new LightToggleSwitch { IsOn = true, Size = new Size(150, 32) }, toggle => ColorToggle(toggle)), interactiveStates));
            rows.Add(new PreviewRow("Custom colors", "Text box, green border", wide, () => With(new LightTextBox { Text = "Typed text", Size = new Size(240, 32) }, box =>
            {
                box.Colors.Border.Default = Color.FromArgb(0x2E, 0x8B, 0x2E);
                box.Colors.Border.Hovered = Color.FromArgb(0x3F, 0xA9, 0x3F);
                box.Colors.Border.Focused = Color.FromArgb(0x6C, 0xCB, 0x5F);
            }), interactiveStates));


            /* Custom fonts: font files embedded in the Gallery, picked with ResourceFont. Font's size and style still count. */
            rows.Add(new PreviewRow("Custom fonts", "Button, Comfortaa", small, () => new LightButton { Text = "Comfortaa", ResourceFont = "Comfortaa", Size = new Size(120, 32) }, interactiveStates));
            rows.Add(new PreviewRow("Custom fonts", "Accent button, Comfortaa bold", small, () => new LightButton { Text = "Bold", Style = ButtonStyle.Accent, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ResourceFont = "Comfortaa", Size = new Size(120, 32) }, rest, pointerOver, disabled));
            rows.Add(new PreviewRow("Custom fonts", "Check box, Comfortaa", small, () => new LightCheckBox { Text = "Checked", Checked = true, ResourceFont = "Comfortaa", Size = new Size(150, 32) }, rest, pointerOver, disabled));
            rows.Add(new PreviewRow("Custom fonts", "Toggle switch, Comfortaa", small, () => new LightToggleSwitch { IsOn = true, ResourceFont = "Comfortaa", Size = new Size(150, 32) }, rest, pointerOver, disabled));

            rows.Add(new PreviewRow("Custom fonts", "Combo box, Comfortaa", new Size(250, 56), () =>
            {
                LightComboBox comboBox = new LightComboBox { ResourceFont = "Comfortaa", Size = new Size(220, 32) };
                comboBox.Items.AddRange(new object[] { "Red", "Green", "Blue" });
                comboBox.SelectedIndex = 1;
                return comboBox;
            }, rest, pointerOver, disabled));

            rows.Add(new PreviewRow("Custom fonts", "Text box, JetBrains Mono", wide, () => new LightTextBox { Text = "var answer = 42;", ResourceFont = "JetBrains Mono", Size = new Size(240, 32) },
                rest,
                State("Focused", control => ((LightControl)control).ForceFocusVisual = true),
                disabled));

            rows.Add(new PreviewRow("Custom fonts", "Number box, JetBrains Mono", wide, () => new LightNumberBox { Maximum = 9999, Value = 1024, ResourceFont = "JetBrains Mono", Size = new Size(240, 32) }, rest, disabled));

            rows.Add(new PreviewRow("Custom fonts", "Card and labels, Comfortaa", new Size(360, 170), () =>
            {
                LightCard card = new LightCard { Header = "Card header", ResourceFont = "Comfortaa", Size = new Size(320, 140) };
                card.Controls.Add(new LightLabel { Text = "Body text in the type ramp.", ResourceFont = "Comfortaa", Location = new Point(16, 56), AutoSize = true });
                card.Controls.Add(new LightLabel { Text = "Caption text", TextStyle = TextStyle.Caption, TextLevel = TextLevel.Secondary, ResourceFont = "Comfortaa", Location = new Point(16, 84), AutoSize = true });
                return card;
            }, rest, disabled));

            rows.Add(new PreviewRow("Custom fonts", "Type ramp, Comfortaa", new Size(560, 300), () =>
            {
                FlowLayoutPanel stack = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, Size = new Size(540, 280), BackColor = Color.Transparent };
                foreach (TextStyle style in new TextStyle[] { TextStyle.Caption, TextStyle.Body, TextStyle.BodyStrong, TextStyle.BodyLarge, TextStyle.Subtitle, TextStyle.Title })
                    stack.Controls.Add(new LightLabel { Text = style.ToString(), TextStyle = style, ResourceFont = "Comfortaa", AutoSize = true });

                return stack;
            }, rest));

            return rows;
        }






        public static void ExportAll(string folder)
        {
            ThemeMode previousMode = Theme.Mode;

            try
            {
                foreach (ThemeMode mode in new ThemeMode[] { ThemeMode.Dark, ThemeMode.Light })
                {
                    Theme.Mode = mode;
                    using (Bitmap sheet = Render())
                    {
                        sheet.Save(Path.Combine(folder, "PreviewSheet_" + mode + ".png"), ImageFormat.Png);
                    }
                }
            }
            finally
            {
                Theme.Mode = previousMode;
            }
        }


        /* The file name of a group's picture in docs: "Text input" becomes text-input. */
        public static string GetSlug(string group)
        {
            return group.ToLowerInvariant().Replace(' ', '-');
        }


        /*
            * One picture per group and theme for the README, at 100% scaling: docs/<group>-light.png, -dark.png and -black.png.
            * The pictures have no group title, the README has one above each.
        */
        public static void ExportDocs(string folder)
        {
            ThemeMode previousMode = Theme.Mode;

            try
            {
                List<string> groups = CreateRows().Select(row => row.group).Distinct().ToList();
                foreach (ThemeMode mode in new ThemeMode[] { ThemeMode.Light, ThemeMode.Dark, ThemeMode.Black })
                {
                    Theme.Mode = mode;
                    foreach (string group in groups)
                    {
                        using (Bitmap picture = Render(group))
                        {
                            picture.Save(Path.Combine(folder, GetSlug(group) + "-" + mode.ToString().ToLowerInvariant() + ".png"), ImageFormat.Png);
                        }
                    }
                }
            }
            finally
            {
                Theme.Mode = previousMode;
            }
        }


        public static Bitmap Render()
        {
            return Render(null);
        }


        /* Every group with its title, or one group without it. */
        public static Bitmap Render(string onlyGroup)
        {
            List<PreviewRow> rows = CreateRows().Where(row => onlyGroup == null || row.group == onlyGroup).ToList();
            bool hasGroupTitles = onlyGroup == null;
            Palette palette = Theme.Palette;
            bool wasAnimating = Animator.IsEnabled;
            Animator.IsEnabled = false;

            using (LightForm host = new LightForm())
            {
                host.FormBorderStyle = FormBorderStyle.None;
                host.ShowInTaskbar = false;
                host.StartPosition = FormStartPosition.Manual;
                host.Location = new Point(-32000, -32000);
                host.Size = new Size(1200, 900);
                host.Show();

                float scale = host.DeviceDpi / 96f;
                Func<int, int> dip = value => (int)Math.Round(value * scale);

                int rowsWidth = rows.Max(row => row.states.Length * (dip(row.cellSize.Width) + dip(gap)));
                int width = dip(labelWidth) + rowsWidth + dip(gap);
                int height = dip(gap);
                string lastGroup = null;

                foreach (PreviewRow row in rows)
                {
                    if (row.group != lastGroup)
                    {
                        if (hasGroupTitles)
                            height += dip(groupHeaderHeight);

                        lastGroup = row.group;
                    }

                    height += dip(stateHeaderHeight) + dip(row.cellSize.Height) + dip(gap);
                }

                Bitmap sheet = new Bitmap(width, height);
                using (Graphics graphics = Graphics.FromImage(sheet))
                {
                    graphics.Clear(palette.SolidBackgroundBase);

                    Font groupFont = Typography.GetFont(TextStyle.Subtitle);
                    Font labelFont = Typography.GetFont(TextStyle.BodyStrong);
                    Font stateFont = Typography.GetFont(TextStyle.Caption);
                    Color background = palette.SolidBackgroundBase;

                    int y = dip(gap);
                    lastGroup = null;

                    foreach (PreviewRow row in rows)
                    {
                        if (row.group != lastGroup && hasGroupTitles)
                        {
                            Rendering.DrawText(graphics, row.group, groupFont, new Rectangle(dip(gap), y, width, dip(groupHeaderHeight)), palette.TextPrimary, background, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                            y += dip(groupHeaderHeight);
                        }

                        lastGroup = row.group;

                        int cellWidth = dip(row.cellSize.Width);
                        int cellHeight = dip(row.cellSize.Height);
                        Rendering.DrawText(graphics, row.name, labelFont, new Rectangle(dip(gap), y + dip(stateHeaderHeight), dip(labelWidth) - dip(gap) * 2, cellHeight), palette.TextPrimary, background, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

                        for (int i = 0; i < row.states.Length; i++)
                        {
                            int x = dip(labelWidth) + i * (cellWidth + dip(gap));
                            Rendering.DrawText(graphics, row.states[i].name, stateFont, new Rectangle(x, y, cellWidth, dip(stateHeaderHeight)), palette.TextSecondary, background, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

                            Rectangle cellBounds = new Rectangle(x, y + dip(stateHeaderHeight), cellWidth, cellHeight);

                            if (row.renderImage != null)
                                RenderImageCell(host, graphics, row, cellBounds, scale);
                            else
                                RenderCell(host, graphics, row, row.states[i], cellBounds, scale);
                        }

                        y += dip(stateHeaderHeight) + cellHeight + dip(gap);
                    }
                }

                host.Hide();
                Animator.IsEnabled = wasAnimating;
                return sheet;
            }
        }


        private static void RenderImageCell(Form host, Graphics graphics, PreviewRow row, Rectangle bounds, float scale)
        {
            try
            {
                using (Bitmap image = row.renderImage(host))
                {
                    graphics.DrawImage(image, bounds.X, bounds.Y + Math.Max(0, (bounds.Height - image.Height) / 2), image.Width, image.Height);
                }
            }
            catch (Exception ex)
            {
                TextRenderer.DrawText(graphics, ex.GetType().Name + ": " + ex.Message, Typography.GetFont(TextStyle.Caption), bounds, Theme.Palette.Critical, TextFormatFlags.WordBreak);
            }
        }


        private static void RenderCell(Form host, Graphics graphics, PreviewRow row, PreviewState state, Rectangle bounds, float scale)
        {
            LightPanel cell = new LightPanel();
            cell.Size = bounds.Size;
            host.Controls.Add(cell);

            try
            {
                Control control = row.create();
                control.Size = new Size((int)Math.Round(control.Width * scale), (int)Math.Round(control.Height * scale));
                cell.Controls.Add(control);
                state.apply(control);
                control.Location = new Point((int)Math.Round(12 * scale), Math.Max(0, (cell.Height - control.Height) / 2));

                cell.CreateControl();
                cell.PerformLayout();
                Application.DoEvents();

                using (Bitmap bitmap = new Bitmap(bounds.Width, bounds.Height))
                {
                    cell.DrawToBitmap(bitmap, new Rectangle(0, 0, bounds.Width, bounds.Height));
                    graphics.DrawImage(bitmap, bounds.Location);
                }
            }
            catch (Exception ex)
            {
                TextRenderer.DrawText(graphics, ex.GetType().Name + ": " + ex.Message, Typography.GetFont(TextStyle.Caption), bounds, Theme.Palette.Critical, TextFormatFlags.WordBreak);
            }
            finally
            {
                host.Controls.Remove(cell);
                cell.Dispose();
            }
        }
    }
}
