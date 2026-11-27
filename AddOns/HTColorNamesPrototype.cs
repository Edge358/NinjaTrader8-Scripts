// HTColorNamesPrototype by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
// Exact named color choices alongside the native color palette.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using NinjaTrader.Gui.Tools;

namespace NinjaTrader.NinjaScript.AddOns
{
    public class HTColorNamesPrototype : AddOnBase
    {
        private const string SlotKey = "HTTA.ColorNamesPrototype.Dispatch.v1";
        private const string RowKey = "HTTA.ColorNamesPrototype.Row.v1";
        // Do not reference the newer picker in CLR type signatures. Older platforms lack it.
        private static readonly Type NativePickerType = typeof(NinjaTrader.Gui.ControlCenter).Assembly.GetType("NinjaTrader.Gui.Tools.NTColorPicker", false);
        private static readonly DependencyProperty SelectedBrushProperty = PickerProperty("SelectedBrushProperty");
        private static readonly DependencyProperty IsReadOnlyProperty = PickerProperty("IsReadOnlyProperty");
        private readonly object rowsGate = new object();
        private readonly List<WeakReference> rows = new List<WeakReference>();
        private readonly List<WeakReference> dialogs = new List<WeakReference>();
        private readonly HashSet<Window> queued = new HashSet<Window>();
        private Action<FrameworkElement, bool> callback;
        private volatile bool stopped;
        private bool started;
        private bool seenRegistered;
        private bool registryChecked;
        private int registryCheckedTick;

        protected override void OnStateChange()
        {
            if (State == State.SetDefaults)
            {
                Name = "HTColorNamesPrototype";
                Description = "Named colors alongside the newer chart color picker.";
            }
            else if (State == State.Terminated) Stop();
        }

        private void Stop()
        {
            stopped = true;
            lock (string.Intern(SlotKey))
            {
                object[] slot = AppDomain.CurrentDomain.GetData(SlotKey) as object[];
                if (slot != null && callback != null && ReferenceEquals(slot[0], callback)) slot[0] = null;
            }
            WeakReference[] snapshot;
            lock (rowsGate) { snapshot = rows.ToArray(); rows.Clear(); }
            foreach (WeakReference weak in snapshot)
            {
                Row row = weak.Target as Row;
                if (row != null && !row.Picker.Dispatcher.HasShutdownStarted)
                    row.Picker.Dispatcher.BeginInvoke(new Action(row.Detach));
            }
            lock (rowsGate) { snapshot = dialogs.ToArray(); dialogs.Clear(); }
            foreach (WeakReference weak in snapshot)
            {
                Window dialog = weak.Target as Window;
                if (dialog != null && !dialog.Dispatcher.HasShutdownStarted)
                    dialog.Dispatcher.BeginInvoke(new Action(() => UnhookDialog(dialog)));
            }
        }

        // A copy whose script file was removed is not ended by the next compile and keeps
        // receiving windows. Stop once this exact type is no longer among the registered
        // add-ons. Only a copy that was seen registered can decide that, so an unreadable
        // or incomplete registry never switches the add-on off.
        private bool Superseded(bool fresh = false)
        {
            if (stopped) return true;
            int now = Environment.TickCount;
            // A new window always asks again, so a stale copy never decorates a newly opened dialog.
            if (!fresh && registryChecked && unchecked(now - registryCheckedTick) < 1000) return false;
            registryChecked = true;
            registryCheckedTick = now;
            bool readable = false;
            try
            {
                Type mine = GetType();
                foreach (Type type in NinjaTrader.Core.Globals.AssemblyRegistry.GetDerivedTypes(typeof(AddOnBase)))
                    if (ReferenceEquals(type, mine)) { seenRegistered = true; return false; }
                // The registry is readable when it lists NinjaTrader's own indicators, which always exist.
                // This must not depend on other add-ons: a machine may have none besides this one.
                foreach (Type type in NinjaTrader.Core.Globals.AssemblyRegistry.GetDerivedTypes(typeof(NinjaTrader.NinjaScript.IndicatorBase)))
                    { readable = true; break; }
            }
            catch { return false; }
            if (!readable || !seenRegistered) return false;
            Stop();
            return true;
        }

