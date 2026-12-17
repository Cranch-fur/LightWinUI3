using System;
using System.Collections.Generic;
using System.ComponentModel;






namespace LightWinUI3
{
    /*
        * The optional colors of one control, grouped by part. Every color left empty follows the theme.
        * The Colors property of each LightWinUI3 control holds one of these.
    */
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public abstract class ControlColors
    {
        private readonly List<StateColors> parts = new List<StateColors>();
        private readonly List<ControlColors> groups = new List<ControlColors>();


        /* Raised when any of the colors changes, the owning control repaints on it. */
        public event EventHandler Changed;


        protected T AddPart<T>(T part) where T : StateColors
        {
            part.Changed += Member_Changed;
            this.parts.Add(part);
            return part;
        }


        protected T AddGroup<T>(T group) where T : ControlColors
        {
            group.Changed += Member_Changed;
            this.groups.Add(group);
            return group;
        }


        private void Member_Changed(object sender, EventArgs e)
        {
            EventHandler handler = this.Changed;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }


        /* Clears every color, the control follows the theme again. */
        public void Reset()
        {
            foreach (StateColors part in this.parts)
                part.Reset();

            foreach (ControlColors group in this.groups)
                group.Reset();
        }


        [Browsable(false)]
        public bool IsEmpty
        {
            get
            {
                foreach (StateColors part in this.parts)
                {
                    if (part.IsEmpty == false)
                        return false;
                }

                foreach (ControlColors group in this.groups)
                {
                    if (group.IsEmpty == false)
                        return false;
                }

                return true;
            }
        }


        /* Keeps the collapsed row in the Properties window empty. */
        public override string ToString()
        {
            return "";
        }
    }






    /* The optional colors of LightButton. */
    public sealed class ButtonColors : ControlColors
    {
        public ButtonColors()
        {
            this.Fill = this.AddPart(new ButtonStateColors());
            this.Border = this.AddPart(new ButtonStateColors());
            this.Text = this.AddPart(new ButtonStateColors());
        }


