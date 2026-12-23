using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Threading;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Resources;
using System.Windows.Shapes;
using System.Windows.Threading;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace XccWifi
{
    public class MonitorRuntime
    {
        public string Url = "";
        public string User = "";
        public string Password = "";
        public double IntervalMinutes = 5.0;
        public bool Enabled = true;
    }

    public class MainWindow : Window
    {
        public static bool SuppressMonitor = false;

        private const double WinW = 1120;
        private const double WinH = 700;
        private const double RootW = 1100;
        private const double RootH = 680;

        private AppConfig _cfg;
        private string _savedPassword = "";
        private string _savedPasswordError = "";
        private readonly object _runtimeLock = new object();
        private MonitorRuntime _runtime = new MonitorRuntime();
        private volatile bool _busy;
        private bool _dark;
        private double _appliedInterval;
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();
        private PortalClient _client;
        private readonly object _clientLock = new object();
        private string _statusStyle = "info";

        private RoundTextBox _urlBox;
        private RoundTextBox _userBox;
        private RoundTextBox _pwdPlainBox;
        private RoundTextBox _intervalBox;
        private RoundPasswordBox _pwdBox;
        private SoftToggle _rememberAccount;
        private SoftToggle _rememberPwd;
        private SoftToggle _showPwd;
        private SoftToggle _autoStartToggle;
        private SoftToggle _highPriorityStartupToggle;
        private SoftToggle _monitorEnabled;
        private GlassButton _loginBtn;
        private GlassButton _localIpBtn;
        private ClickableSurface _logoutCard;
        private Border _statusBorder;
        private TextBlock _statusText;
        private TextBlock _localIpText;
        private Border _leftCard;
        private Border _bottomCard;
        private Border _rightCard;
        private TextBox _logBox;
        private BitmapImage _logoBitmap;
        private BitmapImage _badgeDarkBitmap;
        private BitmapImage _badgeLightBitmap;
        private Image _avatarBadge;
        private Forms.NotifyIcon _trayIcon;
        private Forms.ContextMenuStrip _trayMenu;
        private bool _autoStartEnabled;
        private bool _highPriorityStartupEnabled;
        private bool _startHidden;
        private bool _exitRequested;
        private bool _trayTipShown;
        private EventWaitHandle _showEvent;
        private string _actualAccount = "";
        private bool _suppressAccountEvents;

        public MainWindow() : this(false, null)
        {
        }

        public MainWindow(bool startHidden) : this(startHidden, null)
        {
        }

        public MainWindow(bool startHidden, EventWaitHandle showEvent)
        {
            _startHidden = startHidden;
            _showEvent = showEvent;
            _cfg = ConfigStore.Load();
            if (!string.IsNullOrEmpty(_cfg.PasswordProtected))
            {
                try
                {
                    _savedPassword = ConfigStore.DecryptPassword(_cfg.PasswordProtected);
                }
                catch (Exception ex)
                {
                    _savedPasswordError = ex.Message;
                }
            }
            double interval = _cfg.MonitorIntervalMinutes;
            if (double.IsNaN(interval) || interval < 0.1 || interval > 1440.0) interval = 5.0;
            _appliedInterval = interval;
            _dark = _cfg.DarkTheme;
            _runtime = new MonitorRuntime();
            _runtime.Url = _cfg.Url ?? ConfigStore.DefaultPortalUrl;
            _actualAccount = (_cfg.Account ?? "").Trim();
            _runtime.User = _actualAccount;
            _runtime.Password = _savedPassword ?? "";
            _runtime.IntervalMinutes = interval;
            _runtime.Enabled = _cfg.AutoMonitor;

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--no-monitor") >= 0)
                SuppressMonitor = true;
            _logoBitmap = LoadBitmapResource("XccWifi.logo.png");
            _badgeDarkBitmap = LoadBitmapResource("XccWifi.badge_dark.png");
            _badgeLightBitmap = LoadBitmapResource("XccWifi.badge_light.png");
            if (_logoBitmap != null) Icon = _logoBitmap;
            _autoStartEnabled = AutoStartManager.IsEnabled();
            _highPriorityStartupEnabled = ServiceStartupManager.IsInstalled();
            Theme.Apply(Resources, _dark);
            BuildWindow();
            CreateTrayIcon();
            InitializeRuntime();
            Loaded += OnLoaded;
            Closing += OnClosing;
        }

        // ------------------------------------------------------------------
        // 窗口构建
        // ------------------------------------------------------------------
        private void BuildWindow()
        {
            Title = "西昌学院校园网认证";
            Width = WinW;
            Height = WinH;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;

            Grid outer = new Grid();
            Border root = new Border();
            root.Width = RootW;
            root.Height = RootH;
            root.CornerRadius = new CornerRadius(16);
            root.BorderThickness = new Thickness(1);
            root.SetResourceReference(Border.BackgroundProperty, "BackgroundBrush");
            root.SetResourceReference(Border.BorderBrushProperty, "WindowBorderBrush");
            root.Effect = Ui.CardShadow();
            root.Clip = new RectangleGeometry(new Rect(0, 0, RootW, RootH), 16, 16);
            root.HorizontalAlignment = HorizontalAlignment.Center;
            root.VerticalAlignment = VerticalAlignment.Center;
            root.MouseLeftButtonDown += RootMouseDown;
            outer.Children.Add(root);
            Content = outer;

            Grid main = new Grid();
            root.Child = main;

            Grid bgLayer = new Grid();
            bgLayer.ClipToBounds = true;
            bgLayer.IsHitTestVisible = false;
            AddBlob(bgLayer, 620, 620, HorizontalAlignment.Right, VerticalAlignment.Top,
                new Thickness(0, -220, -160, 0), "BlobMintBrush");
            AddBlob(bgLayer, 560, 560, HorizontalAlignment.Left, VerticalAlignment.Bottom,
                new Thickness(-220, 0, 0, -220), "BlobLavenderBrush");
            AddBlob(bgLayer, 520, 520, HorizontalAlignment.Right, VerticalAlignment.Bottom,
                new Thickness(0, 0, -140, -180), "BlobBlueBrush");
            AddBlob(bgLayer, 440, 440, HorizontalAlignment.Center, VerticalAlignment.Center,
                new Thickness(120, -80, 0, 0), "BlobWhiteBrush");
            if (_logoBitmap != null)
            {
                Image bgLogo = new Image();
                bgLogo.Source = _logoBitmap;
                bgLogo.Width = 560;
                bgLogo.Height = 560;
                bgLogo.Stretch = Stretch.UniformToFill;
                bgLogo.HorizontalAlignment = HorizontalAlignment.Right;
                bgLogo.VerticalAlignment = VerticalAlignment.Top;
                bgLogo.Margin = new Thickness(0, -150, -90, 0);
                bgLogo.Opacity = 0.20;
                BlurEffect blur = new BlurEffect();
                blur.Radius = 70;
                blur.KernelType = KernelType.Gaussian;
                blur.RenderingBias = RenderingBias.Quality;
                bgLogo.Effect = blur;
                bgLogo.IsHitTestVisible = false;
                bgLayer.Children.Add(bgLogo);
            }
            main.Children.Add(bgLayer);

            Grid content = new Grid();
            content.Margin = new Thickness(24, 66, 24, 20);
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(340) });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            main.Children.Add(content);

            _leftCard = BuildLeftCard();
            Grid.SetRow(_leftCard, 0);
            Grid.SetColumn(_leftCard, 0);
            content.Children.Add(_leftCard);

            _bottomCard = BuildBottomCard();
            _bottomCard.Margin = new Thickness(0, 14, 0, 0);
            Grid.SetRow(_bottomCard, 1);
            Grid.SetColumn(_bottomCard, 0);
            content.Children.Add(_bottomCard);

            _rightCard = BuildRightCard();
            Grid.SetColumn(_rightCard, 2);
            Grid.SetRow(_rightCard, 0);
            Grid.SetRowSpan(_rightCard, 2);
            content.Children.Add(_rightCard);

            FrameworkElement controls = BuildWindowControls();
            Panel.SetZIndex(controls, 50);
            main.Children.Add(controls);
        }

        private static void AddBlob(Grid parent, double w, double h,
            HorizontalAlignment ha, VerticalAlignment va, Thickness margin, string key)
        {
            Ellipse e = new Ellipse();
            e.Width = w;
            e.Height = h;
            e.HorizontalAlignment = ha;
            e.VerticalAlignment = va;
            e.Margin = margin;
            e.SetResourceReference(Shape.FillProperty, key);
            parent.Children.Add(e);
        }

        private static BitmapImage LoadBitmapResource(string resourceName)
        {
            try
            {
                System.IO.Stream stream = Assembly.GetExecutingAssembly()
                    .GetManifestResourceStream(resourceName);
                if (stream == null)
                {
                    StreamResourceInfo sri = Application.GetResourceStream(
                        new Uri(resourceName, UriKind.Relative));
                    if (sri != null) stream = sri.Stream;
                }
                if (stream != null)
                {
                    using (stream)
                    {
                        BitmapImage bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.StreamSource = stream;
                        bmp.EndInit();
                        bmp.Freeze();
                        return bmp;
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        private static Border MakeCard()
        {
            Border card = new Border();
            card.CornerRadius = new CornerRadius(14);
            card.BorderThickness = new Thickness(1);
            card.SetResourceReference(Border.BackgroundProperty, "CardBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "CardBorderBrush");
            card.Effect = Ui.CardShadow();
            return card;
        }

        private FrameworkElement BuildWindowControls()
        {
            Border capsule = new Border();
            capsule.CornerRadius = new CornerRadius(10);
            capsule.BorderThickness = new Thickness(1);
            capsule.Padding = new Thickness(4, 3, 4, 3);
            capsule.SetResourceReference(Border.BackgroundProperty, "ControlBgBrush");
            capsule.SetResourceReference(Border.BorderBrushProperty, "CardBorderBrush");
            StackPanel sp = new StackPanel();
            sp.Orientation = Orientation.Horizontal;

            TextBlock moon = Ui.Label("\u263E", 16, false, "IconBrush");
            moon.FontFamily = new FontFamily("Segoe UI Symbol");
            sp.Children.Add(new IconButton(moon, ToggleTheme, "切换昼夜主题", 32));

            Path minIcon = Ui.Icon("M 0,6 L 14,6", 14, 12, 1.6, "IconBrush", null);
            sp.Children.Add(new IconButton(minIcon, delegate { WindowState = WindowState.Minimized; }, "最小化", 32));

            Path closeIcon = Ui.Icon("M 0,0 L 12,12 M 12,0 L 0,12", 12, 12, 1.6, "IconBrush", null);
            sp.Children.Add(new IconButton(closeIcon, delegate { HideToTray(true); }, "隐藏到托盘", 32));

            capsule.Child = sp;
            capsule.HorizontalAlignment = HorizontalAlignment.Right;
            capsule.VerticalAlignment = VerticalAlignment.Top;
            capsule.Margin = new Thickness(0, 12, 16, 0);
            return capsule;
        }

        private Border BuildLeftCard()
        {
            Border card = MakeCard();
            card.Padding = new Thickness(24, 20, 24, 20);

            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Border avatar = new Border();
            avatar.Width = 46;
            avatar.Height = 46;
            avatar.CornerRadius = new CornerRadius(10);
            avatar.BorderThickness = new Thickness(1);
            avatar.SetResourceReference(Border.BackgroundProperty, "FieldBrush");
            avatar.SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush");
            BitmapImage badge = _dark ? _badgeLightBitmap : _badgeDarkBitmap;
            if (badge != null)
            {
                Image avatarImage = new Image();
                avatarImage.Width = 30;
                avatarImage.Height = 30;
                avatarImage.Stretch = Stretch.Uniform;
                avatarImage.Source = badge;
                avatarImage.HorizontalAlignment = HorizontalAlignment.Center;
                avatarImage.VerticalAlignment = VerticalAlignment.Center;
                RenderOptions.SetBitmapScalingMode(avatarImage, BitmapScalingMode.HighQuality);
                avatar.Child = avatarImage;
                _avatarBadge = avatarImage;
            }
            else
            {
                TextBlock avatarText = Ui.Label("西", 18, true, "TextBrush");
                avatarText.HorizontalAlignment = HorizontalAlignment.Center;
                avatarText.VerticalAlignment = VerticalAlignment.Center;
                avatar.Child = avatarText;
            }
            header.Children.Add(avatar);

            StackPanel nameStack = new StackPanel();
            nameStack.Margin = new Thickness(12, 0, 0, 0);
            nameStack.VerticalAlignment = VerticalAlignment.Center;
            TextBlock school = Ui.Label("西昌学院", 14, true, "TextBrush");
            TextBlock sub = Ui.Label("校园网 Portal 客户端", 10.5, false, "MutedBrush");
            sub.Margin = new Thickness(0, 3, 0, 0);
            nameStack.Children.Add(school);
            nameStack.Children.Add(sub);
            Grid.SetColumn(nameStack, 1);
            header.Children.Add(nameStack);
            Grid.SetRow(header, 0);
            g.Children.Add(header);

            StackPanel center = new StackPanel();
            center.VerticalAlignment = VerticalAlignment.Center;
            center.HorizontalAlignment = HorizontalAlignment.Center;
            if (_logoBitmap != null)
            {
                Border tile = new Border();
                tile.Width = 96;
                tile.Height = 96;
                tile.CornerRadius = new CornerRadius(16);
                tile.Background = Brushes.Transparent;
                tile.BorderThickness = new Thickness(0);
                tile.Clip = new RectangleGeometry(new Rect(0, 0, 96, 96), 16, 16);
                DropShadowEffect logoShadow = new DropShadowEffect();
                logoShadow.Color = Colors.Black;
                logoShadow.Opacity = 0.22;
                logoShadow.BlurRadius = 18;
                logoShadow.ShadowDepth = 4;
                logoShadow.Direction = 270;
                tile.Effect = logoShadow;
                Image logoImage = new Image();
                logoImage.Source = _logoBitmap;
                logoImage.Width = 96;
                logoImage.Height = 96;
                logoImage.Stretch = Stretch.UniformToFill;
                tile.Child = logoImage;
                center.Children.Add(tile);
            }
            else
            {
                Border tile = new Border();
                tile.Width = 86;
                tile.Height = 86;
                tile.CornerRadius = new CornerRadius(16);
                tile.BorderThickness = new Thickness(1);
                tile.SetResourceReference(Border.BackgroundProperty, "FieldBrush");
                tile.SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush");
                Canvas logo = new Canvas();
                logo.Width = 56;
                logo.Height = 56;
                logo.Children.Add(Ui.Icon("M 5,40 A 24,24 0 0 1 53,40", 56, 56, 4.2, "IconBrush", null));
                logo.Children.Add(Ui.Icon("M 15,44 A 14,14 0 0 1 43,44", 56, 56, 4.2, "IconBrush", null));
                Ellipse dot = new Ellipse();
                dot.Width = 7;
                dot.Height = 7;
                dot.SetResourceReference(Shape.FillProperty, "IconBrush");
                Canvas.SetLeft(dot, 24.5);
                Canvas.SetTop(dot, 37);
                logo.Children.Add(dot);
                tile.Child = logo;
                center.Children.Add(tile);
            }

            TextBlock title = Ui.Label("校园网认证", 22, true, "TextBrush");
            title.HorizontalAlignment = HorizontalAlignment.Center;
            title.Margin = new Thickness(0, 16, 0, 0);
            center.Children.Add(title);
            TextBlock subtitle = Ui.Label("Portal 一键登录 · XCC", 11, false, "MutedBrush");
            subtitle.HorizontalAlignment = HorizontalAlignment.Center;
            subtitle.Margin = new Thickness(0, 4, 0, 0);
            center.Children.Add(subtitle);
            Grid.SetRow(center, 1);
            g.Children.Add(center);

            _loginBtn = new GlassButton("登 录", OnLoginClick, "PrimaryBgBrush", "PrimaryFgBrush",
                null, 15, true, 56,
                Ui.FilledIcon("M 0,0 L 11,6.5 L 0,13 Z", 11, 13, "PrimaryFgBrush"));
            Grid.SetRow(_loginBtn, 2);
            g.Children.Add(_loginBtn);

            _logoutCard = BuildLogoutCard();
            _logoutCard.Margin = new Thickness(0, 12, 0, 0);
            Grid.SetRow(_logoutCard, 3);
            g.Children.Add(_logoutCard);

            _statusBorder = new Border();
            _statusBorder.CornerRadius = new CornerRadius(10);
            _statusBorder.Padding = new Thickness(14, 10, 14, 10);
            _statusBorder.Margin = new Thickness(0, 12, 0, 0);
            _statusText = new TextBlock();
            _statusText.FontFamily = Ui.UiFont;
            _statusText.FontSize = 11.5;
            _statusText.FontWeight = FontWeights.SemiBold;
            _statusText.TextWrapping = TextWrapping.Wrap;
            _statusText.Text = !string.IsNullOrEmpty(_savedPassword)
                ? "● 就绪，已载入本机保存的密码，点击登录"
                : "● 就绪，请输入密码后点击登录";
            _statusBorder.Child = _statusText;
            ApplyStatusStyle("info");
            Grid.SetRow(_statusBorder, 4);
            g.Children.Add(_statusBorder);

            card.Child = g;
            return card;
        }

        private ClickableSurface BuildLogoutCard()
        {
            ClickableSurface card = new ClickableSurface(OnLogoutClick, "SecondaryBgBrush", "SecondaryBorderBrush");
            card.Height = 60;
            card.CornerRadius = new CornerRadius(12);
            card.Padding = new Thickness(14, 0, 14, 0);

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border iconTile = new Border();
            iconTile.Width = 34;
            iconTile.Height = 34;
            iconTile.CornerRadius = new CornerRadius(8);
            iconTile.BorderThickness = new Thickness(1);
            iconTile.SetResourceReference(Border.BackgroundProperty, "FieldBrush");
            iconTile.SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush");
            iconTile.Child = Ui.Icon("M 6,4 A 7,7 0 1 0 14,4 M 10,1 L 10,9", 20, 20, 1.8, "IconBrush", null);
            g.Children.Add(iconTile);

            StackPanel texts = new StackPanel();
            texts.Margin = new Thickness(12, 0, 0, 0);
            texts.VerticalAlignment = VerticalAlignment.Center;
            TextBlock t1 = Ui.Label("注销(离线)", 11.5, true, "TextBrush");
            TextBlock t2 = Ui.Label("断开当前设备网络连接", 9.5, false, "MutedBrush");
            t2.Margin = new Thickness(0, 2, 0, 0);
            texts.Children.Add(t1);
            texts.Children.Add(t2);
            Grid.SetColumn(texts, 1);
            g.Children.Add(texts);

            Path arrow = Ui.FilledIcon("M 0,0 L 6,5 L 0,10 Z", 7, 11, "MutedBrush");
            arrow.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(arrow, 2);
            g.Children.Add(arrow);
            card.Child = g;
            return card;
        }

        private Border BuildBottomCard()
        {
            Border card = MakeCard();
            card.Height = 50;
            card.CornerRadius = new CornerRadius(12);
            card.Padding = new Thickness(18, 0, 18, 0);

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Grid gridIcon = new Grid();
            gridIcon.Width = 18;
            gridIcon.Height = 18;
            for (int i = 0; i < 2; i++)
            {
                gridIcon.RowDefinitions.Add(new RowDefinition());
                gridIcon.ColumnDefinitions.Add(new ColumnDefinition());
            }
            for (int r = 0; r < 2; r++)
            {
                for (int c = 0; c < 2; c++)
                {
                    Border sq = new Border();
                    sq.CornerRadius = new CornerRadius(2);
                    sq.BorderThickness = new Thickness(1.5);
                    sq.Margin = new Thickness(1.5);
                    sq.SetResourceReference(Border.BorderBrushProperty, "IconBrush");
                    Grid.SetRow(sq, r);
                    Grid.SetColumn(sq, c);
                    gridIcon.Children.Add(sq);
                }
            }
            IconButton openBtn = new IconButton(gridIcon, OpenConfigDir, "打开配置目录", 34);
            openBtn.HorizontalAlignment = HorizontalAlignment.Center;
            openBtn.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(openBtn);

            TextBlock gear = Ui.Label("\u2699", 19, false, "IconBrush");
            gear.FontFamily = new FontFamily("Segoe UI Symbol");
            IconButton gearBtn = new IconButton(gear, ToggleRightPanel, "显示 / 隐藏设置与日志", 34);
            gearBtn.HorizontalAlignment = HorizontalAlignment.Center;
            gearBtn.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(gearBtn, 1);
            g.Children.Add(gearBtn);

            card.Child = g;
            return card;
        }

        private Border BuildRightCard()
        {
            Border card = MakeCard();
            card.Padding = new Thickness(24, 20, 24, 20);
            Grid g = new Grid();
            for (int i = 0; i < 7; i++)
                g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // 标题
            Grid header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBlock hTitle = Ui.Label("连接设置", 16, true, "TextBrush");
            TextBlock hHint = Ui.Label("配置自动保存", 10, false, "MutedBrush");
            hHint.VerticalAlignment = VerticalAlignment.Center;
            header.Children.Add(hTitle);
            Grid.SetColumn(hHint, 1);
            header.Children.Add(hHint);
            Grid.SetRow(header, 0);
            g.Children.Add(header);

            // 门户地址
            StackPanel urlBlock = new StackPanel();
            urlBlock.Margin = new Thickness(0, 12, 0, 0);
            urlBlock.Children.Add(Ui.Label("门户地址", 10.5, true, "MutedBrush"));
            _urlBox = new RoundTextBox(38, 12);
            _urlBox.Margin = new Thickness(0, 5, 0, 0);
            _urlBox.Box.Text = _cfg.Url ?? ConfigStore.DefaultPortalUrl;
            urlBlock.Children.Add(_urlBox);
            Grid.SetRow(urlBlock, 1);
            g.Children.Add(urlBlock);

            // 账号与密码
            Grid creds = new Grid();
            creds.Margin = new Thickness(0, 12, 0, 0);
            creds.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            creds.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            creds.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel left = new StackPanel();
            left.Children.Add(Ui.Label("账号", 10.5, true, "MutedBrush"));
            _userBox = new RoundTextBox(38, 12);
            _userBox.Margin = new Thickness(0, 5, 0, 0);
            _userBox.Box.Text = MaskAccount(_actualAccount);
            _userBox.ToolTip = "当前账号已隐藏；点击后直接输入完整账号即可替换";
            left.Children.Add(_userBox);
            creds.Children.Add(left);

            StackPanel right = new StackPanel();
            Grid.SetColumn(right, 2);
            right.Children.Add(Ui.Label("密码", 10.5, true, "MutedBrush"));
            Grid pwdHost = new Grid();
            _pwdBox = new RoundPasswordBox(38, 12);
            _pwdBox.Margin = new Thickness(0, 5, 0, 0);
            _pwdPlainBox = new RoundTextBox(38, 12);
            _pwdPlainBox.Margin = new Thickness(0, 5, 0, 0);
            _pwdPlainBox.Visibility = Visibility.Collapsed;
            if (!string.IsNullOrEmpty(_savedPassword))
            {
                _pwdBox.Box.Password = _savedPassword;
                _pwdPlainBox.Box.Text = _savedPassword;
            }
            pwdHost.Children.Add(_pwdBox);
            pwdHost.Children.Add(_pwdPlainBox);
            right.Children.Add(pwdHost);
            creds.Children.Add(right);
            Grid.SetRow(creds, 2);
            g.Children.Add(creds);

            // 选项
            StackPanel opts = new StackPanel();
            opts.Orientation = Orientation.Horizontal;
            opts.Margin = new Thickness(0, 12, 0, 0);
            _rememberAccount = new SoftToggle("记住账号", _cfg.RememberAccount, OnRememberAccountChanged);
            _rememberAccount.Margin = new Thickness(0, 0, 18, 0);
            _rememberPwd = new SoftToggle("记住密码（本机加密保存）",
                _cfg.RememberPassword || !string.IsNullOrEmpty(_savedPassword), OnRememberPasswordChanged);
            _rememberPwd.Margin = new Thickness(0, 0, 18, 0);
            _showPwd = new SoftToggle("显示密码", false, OnShowPasswordChanged);
            _autoStartToggle = new SoftToggle("开机自启（隐藏到托盘）", _autoStartEnabled,
                OnAutoStartChanged);
            _autoStartToggle.Margin = new Thickness(18, 0, 0, 0);
            _highPriorityStartupToggle = new SoftToggle("高优先级自启（管理员）",
                _highPriorityStartupEnabled, OnHighPriorityStartupChanged);
            _highPriorityStartupToggle.Margin = new Thickness(18, 0, 0, 0);
            _highPriorityStartupToggle.ToolTip =
                "通过管理员权限安装 Windows 服务，开机阶段/锁屏时以 SYSTEM 权限运行自动认证；需要已保存密码，开启时会同时开启普通开机自启";
            opts.Children.Add(_rememberAccount);
            opts.Children.Add(_rememberPwd);
            opts.Children.Add(_showPwd);
            opts.Children.Add(_autoStartToggle);
            opts.Children.Add(_highPriorityStartupToggle);
            Grid.SetRow(opts, 3);
            g.Children.Add(opts);

            // 自动检测
            Border monitorBox = new Border();
            monitorBox.CornerRadius = new CornerRadius(10);
            monitorBox.BorderThickness = new Thickness(1);
            monitorBox.Padding = new Thickness(14, 10, 14, 10);
            monitorBox.Margin = new Thickness(0, 12, 0, 0);
            monitorBox.SetResourceReference(Border.BackgroundProperty, "FieldBrush");
            monitorBox.SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush");
            StackPanel msp = new StackPanel();

            Grid mhead = new Grid();
            mhead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            mhead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBlock mtitle = Ui.Label("断网自动检测", 11.5, true, "TextBrush");
            mtitle.VerticalAlignment = VerticalAlignment.Center;
            _monitorEnabled = new SoftToggle("启用", _cfg.AutoMonitor, OnMonitorEnabledChanged);
            mhead.Children.Add(mtitle);
            Grid.SetColumn(_monitorEnabled, 1);
            mhead.Children.Add(_monitorEnabled);
            msp.Children.Add(mhead);

            StackPanel intervalRow = new StackPanel();
            intervalRow.Orientation = Orientation.Horizontal;
            intervalRow.Margin = new Thickness(0, 8, 0, 0);
            TextBlock every = Ui.Label("每", 10.5, false, "MutedBrush");
            every.VerticalAlignment = VerticalAlignment.Center;
            every.Margin = new Thickness(0, 0, 6, 0);
            _intervalBox = new RoundTextBox(30, 11);
            _intervalBox.Width = 54;
            _intervalBox.Box.TextAlignment = TextAlignment.Center;
            _intervalBox.Box.Padding = new Thickness(4, 0, 4, 0);
            _intervalBox.Box.Text = FormatNumber(_runtime.IntervalMinutes);
            TextBlock unit = Ui.Label("分钟 ping 百度 / Google", 10.5, false, "MutedBrush");
            unit.VerticalAlignment = VerticalAlignment.Center;
            unit.Margin = new Thickness(7, 0, 0, 0);
            intervalRow.Children.Add(every);
            intervalRow.Children.Add(_intervalBox);
            intervalRow.Children.Add(unit);
            msp.Children.Add(intervalRow);

            TextBlock mhint = Ui.Label(
                "断网时自动连接 " + NetworkTools.WifiSsid + " 并认证，最多重试 " +
                NetworkTools.WifiConnectRetries + " 次", 9.5, false, "MutedBrush");
            mhint.Margin = new Thickness(0, 6, 0, 0);
            msp.Children.Add(mhint);
            monitorBox.Child = msp;
            Grid.SetRow(monitorBox, 4);
            g.Children.Add(monitorBox);

            // 本机 IP
            Grid actions = new Grid();
            actions.Margin = new Thickness(0, 12, 0, 0);
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _localIpBtn = new GlassButton("使用本机 IP", OnUseLocalIpClick,
                "SecondaryBgBrush", "SecondaryFgBrush", "SecondaryBorderBrush", 11, true, 36, null);
            _localIpBtn.Width = 116;
            _localIpBtn.CornerRadius = new CornerRadius(8);
            actions.Children.Add(_localIpBtn);
            _localIpText = Ui.Label("本机 IP：检测中…", 10, false, "MutedBrush");
            _localIpText.VerticalAlignment = VerticalAlignment.Center;
            _localIpText.HorizontalAlignment = HorizontalAlignment.Right;
            _localIpText.Margin = new Thickness(12, 0, 0, 0);
            Grid.SetColumn(_localIpText, 2);
            actions.Children.Add(_localIpText);
            Grid.SetRow(actions, 5);
            g.Children.Add(actions);

            // 日志标题
            Grid lh = new Grid();
            lh.Margin = new Thickness(0, 14, 0, 6);
            lh.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            lh.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBlock lTitle = Ui.Label("运行日志", 11, true, "TextBrush");
            TextBlock lClear = Ui.Label("清空", 10, false, "MutedBrush");
            lClear.Cursor = Cursors.Hand;
            lClear.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
            };
            lClear.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (_logBox != null) _logBox.Clear();
            };
            lh.Children.Add(lTitle);
            Grid.SetColumn(lClear, 1);
            lh.Children.Add(lClear);
            Grid.SetRow(lh, 6);
            g.Children.Add(lh);

            // 日志区域
            Border logBorder = new Border();
            logBorder.CornerRadius = new CornerRadius(10);
            logBorder.SetResourceReference(Border.BackgroundProperty, "LogBgBrush");
            _logBox = new TextBox();
            _logBox.IsReadOnly = true;
            _logBox.AcceptsReturn = true;
            _logBox.TextWrapping = TextWrapping.Wrap;
            _logBox.BorderThickness = new Thickness(0);
            _logBox.Background = Brushes.Transparent;
            _logBox.FontFamily = new FontFamily("Consolas");
            _logBox.FontSize = 11.5;
            _logBox.Padding = new Thickness(12, 10, 12, 10);
            _logBox.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            _logBox.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            _logBox.IsTabStop = false;
            _logBox.SetResourceReference(Control.ForegroundProperty, "LogFgBrush");
            logBorder.Child = _logBox;
            Grid.SetRow(logBorder, 7);
            g.Children.Add(logBorder);

            card.Child = g;

            // 事件绑定
            _urlBox.Box.TextChanged += delegate { UpdateRuntime(); };
            _userBox.Box.GotFocus += delegate { _userBox.Box.SelectAll(); };
            _userBox.Box.PreviewMouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (_userBox.Box.Text == MaskAccount(_actualAccount))
                {
                    _userBox.Box.Focus();
                    _userBox.Box.SelectAll();
                    e.Handled = true;
                }
            };
            _userBox.Box.TextChanged += delegate
            {
                if (!_suppressAccountEvents)
                {
                    string text = _userBox.Box.Text.Trim();
                    if (text != MaskAccount(_actualAccount)) _actualAccount = text;
                }
                UpdateRuntime();
            };
            _userBox.Box.LostFocus += delegate
            {
                _suppressAccountEvents = true;
                _userBox.Box.Text = MaskAccount(_actualAccount);
                _suppressAccountEvents = false;
                UpdateRuntime();
            };
            _pwdBox.Box.PasswordChanged += delegate { UpdateRuntime(); };
            _pwdPlainBox.Box.TextChanged += delegate { UpdateRuntime(); };
            _intervalBox.Box.TextChanged += OnIntervalTextChanged;
            _intervalBox.Box.LostFocus += delegate { ApplyInterval(); };
            _intervalBox.Box.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    ApplyInterval();
                }
            };
            _urlBox.Box.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; FocusPassword(); }
            };
            _userBox.Box.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; FocusPassword(); }
            };
            _pwdBox.Box.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; OnLoginClick(); }
            };
            _pwdPlainBox.Box.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; OnLoginClick(); }
            };
            PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.L && Keyboard.Modifiers == ModifierKeys.Control)
                {
                    e.Handled = true;
                    OnLoginClick();
                }
            };
            return card;
        }

        private static string FormatNumber(double n)
        {
            return n.ToString("0.###", CultureInfo.InvariantCulture);
        }

        // ------------------------------------------------------------------
        // 窗口事件与主题
        // ------------------------------------------------------------------
        private void RootMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState != MouseButtonState.Pressed) return;
            DependencyObject d = e.OriginalSource as DependencyObject;
            try
            {
                while (d != null)
                {
                    if (d is TextBox || d is PasswordBox) return;
                    if (d is ClickableSurface || d is SoftToggle) return;
                    d = LogicalTreeHelper.GetParent(d);
                }
            }
            catch
            {
            }
            try { DragMove(); }
            catch { }
        }

        private void ToggleTheme()
        {
            _dark = !_dark;
            Theme.Apply(Resources, _dark);
            UpdateBadgeTheme();
            PersistSettings();
        }

        private void UpdateBadgeTheme()
        {
            if (_avatarBadge == null) return;
            BitmapImage badge = _dark ? _badgeLightBitmap : _badgeDarkBitmap;
            if (badge != null) _avatarBadge.Source = badge;
        }

        private void OpenConfigDir()
        {
            try
            {
                System.IO.Directory.CreateDirectory(ConfigStore.ConfigDir);
                Process.Start("explorer.exe", "\"" + ConfigStore.ConfigDir + "\"");
            }
            catch (Exception ex)
            {
                Log("打开配置目录失败: " + ex.Message);
            }
        }

        private void ToggleRightPanel()
        {
            if (_rightCard == null) return;
            _rightCard.Visibility = _rightCard.Visibility == Visibility.Visible
                ? Visibility.Collapsed : Visibility.Visible;
        }

        private void CreateTrayIcon()
        {
            try
            {
                Forms.NotifyIcon icon = new Forms.NotifyIcon();
                Drawing.Icon trayImage = null;
                try
                {
                    System.IO.Stream stream = Assembly.GetExecutingAssembly()
                        .GetManifestResourceStream("XccWifi.app.ico");
                    if (stream != null)
                    {
                        using (stream) trayImage = new Drawing.Icon(stream);
                    }
                }
                catch
                {
                }
                if (trayImage == null)
                {
                    try
                    {
                        trayImage = Drawing.Icon.ExtractAssociatedIcon(
                            Assembly.GetExecutingAssembly().Location);
                    }
                    catch
                    {
                    }
                }
                if (trayImage == null) trayImage = Drawing.SystemIcons.Application;
                icon.Icon = trayImage;
                icon.Text = "西昌学院校园网认证";
                Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
                Forms.ToolStripMenuItem showItem = new Forms.ToolStripMenuItem("显示主界面");
                showItem.Click += delegate { ShowFromTray(); };
                Forms.ToolStripMenuItem exitItem = new Forms.ToolStripMenuItem("退出");
                exitItem.Click += delegate { ExitApplication(); };
                menu.Items.Add(showItem);
                menu.Items.Add(new Forms.ToolStripSeparator());
                menu.Items.Add(exitItem);
                icon.ContextMenuStrip = menu;
                icon.DoubleClick += delegate { ShowFromTray(); };
                icon.Visible = true;
                _trayMenu = menu;
                _trayIcon = icon;
            }
            catch (Exception ex)
            {
                Log("创建托盘图标失败: " + ex.Message);
            }
        }

        private void DisposeTrayIcon()
        {
            if (_trayIcon != null)
            {
                try { _trayIcon.Visible = false; _trayIcon.Dispose(); }
                catch { }
                _trayIcon = null;
            }
            if (_trayMenu != null)
            {
                try { _trayMenu.Dispose(); }
                catch { }
                _trayMenu = null;
            }
        }

        private void ShowFromTray()
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(ShowFromTray));
                return;
            }
            ShowInTaskbar = true;
            if (!IsVisible) Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            Topmost = true;
            Topmost = false;
            FocusPassword();
        }

        private void HideToTray(bool showTip)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(delegate { HideToTray(showTip); }));
                return;
            }
            ShowInTaskbar = false;
            Hide();
            if (showTip) ShowTrayTip();
        }

        private void ShowTrayTip()
        {
            if (_trayTipShown || _trayIcon == null) return;
            _trayTipShown = true;
            try
            {
                Window toast = new Window();
                toast.WindowStyle = WindowStyle.None;
                toast.AllowsTransparency = true;
                toast.Background = Brushes.Transparent;
                toast.ShowInTaskbar = false;
                toast.Topmost = true;
                toast.ShowActivated = false;
                toast.ResizeMode = ResizeMode.NoResize;
                toast.Width = 336;
                toast.Height = 86;
                toast.WindowStartupLocation = WindowStartupLocation.Manual;
                Rect workArea = SystemParameters.WorkArea;
                toast.Left = workArea.Right - toast.Width - 18;
                toast.Top = workArea.Bottom - toast.Height - 18;

                Border card = new Border();
                card.CornerRadius = new CornerRadius(14);
                card.BorderThickness = new Thickness(1);
                card.Padding = new Thickness(14, 12, 14, 12);
                Brush cardBrush = Resources["CardBrush"] as Brush;
                Brush borderBrush = Resources["CardBorderBrush"] as Brush;
                if (cardBrush != null) card.Background = cardBrush;
                if (borderBrush != null) card.BorderBrush = borderBrush;
                card.Effect = Ui.CardShadow();

                Grid grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                BitmapImage badge = _dark ? _badgeLightBitmap : _badgeDarkBitmap;
                if (badge != null)
                {
                    Image badgeImage = new Image();
                    badgeImage.Source = badge;
                    badgeImage.Width = 34;
                    badgeImage.Height = 34;
                    badgeImage.Stretch = Stretch.Uniform;
                    badgeImage.VerticalAlignment = VerticalAlignment.Center;
                    badgeImage.Margin = new Thickness(0, 0, 12, 0);
                    RenderOptions.SetBitmapScalingMode(badgeImage, BitmapScalingMode.HighQuality);
                    grid.Children.Add(badgeImage);
                }
                StackPanel texts = new StackPanel();
                texts.VerticalAlignment = VerticalAlignment.Center;
                TextBlock title = Ui.Label("西昌学院校园网认证", 12, true, "TextBrush");
                TextBlock subtitle = Ui.Label("已在系统托盘运行，双击图标或再次打开程序可显示窗口", 9.5, false, "MutedBrush");
                subtitle.TextWrapping = TextWrapping.Wrap;
                subtitle.Margin = new Thickness(0, 4, 0, 0);
                texts.Children.Add(title);
                texts.Children.Add(subtitle);
                Grid.SetColumn(texts, 1);
                grid.Children.Add(texts);
                card.Child = grid;
                toast.Content = card;

                toast.MouseLeftButtonUp += delegate
                {
                    try { toast.Close(); } catch { }
                    ShowFromTray();
                };
                DispatcherTimer closeTimer = new DispatcherTimer();
                closeTimer.Interval = TimeSpan.FromSeconds(5);
                closeTimer.Tick += delegate
                {
                    closeTimer.Stop();
                    try { toast.Close(); } catch { }
                };
                closeTimer.Start();
                toast.Show();
            }
            catch
            {
                if (_trayIcon != null)
                {
                    try
                    {
                        _trayIcon.ShowBalloonTip(2500, "西昌学院校园网认证",
                            "程序已在系统托盘运行，双击图标可重新打开。", Forms.ToolTipIcon.Info);
                    }
                    catch
                    {
                    }
                }
            }
        }

        private void ExitApplication()
        {
            _exitRequested = true;
            _cts.Cancel();
            try { PersistSettings(); }
            catch { }
            DisposeTrayIcon();
            if (Dispatcher.CheckAccess())
            {
                if (Application.Current != null) Application.Current.Shutdown();
                else Close();
            }
            else
            {
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (Application.Current != null) Application.Current.Shutdown();
                }));
            }
        }

        private void InitializeRuntime()
        {
            Log("客户端已就绪（C# / WPF 版）。输入账号和密码后点击“登录”。");
            if (!string.IsNullOrEmpty(_actualAccount))
                Log("已载入保存的账号（界面中隐藏显示）。");
            Log("说明：门户服务端以实际请求来源 IP 为准，点击“使用本机 IP”可对齐。");
            Log("说明：注销会复用登录时的会话；若客户端重启后未登录，需输入密码，点“注销”时会先自动认证再注销。");
            if (!string.IsNullOrEmpty(_savedPassword))
                Log("已载入本机保存的密码（Windows 用户级加密，仅当前 Windows 用户可解密）。");
            if (!string.IsNullOrEmpty(_savedPasswordError))
                Log("[警告] 无法读取已保存的密码，请重新输入: " + _savedPasswordError);
            if (_highPriorityStartupEnabled)
                Log("高优先级自启服务已安装（管理员权限，开机/锁屏阶段运行）。");
            if (_autoStartEnabled)
                Log("开机自启已开启：开机后程序将隐藏到系统托盘运行。");

            if (SuppressMonitor)
            {
                // 测试模式：不启动后台检测线程
            }
            else
            {
                if (_runtime.Enabled)
                {
                    Log("自动检测已启用：每 " + FormatNumber(_runtime.IntervalMinutes) +
                        " 分钟 ping 百度/谷歌一次；断网时自动连接 " + NetworkTools.WifiSsid + " 并认证。");
                }
                else
                {
                    Log("自动检测未启用（可在界面勾选“启用”，勾选后立即生效）。");
                }
                Thread t = new Thread(MonitorLoop);
                t.IsBackground = true;
                t.Start();
            }
            RefreshLocalIpAsync();
            if (_showEvent != null)
            {
                Thread waitThread = new Thread(delegate()
                {
                    while (!_cts.IsCancellationRequested)
                    {
                        bool signaled = false;
                        try { signaled = _showEvent.WaitOne(500); }
                        catch { break; }
                        if (signaled && !_cts.IsCancellationRequested)
                        {
                            try { Dispatcher.BeginInvoke(new Action(ShowFromTray)); }
                            catch { }
                        }
                    }
                });
                waitThread.IsBackground = true;
                waitThread.Start();
            }
            if (_startHidden && _trayIcon != null)
            {
                DispatcherTimer timer = new DispatcherTimer();
                timer.Interval = TimeSpan.FromMilliseconds(1200);
                timer.Tick += delegate
                {
                    timer.Stop();
                    ShowTrayTip();
                };
                timer.Start();
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_actualAccount)) _userBox.Box.Focus();
            else FocusPassword();
            Dispatcher.BeginInvoke(new Action(CheckServiceUpdate));
        }

        private void CheckServiceUpdate()
        {
            try
            {
                if (!ServiceStartupManager.IsInstalled() ||
                    ServiceStartupManager.HasWlanDependency()) return;
                MessageBoxResult result = MessageBox.Show(this,
                    "检测到已安装的高优先级自启服务为旧版配置（缺少 WLAN 依赖），可能导致开机/锁屏阶段无法及时连接 XC-University。\n\n是否立即以管理员权限更新服务？",
                    "更新高优先级自启", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result != MessageBoxResult.Yes)
                {
                    Log("高优先级自启服务未更新：锁屏阶段可能无法及时连接 Wi-Fi。");
                    return;
                }
                PersistSettings();
                int exitCode;
                string message;
                if (!RunElevatedServiceCommand("--install-service", out exitCode, out message))
                {
                    Log("更新高优先级自启服务失败: " + message);
                    MessageBox.Show(this, "更新高优先级自启服务失败：\n" + message, "提示",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                _cfg = ConfigStore.Load();
                _highPriorityStartupEnabled = ServiceStartupManager.IsInstalled();
                if (_highPriorityStartupToggle != null)
                    _highPriorityStartupToggle.SetState(_highPriorityStartupEnabled);
                PersistSettings();
                Log("高优先级自启服务已更新（添加 WlanSvc 依赖）并重新启动。");
            }
            catch (Exception ex)
            {
                Log("检查高优先级自启服务更新失败: " + ex.Message);
            }
        }

        private void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            bool trayMode = !_exitRequested && Application.Current != null &&
                Application.Current.ShutdownMode == ShutdownMode.OnExplicitShutdown &&
                _trayIcon != null;
            if (trayMode)
            {
                e.Cancel = true;
                HideToTray(true);
                return;
            }
            _cts.Cancel();
            try { PersistSettings(); }
            catch { }
            DisposeTrayIcon();
        }

        // ------------------------------------------------------------------
        // 运行时状态与配置
        // ------------------------------------------------------------------
        private string GetPassword()
        {
            return _showPwd.State ? _pwdPlainBox.Box.Text : _pwdBox.Box.Password;
        }

        private string GetAccount()
        {
            return (_actualAccount ?? "").Trim();
        }

        private static string MaskAccount(string account)
        {
            account = (account ?? "").Trim();
            if (account.Length == 0) return "";
            if (account.Length <= 2) return new string('*', account.Length);
            if (account.Length <= 4)
                return account.Substring(0, 1) + new string('*', account.Length - 1);
            return account.Substring(0, 2) +
                   new string('*', account.Length - 4) +
                   account.Substring(account.Length - 2);
        }

        private string RedactAccount(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string account = GetAccount();
            if (account.Length >= 2)
            {
                text = Regex.Replace(text, Regex.Escape(account), MaskAccount(account),
                    RegexOptions.IgnoreCase);
            }
            return text;
        }

        private void UpdateRuntime()
        {
            if (_urlBox == null || _userBox == null || _monitorEnabled == null) return;
            lock (_runtimeLock)
            {
                _runtime.Url = _urlBox.Box.Text.Trim();
                _runtime.User = GetAccount();
                _runtime.Password = GetPassword();
                _runtime.Enabled = _monitorEnabled.State;
            }
        }

        private void PersistSettings()
        {
            if (_urlBox == null || _monitorEnabled == null) return;
            UpdateRuntime();
            double interval;
            lock (_runtimeLock) interval = _runtime.IntervalMinutes;
            AppConfig cfg = new AppConfig();
            cfg.Url = _urlBox.Box.Text.Trim();
            cfg.Account = _rememberAccount.State ? GetAccount() : "";
            cfg.RememberAccount = _rememberAccount.State;
            cfg.RememberPassword = _rememberPwd.State;
            cfg.PasswordProtected = _rememberPwd.State ? (_cfg.PasswordProtected ?? "") : "";
            cfg.AutoMonitor = _monitorEnabled.State;
            cfg.MonitorIntervalMinutes = interval;
            cfg.DarkTheme = _dark;
            cfg.AutoStart = _autoStartToggle != null && _autoStartToggle.State;
            cfg.HighPriorityStartup = _highPriorityStartupToggle != null &&
                _highPriorityStartupToggle.State;
            cfg.ServicePasswordProtected = _cfg.ServicePasswordProtected ?? "";
            _cfg = cfg;
            ConfigStore.Save(cfg);
        }

        private void StorePasswordToken(string token, string password)
        {
            if (!_rememberPwd.State) return;
            _cfg.PasswordProtected = token;
            _cfg.RememberPassword = true;
            try
            {
                if (ServiceStartupManager.IsInstalled())
                {
                    _cfg.ServicePasswordProtected =
                        ConfigStore.EncryptPasswordMachine(password);
                }
            }
            catch
            {
            }
            ConfigStore.Save(_cfg);
        }

        private void OnRememberAccountChanged(bool state)
        {
            PersistSettings();
        }

        private void OnRememberPasswordChanged(bool state)
        {
            PersistSettings();
        }

        private void OnMonitorEnabledChanged(bool state)
        {
            PersistSettings();
            Log(state ? "自动检测已启用。" : "自动检测已停用。");
        }

        private void OnAutoStartChanged(bool state)
        {
            string error;
            if (!AutoStartManager.SetEnabled(state, out error))
            {
                RefreshAutoStartState();
                PersistSettings();
                Log("设置开机自启失败: " + error);
                MessageBox.Show(this, "设置开机自启失败：" + error, "提示",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            _autoStartEnabled = state;
            PersistSettings();
            Log(state ? "已开启开机自启（开机后隐藏到系统托盘）。" : "已关闭开机自启。");
        }

        private void OnHighPriorityStartupChanged(bool state)
        {
            if (state)
            {
                if (_rememberAccount != null && !_rememberAccount.State)
                    _rememberAccount.SetState(true);
                PersistSettings();
                if (string.IsNullOrEmpty(_cfg.PasswordProtected) ||
                    string.IsNullOrEmpty(GetAccount()))
                {
                    _highPriorityStartupToggle.SetState(false);
                    _highPriorityStartupEnabled = false;
                    PersistSettings();
                    Log("开启高优先级自启失败：请先填写账号、勾选“记住密码”并成功登录一次。");
                    MessageBox.Show(this,
                        "开启高优先级自启需要已保存的账号和密码。\n请先填写账号、勾选“记住密码”并成功登录一次后再试。",
                        "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                // 同时开启普通开机自启（登录后托盘界面），并规范化 Run 命令
                string error;
                if (!AutoStartManager.SetEnabled(true, out error))
                {
                    _highPriorityStartupToggle.SetState(false);
                    _highPriorityStartupEnabled = false;
                    RefreshAutoStartState();
                    PersistSettings();
                    Log("设置开机自启失败: " + error);
                    MessageBox.Show(this, "设置开机自启失败：" + error, "提示",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (_autoStartToggle != null)
                {
                    _autoStartToggle.SetState(true);
                    _autoStartEnabled = true;
                }
                PersistSettings();

                int exitCode;
                string message;
                if (!RunElevatedServiceCommand("--install-service", out exitCode, out message))
                {
                    _cfg = ConfigStore.Load();
                    _highPriorityStartupEnabled = ServiceStartupManager.IsInstalled();
                    if (_highPriorityStartupToggle != null)
                        _highPriorityStartupToggle.SetState(_highPriorityStartupEnabled);
                    PersistSettings();
                    Log("安装高优先级自启服务失败: " + message);
                    MessageBox.Show(this, "安装高优先级自启服务失败：\n" + message, "提示",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                _cfg = ConfigStore.Load();
                _highPriorityStartupEnabled = ServiceStartupManager.IsInstalled();
                if (_highPriorityStartupToggle != null)
                    _highPriorityStartupToggle.SetState(_highPriorityStartupEnabled);
                PersistSettings();
                if (!_highPriorityStartupEnabled)
                {
                    Log("安装高优先级自启服务后未检测到服务。");
                    MessageBox.Show(this, "未检测到已安装的高优先级自启服务。", "提示",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                Log("高优先级自启服务已安装并启动（管理员权限，开机/锁屏阶段运行）。");
            }
            else
            {
                int exitCode;
                string message;
                if (!RunElevatedServiceCommand("--uninstall-service", out exitCode, out message))
                {
                    _cfg = ConfigStore.Load();
                    _highPriorityStartupEnabled = ServiceStartupManager.IsInstalled();
                    if (_highPriorityStartupToggle != null)
                        _highPriorityStartupToggle.SetState(_highPriorityStartupEnabled);
                    PersistSettings();
                    Log("卸载高优先级自启服务失败: " + message);
                    MessageBox.Show(this, "卸载高优先级自启服务失败：\n" + message, "提示",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                _cfg = ConfigStore.Load();
                _highPriorityStartupEnabled = ServiceStartupManager.IsInstalled();
                if (_highPriorityStartupToggle != null)
                    _highPriorityStartupToggle.SetState(_highPriorityStartupEnabled);
                PersistSettings();
                Log("高优先级自启服务已卸载。");
            }
        }

        private bool RunElevatedServiceCommand(string argument, out int exitCode,
            out string message)
        {
            exitCode = -1;
            message = "";
            try
            {
                System.IO.File.Delete(ServiceStartupManager.ResultFile);
            }
            catch
            {
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = Assembly.GetExecutingAssembly().Location;
                psi.Arguments = argument;
                psi.Verb = "runas";
                psi.UseShellExecute = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process process = Process.Start(psi);
                if (process == null)
                {
                    message = "无法启动管理员进程";
                    return false;
                }
                process.WaitForExit();
                exitCode = process.ExitCode;
            }
            catch (Exception ex)
            {
                message = "请求管理员权限失败或已取消: " + ex.Message;
                return false;
            }
            try
            {
                if (System.IO.File.Exists(ServiceStartupManager.ResultFile))
                {
                    message = System.IO.File.ReadAllText(ServiceStartupManager.ResultFile,
                        System.Text.Encoding.UTF8);
                }
            }
            catch
            {
            }
            if (exitCode == 0) return true;
            if (string.IsNullOrEmpty(message))
                message = "管理员操作失败，退出码 " + exitCode;
            return false;
        }

        private void RefreshAutoStartState()
        {
            _autoStartEnabled = AutoStartManager.IsEnabled();
            if (_autoStartToggle != null) _autoStartToggle.SetState(_autoStartEnabled);
            _highPriorityStartupEnabled = ServiceStartupManager.IsInstalled();
            if (_highPriorityStartupToggle != null)
                _highPriorityStartupToggle.SetState(_highPriorityStartupEnabled);
        }

        private void OnShowPasswordChanged(bool show)
        {
            if (show)
            {
                _pwdPlainBox.Box.Text = _pwdBox.Box.Password;
                _pwdBox.Visibility = Visibility.Collapsed;
                _pwdPlainBox.Visibility = Visibility.Visible;
                _pwdPlainBox.Box.Focus();
                _pwdPlainBox.Box.CaretIndex = _pwdPlainBox.Box.Text.Length;
            }
            else
            {
                _pwdBox.Box.Password = _pwdPlainBox.Box.Text;
                _pwdPlainBox.Visibility = Visibility.Collapsed;
                _pwdBox.Visibility = Visibility.Visible;
                _pwdBox.Box.Focus();
            }
            UpdateRuntime();
        }

        private void FocusPassword()
        {
            if (_showPwd != null && _showPwd.State) _pwdPlainBox.Box.Focus();
            else if (_pwdBox != null) _pwdBox.Box.Focus();
        }

        private void OnIntervalTextChanged(object sender, TextChangedEventArgs e)
        {
            double n;
            if (double.TryParse(_intervalBox.Box.Text.Trim(), NumberStyles.Float,
                    CultureInfo.InvariantCulture, out n) && n >= 0.1 && n <= 1440.0)
            {
                lock (_runtimeLock) _runtime.IntervalMinutes = n;
            }
        }

        private void ApplyInterval()
        {
            if (_intervalBox == null) return;
            string raw = _intervalBox.Box.Text.Trim();
            double n;
            if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out n) ||
                n < 0.1 || n > 1440.0)
            {
                MessageBox.Show(this, "检测间隔需为 0.1 到 1440 之间的数字（分钟）", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                double current;
                lock (_runtimeLock) current = _runtime.IntervalMinutes;
                _intervalBox.Box.Text = FormatNumber(current);
                return;
            }
            if (Math.Abs(n - _appliedInterval) < 1e-9) return;
            _appliedInterval = n;
            lock (_runtimeLock) _runtime.IntervalMinutes = n;
            _intervalBox.Box.Text = FormatNumber(n);
            PersistSettings();
            Log("[自动检测] 检测间隔已设为 " + FormatNumber(n) + " 分钟。");
        }

        // ------------------------------------------------------------------
        // 界面状态与日志
        // ------------------------------------------------------------------
        private void ApplyStatusStyle(string style)
        {
            string s = style ?? "info";
            if (s != "success" && s != "error" && s != "warn" && s != "busy") s = "info";
            string cap = char.ToUpperInvariant(s[0]) + s.Substring(1);
            _statusBorder.SetResourceReference(Border.BackgroundProperty, "Status" + cap + "BgBrush");
            _statusText.SetResourceReference(TextBlock.ForegroundProperty, "Status" + cap + "FgBrush");
            _statusStyle = s;
        }

        private void SetStatus(string text, string style)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(delegate { SetStatus(text, style); }));
                return;
            }
            if (_statusText == null) return;
            _statusText.Text = RedactAccount(text ?? "");
            ApplyStatusStyle(style);
        }

        private void Log(string message)
        {
            if (message == null) message = "";
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(delegate { AppendLog(message); }));
                return;
            }
            AppendLog(message);
        }

        private void AppendLog(string message)
        {
            if (_logBox == null) return;
            message = RedactAccount(message);
            _logBox.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message +
                               Environment.NewLine);
            _logBox.ScrollToEnd();
        }

        private void SetBusy(bool busy)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(delegate { SetBusy(busy); }));
                return;
            }
            _busy = busy;
            bool enabled = !busy;
            if (_urlBox != null) _urlBox.Box.IsEnabled = enabled;
            if (_userBox != null) _userBox.Box.IsEnabled = enabled;
            if (_pwdBox != null) _pwdBox.Box.IsEnabled = enabled;
            if (_pwdPlainBox != null) _pwdPlainBox.Box.IsEnabled = enabled;
            if (_loginBtn != null) _loginBtn.SetEnabled(enabled);
            if (_logoutCard != null) _logoutCard.SetEnabled(enabled);
            if (_localIpBtn != null) _localIpBtn.SetEnabled(enabled);
        }

        private void RefreshLocalIpAsync()
        {
            string url = _urlBox.Box.Text;
            Thread t = new Thread(delegate()
            {
                string ip = "";
                try { ip = NetworkTools.GetLocalIp(url); }
                catch { ip = ""; }
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (_localIpText == null) return;
                    _localIpText.Text = ip.Length > 0 ? "本机 IP：" + ip : "本机 IP：获取失败";
                }));
            });
            t.IsBackground = true;
            t.Start();
        }

        private void OnUseLocalIpClick()
        {
            try
            {
                string ip = NetworkTools.GetLocalIp(_urlBox.Box.Text);
                _urlBox.Box.Text = NetworkTools.WithWlanUserIp(_urlBox.Box.Text, ip);
                _localIpText.Text = "本机 IP：" + ip;
                Log("[信息] 已将 wlanuserip 改为本机 IP: " + ip);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ------------------------------------------------------------------
        // 手动登录与注销
        // ------------------------------------------------------------------
        private PortalClient GetClient(string url)
        {
            lock (_clientLock)
            {
                if (_client == null) _client = new PortalClient(url);
                else _client.SetUrl(url);
                return _client;
            }
        }

        private void OnLoginClick()
        {
            if (_busy) return;
            string url = _urlBox.Box.Text.Trim();
            string user = GetAccount();
            string pwd = GetPassword();
            if (url.Length == 0)
            {
                MessageBox.Show(this, "请填写门户地址", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (user.Length == 0)
            {
                MessageBox.Show(this, "请填写账号", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                _userBox.Box.Focus();
                return;
            }
            if (pwd.Length == 0)
            {
                MessageBox.Show(this, "请填写密码", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                FocusPassword();
                return;
            }

            bool savePwd = _rememberPwd.State;
            string token = "";
            if (savePwd)
            {
                try { token = ConfigStore.EncryptPassword(pwd); }
                catch (Exception ex)
                {
                    savePwd = false;
                    Log("[警告] 密码加密保存失败，本次不保存密码: " + ex.Message);
                }
            }
            PersistSettings();
            SetBusy(true);
            SetStatus("正在认证，请稍候…", "busy");

            Thread t = new Thread(delegate()
            {
                try
                {
                    PortalClient client = new PortalClient(url);
                    PortalResult res = client.Login(user, pwd, 20, Log);
                    Log("返回: title=" + res.Title + " message=" + res.Message + " act=" +
                        res.Act + " account=" + MaskAccount(res.Account) + " ip=" + res.Ip +
                        " acip=" + res.Acip);
                    if (res.Success)
                    {
                        lock (_clientLock) { _client = client; }
                        string msg = string.IsNullOrEmpty(res.Message) ? "登录成功" : res.Message;
                        if (msg.Contains("已在线"))
                            SetStatus("此 IP 已在线，请勿重复认证（当前设备已在线）", "success");
                        else
                            SetStatus("登录成功：" + msg, "success");
                        Log("结果: 成功 - " + msg);
                        if (savePwd && token.Length > 0)
                        {
                            Dispatcher.BeginInvoke(new Action(delegate
                            {
                                StorePasswordToken(token, pwd);
                            }));
                        }
                    }
                    else
                    {
                        string msg = !string.IsNullOrEmpty(res.Message) ? res.Message :
                            (!string.IsNullOrEmpty(res.Title) ? res.Title : "认证失败，请查看日志");
                        SetStatus("认证失败：" + msg, "error");
                        Log("结果: 失败 - " + msg);
                    }
                }
                catch (PortalException ex)
                {
                    SetStatus("请求失败，请查看日志", "error");
                    Log("错误: " + ex.Message);
                }
                catch (Exception ex)
                {
                    SetStatus("发生未知错误，请查看日志", "error");
                    Log("异常: " + ex.ToString());
                }
                finally
                {
                    Dispatcher.BeginInvoke(new Action(delegate { SetBusy(false); }));
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void OnLogoutClick()
        {
            if (_busy) return;
            MessageBoxResult mr = MessageBox.Show(this,
                "注销会立即断开当前设备的网络连接（包括本机正在使用的上网会话）。\n\n确定要继续吗？",
                "确认注销", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (mr != MessageBoxResult.Yes) return;

            string url = _urlBox.Box.Text.Trim();
            string user = GetAccount();
            string pwd = GetPassword();
            if (url.Length == 0)
            {
                MessageBox.Show(this, "请填写门户地址", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            PortalClient client;
            try
            {
                client = GetClient(url);
            }
            catch (PortalException ex)
            {
                MessageBox.Show(this, ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (!client.HasAuthSession() && pwd.Length == 0)
            {
                MessageBox.Show(this,
                    "注销必须复用已认证的会话。\n当前客户端还没有登录会话，请先在密码框输入密码再点“注销”，客户端会先自动认证一次再执行注销。",
                    "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                FocusPassword();
                return;
            }

            SetBusy(true);
            SetStatus("正在注销…", "busy");
            Thread t = new Thread(delegate()
            {
                try
                {
                    if (!client.HasAuthSession())
                    {
                        Log("当前客户端会话尚未认证，先自动认证一次以建立可注销的会话...");
                        PortalResult lres = client.Login(user, pwd, 20, Log);
                        string lmsg = !string.IsNullOrEmpty(lres.Message) ? lres.Message :
                            (lres.Title ?? "");
                        Log("自动认证返回: success=" + (lres.Success ? "True" : "False") +
                            " message=" + lmsg);
                        if (!lres.Success)
                        {
                            SetStatus("无法建立认证会话：" + (lmsg.Length > 0 ? lmsg : "认证失败"), "error");
                            Log("结果: 无法建立认证会话 - " + (lmsg.Length > 0 ? lmsg : "认证失败"));
                            return;
                        }
                        Log("已建立认证会话，继续提交注销请求...");
                    }
                    PortalResult res = client.Logout(user, 20, Log);
                    if (res.Success)
                    {
                        string msg = string.IsNullOrEmpty(res.Message) ? "注销成功" : res.Message;
                        SetStatus("已注销：" + msg, "success");
                        Log("结果: 注销成功 - " + msg);
                    }
                    else
                    {
                        string msg = string.IsNullOrEmpty(res.Message) ? "注销失败" : res.Message;
                        SetStatus("注销失败：" + msg, "error");
                        Log("结果: 注销失败 - " + msg);
                    }
                }
                catch (PortalException ex)
                {
                    SetStatus("请求失败，请查看日志", "error");
                    Log("错误: " + ex.Message);
                }
                catch (Exception ex)
                {
                    SetStatus("发生未知错误，请查看日志", "error");
                    Log("异常: " + ex.ToString());
                }
                finally
                {
                    Dispatcher.BeginInvoke(new Action(delegate { SetBusy(false); }));
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        // ------------------------------------------------------------------
        // 后台网络检测
        // ------------------------------------------------------------------
        private MonitorRuntime SnapshotRuntime()
        {
            lock (_runtimeLock)
            {
                MonitorRuntime s = new MonitorRuntime();
                s.Url = _runtime.Url;
                s.User = _runtime.User;
                s.Password = _runtime.Password;
                s.IntervalMinutes = _runtime.IntervalMinutes;
                s.Enabled = _runtime.Enabled;
                return s;
            }
        }

        private void SleepCancellable(int ms)
        {
            int waited = 0;
            while (waited < ms && !_cts.IsCancellationRequested)
            {
                int slice = Math.Min(100, ms - waited);
                Thread.Sleep(slice);
                waited += slice;
            }
        }

        private void MonitorLoop()
        {
            DateTime lastRun = DateTime.MinValue;
            bool first = true;
            while (!_cts.IsCancellationRequested)
            {
                MonitorRuntime rt = SnapshotRuntime();
                if (!rt.Enabled)
                {
                    SleepCancellable(500);
                    continue;
                }
                double intervalSec = Math.Max(0.1, rt.IntervalMinutes) * 60.0;
                if (first || (DateTime.UtcNow - lastRun).TotalSeconds >= intervalSec)
                {
                    first = false;
                    lastRun = DateTime.UtcNow;
                    if (_busy)
                    {
                        Log("[自动检测] 手动操作进行中，跳过本轮检测。");
                    }
                    else
                    {
                        try
                        {
                            RecoveryResult res = NetworkTools.AutoRecover(rt.Url, rt.User,
                                rt.Password, Log, NetworkTools.WifiConnectRetries, 1500);
                            HandleRecoveryResult(res);
                        }
                        catch (Exception ex)
                        {
                            Log("[自动检测] 本轮检测异常: " + ex.Message);
                        }
                    }
                }
                SleepCancellable(1000);
            }
        }

        private void HandleRecoveryResult(RecoveryResult res)
        {
            if (res == null) return;
            string action = res.Action ?? "";
            if (action == "online")
            {
                bool baidu = false;
                bool google = false;
                if (res.Ping != null)
                {
                    res.Ping.TryGetValue("百度", out baidu);
                    res.Ping.TryGetValue("谷歌", out google);
                }
                Log("[自动检测] 网络正常（百度：" + (baidu ? "通" : "不通") +
                    "，谷歌：" + (google ? "通" : "不通") + "）。");
                return;
            }
            if (action == "login")
            {
                string msg = res.Message ?? "";
                if (res.Success)
                {
                    SetStatus("断网后自动登录成功：" + (msg.Length > 0 ? msg : "认证成功"), "success");
                    Log("[自动检测] 自动登录成功 - " + (msg.Length > 0 ? msg : "认证成功"));
                }
                else
                {
                    SetStatus("断网后自动登录失败：" + (msg.Length > 0 ? msg : "认证失败"), "error");
                    Log("[自动检测] 自动登录失败 - " + (msg.Length > 0 ? msg : "认证失败"));
                }
            }
            else if (action == "connect_failed")
            {
                SetStatus("自动连接 " + NetworkTools.WifiSsid + " 失败（已重试 " +
                    NetworkTools.WifiConnectRetries + " 次）", "error");
            }
            else if (action == "other_network")
            {
                SetStatus("当前连接其他网络但无法上网，未自动切换", "warn");
            }
            else if (action == "no_credentials")
            {
                SetStatus("已连接 " + NetworkTools.WifiSsid + "，但缺少密码，无法自动登录", "warn");
            }
        }
    }
}