        protected override void OnWindowCreated(Window window)
        {
            if (stopped || NativePickerType == null || SelectedBrushProperty == null || IsReadOnlyProperty == null) return;
            if (Superseded(true)) return;
            if (IsDialogCandidate(window))
            {
                window.Loaded += DialogChanged;
                window.AddHandler(Selector.SelectionChangedEvent, new SelectionChangedEventHandler(DialogSelectionChanged), true);
                window.AddHandler(Expander.ExpandedEvent, new RoutedEventHandler(DialogChanged), true);
                window.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(DialogScrollChanged), true);
                window.Closed += DialogClosed;
                lock (rowsGate) dialogs.Add(new WeakReference(window));
                // Stop may have emptied the list between the check above and this hook.
                if (stopped) { UnhookDialog(window); return; }
                QueueDialog(window);
                return;
            }
            if (!(window is NinjaTrader.Gui.ControlCenter)) return;
            lock (string.Intern(SlotKey))
            {
                if (started) return;
                started = true;
                object[] slot = AppDomain.CurrentDomain.GetData(SlotKey) as object[];
                if (slot == null)
                {
                    slot = new object[1];
                    AppDomain.CurrentDomain.SetData(SlotKey, slot);
                    // One process-lifetime forwarding pair, even after NinjaScript recompiles.
                    EventManager.RegisterClassHandler(NativePickerType,
                        FrameworkElement.LoadedEvent, new RoutedEventHandler(ForwardLoaded));
                    EventManager.RegisterClassHandler(NativePickerType,
                        FrameworkElement.UnloadedEvent, new RoutedEventHandler(ForwardUnloaded));
                }
                callback = OnPicker;
                slot[0] = callback;
            }
        }