        [Category("Appearance")]
        [Description("The background.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The outline.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Border { get; private set; }


        [Category("Appearance")]
        [Description("The text.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Text { get; private set; }
    }






    /* The optional colors of LightHyperlinkButton. */
    public sealed class HyperlinkButtonColors : ControlColors
    {
        public HyperlinkButtonColors()
        {
            this.Fill = this.AddPart(new ButtonStateColors());
            this.Text = this.AddPart(new ButtonStateColors());
        }


        [Category("Appearance")]
        [Description("The background shown on hover and press.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The link text.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Text { get; private set; }
    }






    /* The optional colors of LightCheckBox, LightRadioButton and LightToggleSwitch. */
    public sealed class ToggleColors : ControlColors
    {
        public ToggleColors()
        {
            this.Fill = this.AddPart(new ToggleStateColors());
            this.Border = this.AddPart(new ToggleStateColors());
            this.Glyph = this.AddPart(new ToggleStateColors());
            this.Text = this.AddPart(new ToggleStateColors());
        }


        [Category("Appearance")]
        [Description("The box, circle or track.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ToggleStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The outline of the box, circle or track.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ToggleStateColors Border { get; private set; }


        [Category("Appearance")]
        [Description("The check mark, dot or knob.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ToggleStateColors Glyph { get; private set; }


        [Category("Appearance")]
        [Description("The label.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ToggleStateColors Text { get; private set; }
    }






    /* The optional colors of LightTextBox, LightRichTextBox and LightMaskedTextBox. */
    public sealed class InputColors : ControlColors
    {
        public InputColors()
        {
            this.Fill = this.AddPart(new InputStateColors());
            this.Border = this.AddPart(new InputStateColors());
            this.Text = this.AddPart(new InputStateColors());
        }


        [Category("Appearance")]
        [Description("The background.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public InputStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The outline, including the line along the bottom.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public InputStateColors Border { get; private set; }


        [Category("Appearance")]
        [Description("The typed text.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public InputStateColors Text { get; private set; }
    }






    /* The optional colors of LightNumberBox. */
    public sealed class NumberBoxColors : ControlColors
    {
        public NumberBoxColors()
        {
            this.Fill = this.AddPart(new InputStateColors());
            this.Border = this.AddPart(new InputStateColors());
            this.Text = this.AddPart(new InputStateColors());
            this.Glyph = this.AddPart(new InputStateColors());
        }


        [Category("Appearance")]
        [Description("The background.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public InputStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The outline, including the line along the bottom.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public InputStateColors Border { get; private set; }


        [Category("Appearance")]
        [Description("The typed number.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public InputStateColors Text { get; private set; }


        [Category("Appearance")]
        [Description("The up and down arrows.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public InputStateColors Glyph { get; private set; }
    }






    /* The optional colors of the drop-down list of LightComboBox. */
    public sealed class DropDownColors : ControlColors
    {
        public DropDownColors()
        {
            this.Fill = this.AddPart(new SurfaceStateColors());
            this.Border = this.AddPart(new SurfaceStateColors());
            this.ItemFill = this.AddPart(new ItemStateColors());
            this.ItemText = this.AddPart(new ItemStateColors());
            this.Indicator = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The background of the list.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The outline of the list.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Border { get; private set; }


        [Category("Appearance")]
        [Description("The background of the items.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ItemStateColors ItemFill { get; private set; }


        [Category("Appearance")]
        [Description("The text of the items.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ItemStateColors ItemText { get; private set; }


        [Category("Appearance")]
        [Description("The bar beside the selected item.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Indicator { get; private set; }
    }






    /* The optional colors of LightComboBox. */
    public sealed class ComboBoxColors : ControlColors
    {
        public ComboBoxColors()
        {
            this.Fill = this.AddPart(new InputStateColors());
            this.Border = this.AddPart(new InputStateColors());
            this.Text = this.AddPart(new InputStateColors());
            this.Glyph = this.AddPart(new InputStateColors());
            this.DropDown = this.AddGroup(new DropDownColors());
        }


        [Category("Appearance")]
        [Description("The background.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public InputStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The outline, including the line along the bottom.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public InputStateColors Border { get; private set; }


        [Category("Appearance")]
        [Description("The selected or typed text.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public InputStateColors Text { get; private set; }


        [Category("Appearance")]
        [Description("The chevron.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public InputStateColors Glyph { get; private set; }


        [Category("Appearance")]
        [Description("The list that opens below the box.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public DropDownColors DropDown { get; private set; }
    }






    /* The optional colors of LightListBox and LightSystemComboBox. */
    public sealed class ListColors : ControlColors
    {
        public ListColors()
        {
            this.Fill = this.AddPart(new SurfaceStateColors());
            this.ItemFill = this.AddPart(new ItemStateColors());
            this.ItemText = this.AddPart(new ItemStateColors());
            this.Indicator = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The background.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The background of the items.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ItemStateColors ItemFill { get; private set; }


        [Category("Appearance")]
        [Description("The text of the items.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ItemStateColors ItemText { get; private set; }


        [Category("Appearance")]
        [Description("The bar beside the selected item.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Indicator { get; private set; }
    }






    /* The optional colors of LightListView. */
    public sealed class ListViewColors : ControlColors
    {
        public ListViewColors()
        {
            this.Fill = this.AddPart(new SurfaceStateColors());
            this.ItemFill = this.AddPart(new ItemStateColors());
            this.ItemText = this.AddPart(new ItemStateColors());
            this.Indicator = this.AddPart(new SurfaceStateColors());
            this.HeaderText = this.AddPart(new SurfaceStateColors());
            this.Divider = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The background.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The background of the rows.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ItemStateColors ItemFill { get; private set; }


        [Category("Appearance")]
        [Description("The text of the rows.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ItemStateColors ItemText { get; private set; }


        [Category("Appearance")]
        [Description("The bar beside the selected row.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Indicator { get; private set; }


        [Category("Appearance")]
        [Description("The column headers.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors HeaderText { get; private set; }


        [Category("Appearance")]
        [Description("The line under the column headers.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Divider { get; private set; }
    }






    /* The optional colors of LightTreeView. */
    public sealed class TreeViewColors : ControlColors
    {
        public TreeViewColors()
        {
            this.Fill = this.AddPart(new SurfaceStateColors());
            this.ItemFill = this.AddPart(new ItemStateColors());
            this.ItemText = this.AddPart(new ItemStateColors());
            this.Indicator = this.AddPart(new SurfaceStateColors());
            this.Glyph = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The background.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The background of the nodes.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ItemStateColors ItemFill { get; private set; }


        [Category("Appearance")]
        [Description("The text of the nodes.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ItemStateColors ItemText { get; private set; }


        [Category("Appearance")]
        [Description("The bar beside the selected node.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Indicator { get; private set; }


        [Category("Appearance")]
        [Description("The expand and collapse chevrons.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Glyph { get; private set; }
    }






    /* The optional colors of LightDataGridView. */
    public sealed class DataGridViewColors : ControlColors
    {
        public DataGridViewColors()
        {
            this.Fill = this.AddPart(new SurfaceStateColors());
            this.Text = this.AddPart(new SurfaceStateColors());
            this.SelectionFill = this.AddPart(new SurfaceStateColors());
            this.SelectionText = this.AddPart(new SurfaceStateColors());
            this.HeaderText = this.AddPart(new SurfaceStateColors());
            this.Grid = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The background of the cells.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The text of the cells.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Text { get; private set; }


        [Category("Appearance")]
        [Description("The background of selected cells.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors SelectionFill { get; private set; }


        [Category("Appearance")]
        [Description("The text of selected cells.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors SelectionText { get; private set; }


        [Category("Appearance")]
        [Description("The column headers.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors HeaderText { get; private set; }


        [Category("Appearance")]
        [Description("The lines between cells.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Grid { get; private set; }
    }






    /* The optional colors of LightTabControl. */
    public sealed class TabControlColors : ControlColors
    {
        public TabControlColors()
        {
            this.Fill = this.AddPart(new SurfaceStateColors());
            this.TabFill = this.AddPart(new ItemStateColors());
            this.TabText = this.AddPart(new ItemStateColors());
            this.Indicator = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The background of the pages.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The background of the tabs.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ItemStateColors TabFill { get; private set; }


        [Category("Appearance")]
        [Description("The text of the tabs.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ItemStateColors TabText { get; private set; }


        [Category("Appearance")]
        [Description("The bar under the selected tab.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Indicator { get; private set; }
    }






    /* The optional colors of LightSplitContainer. */
    public sealed class SplitContainerColors : ControlColors
    {
        public SplitContainerColors()
        {
            this.Splitter = this.AddPart(new ButtonStateColors());
        }


        [Category("Appearance")]
        [Description("The line between the two panels.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Splitter { get; private set; }
    }






    /* The optional colors of LightSlider. */
    public sealed class SliderColors : ControlColors
    {
        public SliderColors()
        {
            this.Track = this.AddPart(new SurfaceStateColors());
            this.Value = this.AddPart(new SurfaceStateColors());
            this.Thumb = this.AddPart(new ButtonStateColors());
            this.ThumbCenter = this.AddPart(new ButtonStateColors());
            this.Tick = this.AddPart(new SurfaceStateColors());
            this.TickLabel = this.AddPart(new SurfaceStateColors());
            this.Header = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The tick marks, empty uses the color of the track.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Tick { get; private set; }


        [Category("Appearance")]
        [Description("The values written beside the ticks.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors TickLabel { get; private set; }


        [Category("Appearance")]
        [Description("The Header text, same as ForeColor.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Header { get; private set; }


        [Category("Appearance")]
        [Description("The empty part of the track.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Track { get; private set; }


        [Category("Appearance")]
        [Description("The filled part of the track.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Value { get; private set; }


        [Category("Appearance")]
        [Description("The disc that is dragged.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Thumb { get; private set; }


        [Category("Appearance")]
        [Description("The dot in the middle of the disc.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors ThumbCenter { get; private set; }
    }






    /* The optional colors of LightTrackBar. */
    public sealed class TrackBarColors : ControlColors
    {
        public TrackBarColors()
        {
            this.Track = this.AddPart(new SurfaceStateColors());
            this.Value = this.AddPart(new SurfaceStateColors());
            this.Tick = this.AddPart(new SurfaceStateColors());
            this.Thumb = this.AddPart(new ButtonStateColors());
            this.ThumbBorder = this.AddPart(new ButtonStateColors());
        }


        [Category("Appearance")]
        [Description("The empty part of the track.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Track { get; private set; }


        [Category("Appearance")]
        [Description("The filled part of the track, from Minimum to the thumb.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Value { get; private set; }


        [Category("Appearance")]
        [Description("The tick marks beside the track.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Tick { get; private set; }


        [Category("Appearance")]
        [Description("The bar that is dragged.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Thumb { get; private set; }


        [Category("Appearance")]
        [Description("The raised outline around the bar.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors ThumbBorder { get; private set; }
    }






    /* The optional colors of LightProgressBar. */
    public sealed class ProgressBarColors : ControlColors
    {
        public ProgressBarColors()
        {
            this.Track = this.AddPart(new SurfaceStateColors());
            this.Indicator = this.AddPart(new SurfaceStateColors());
            this.PausedIndicator = this.AddPart(new SurfaceStateColors());
            this.ErrorIndicator = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The thin line behind the bar.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Track { get; private set; }


        [Category("Appearance")]
        [Description("The bar in the Normal state.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Indicator { get; private set; }


        [Category("Appearance")]
        [Description("The bar in the Paused state.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors PausedIndicator { get; private set; }


        [Category("Appearance")]
        [Description("The bar in the Error state.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors ErrorIndicator { get; private set; }
    }






    /* The optional colors of LightProgressRing. */
    public sealed class ProgressRingColors : ControlColors
    {
        public ProgressRingColors()
        {
            this.Track = this.AddPart(new SurfaceStateColors());
            this.Indicator = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The full circle behind the ring.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Track { get; private set; }


        [Category("Appearance")]
        [Description("The ring.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Indicator { get; private set; }
    }






    /* The optional colors of LightScrollBar. */
    public sealed class ScrollBarColors : ControlColors
    {
        public ScrollBarColors()
        {
            this.Track = this.AddPart(new SurfaceStateColors());
            this.Thumb = this.AddPart(new SurfaceStateColors());
            this.Arrow = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The background shown while the pointer is over the bar.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Track { get; private set; }


        [Category("Appearance")]
        [Description("The part that is dragged.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Thumb { get; private set; }


        [Category("Appearance")]
        [Description("The arrows at both ends.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Arrow { get; private set; }
    }






    /* The optional colors of LightPanel. */
    public sealed class PanelColors : ControlColors
    {
        public PanelColors()
        {
            this.Fill = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The background.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Fill { get; private set; }
    }






    /* The optional colors of LightCard. */
    public class CardColors : ControlColors
    {
        public CardColors()
        {
            this.Fill = this.AddPart(new SurfaceStateColors());
            this.Border = this.AddPart(new SurfaceStateColors());
            this.Text = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The background.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The outline.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Border { get; private set; }


        [Category("Appearance")]
        [Description("The header.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Text { get; private set; }
    }






    /* The optional colors of LightExpander, on top of the colors of LightCard. */
    public sealed class ExpanderColors : CardColors
    {
        public ExpanderColors()
        {
            this.HeaderFill = this.AddPart(new ButtonStateColors());
            this.Glyph = this.AddPart(new SurfaceStateColors());
            this.Divider = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The header's background on hover and press.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors HeaderFill { get; private set; }


        [Category("Appearance")]
        [Description("The chevron.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Glyph { get; private set; }


        [Category("Appearance")]
        [Description("The line under the header while the content is shown.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Divider { get; private set; }
    }






    /* The optional colors of LightLabel. */
    public sealed class LabelColors : ControlColors
    {
        public LabelColors()
        {
            this.Text = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The text.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Text { get; private set; }
    }






    /* The optional colors of LightInfoBar. */
    public sealed class InfoBarColors : ControlColors
    {
        public InfoBarColors()
        {
            this.Fill = this.AddPart(new SurfaceStateColors());
            this.Border = this.AddPart(new SurfaceStateColors());
            this.Text = this.AddPart(new SurfaceStateColors());
            this.Icon = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The background, for every severity.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The outline.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Border { get; private set; }


        [Category("Appearance")]
        [Description("The title and the message.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Text { get; private set; }


        [Category("Appearance")]
        [Description("The circle behind the severity icon.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Icon { get; private set; }
    }






    /* The optional colors of LightCalendar. */
    public sealed class CalendarColors : ControlColors
    {
        public CalendarColors()
        {
            this.Text = this.AddPart(new SurfaceStateColors());
            this.DayFill = this.AddPart(new ButtonStateColors());
            this.TodayFill = this.AddPart(new ButtonStateColors());
            this.TodayText = this.AddPart(new SurfaceStateColors());
            this.Selection = this.AddPart(new SurfaceStateColors());
            this.Glyph = this.AddPart(new ButtonStateColors());
        }


        [Category("Appearance")]
        [Description("The month, the day names and the days.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Text { get; private set; }


        [Category("Appearance")]
        [Description("The background of a day under the pointer.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors DayFill { get; private set; }


        [Category("Appearance")]
        [Description("The circle behind today.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors TodayFill { get; private set; }


        [Category("Appearance")]
        [Description("Today's number.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors TodayText { get; private set; }


        [Category("Appearance")]
        [Description("The ring around the selected day.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Selection { get; private set; }


        [Category("Appearance")]
        [Description("The arrows that change the month.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Glyph { get; private set; }
    }






    /* The optional colors of LightDatePicker and LightTimePicker. */
    public sealed class PickerColors : ControlColors
    {
        public PickerColors()
        {
            this.Fill = this.AddPart(new ButtonStateColors());
            this.Border = this.AddPart(new ButtonStateColors());
            this.Text = this.AddPart(new ButtonStateColors());
            this.Glyph = this.AddPart(new ButtonStateColors());
        }


        [Category("Appearance")]
        [Description("The background.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The outline.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Border { get; private set; }


        [Category("Appearance")]
        [Description("The date or the time.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Text { get; private set; }


        [Category("Appearance")]
        [Description("The calendar icon, or the lines between the time fields.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Glyph { get; private set; }
    }






    /* The optional colors of LightMenuStrip, LightContextMenuStrip, LightToolStrip, LightStatusStrip and LightContextMenu. */
    public sealed class MenuColors : ControlColors
    {
        public MenuColors()
        {
            this.Fill = this.AddPart(new SurfaceStateColors());
            this.Border = this.AddPart(new SurfaceStateColors());
            this.ItemFill = this.AddPart(new ItemStateColors());
            this.ItemText = this.AddPart(new ItemStateColors());
            this.Glyph = this.AddPart(new SurfaceStateColors());
            this.Separator = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The background of the strip and of the menus it opens.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The outline of the menus.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Border { get; private set; }


        [Category("Appearance")]
        [Description("The background of the items.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ItemStateColors ItemFill { get; private set; }


        [Category("Appearance")]
        [Description("The text of the items.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ItemStateColors ItemText { get; private set; }


        [Category("Appearance")]
        [Description("The arrows, check marks and shortcut keys.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Glyph { get; private set; }


        [Category("Appearance")]
        [Description("The lines between groups of items.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Separator { get; private set; }
    }






    /* The optional colors of LightForm and LightDialog. */
    public sealed class FormColors : ControlColors
    {
        public FormColors()
        {
            this.Fill = this.AddPart(new SurfaceStateColors());
            this.Text = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The background of the window.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The default text color of the controls inside.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Text { get; private set; }
    }






    /* The optional colors of LightToolTip and LightSystemToolTip. */
    public sealed class ToolTipColors : ControlColors
    {
        public ToolTipColors()
        {
            this.Fill = this.AddPart(new SurfaceStateColors());
            this.Border = this.AddPart(new SurfaceStateColors());
            this.Text = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The background.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The outline.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Border { get; private set; }


        [Category("Appearance")]
        [Description("The text.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Text { get; private set; }
    }






    /* The optional colors of LightSeparator. */
    public sealed class SeparatorColors : ControlColors
    {
        public SeparatorColors()
        {
            this.Line = this.AddPart(new SurfaceStateColors());
            this.Text = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The line.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Line { get; private set; }


        [Category("Appearance")]
        [Description("The Header text, same as ForeColor.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Text { get; private set; }
    }






    /* The optional colors of LightRangeSlider. */
    public sealed class RangeSliderColors : ControlColors
    {
        public RangeSliderColors()
        {
            this.Track = this.AddPart(new SurfaceStateColors());
            this.Value = this.AddPart(new SurfaceStateColors());
            this.Thumb = this.AddPart(new ButtonStateColors());
            this.ThumbCenter = this.AddPart(new ButtonStateColors());
            this.Header = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The part of the track outside the range.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Track { get; private set; }


        [Category("Appearance")]
        [Description("The part of the track between the two thumbs.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Value { get; private set; }


        [Category("Appearance")]
        [Description("The discs that are dragged.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Thumb { get; private set; }


        [Category("Appearance")]
        [Description("The dot in the middle of the discs.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors ThumbCenter { get; private set; }


        [Category("Appearance")]
        [Description("The Header text, same as ForeColor.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Header { get; private set; }
    }






    /* The optional colors of LightVectorBox, shared by the number boxes inside it. */
    public sealed class VectorBoxColors : ControlColors
    {
        public VectorBoxColors()
        {
            this.Fill = this.AddPart(new InputStateColors());
            this.Border = this.AddPart(new InputStateColors());
            this.Text = this.AddPart(new InputStateColors());
            this.Label = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The background of the number boxes.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public InputStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The outline of the number boxes.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public InputStateColors Border { get; private set; }


        [Category("Appearance")]
        [Description("The numbers.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public InputStateColors Text { get; private set; }


        [Category("Appearance")]
        [Description("The component names in front of the boxes, same as ForeColor.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Label { get; private set; }
    }






    /* The optional colors of LightSparkline. */
    public sealed class SparklineColors : ControlColors
    {
        public SparklineColors()
        {
            this.Fill = this.AddPart(new SurfaceStateColors());
            this.Border = this.AddPart(new SurfaceStateColors());
            this.Line = this.AddPart(new SurfaceStateColors());
            this.Area = this.AddPart(new SurfaceStateColors());
            this.Marker = this.AddPart(new SurfaceStateColors());
            this.Text = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The background of the frame.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The outline of the frame.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Border { get; private set; }


        [Category("Appearance")]
        [Description("The line, and the bars of the bar style.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Line { get; private set; }


        [Category("Appearance")]
        [Description("The area under the line of the area style, empty uses the line color faded.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Area { get; private set; }


        [Category("Appearance")]
        [Description("The dot on the last value and on the value under the pointer.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Marker { get; private set; }


        [Category("Appearance")]
        [Description("The overlay text, same as ForeColor.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Text { get; private set; }
    }






    /* The optional colors of LightFlyout. */
    public sealed class FlyoutColors : ControlColors
    {
        public FlyoutColors()
        {
            this.Fill = this.AddPart(new SurfaceStateColors());
            this.Border = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The background.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The outline.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Border { get; private set; }
    }






    /* The optional colors of LightColorPicker. */
    public sealed class ColorPickerColors : ControlColors
    {
        public ColorPickerColors()
        {
            this.Border = this.AddPart(new SurfaceStateColors());
            this.Text = this.AddPart(new SurfaceStateColors());
        }


        [Category("Appearance")]
        [Description("The outline of the spectrum, the sliders and the preview.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Border { get; private set; }


        [Category("Appearance")]
        [Description("The names of the channels, same as ForeColor.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Text { get; private set; }
    }






    /* The optional colors of LightColorPickerButton. */
    public sealed class ColorPickerButtonColors : ControlColors
    {
        public ColorPickerButtonColors()
        {
            this.Fill = this.AddPart(new ButtonStateColors());
            this.Border = this.AddPart(new ButtonStateColors());
            this.Glyph = this.AddPart(new ButtonStateColors());
        }


        [Category("Appearance")]
        [Description("The background.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The outline.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Border { get; private set; }


        [Category("Appearance")]
        [Description("The chevron.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Glyph { get; private set; }
    }






    /* The optional colors of LightTabView. */
    public sealed class TabViewColors : ControlColors
    {
        public TabViewColors()
        {
            this.Fill = this.AddPart(new SurfaceStateColors());
            this.StripFill = this.AddPart(new SurfaceStateColors());
            this.TabFill = this.AddPart(new ItemStateColors());
            this.TabText = this.AddPart(new ItemStateColors());
            this.Border = this.AddPart(new SurfaceStateColors());
            this.Glyph = this.AddPart(new ButtonStateColors());
        }


        [Category("Appearance")]
        [Description("The background of the pages and of the selected tab.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Fill { get; private set; }


        [Category("Appearance")]
        [Description("The background behind the tabs, empty lets the parent show through.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors StripFill { get; private set; }


        [Category("Appearance")]
        [Description("The background of the tabs that aren't selected.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ItemStateColors TabFill { get; private set; }


        [Category("Appearance")]
        [Description("The text of the tabs.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ItemStateColors TabText { get; private set; }


        [Category("Appearance")]
        [Description("The outline of the selected tab and the pages.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public SurfaceStateColors Border { get; private set; }


        [Category("Appearance")]
        [Description("The close buttons, the add button and the scroll buttons.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [NotifyParentProperty(true)]
        public ButtonStateColors Glyph { get; private set; }
    }
}
