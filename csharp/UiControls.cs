using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace XccWifi
{
    public static class Theme
    {
        private static Color C(uint argb)
        {
            return Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16),
                (byte)(argb >> 8), (byte)argb);
        }

        private static SolidColorBrush B(uint argb)
        {
            SolidColorBrush b = new SolidColorBrush(C(argb));
            b.Freeze();
            return b;
        }

        private static LinearGradientBrush Grad(uint c0, uint c1, uint c2)
        {
            LinearGradientBrush g = new LinearGradientBrush();
            g.StartPoint = new Point(0, 0);
            g.EndPoint = new Point(1, 1);
            g.GradientStops.Add(new GradientStop(C(c0), 0.0));
            g.GradientStops.Add(new GradientStop(C(c1), 0.55));
            g.GradientStops.Add(new GradientStop(C(c2), 1.0));
            g.Freeze();
            return g;
        }

        private static RadialGradientBrush Blob(uint argb)
        {
            RadialGradientBrush g = new RadialGradientBrush();
            g.Center = new Point(0.5, 0.5);
            g.GradientOrigin = new Point(0.5, 0.5);
            g.RadiusX = 0.5;
            g.RadiusY = 0.5;
            g.GradientStops.Add(new GradientStop(C(argb), 0.0));
            g.GradientStops.Add(new GradientStop(C(argb & 0x00FFFFFF), 1.0));
            g.Freeze();
            return g;
        }

        public static void Apply(ResourceDictionary r, bool dark)
        {
            if (!dark)
            {
                r["BackgroundBrush"] = Grad(0xFFF8F8F8, 0xFFEDEDED, 0xFFDEDEDE);
                r["BlobMintBrush"] = Blob(0x66202020);
                r["BlobLavenderBrush"] = Blob(0x40A0A0A0);
                r["BlobBlueBrush"] = Blob(0x55B8B8B8);
                r["BlobWhiteBrush"] = Blob(0xB8FFFFFF);
                r["CardBrush"] = B(0xB8FFFFFF);
                r["CardBorderBrush"] = B(0xCCFFFFFF);
                r["WindowBorderBrush"] = B(0xB3FFFFFF);
                r["TextBrush"] = B(0xFF1A1A1A);
                r["MutedBrush"] = B(0xFF6B6B6B);
                r["FieldBrush"] = B(0xD9F0F0F0);
                r["FieldBorderBrush"] = B(0xFFD5D5D5);
                r["FieldFocusBrush"] = B(0xFF8A8A8A);
                r["PrimaryBgBrush"] = B(0xFF1C1C1C);
                r["PrimaryFgBrush"] = B(0xFFFFFFFF);
                r["SecondaryBgBrush"] = B(0xC7DFDFDF);
                r["SecondaryFgBrush"] = B(0xFF1A1A1A);
                r["SecondaryBorderBrush"] = B(0xCCFFFFFF);
                r["LogBgBrush"] = B(0xE6181818);
                r["LogFgBrush"] = B(0xFFDADADA);
                r["ControlBgBrush"] = B(0xCCF4F4F4);
                r["ControlHoverBrush"] = B(0xFFE3E3E3);
                r["IconBrush"] = B(0xFF1C1C1C);
                r["ToggleOffBorderBrush"] = B(0xFFA8A8A8);
                r["AccentBrush"] = B(0xFF333333);
                r["StatusInfoBgBrush"] = B(0xFFECECEC);
                r["StatusInfoFgBrush"] = B(0xFF3A3A3A);
                r["StatusSuccessBgBrush"] = B(0xFFE3E3E3);
                r["StatusSuccessFgBrush"] = B(0xFF111111);
                r["StatusErrorBgBrush"] = B(0xFF222222);
                r["StatusErrorFgBrush"] = B(0xFFF5F5F5);
                r["StatusWarnBgBrush"] = B(0xFFD8D8D8);
                r["StatusWarnFgBrush"] = B(0xFF111111);
                r["StatusBusyBgBrush"] = B(0xFFF2F2F2);
                r["StatusBusyFgBrush"] = B(0xFF555555);
            }
            else
            {
                r["BackgroundBrush"] = Grad(0xFF161616, 0xFF1F1F1F, 0xFF111111);
                r["BlobMintBrush"] = Blob(0x66FFFFFF);
                r["BlobLavenderBrush"] = Blob(0x40101010);
                r["BlobBlueBrush"] = Blob(0x55303030);
                r["BlobWhiteBrush"] = Blob(0x22FFFFFF);
                r["CardBrush"] = B(0xC71F1F1F);
                r["CardBorderBrush"] = B(0xCC3D3D3D);
                r["WindowBorderBrush"] = B(0x804A4A4A);
                r["TextBrush"] = B(0xFFF2F2F2);
                r["MutedBrush"] = B(0xFFA8A8A8);
                r["FieldBrush"] = B(0xD92B2B2B);
                r["FieldBorderBrush"] = B(0xFF3F3F3F);
                r["FieldFocusBrush"] = B(0xFF9A9A9A);
                r["PrimaryBgBrush"] = B(0xFFF2F2F2);
                r["PrimaryFgBrush"] = B(0xFF111111);
                r["SecondaryBgBrush"] = B(0xC7353535);
                r["SecondaryFgBrush"] = B(0xFFF2F2F2);
                r["SecondaryBorderBrush"] = B(0xCC4A4A4A);
                r["LogBgBrush"] = B(0xE60C0C0C);
                r["LogFgBrush"] = B(0xFFDADADA);
                r["ControlBgBrush"] = B(0xCC2A2A2A);
                r["ControlHoverBrush"] = B(0xFF3A3A3A);
                r["IconBrush"] = B(0xFFF2F2F2);
                r["ToggleOffBorderBrush"] = B(0xFF666666);
                r["AccentBrush"] = B(0xFFBFBFBF);
                r["StatusInfoBgBrush"] = B(0xFF2C2C2C);
                r["StatusInfoFgBrush"] = B(0xFFCACACA);
                r["StatusSuccessBgBrush"] = B(0xFF3A3A3A);
                r["StatusSuccessFgBrush"] = B(0xFFFFFFFF);
                r["StatusErrorBgBrush"] = B(0xFFEFEFEF);
                r["StatusErrorFgBrush"] = B(0xFF111111);
                r["StatusWarnBgBrush"] = B(0xFF474747);
                r["StatusWarnFgBrush"] = B(0xFFFFFFFF);
                r["StatusBusyBgBrush"] = B(0xFF242424);
                r["StatusBusyFgBrush"] = B(0xFFB0B0B0);
            }
        }
    }

    public static class Ui
    {
        public static readonly FontFamily UiFont = new FontFamily("Microsoft YaHei UI");

        public static TextBlock Label(string text, double size, bool bold, string colorKey)
        {
            TextBlock tb = new TextBlock();
            tb.Text = text ?? "";
            tb.FontFamily = UiFont;
            tb.FontSize = size;
            tb.FontWeight = bold ? FontWeights.Bold : FontWeights.Normal;
            tb.SetResourceReference(TextBlock.ForegroundProperty, colorKey);
            return tb;
        }

        public static Path Icon(string data, double width, double height,
            double thickness, string strokeKey, string fillKey)
        {
            Path p = new Path();
            p.Data = Geometry.Parse(data);
            p.Stretch = Stretch.Uniform;
            p.Width = width;
            p.Height = height;
            p.IsHitTestVisible = false;
            if (fillKey != null)
            {
                p.SetResourceReference(Shape.FillProperty, fillKey);
            }
            else
            {
                if (strokeKey != null) p.SetResourceReference(Shape.StrokeProperty, strokeKey);
                p.StrokeThickness = thickness;
                p.StrokeStartLineCap = PenLineCap.Round;
                p.StrokeEndLineCap = PenLineCap.Round;
                p.StrokeLineJoin = PenLineJoin.Round;
            }
            return p;
        }

        public static Path FilledIcon(string data, double width, double height, string fillKey)
        {
            return Icon(data, width, height, 0, null, fillKey);
        }

        public static DropShadowEffect CardShadow()
        {
            DropShadowEffect e = new DropShadowEffect();
            e.Color = Color.FromRgb(49, 65, 58);
            e.Opacity = 0.16;
            e.BlurRadius = 30;
            e.ShadowDepth = 6;
            e.Direction = 270;
            return e;
        }
    }

    public class RoundTextBox : Border
    {
        public TextBox Box;

        public RoundTextBox(double height, double fontSize)
        {
            Height = height;
            CornerRadius = new CornerRadius(8);
            BorderThickness = new Thickness(1);
            Padding = new Thickness(0);
            SetResourceReference(Border.BackgroundProperty, "FieldBrush");
            SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush");

            Box = new TextBox();
            Box.BorderThickness = new Thickness(0);
            Box.Background = Brushes.Transparent;
            Box.FontFamily = Ui.UiFont;
            Box.FontSize = fontSize;
            Box.VerticalContentAlignment = VerticalAlignment.Center;
            Box.Padding = new Thickness(12, 0, 12, 0);
            Box.SetResourceReference(Control.ForegroundProperty, "TextBrush");
            Box.SetResourceReference(TextBoxBase.CaretBrushProperty, "TextBrush");
            Box.GotFocus += delegate { SetResourceReference(Border.BorderBrushProperty, "FieldFocusBrush"); };
            Box.LostFocus += delegate { SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush"); };
            Child = Box;
        }
    }

    public class RoundPasswordBox : Border
    {
        public PasswordBox Box;

        public RoundPasswordBox(double height, double fontSize)
        {
            Height = height;
            CornerRadius = new CornerRadius(8);
            BorderThickness = new Thickness(1);
            Padding = new Thickness(0);
            SetResourceReference(Border.BackgroundProperty, "FieldBrush");
            SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush");

            Box = new PasswordBox();
            Box.BorderThickness = new Thickness(0);
            Box.Background = Brushes.Transparent;
            Box.FontFamily = Ui.UiFont;
            Box.FontSize = fontSize;
            Box.VerticalContentAlignment = VerticalAlignment.Center;
            Box.Padding = new Thickness(12, 0, 12, 0);
            Box.SetResourceReference(Control.ForegroundProperty, "TextBrush");
            Box.GotFocus += delegate { SetResourceReference(Border.BorderBrushProperty, "FieldFocusBrush"); };
            Box.LostFocus += delegate { SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush"); };
            Child = Box;
        }
    }

    public class ClickableSurface : Border
    {
        protected Action Action;
        public bool Enabled = true;
        private bool _pressed;

        public ClickableSurface(Action click, string bgKey, string borderKey)
        {
            Action = click;
            Cursor = Cursors.Hand;
            if (bgKey != null)
            {
                SetResourceReference(Border.BackgroundProperty, bgKey);
            }
            else
            {
                Background = Brushes.Transparent;
            }
            if (borderKey != null)
            {
                BorderThickness = new Thickness(1);
                SetResourceReference(Border.BorderBrushProperty, borderKey);
            }
            MouseEnter += delegate { if (Enabled) Opacity = 0.90; };
            MouseLeave += delegate
            {
                _pressed = false;
                if (Enabled) Opacity = 1.0;
            };
            MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (!Enabled) return;
                _pressed = true;
                Opacity = 0.74;
                e.Handled = true;
            };
            MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (!Enabled) return;
                e.Handled = true;
                if (_pressed)
                {
                    _pressed = false;
                    Opacity = 1.0;
                    OnClicked();
                }
            };
        }

        protected virtual void OnClicked()
        {
            if (Action != null) Action();
        }

        public virtual void SetEnabled(bool enabled)
        {
            Enabled = enabled;
            Opacity = enabled ? 1.0 : 0.42;
            Cursor = enabled ? Cursors.Hand : Cursors.Arrow;
        }
    }

    public class GlassButton : ClickableSurface
    {
        public GlassButton(string text, Action click, string bgKey, string fgKey,
            string borderKey, double fontSize, bool bold, double height, UIElement icon)
            : base(click, bgKey, borderKey)
        {
            Height = height;
            CornerRadius = new CornerRadius(10);
            StackPanel sp = new StackPanel();
            sp.Orientation = Orientation.Horizontal;
            sp.HorizontalAlignment = HorizontalAlignment.Center;
            sp.VerticalAlignment = VerticalAlignment.Center;
            if (icon != null)
            {
                if (icon is FrameworkElement) ((FrameworkElement)icon).Margin = new Thickness(0, 0, 10, 0);
                sp.Children.Add(icon);
            }
            TextBlock tb = Ui.Label(text, fontSize, bold, fgKey);
            tb.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(tb);
            Child = sp;
        }
    }

    public class IconButton : ClickableSurface
    {
        public IconButton(UIElement content, Action click, string tooltip, double size)
            : base(click, null, null)
        {
            Width = size;
            Height = size;
            CornerRadius = new CornerRadius(8);
            ToolTip = tooltip;
            if (content is FrameworkElement)
            {
                ((FrameworkElement)content).HorizontalAlignment = HorizontalAlignment.Center;
                ((FrameworkElement)content).VerticalAlignment = VerticalAlignment.Center;
            }
            Child = content;
        }
    }

    public class SoftToggle : Border
    {
        public bool State;
        public Action<bool> Changed;
        private Border _box;
        private Path _mark;

        public SoftToggle(string text, bool initial, Action<bool> changed)
        {
            State = initial;
            Changed = changed;
            Cursor = Cursors.Hand;
            Background = Brushes.Transparent;
            BorderThickness = new Thickness(0);
            Padding = new Thickness(0);

            StackPanel sp = new StackPanel();
            sp.Orientation = Orientation.Horizontal;
            sp.VerticalAlignment = VerticalAlignment.Center;

            _box = new Border();
            _box.Width = 18;
            _box.Height = 18;
            _box.CornerRadius = new CornerRadius(3);
            _box.BorderThickness = new Thickness(1.3);
            _box.Background = Brushes.Transparent;
            _box.VerticalAlignment = VerticalAlignment.Center;
            _box.SetResourceReference(Border.BorderBrushProperty, "ToggleOffBorderBrush");

            _mark = new Path();
            _mark.Data = Geometry.Parse("M 1,5 L 4,8 L 9,2");
            _mark.Stretch = Stretch.Uniform;
            _mark.Width = 12;
            _mark.Height = 12;
            _mark.Stroke = Brushes.White;
            _mark.StrokeThickness = 1.8;
            _mark.StrokeStartLineCap = PenLineCap.Round;
            _mark.StrokeEndLineCap = PenLineCap.Round;
            _mark.StrokeLineJoin = PenLineJoin.Round;
            _mark.HorizontalAlignment = HorizontalAlignment.Center;
            _mark.VerticalAlignment = VerticalAlignment.Center;
            _mark.Visibility = Visibility.Collapsed;
            _box.Child = _mark;
            sp.Children.Add(_box);

            TextBlock label = Ui.Label(text, 10.5, false, "TextBrush");
            label.Margin = new Thickness(7, 0, 0, 0);
            label.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(label);

            Child = sp;
            MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
            };
            MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                State = !State;
                ApplyState();
                if (Changed != null) Changed(State);
            };
            ApplyState();
        }

        public void SetState(bool state)
        {
            State = state;
            ApplyState();
        }

        private void ApplyState()
        {
            if (State)
            {
                _box.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
                _box.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
                _mark.Visibility = Visibility.Visible;
            }
            else
            {
                _box.Background = Brushes.Transparent;
                _box.SetResourceReference(Border.BorderBrushProperty, "ToggleOffBorderBrush");
                _mark.Visibility = Visibility.Collapsed;
            }
        }
    }
}