        private static DependencyProperty PickerProperty(string name)
        {
            FieldInfo field = NativePickerType == null ? null : NativePickerType.GetField(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
            return field == null ? null : field.GetValue(null) as DependencyProperty;
        }
        private static bool IsDialogCandidate(Window window)
        {
            if (window == null) return false;
            string name = window.GetType().FullName;
            return name == "NinjaTrader.Gui.Tools.IndicatorSelector" || name == "NinjaTrader.Gui.Chart.DrawingToolEditor"
                || name == "NinjaTrader.Gui.Chart.BarsDialog" || name == "NinjaTrader.Gui.Tools.Properties";
        }
        private static bool IsSupportedHost(Window window)
        {
            if (!IsDialogCandidate(window)) return false;
            return window.GetType().FullName != "NinjaTrader.Gui.Tools.Properties" || window.Owner is NinjaTrader.Gui.Chart.Chart;
        }
        private void DialogChanged(object sender, RoutedEventArgs e) { QueueDialog(sender as Window); }
        private void DialogSelectionChanged(object sender, SelectionChangedEventArgs e) { QueueDialog(sender as Window); }
        private void DialogScrollChanged(object sender, ScrollChangedEventArgs e) { QueueDialog(sender as Window); }
        // Handlers run on NinjaTrader's UI thread: an exception must never escape into its dialogs.
        private void DialogClosed(object sender, EventArgs e)
        {
            Window window = sender as Window;
            WeakReference[] snapshot;
            lock (rowsGate) snapshot = rows.ToArray();
            foreach (WeakReference weak in snapshot)
            {
                Row row = weak.Target as Row;
                if (row != null && ReferenceEquals(row.Host, window))
                    try { row.Detach(); } catch { }
            }
            try { UnhookDialog(window); } catch { }
        }
        private void UnhookDialog(Window window)
        {
            if (window == null) return;
            window.Loaded -= DialogChanged;
            window.RemoveHandler(Selector.SelectionChangedEvent, new SelectionChangedEventHandler(DialogSelectionChanged));
            window.RemoveHandler(Expander.ExpandedEvent, new RoutedEventHandler(DialogChanged));
            window.RemoveHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(DialogScrollChanged));
            window.Closed -= DialogClosed;
            lock (rowsGate) { queued.Remove(window); dialogs.RemoveAll(w => !w.IsAlive || ReferenceEquals(w.Target, window)); }
        }
        private void QueueDialog(Window window)
        {
            if (window == null || Superseded()) return;
            lock (rowsGate) if (!queued.Add(window)) return;
            window.Dispatcher.BeginInvoke(new Action(() =>
            {
                lock (rowsGate) queued.Remove(window);
                if (!stopped && window.IsLoaded) ScanDialog(window);
            }), DispatcherPriority.Loaded);
        }
        private void ScanDialog(DependencyObject root)
        {
            FrameworkElement picker = root as FrameworkElement;
            if (NativePickerType != null && NativePickerType.IsInstanceOfType(root)) { OnPicker(picker, true); return; }
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++) ScanDialog(VisualTreeHelper.GetChild(root, i));
        }

        private static void ForwardLoaded(object sender, RoutedEventArgs e) { Forward(sender, true); }
        private static void ForwardUnloaded(object sender, RoutedEventArgs e) { Forward(sender, false); }
        private static void Forward(object sender, bool loaded)
        {
            Action<FrameworkElement, bool> current = null;
            lock (string.Intern(SlotKey))
            {
                object[] slot = AppDomain.CurrentDomain.GetData(SlotKey) as object[];
                if (slot != null) current = slot[0] as Action<FrameworkElement, bool>;
            }
            if (current != null) current(sender as FrameworkElement, loaded);
        }

        private void OnPicker(FrameworkElement element, bool loaded)
        {
            if (element == null || (loaded ? Superseded() : stopped)) return;
            try
            {
                if (!loaded)
                {
                    Action cleanup = element.Resources[RowKey] as Action;
                    if (cleanup != null) cleanup();
                    return;
                }
                // Defer only this picker until its containing dialog and adorner layer exist.
                element.Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (stopped || !element.IsLoaded) return;
                    try
                    {
                        Window host = Window.GetWindow(element);
                        if (!IsSupportedHost(host)) return;
                        if (element.Resources.Contains(RowKey)) return;
                        FrameworkElement picker = element;
                        if (NativePickerType == null || !NativePickerType.IsInstanceOfType(picker)) return;
                        FrameworkElement palette = FindPalette(picker);
                        AdornerLayer layer = AdornerLayer.GetAdornerLayer(picker);
                        if (palette == null || layer == null || BindingOperations.IsDataBound(picker, FrameworkElement.MarginProperty))
                            return;
                        Row row = new Row(picker, palette, layer);
                        try { row.Attach(); }
                        catch { row.Detach(); throw; }
                        lock (rowsGate)
                        {
                            rows.RemoveAll(w => !w.IsAlive);
                            rows.Add(new WeakReference(row));
                        }
                        // Stop may have run while this row was attaching; it would not have seen it.
                        if (stopped) row.Detach();
                    }
                    catch { }
                }), DispatcherPriority.Loaded);
            }
            catch { }
        }

        private static FrameworkElement FindPalette(DependencyObject root)
        {
            if (root.GetType().FullName == "Infragistics.Controls.Editors.XamColorPicker") return root as FrameworkElement;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                FrameworkElement child = FindPalette(VisualTreeHelper.GetChild(root, i));
                if (child != null) return child;
            }
            return null;
        }

        private sealed class Row
        {
            internal readonly FrameworkElement Picker;
            internal readonly Window Host;
            private readonly FrameworkElement palette;
            private readonly AdornerLayer layer;
            private readonly NameAdorner label;
            private readonly Popup hover;
            private readonly Popup nativePopup;
            private readonly TextBlock hoverText;
            private readonly object oldMargin;
            private readonly Thickness appliedMargin;
            private readonly Action cleanup;
            private readonly PropertyInfo selectedColor;
            private bool detached;

            internal Row(FrameworkElement picker, FrameworkElement palette, AdornerLayer layer)
            {
                Picker = picker;
                Host = Window.GetWindow(picker);
                this.palette = palette;
                nativePopup = FindPalettePopup(palette, palette);
                if (nativePopup == null) throw new InvalidOperationException("The color palette is unavailable.");
                this.layer = layer;
                oldMargin = picker.ReadLocalValue(FrameworkElement.MarginProperty);
                Thickness m = picker.Margin;
                appliedMargin = new Thickness(m.Left, m.Top, m.Right, m.Bottom + 28);
                label = new NameAdorner(picker);
                selectedColor = palette.GetType().GetProperty("SelectedColor");
                if (selectedColor == null || !selectedColor.CanWrite) throw new InvalidOperationException("Named color selection is unavailable.");
                label.Choices.SetBinding(Selector.SelectedValueProperty, new Binding("SelectedBrush")
                {
                    Source = picker, Mode = BindingMode.OneWay, Converter = new ColorNameConverter(), ConverterParameter = "choice"
                });
                MultiBinding enabled = new MultiBinding { Mode = BindingMode.OneWay, Converter = new PickerEnabledConverter() };
                enabled.Bindings.Add(new Binding("IsReadOnly") { Source = picker });
                enabled.Bindings.Add(new Binding("IsEnabled") { Source = picker });
                label.Choices.SetBinding(UIElement.IsEnabledProperty, enabled);
                hoverText = new TextBlock { FontSize = 13, Margin = new Thickness(6, 3, 6, 3), Foreground = SystemColors.InfoTextBrush };
                hoverText.SetBinding(TextBlock.TextProperty, new Binding("SelectedColorPreview")
                {
                    Source = palette, Mode = BindingMode.OneWay, Converter = new ColorNameConverter()
                });
                hover = new Popup
                {
                    Child = new Border { Child = hoverText, Background = SystemColors.InfoBrush,
                        BorderBrush = SystemColors.ActiveBorderBrush, BorderThickness = new Thickness(1) }, PlacementTarget = palette,
                    Placement = PlacementMode.Right, HorizontalOffset = 12,
                    StaysOpen = true, Focusable = false, IsHitTestVisible = false
                };
                cleanup = Detach;
            }

            internal void Attach()
            {
                Picker.Resources[RowKey] = cleanup;
                Picker.Unloaded += Unloaded;
                Picker.IsVisibleChanged += PickerVisibleChanged;
                Picker.Margin = appliedMargin;
                layer.Add(label);
                label.Visibility = Picker.IsVisible ? Visibility.Visible : Visibility.Collapsed;
                label.Choices.SelectionChanged += NamedColorSelected;
                nativePopup.Opened += PaletteOpened;
                nativePopup.Closed += PaletteClosed;
                if (nativePopup.IsOpen) PaletteOpened(nativePopup, EventArgs.Empty);
            }

            // A collapsed settings group hides the field without unloading it; hide its list with it.
            private void PickerVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
            {
                try
                {
                    if (detached) return;
                    if (!Picker.IsVisible) label.Choices.IsDropDownOpen = false;
                    label.Visibility = Picker.IsVisible ? Visibility.Visible : Visibility.Collapsed;
                }
                catch { }
            }

            private bool restoring;

            private void NamedColorSelected(object sender, SelectionChangedEventArgs e)
            {
                if (restoring || detached) return;
                try
                {
                    NamedColor choice = label.Choices.SelectedItem as NamedColor;
                    if (!(bool)Picker.GetValue(IsReadOnlyProperty) && Picker.IsEnabled && choice != null && choice.Brush != null)
                    {
                        SolidColorBrush current = Picker.GetValue(SelectedBrushProperty) as SolidColorBrush;
                        if (current == null || current.Opacity != 1 || ColorNameConverter.Key(current.Color) != ColorNameConverter.Key(choice.Brush.Color))
                            // Use the native palette's selection path, including its property-grid update.
                            selectedColor.SetValue(palette, choice.Brush.Color, null);
                    }
                }
                catch { }
                finally
                {
                    // Show the field's real color again: typing can land on "Custom color", and a pick
                    // the palette ignores must not leave a name that does not match the color.
                    restoring = true;
                    try
                    {
                        BindingExpression shown = BindingOperations.GetBindingExpression(label.Choices, Selector.SelectedValueProperty);
                        if (shown != null) shown.UpdateTarget();
                    }
                    catch { }
                    finally { restoring = false; }
                }
            }

            private static Popup FindPalettePopup(DependencyObject root, FrameworkElement owner)
            {
                Popup popup = root as Popup;
                // The advanced-color dialog has a different popup inside this template.
                if (popup != null && ReferenceEquals(popup.TemplatedParent, owner)) return popup;
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
                {
                    popup = FindPalettePopup(VisualTreeHelper.GetChild(root, i), owner);
                    if (popup != null) return popup;
                }
                return null;
            }
            private void PaletteOpened(object sender, EventArgs e)
            {
                // The native popup must finish opening before a second popup is created.
                palette.Dispatcher.BeginInvoke(new Action(() =>
                {
                    try { if (!detached && Picker.IsLoaded && nativePopup.IsOpen) hover.IsOpen = true; } catch { }
                }), DispatcherPriority.Loaded);
            }
            private void PaletteClosed(object sender, EventArgs e) { try { hover.IsOpen = false; } catch { } }

            private void Unloaded(object sender, RoutedEventArgs e) { try { Detach(); } catch { } }

            internal void Detach()
            {
                if (detached) return;
                detached = true;
                Picker.Unloaded -= Unloaded;
                Picker.IsVisibleChanged -= PickerVisibleChanged;
                nativePopup.Opened -= PaletteOpened;
                nativePopup.Closed -= PaletteClosed;
                hover.IsOpen = false;
                label.Choices.SelectionChanged -= NamedColorSelected;
                label.Choices.IsDropDownOpen = false;
                layer.Remove(label);
                BindingOperations.ClearBinding(label.Choices, Selector.SelectedValueProperty);
                BindingOperations.ClearBinding(label.Choices, UIElement.IsEnabledProperty);
                BindingOperations.ClearBinding(hoverText, TextBlock.TextProperty);
                hover.Child = null;
                hover.PlacementTarget = null;
                if (ReferenceEquals(Picker.Resources[RowKey], cleanup))
                {
                    Picker.Resources.Remove(RowKey);
                    if (!BindingOperations.IsDataBound(Picker, FrameworkElement.MarginProperty) && Picker.Margin == appliedMargin)
                    {
                        if (oldMargin == DependencyProperty.UnsetValue) Picker.ClearValue(FrameworkElement.MarginProperty);
                        else Picker.SetValue(FrameworkElement.MarginProperty, oldMargin);
                    }
                }
            }
        }

        private sealed class NameAdorner : Adorner
        {
            internal readonly ComboBox Choices;
            private readonly VisualCollection children;
            internal NameAdorner(FrameworkElement picker) : base(picker)
            {
                Choices = new ComboBox
                {
                    Name = "HTNamedColors", FontSize = 12, Height = 24,
                    SelectedValuePath = "Name", IsTextSearchEnabled = true,
                    MaxDropDownHeight = 300, ToolTip = "Choose a named color"
                };
                TextSearch.SetTextPath(Choices, "Name");
                System.Windows.Automation.AutomationProperties.SetName(Choices, "Named colors");
                Choices.Items.Add(new NamedColor { Name = "Custom color" });
                foreach (NamedColor color in ColorNameConverter.NamedColors) Choices.Items.Add(color);
                Style itemStyle = new Style(typeof(ComboBoxItem));
                DataTrigger custom = new DataTrigger { Binding = new Binding("Brush"), Value = null };
                custom.Setters.Add(new Setter(UIElement.IsEnabledProperty, false));
                itemStyle.Triggers.Add(custom);
                Choices.ItemContainerStyle = itemStyle;
                FrameworkElementFactory panel = new FrameworkElementFactory(typeof(StackPanel));
                panel.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
                FrameworkElementFactory swatch = new FrameworkElementFactory(typeof(Border));
                swatch.SetValue(FrameworkElement.WidthProperty, 15.0);
                swatch.SetValue(FrameworkElement.HeightProperty, 12.0);
                swatch.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 6, 0));
                swatch.SetValue(Border.BorderThicknessProperty, new Thickness(1));
                swatch.SetValue(Border.BorderBrushProperty, Brushes.Gray);
                swatch.SetBinding(Border.BackgroundProperty, new Binding("Brush"));
                FrameworkElementFactory name = new FrameworkElementFactory(typeof(TextBlock));
                name.SetBinding(TextBlock.TextProperty, new Binding("Name"));
                panel.AppendChild(swatch);
                panel.AppendChild(name);
                Choices.ItemTemplate = new DataTemplate { VisualTree = panel };
                children = new VisualCollection(this) { Choices };
            }
            protected override int VisualChildrenCount { get { return children == null ? 0 : children.Count; } }
            protected override Visual GetVisualChild(int index) { return children[index]; }
            protected override Size MeasureOverride(Size constraint)
            {
                Choices.Measure(new Size(Math.Max(0, AdornedElement.RenderSize.Width), 28));
                return AdornedElement.RenderSize;
            }
            protected override Size ArrangeOverride(Size size)
            {
                Choices.Arrange(new Rect(0, AdornedElement.RenderSize.Height + 2, Math.Max(0, AdornedElement.RenderSize.Width), 24));
                return size;
            }
        }

        public sealed class NamedColor
        {
            public string Name { get; set; }
            public SolidColorBrush Brush { get; set; }
        }

        public sealed class PickerEnabledConverter : IMultiValueConverter
        {
            public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
            { return values.Length == 2 && values[0] is bool && !(bool)values[0] && values[1] is bool && (bool)values[1]; }
            public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            { return new object[] { Binding.DoNothing, Binding.DoNothing }; }
        }

        public sealed class ColorNameConverter : IValueConverter
        {
            internal static uint Key(Color c) { return ((uint)c.A << 24) | ((uint)c.R << 16) | ((uint)c.G << 8) | c.B; }
            private static readonly Dictionary<uint, string> Names = BuildNames();
            internal static readonly NamedColor[] NamedColors = BuildChoices();
            private static NamedColor[] BuildChoices()
            {
                List<NamedColor> choices = new List<NamedColor>();
                foreach (KeyValuePair<uint, string> pair in Names)
                {
                    uint c = pair.Key;
                    SolidColorBrush brush = new SolidColorBrush(Color.FromArgb((byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c));
                    brush.Freeze();
                    choices.Add(new NamedColor { Name = pair.Value, Brush = brush });
                }
                choices.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
                return choices.ToArray();
            }
            private static Dictionary<uint, string> BuildNames()
            {
                Dictionary<uint, string> result = new Dictionary<uint, string>();
                PropertyInfo[] properties = typeof(Colors).GetProperties(BindingFlags.Public | BindingFlags.Static);
                Array.Sort(properties, (a, b) => string.CompareOrdinal(a.Name, b.Name));
                foreach (PropertyInfo property in properties)
                    if (property.PropertyType == typeof(Color))
                    {
                        Color color = (Color)property.GetValue(null, null);
                        if (!result.ContainsKey(Key(color))) result.Add(Key(color), property.Name);
                    }
                result[Key(Colors.Cyan)] = "Cyan";
                result[Key(Colors.Magenta)] = "Magenta";
                return result;
            }
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                SolidColorBrush brush = value as SolidColorBrush;
                Color color;
                if (brush != null) color = brush.Color;
                else if (value is Color) color = (Color)value;
                else return Equals(parameter, "choice") ? "Custom color" : (value is Brush) ? "Gradient / custom brush" : "";
                string name;
                if (Equals(parameter, "choice"))
                    return (brush == null || brush.Opacity == 1) && Names.TryGetValue(Key(color), out name) ? name : "Custom color";
                string result = Names.TryGetValue(Key(color), out name) ? name : color.ToString(CultureInfo.InvariantCulture);
                if (brush != null && brush.Opacity < 1)
                    result += " | opacity " + (brush.Opacity * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";
                return result;
            }
            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            { return Binding.DoNothing; }
        }
    }
}

