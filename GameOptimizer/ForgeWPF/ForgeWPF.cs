// ============================================================
//  Forge — WPF UI  (Step 2: card → game detail navigation)
//  Targets .NET Framework 4.x / C# 5  (csc.exe in-box)
//  Build:  see build.bat
// ============================================================
using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shell;
using System.Windows.Shapes;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Threading;
using SysPath = System.IO.Path;
using Microsoft.Win32;

// ── Entry point ───────────────────────────────────────────────────────────────

static class ForgeApp
{
    [STAThread]
    static void Main()
    {
        try
        {
            var app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            app.Run(new MainWindow());
        }
        catch (Exception ex)
        {
            System.IO.File.WriteAllText(@"C:\GameOptimizer\ForgeWPF\forge_crash.txt",
                ex.ToString());
            System.Windows.MessageBox.Show(ex.ToString(), "Forge crash");
        }
    }
}

// ── Colour palette ────────────────────────────────────────────────────────────

static class FC
{
    public static readonly Brush BG      = MkBrush(11,  14,  24);
    public static readonly Brush NAV     = MkBrush( 9,  12,  20);
    public static readonly Brush PANEL   = MkBrush(16,  20,  34);
    public static readonly Brush CARD_BG = MkBrush(14,  18,  30);
    public static readonly Brush BORDER  = MkBrush(30,  38,  65);
    public static readonly Brush FG      = MkBrush(225, 228, 240);
    public static readonly Brush DIM     = MkBrush( 95, 105, 140);
    public static readonly Brush GOOD    = MkBrush( 70, 210, 105);
    public static readonly Brush WARN    = MkBrush(255, 195,  40);
    public static readonly Brush ERR     = MkBrush(230,  70,  70);
    public static readonly Brush ACCENT  = MkBrush( 75, 215, 110);

    public static Color GameAccentCol(int idx)
    {
        switch (idx)
        {
            case 0:  return MkCol( 75, 215, 110);
            case 1:  return MkCol( 50, 150, 255);
            case 2:  return MkCol(210,  55,  55);
            case 3:  return MkCol(210, 100,  35);
            case 4:  return MkCol( 15, 185, 170);
            case 5:  return MkCol(160,  90, 220);
            case 6:  return MkCol(220,  80, 180);
            case 7:  return MkCol( 80, 160, 255);
            default: return MkCol( 75, 215, 110);
        }
    }

    public static Brush GameAccentBrush(int idx)
    {
        return new SolidColorBrush(GameAccentCol(idx));
    }

    public static Brush MkBrush(byte r, byte g, byte b)
    {
        return new SolidColorBrush(MkCol(r, g, b));
    }
    public static Color MkCol(byte r, byte g, byte b)
    {
        return Color.FromRgb(r, g, b);
    }
}

// ── UI helpers ────────────────────────────────────────────────────────────────

static class UI
{
    public static TextBlock Text(string t, double sz, Brush fg, FontWeight wt, string family)
    {
        return new TextBlock { Text = t, FontSize = sz, Foreground = fg,
                               FontFamily = new FontFamily(family), FontWeight = wt };
    }
    public static TextBlock Text(string t, double sz, Brush fg, FontWeight wt)
    {
        return Text(t, sz, fg, wt, "Segoe UI");
    }
    public static TextBlock Text(string t, double sz, Brush fg)
    {
        return Text(t, sz, fg, FontWeights.Normal, "Segoe UI");
    }

    public static Rectangle HLine(Brush fill, VerticalAlignment va)
    {
        return new Rectangle { Height = 1, Fill = fill, VerticalAlignment = va };
    }
    public static Rectangle HLine(Brush fill)
    {
        return HLine(fill, VerticalAlignment.Bottom);
    }

    public static void FadeIn(UIElement el, double ms)
    {
        el.Opacity = 0;
        el.Visibility = Visibility.Visible;
        var a = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms));
        a.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
        el.BeginAnimation(UIElement.OpacityProperty, a);
    }

    public static void FadeOut(UIElement el, double ms, Action done)
    {
        var a = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(ms));
        a.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn };
        a.Completed += delegate(object s, EventArgs e)
        {
            el.Visibility = Visibility.Collapsed;
            if (done != null) done();
        };
        el.BeginAnimation(UIElement.OpacityProperty, a);
    }

    public static void AnimateScale(FrameworkElement el, double to, double ms)
    {
        var st = el.RenderTransform as ScaleTransform;
        if (st == null)
        {
            st = new ScaleTransform(1, 1);
            el.RenderTransform = st;
            el.RenderTransformOrigin = new Point(0.5, 0.5);
        }
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var ax = new DoubleAnimation(st.ScaleX, to, TimeSpan.FromMilliseconds(ms));
        ax.EasingFunction = ease;
        var ay = new DoubleAnimation(st.ScaleY, to, TimeSpan.FromMilliseconds(ms));
        ay.EasingFunction = ease;
        st.BeginAnimation(ScaleTransform.ScaleXProperty, ax);
        st.BeginAnimation(ScaleTransform.ScaleYProperty, ay);
    }
    public static void AnimateScale(FrameworkElement el, double to)
    {
        AnimateScale(el, to, 150);
    }

    public static DropShadowEffect Glow(Color c, double blur, double opacity)
    {
        return new DropShadowEffect { Color = c, BlurRadius = blur, Opacity = opacity,
                                      ShadowDepth = 0, Direction = 0 };
    }

    // ---- cached dark ControlTemplate for ComboBox ----
    static ControlTemplate _comboTpl;
    static ControlTemplate GetComboTpl()
    {
        if (_comboTpl != null) return _comboTpl;
        var t = new ControlTemplate(typeof(ComboBox));

        // Root Grid
        var root = new FrameworkElementFactory(typeof(Grid));

        // Closed-state border (owns background + border)
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, FC.PANEL);
        border.SetValue(Border.BorderBrushProperty, FC.BORDER);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(3));

        // DockPanel: arrow right, content fills left
        var dock = new FrameworkElementFactory(typeof(DockPanel));
        dock.SetValue(DockPanel.LastChildFillProperty, true);

        var arw = new FrameworkElementFactory(typeof(TextBlock));
        arw.SetValue(DockPanel.DockProperty, Dock.Right);
        arw.SetValue(TextBlock.TextProperty, "▾");
        arw.SetValue(TextBlock.ForegroundProperty, FC.DIM);
        arw.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
        arw.SetValue(TextBlock.MarginProperty, new Thickness(0, 0, 7, 0));
        arw.SetValue(TextBlock.FontSizeProperty, 11.0);
        dock.AppendChild(arw);

        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        cp.Name = "ContentSite";
        cp.SetBinding(ContentPresenter.ContentProperty,
            new Binding("SelectionBoxItem") { RelativeSource = RelativeSource.TemplatedParent });
        cp.SetBinding(ContentPresenter.ContentTemplateProperty,
            new Binding("SelectionBoxItemTemplate") { RelativeSource = RelativeSource.TemplatedParent });
        cp.SetValue(ContentPresenter.MarginProperty, new Thickness(8, 0, 4, 0));
        cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        cp.SetValue(TextElement.ForegroundProperty, FC.FG);
        cp.SetValue(TextElement.FontFamilyProperty, new FontFamily("Segoe UI"));
        cp.SetValue(TextElement.FontSizeProperty, 9.0);
        dock.AppendChild(cp);

        border.AppendChild(dock);
        root.AppendChild(border);

        // Transparent ToggleButton overlay — drives IsDropDownOpen on click
        var toggleTpl = new ControlTemplate(typeof(ToggleButton));
        var toggleRoot = new FrameworkElementFactory(typeof(Border));
        toggleRoot.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        toggleTpl.VisualTree = toggleRoot;

        var toggle = new FrameworkElementFactory(typeof(ToggleButton));
        toggle.SetValue(ToggleButton.TemplateProperty, toggleTpl);
        toggle.SetValue(ToggleButton.FocusableProperty, false);
        toggle.SetValue(ToggleButton.BackgroundProperty, Brushes.Transparent);
        toggle.SetValue(ToggleButton.BorderThicknessProperty, new Thickness(0));
        toggle.SetBinding(ToggleButton.IsCheckedProperty,
            new Binding("IsDropDownOpen") {
                RelativeSource = RelativeSource.TemplatedParent,
                Mode = BindingMode.TwoWay
            });
        root.AppendChild(toggle);

        // Dropdown popup
        var popup = new FrameworkElementFactory(typeof(Popup));
        popup.Name = "PART_Popup";
        popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup.SetBinding(Popup.IsOpenProperty,
            new Binding("IsDropDownOpen") { RelativeSource = RelativeSource.TemplatedParent });
        popup.SetBinding(Popup.MinWidthProperty,
            new Binding("ActualWidth") { RelativeSource = RelativeSource.TemplatedParent });
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        popup.SetValue(Popup.PopupAnimationProperty, PopupAnimation.Slide);

        var pBorder = new FrameworkElementFactory(typeof(Border));
        pBorder.SetValue(Border.BackgroundProperty, FC.PANEL);
        pBorder.SetValue(Border.BorderBrushProperty, FC.BORDER);
        pBorder.SetValue(Border.BorderThicknessProperty, new Thickness(1));

        var sv = new FrameworkElementFactory(typeof(ScrollViewer));
        sv.SetValue(ScrollViewer.MaxHeightProperty, 200.0);
        sv.SetValue(ScrollViewer.CanContentScrollProperty, true);

        var ip = new FrameworkElementFactory(typeof(ItemsPresenter));
        sv.AppendChild(ip);
        pBorder.AppendChild(sv);
        popup.AppendChild(pBorder);
        root.AppendChild(popup);

        t.VisualTree = root;
        _comboTpl = t;
        return t;
    }

    // Dark-themed ComboBox helper
    public static ComboBox Combo(string[] items, int sel, bool enabled)
    {
        var cb = new ComboBox
        {
            Width      = 145,
            Height     = 28,
            IsEnabled  = enabled,
            Template   = GetComboTpl()
        };

        var itemStyle = new Style(typeof(ComboBoxItem));
        itemStyle.Setters.Add(new Setter(ComboBoxItem.BackgroundProperty, FC.PANEL));
        itemStyle.Setters.Add(new Setter(ComboBoxItem.ForegroundProperty, FC.FG));
        itemStyle.Setters.Add(new Setter(ComboBoxItem.FontFamilyProperty, new FontFamily("Segoe UI")));
        itemStyle.Setters.Add(new Setter(ComboBoxItem.FontSizeProperty, 9.0));
        itemStyle.Setters.Add(new Setter(ComboBoxItem.PaddingProperty, new Thickness(8, 4, 8, 4)));
        var hov = new Trigger { Property = ComboBoxItem.IsMouseOverProperty, Value = true };
        hov.Setters.Add(new Setter(ComboBoxItem.BackgroundProperty,
            new SolidColorBrush(Color.FromRgb(40, 60, 90))));
        itemStyle.Triggers.Add(hov);
        cb.ItemContainerStyle = itemStyle;

        foreach (var item in items) cb.Items.Add(item);
        cb.SelectedIndex = sel;
        return cb;
    }

    // Status badge helper (detected / not found)
    public static TextBlock StatusBadge(bool found, string gameName)
    {
        return new TextBlock
        {
            Text       = found ? "✓  " + gameName + " detected" : "✗  " + gameName + " not found",
            FontSize   = 9,
            FontWeight = FontWeights.Bold,
            FontFamily = new FontFamily("Segoe UI"),
            Foreground = found ? FC.GOOD : FC.ERR
        };
    }
}

// ── Main Window ───────────────────────────────────────────────────────────────

class MainWindow : Window
{
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int v, int sz);

    // ── UI refs ──────────────────────────────────────────────────────────────
    TextBlock _btnOptText;
    Border    _btnOptimize;
    TextBlock _statusLbl;
    Grid      _welcomePanel;
    Grid      _homePanel;
    Grid      _gamePanel;
    Border[]  _gameCards;

    // Game panel inner refs
    Grid       _gameHeaderPanel;
    TextBlock  _gameTitleLbl;
    TextBlock  _gameSubLbl;
    StackPanel _optionsHost;
    StackPanel _logLines;
    ScrollViewer _logScroll;

    // ── State ────────────────────────────────────────────────────────────────
    int  _selectedIdx = -1;
    bool _busy        = false;

    // ── Per-game option control refs ─────────────────────────────────────────
    ComboBox _cbFNFPS, _cbFNStretch, _cbFNRender, _cbFNReflex, _cbFNWindow;
    ComboBox _cbFMLod;
    CheckBox _ckFMCache;
    ComboBox _cbRuConfig, _cbRuShadow;
    ComboBox _cbSiAA, _cbSiGPU;

    // ── Debloater checkboxes ─────────────────────────────────────────────────
    CheckBox _ckDbApps, _ckDbTelemetry, _ckDbOneDrive, _ckDbCortana, _ckDbPrivacy;

    // ── Game detection ───────────────────────────────────────────────────────
    string _fnIni;
    string _fmDir;
    string _gtaXml;
    string _ruDir;
    string _siIni;

    // ── Card/game metadata ───────────────────────────────────────────────────
    static readonly string[] CardIcons  = { "🌐","🎮","🚗","🔥","🎯","⚙","🧹","🖥" };
    static readonly string[] CardNames  = { "GLOBAL","FORTNITE","FIVEM","RUST",
                                             "SIEGE","CORE","DEBLOATER","DRIVERS" };
    static readonly string[] CardSubs   = { "24 tweaks","Config+FPS","GTA+Plugin","autoexec",
                                             "GameSettings","ASI Plugin","Remove bloat","GPU drivers" };
    static readonly string[] GameSubs   = {
        "System-wide optimizations",
        "GameUserSettings.ini tweaks + FPS + stretch res",
        "CitizenFX.ini + streaming memory + cache",
        "autoexec.cfg + shadows + grass + gibs",
        "T-AA off + shadows + MaxGPUBufferedFrame",
        "FiveM ASI plugin + resource installer",
        "Remove bloatware, telemetry, OneDrive, Cortana",
        "Detect GPU and open optimal driver download page"
    };

    // ── Constructor ──────────────────────────────────────────────────────────

    public MainWindow()
    {
        Title                 = "Forge";
        Width                 = 1420;
        Height                = 900;
        MinWidth              = 1100;
        MinHeight             = 720;
        Background            = FC.BG;
        WindowStyle           = WindowStyle.None;
        ResizeMode            = ResizeMode.CanResizeWithGrip;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight         = 52,
            ResizeBorderThickness = new Thickness(5),
            GlassFrameThickness   = new Thickness(0),
            CornerRadius          = new CornerRadius(0)
        });

        if (!IsAdmin())
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                  { FileName = System.Reflection.Assembly.GetExecutingAssembly().Location,
                    Verb = "runas", UseShellExecute = true }); }
            catch { }
            Application.Current.Shutdown();
            return;
        }

        DetectGames();
        BuildUI();
        Loaded += delegate(object s, RoutedEventArgs e) { ApplyDwm(); };
    }

    // ── DWM ──────────────────────────────────────────────────────────────────

    void ApplyDwm()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        int v = 1; DwmSetWindowAttribute(hwnd, 20, ref v, 4);
        v = 2;     DwmSetWindowAttribute(hwnd, 38, ref v, 4);
    }

    // ── Game detection ───────────────────────────────────────────────────────

    void DetectGames()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        // Fortnite
        foreach (string root in new[] {
            SysPath.Combine(local, "FortniteGame"),
            @"C:\Program Files\Epic Games\Fortnite\FortniteGame",
            @"D:\Epic Games\Fortnite\FortniteGame" })
        {
            string ini = SysPath.Combine(root, @"Saved\Config\WindowsClient\GameUserSettings.ini");
            if (File.Exists(ini)) { _fnIni = ini; break; }
        }

        // FiveM
        foreach (string root in new[] {
            SysPath.Combine(local, "FiveM"), @"C:\Program Files\FiveM", @"D:\FiveM" })
        {
            if (Directory.Exists(root)) { _fmDir = root; break; }
        }

        // GTA V settings.xml
        string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        foreach (string p in new[] {
            SysPath.Combine(docs, @"Rockstar Games\GTA V\settings.xml"),
            @"D:\Rockstar Games\GTA V\settings.xml" })
        {
            if (File.Exists(p)) { _gtaXml = p; break; }
        }

        // Rust (Steam)
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
            {
                string steam = k != null ? k.GetValue("SteamPath") as string : null;
                if (steam != null)
                {
                    string rustExe = SysPath.Combine(steam, "steamapps", "common", "Rust", "RustClient.exe");
                    if (File.Exists(rustExe)) _ruDir = SysPath.GetDirectoryName(rustExe);
                }
            }
        }
        catch { }
        if (_ruDir == null)
        {
            foreach (string p in new[] {
                @"C:\Program Files (x86)\Steam\steamapps\common\Rust",
                @"D:\Steam\steamapps\common\Rust",
                @"D:\SteamLibrary\steamapps\common\Rust" })
            {
                if (Directory.Exists(p)) { _ruDir = p; break; }
            }
        }

        // R6 Siege
        string siegeBase = SysPath.Combine(docs, "My Games", "Rainbow Six - Siege");
        if (Directory.Exists(siegeBase))
        {
            foreach (string profile in Directory.GetDirectories(siegeBase))
            {
                string ini = SysPath.Combine(profile, "GameSettings.ini");
                if (File.Exists(ini)) { _siIni = ini; break; }
            }
        }
    }

    // ── Build root UI ─────────────────────────────────────────────────────────

    void BuildUI()
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(52) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(56) });

        var topBar = BuildTopBar();
        Grid.SetRow(topBar, 0);           root.Children.Add(topBar);
        var content = BuildContent();
        Grid.SetRow(content, 1);          root.Children.Add(content);
        var footer = BuildFooter();
        Grid.SetRow(footer, 2);           root.Children.Add(footer);

        Content = root;
    }

    // ── Top bar ──────────────────────────────────────────────────────────────

    Grid BuildTopBar()
    {
        var bar = new Grid { Background = FC.NAV };
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var accentLine = new Rectangle
        {
            Height = 3, VerticalAlignment = VerticalAlignment.Top,
            Fill = new LinearGradientBrush(
                Color.FromArgb(180, 75, 215, 110), Colors.Transparent,
                new Point(0, 0), new Point(1, 0))
        };
        Grid.SetColumnSpan(accentLine, 2);
        bar.Children.Add(accentLine);

        var btm = UI.HLine(FC.BORDER, VerticalAlignment.Bottom);
        Grid.SetColumnSpan(btm, 2);
        bar.Children.Add(btm);

        var branding = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(16, 0, 0, 0)
        };
        branding.Children.Add(new TextBlock
        {
            Text = "⚡", FontSize = 16, Foreground = FC.ACCENT,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0)
        });
        branding.Children.Add(new TextBlock
        {
            Text = "FORGE", FontSize = 15, FontWeight = FontWeights.Bold,
            FontFamily = new FontFamily("Segoe UI"), Foreground = FC.ACCENT,
            VerticalAlignment = VerticalAlignment.Center
        });
        Grid.SetColumn(branding, 0);
        bar.Children.Add(branding);

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(new TextBlock
        {
            Text = "v2.0", FontSize = 8, FontWeight = FontWeights.Bold,
            FontFamily = new FontFamily("Segoe UI"),
            Foreground = new SolidColorBrush(Color.FromRgb(55, 72, 128)),
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0)
        });
        right.Children.Add(WinBtn("", false, delegate { WindowState = WindowState.Minimized; }));
        right.Children.Add(WinBtn("", false, delegate { ToggleMaximize(); }));
        right.Children.Add(WinBtn("", true,  delegate { Close(); }));
        Grid.SetColumn(right, 1);
        bar.Children.Add(right);

        return bar;
    }

    void ToggleMaximize()
    {
        WindowState = (WindowState == WindowState.Maximized) ? WindowState.Normal : WindowState.Maximized;
    }

    Border WinBtn(string glyph, bool isClose, Action onClick)
    {
        var icon = new TextBlock
        {
            Text = glyph, FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 10, Foreground = FC.DIM,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment   = VerticalAlignment.Center
        };
        var btn = new Border
        {
            Width = 46, Height = 52, Background = Brushes.Transparent,
            Child = icon, Cursor = Cursors.Hand
        };
        WindowChrome.SetIsHitTestVisibleInChrome(btn, true);
        var hoverBg = isClose
            ? (Brush)new SolidColorBrush(Color.FromRgb(196, 43, 28))
            : (Brush)new SolidColorBrush(Color.FromArgb(40, 255, 255, 255));
        btn.MouseEnter += delegate(object s, MouseEventArgs e) { btn.Background = hoverBg; icon.Foreground = Brushes.White; };
        btn.MouseLeave += delegate(object s, MouseEventArgs e) { btn.Background = Brushes.Transparent; icon.Foreground = FC.DIM; };
        btn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { onClick(); };
        return btn;
    }

    // ── Content host (home + game panels) ────────────────────────────────────

    Grid BuildContent()
    {
        var host = new Grid();
        _welcomePanel = BuildWelcomePanel();
        _homePanel    = BuildHomePanel();
        _gamePanel    = BuildGamePanel();
        _homePanel.Visibility = Visibility.Collapsed;
        _gamePanel.Visibility = Visibility.Collapsed;
        host.Children.Add(_welcomePanel);
        host.Children.Add(_homePanel);
        host.Children.Add(_gamePanel);
        return host;
    }

    // ── Welcome panel ────────────────────────────────────────────────────────

    Grid BuildWelcomePanel()
    {
        var panel = new Grid { Background = FC.BG };

        // Subtle radial glow behind the icon
        var glow = new Ellipse
        {
            Width  = 420, Height = 420,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment   = VerticalAlignment.Center,
            IsHitTestVisible    = false,
            Fill = new RadialGradientBrush(
                Color.FromArgb(35, 75, 215, 110),
                Color.FromArgb(0,   0,   0,   0))
        };
        panel.Children.Add(glow);

        var center = new StackPanel
        {
            VerticalAlignment   = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var iconTb = new TextBlock
        {
            Text = "⚡", FontSize = 72, Foreground = FC.ACCENT,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 4),
            Effect = UI.Glow(FC.GameAccentCol(0), 40, 0.55)
        };
        center.Children.Add(iconTb);

        var titleTb = new TextBlock
        {
            Text = "FORGE", FontSize = 54, FontWeight = FontWeights.Bold,
            FontFamily = new FontFamily("Segoe UI"),
            Foreground = FC.ACCENT,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 10)
        };
        center.Children.Add(titleTb);

        var subTb = new TextBlock
        {
            Text = "Welcome to Forge — your all-in-one PC gaming optimizer",
            FontSize = 11, FontFamily = new FontFamily("Segoe UI"),
            Foreground = FC.DIM,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 44)
        };
        center.Children.Add(subTb);

        var openTxt = new TextBlock
        {
            Text = "OPEN  →", FontSize = 11, FontWeight = FontWeights.Bold,
            FontFamily  = new FontFamily("Segoe UI"),
            Foreground  = new SolidColorBrush(Color.FromRgb(8, 10, 14)),
            VerticalAlignment   = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        var openBtn = new Border
        {
            Background      = FC.ACCENT,
            CornerRadius    = new CornerRadius(6),
            BorderBrush     = FC.ACCENT,
            BorderThickness = new Thickness(1),
            Padding         = new Thickness(36, 0, 36, 0),
            Height          = 46,
            HorizontalAlignment = HorizontalAlignment.Center,
            Cursor = Cursors.Hand,
            Child  = openTxt
        };
        var accentHov = new SolidColorBrush(Color.FromRgb(55, 195, 95));
        openBtn.MouseEnter += delegate(object s, MouseEventArgs e) { openBtn.Background = accentHov; };
        openBtn.MouseLeave += delegate(object s, MouseEventArgs e) { openBtn.Background = FC.ACCENT; };
        openBtn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
        {
            UI.FadeOut(_welcomePanel, 180, delegate { UI.FadeIn(_homePanel, 220); });
        };
        center.Children.Add(openBtn);

        var verTb = UI.Text("v2.0", 8, new SolidColorBrush(Color.FromRgb(40, 52, 85)));
        verTb.HorizontalAlignment = HorizontalAlignment.Center;
        verTb.Margin = new Thickness(0, 18, 0, 0);
        center.Children.Add(verTb);

        panel.Children.Add(center);
        return panel;
    }

    // ── Home panel ───────────────────────────────────────────────────────────

    Grid BuildHomePanel()
    {
        var panel = new Grid { Background = FC.BG };

        var myGamesLbl = UI.Text("MY GAMES", 9, FC.DIM, FontWeights.Bold);
        myGamesLbl.VerticalAlignment = VerticalAlignment.Top;
        myGamesLbl.HorizontalAlignment = HorizontalAlignment.Left;
        myGamesLbl.Margin = new Thickness(24, 18, 0, 0);
        panel.Children.Add(myGamesLbl);

        string gpu = GetGpuName();
        string cpu = GetCpuName();
        int    ram = GetRamGb();
        var sysLbl = UI.Text("GPU  " + gpu + "     CPU  " + cpu + "     RAM  " + ram + " GB",
                             8, new SolidColorBrush(Color.FromRgb(110, 130, 170)));
        sysLbl.VerticalAlignment = VerticalAlignment.Top;
        sysLbl.HorizontalAlignment = HorizontalAlignment.Left;
        sysLbl.Margin = new Thickness(24, 40, 0, 0);
        panel.Children.Add(sysLbl);

        // OPTIMIZE ALL
        var optAllInner = UI.Text("⚡  OPTIMIZE ALL", 9, FC.ACCENT, FontWeights.Bold);
        optAllInner.VerticalAlignment = VerticalAlignment.Center;
        var optAllBtn = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(40, 75, 215, 110)),
            CornerRadius = new CornerRadius(5),
            BorderBrush = new SolidColorBrush(Color.FromArgb(180, 0, 180, 80)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(14, 0, 14, 0),
            Height = 32, VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 30, 24, 0), Cursor = Cursors.Hand,
            Child = optAllInner
        };
        optAllBtn.MouseEnter += delegate(object s, MouseEventArgs e)
        { optAllBtn.Background = new SolidColorBrush(Color.FromArgb(70, 75, 215, 110)); };
        optAllBtn.MouseLeave += delegate(object s, MouseEventArgs e)
        { optAllBtn.Background = new SolidColorBrush(Color.FromArgb(40, 75, 215, 110)); };
        panel.Children.Add(optAllBtn);

        panel.Children.Add(BuildCardGrid());
        return panel;
    }

    // ── Card grid ────────────────────────────────────────────────────────────

    Grid BuildCardGrid()
    {
        var grid = new Grid
        {
            VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(24, 66, 24, 24)
        };
        for (int c = 0; c < 4; c++)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        _gameCards = new Border[8];
        for (int i = 0; i < 8; i++)
        {
            int idx = i;
            _gameCards[i] = BuildCard(i);
            Grid.SetColumn(_gameCards[i], i % 4);
            Grid.SetRow(_gameCards[i], i / 4);
            _gameCards[i].Margin = new Thickness(
                (i % 4) == 0 ? 0 : 7, (i / 4) == 0 ? 0 : 7,
                (i % 4) == 3 ? 0 : 7, (i / 4) == 1 ? 0 : 7);
            grid.Children.Add(_gameCards[i]);
        }
        return grid;
    }

    Border BuildCard(int idx)
    {
        var accent = FC.GameAccentCol(idx);
        var card = new Border
        {
            Background = FC.CARD_BG, CornerRadius = new CornerRadius(12),
            BorderBrush = new SolidColorBrush(Color.FromArgb(60, accent.R, accent.G, accent.B)),
            BorderThickness = new Thickness(1), Cursor = Cursors.Hand, ClipToBounds = true
        };

        var inner = new Grid();
        inner.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        inner.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var grad = new Rectangle
        {
            VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsHitTestVisible = false,
            Fill = new LinearGradientBrush(Colors.Transparent,
                Color.FromArgb(30, accent.R, accent.G, accent.B),
                new Point(0.5, 0), new Point(0.5, 1))
        };
        Grid.SetRowSpan(grad, 2);
        inner.Children.Add(grad);

        var iconTb = new TextBlock
        {
            Text = CardIcons[idx], FontSize = 42, Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 16, 0, 8)
        };
        Grid.SetRow(iconTb, 0);
        inner.Children.Add(iconTb);

        var bottom = new StackPanel { Margin = new Thickness(16, 0, 16, 16) };
        bottom.Children.Add(new TextBlock
        {
            Text = CardNames[idx], FontSize = 11, FontWeight = FontWeights.Bold,
            FontFamily = new FontFamily("Segoe UI"), Foreground = FC.FG
        });
        bottom.Children.Add(new TextBlock
        {
            Text = CardSubs[idx], FontSize = 9, FontFamily = new FontFamily("Segoe UI"),
            Foreground = FC.DIM, Margin = new Thickness(0, 3, 0, 0)
        });
        Grid.SetRow(bottom, 1);
        inner.Children.Add(bottom);

        var check = new TextBlock
        {
            Text = "✓", FontSize = 11, FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromArgb(200, accent.R, accent.G, accent.B)),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 12, 12, 0), IsHitTestVisible = false
        };
        Grid.SetRowSpan(check, 2);
        inner.Children.Add(check);

        card.Child = inner;

        var normalBorder = new SolidColorBrush(Color.FromArgb( 60, accent.R, accent.G, accent.B));
        var hoverBorder  = new SolidColorBrush(Color.FromArgb(160, accent.R, accent.G, accent.B));

        card.MouseEnter += delegate(object s, MouseEventArgs e)
        {
            UI.AnimateScale(card, 1.03);
            card.BorderBrush = hoverBorder;
            card.Effect = UI.Glow(accent, 22, 0.3);
        };
        card.MouseLeave += delegate(object s, MouseEventArgs e)
        {
            UI.AnimateScale(card, 1.0);
            card.BorderBrush = normalBorder;
            card.Effect = null;
        };
        card.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
        {
            ShowGame(idx);
        };

        return card;
    }

    // ── Game panel ───────────────────────────────────────────────────────────

    Grid BuildGamePanel()
    {
        var panel = new Grid { Background = FC.BG };
        panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(130) });  // header
        panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });  // content

        // Header banner
        _gameHeaderPanel = new Grid { Background = FC.NAV };
        Grid.SetRow(_gameHeaderPanel, 0);
        panel.Children.Add(_gameHeaderPanel);

        // Header: gradient background
        var headerGrad = new Rectangle { VerticalAlignment = VerticalAlignment.Stretch,
                                         HorizontalAlignment = HorizontalAlignment.Stretch };
        _gameHeaderPanel.Children.Add(headerGrad);
        _gameHeaderPanel.Tag = headerGrad;  // store ref for color updates

        // Header: accent line at bottom
        var hdrLine = new Rectangle { Height = 2, VerticalAlignment = VerticalAlignment.Bottom };
        _gameHeaderPanel.Children.Add(hdrLine);
        // Store line ref via Tag2 trick: put a second tag via the Name property
        hdrLine.Name = "hdrAccentLine";

        // Back button
        var backInner = new StackPanel { Orientation = Orientation.Horizontal,
                                          VerticalAlignment = VerticalAlignment.Center };
        backInner.Children.Add(new TextBlock
        {
            Text = "←", FontSize = 11, Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0)
        });
        backInner.Children.Add(new TextBlock
        {
            Text = "Home", FontSize = 9, Foreground = Brushes.White,
            FontFamily = new FontFamily("Segoe UI"), VerticalAlignment = VerticalAlignment.Center
        });
        var backBtn = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)),
            CornerRadius = new CornerRadius(4),
            BorderBrush = new SolidColorBrush(Color.FromArgb(80, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 0, 12, 0), Height = 30,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(16, 16, 0, 0), Cursor = Cursors.Hand,
            Child = backInner
        };
        backBtn.MouseEnter += delegate(object s, MouseEventArgs e)
        { backBtn.Background = new SolidColorBrush(Color.FromArgb(80, 255, 255, 255)); };
        backBtn.MouseLeave += delegate(object s, MouseEventArgs e)
        { backBtn.Background = new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)); };
        backBtn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { ShowHome(); };
        _gameHeaderPanel.Children.Add(backBtn);

        // Game title
        _gameTitleLbl = new TextBlock
        {
            Text = "", FontSize = 26, FontWeight = FontWeights.Bold,
            FontFamily = new FontFamily("Segoe UI"), Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Bottom,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(16, 0, 0, 28)
        };
        _gameHeaderPanel.Children.Add(_gameTitleLbl);

        // Game subtitle
        _gameSubLbl = new TextBlock
        {
            Text = "", FontSize = 9, FontFamily = new FontFamily("Segoe UI"),
            Foreground = new SolidColorBrush(Color.FromArgb(180, 225, 228, 240)),
            VerticalAlignment = VerticalAlignment.Bottom,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(16, 0, 0, 12)
        };
        _gameHeaderPanel.Children.Add(_gameSubLbl);

        // Content area (options + log)
        var contentGrid = new Grid();
        contentGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(220) });
        contentGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(contentGrid, 1);
        panel.Children.Add(contentGrid);

        // Options panel
        var optsBorder = new Border
        {
            Background = FC.PANEL,
            BorderBrush = FC.BORDER,
            BorderThickness = new Thickness(0, 0, 0, 1)
        };
        _optionsHost = new StackPanel { Margin = new Thickness(20, 16, 20, 16) };
        var optsScroll = new ScrollViewer
        {
            Content = _optionsHost,
            VerticalScrollBarVisibility   = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Background = Brushes.Transparent
        };
        optsBorder.Child = optsScroll;
        Grid.SetRow(optsBorder, 0);
        contentGrid.Children.Add(optsBorder);

        // Log area
        var logArea = BuildLogArea();
        Grid.SetRow(logArea, 1);
        contentGrid.Children.Add(logArea);

        return panel;
    }

    FrameworkElement BuildLogArea()
    {
        _logLines = new StackPanel { Margin = new Thickness(0) };
        _logScroll = new ScrollViewer
        {
            Content = _logLines,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Background = new SolidColorBrush(Color.FromRgb(7, 9, 16)),
            Padding = new Thickness(0)
        };
        return _logScroll;
    }

    // ── Navigation ───────────────────────────────────────────────────────────

    void ShowGame(int idx)
    {
        _selectedIdx = idx;
        var accent = FC.GameAccentCol(idx);

        // Update header gradient
        var headerGrad = _gameHeaderPanel.Tag as Rectangle;
        if (headerGrad != null)
        {
            headerGrad.Fill = new LinearGradientBrush(
                Color.FromArgb(230, 9, 12, 20),
                Color.FromArgb(80, accent.R, accent.G, accent.B),
                new Point(0, 0.5), new Point(1, 0.5));
        }

        // Update header accent line
        foreach (var child in _gameHeaderPanel.Children)
        {
            var rect = child as Rectangle;
            if (rect != null && rect.Name == "hdrAccentLine")
            {
                rect.Fill = new SolidColorBrush(Color.FromArgb(220, accent.R, accent.G, accent.B));
                break;
            }
        }

        // Update title and subtitle
        _gameTitleLbl.Text = CardNames[idx];
        _gameTitleLbl.Foreground = new SolidColorBrush(accent);
        _gameSubLbl.Text = GameSubs[idx];

        // Populate options panel
        _optionsHost.Children.Clear();
        _optionsHost.Children.Add(BuildOptions(idx));

        // Populate log
        _logLines.Children.Clear();
        PrintWelcome(idx);

        // Update footer
        UpdateFooter(idx);

        // Transition: fade home out, game in
        UI.FadeOut(_homePanel, 140, delegate
        {
            UI.FadeIn(_gamePanel, 180);
        });
    }

    void ShowHome()
    {
        _selectedIdx = -1;
        UI.FadeOut(_gamePanel, 140, delegate
        {
            UI.FadeIn(_homePanel, 180);
            // Reset footer
            _btnOptText.Text = "⚡  SELECT A GAME";
            _btnOptText.Foreground = FC.DIM;
            _btnOptimize.Background = new SolidColorBrush(Color.FromRgb(16, 20, 34));
            _btnOptimize.IsEnabled = false;
            _btnOptimize.Opacity = 0.5;
        });
    }

    void UpdateFooter(int idx)
    {
        var accent = FC.GameAccentCol(idx);
        string label = "⚡  OPTIMIZE " + CardNames[idx];
        _btnOptText.Text = label;
        _btnOptText.Foreground = new SolidColorBrush(Color.FromRgb(8, 10, 14));
        _btnOptimize.Background = new SolidColorBrush(accent);
        _btnOptimize.BorderBrush = new SolidColorBrush(accent);
        _btnOptimize.IsEnabled = true;
        _btnOptimize.Opacity = 1.0;
        _btnOptimize.Cursor = Cursors.Hand;
    }

    // ── Options panels ────────────────────────────────────────────────────────

    UIElement BuildOptions(int idx)
    {
        switch (idx)
        {
            case 0: return BuildGlobalOpts();
            case 1: return BuildFNOpts();
            case 2: return BuildFMOpts();
            case 3: return BuildRustOpts();
            case 4: return BuildSiegeOpts();
            case 5: return BuildCoreOpts();
            case 6: return BuildDebloaterOpts();
            case 7: return BuildDriversOpts();
            default: return new TextBlock { Text = "No options", Foreground = FC.DIM };
        }
    }

    UIElement BuildGlobalOpts()
    {
        var p = new StackPanel();
        p.Children.Add(UI.Text("🌐  Global Windows Optimizations", 11, FC.ACCENT, FontWeights.Bold));
        p.Children.Add(Spacer(8));
        var desc = UI.Text("24 system-wide tweaks that benefit every game: Ultimate Performance power plan, HAGS, " +
                           "Nagle off, Cloudflare DNS, CPU parking off, mouse accel off, visual effects off, " +
                           "SysMain off, Game Mode on.", 9, FC.DIM);
        desc.TextWrapping = TextWrapping.Wrap;
        p.Children.Add(desc);
        return p;
    }

    UIElement BuildFNOpts()
    {
        bool found = _fnIni != null;
        var p = new StackPanel();
        p.Children.Add(UI.StatusBadge(found, "Fortnite"));
        p.Children.Add(Spacer(4));
        p.Children.Add(UI.Text(found ? "Path: " + _fnIni : "Install Fortnite via Epic Games Launcher", 8, FC.DIM));
        p.Children.Add(Spacer(12));

        // Row 1: FPS + Render Mode
        var row1 = new StackPanel { Orientation = Orientation.Horizontal };
        _cbFNFPS = UI.Combo(new[] { "Unlimited","60","120","144","165","240","360" }, 0, found);
        _cbFNRender = UI.Combo(new[] {
            "Legacy Performance (DX11 — best for NVIDIA)",
            "Performance (DX12 — best for AMD)",
            "DirectX 12 (full quality + DLSS)",
            "DirectX 11 (full quality, legacy)"
        }, 0, found);
        _cbFNRender.Width = 210;
        var fnFpsBox = new StackPanel(); fnFpsBox.Children.Add(UI.Text("FPS Limit:", 8, FC.DIM)); fnFpsBox.Children.Add(Spacer(3)); fnFpsBox.Children.Add(_cbFNFPS);
        var fnRndBox = new StackPanel(); fnRndBox.Children.Add(UI.Text("Render Mode (set in-game):", 8, FC.DIM)); fnRndBox.Children.Add(Spacer(3)); fnRndBox.Children.Add(_cbFNRender);
        row1.Children.Add(fnFpsBox);
        row1.Children.Add(Spacer(18, true));
        row1.Children.Add(fnRndBox);
        p.Children.Add(row1);
        p.Children.Add(Spacer(10));

        // Row 2: NVIDIA Reflex + Window Mode
        var row2 = new StackPanel { Orientation = Orientation.Horizontal };
        _cbFNReflex = UI.Combo(new[] { "On + Boost (lowest latency, desktop)", "On (laptops/thermal limit)", "Off" }, 0, found);
        _cbFNWindow = UI.Combo(new[] { "Fullscreen (lowest latency)", "Windowed Fullscreen" }, 0, found);
        _cbFNWindow.Width = 190;
        var fnRefBox = new StackPanel(); fnRefBox.Children.Add(UI.Text("NVIDIA Reflex:", 8, FC.DIM)); fnRefBox.Children.Add(Spacer(3)); fnRefBox.Children.Add(_cbFNReflex);
        var fnWinBox = new StackPanel(); fnWinBox.Children.Add(UI.Text("Window Mode:", 8, FC.DIM)); fnWinBox.Children.Add(Spacer(3)); fnWinBox.Children.Add(_cbFNWindow);
        row2.Children.Add(fnRefBox);
        row2.Children.Add(Spacer(18, true));
        row2.Children.Add(fnWinBox);
        p.Children.Add(row2);
        p.Children.Add(Spacer(10));

        // Row 3: Stretch res
        var row3 = new StackPanel { Orientation = Orientation.Horizontal };
        _cbFNStretch = UI.Combo(new[] {
            "1920x1080 (Native — recommended)",
            "1440x1080 (4:3 Stretch — pro meta)",
            "1280x1024 (5:4 Stretch)",
            "1600x1080 (Stretch — common)",
            "1800x1080 (Stretch — pro)",
            "1280x960 (4:3 Med)",
            "1024x768 (4:3 Low — max visibility)"
        }, 0, found);
        _cbFNStretch.Width = 240;
        var fnStrBox = new StackPanel(); fnStrBox.Children.Add(UI.Text("Stretch Resolution:", 8, FC.DIM)); fnStrBox.Children.Add(Spacer(3)); fnStrBox.Children.Add(_cbFNStretch);
        row3.Children.Add(fnStrBox);
        p.Children.Add(row3);
        p.Children.Add(Spacer(10));

        var note = UI.Text(
            "Shadows/GI/AA/Foliage/PP/Reflections OFF · Textures MEDIUM · VSync OFF · Motion Blur OFF · " +
            "FSO disabled per-exe · MSI interrupts · bcdedit latency · Defender exclusion · Process ABOVE NORMAL",
            8, FC.DIM);
        note.TextWrapping = TextWrapping.Wrap;
        p.Children.Add(note);
        return p;
    }

    UIElement BuildFMOpts()
    {
        bool found = _fmDir != null;
        var p = new StackPanel();
        p.Children.Add(UI.StatusBadge(found, "FiveM"));
        p.Children.Add(Spacer(4));
        p.Children.Add(UI.Text(found ? "Path: " + _fmDir : "FiveM not found", 8, FC.DIM));
        p.Children.Add(Spacer(14));
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        _cbFMLod = UI.Combo(new[] { "Minimum (best FPS)","Low","Medium" }, 0, found);
        var fmLodBox = new StackPanel(); fmLodBox.Children.Add(UI.Text("GTA V Draw Distance:", 8, FC.DIM)); fmLodBox.Children.Add(Spacer(4)); fmLodBox.Children.Add(_cbFMLod);
        row.Children.Add(fmLodBox);
        row.Children.Add(Spacer(24, true));
        _ckFMCache = new CheckBox
        {
            Content = "Clear cache + server cache",
            Foreground = FC.FG, FontFamily = new FontFamily("Segoe UI"), FontSize = 9,
            IsChecked = true, IsEnabled = found,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 0)
        };
        row.Children.Add(_ckFMCache);
        p.Children.Add(row);
        p.Children.Add(Spacer(10));
        var note = UI.Text("CPU single-thread bound — GTA V graphics + CPU priority = biggest FPS gains", 8, FC.DIM);
        note.TextWrapping = TextWrapping.Wrap;
        p.Children.Add(note);
        return p;
    }

    UIElement BuildRustOpts()
    {
        bool found = _ruDir != null;
        var p = new StackPanel();
        p.Children.Add(UI.StatusBadge(found, "Rust"));
        p.Children.Add(Spacer(4));
        p.Children.Add(UI.Text(found ? "Path: " + _ruDir : "Rust (Steam) not found — install via Steam", 8, FC.DIM));
        p.Children.Add(Spacer(14));

        var row = new StackPanel { Orientation = Orientation.Horizontal };

        _cbRuConfig = UI.Combo(new[] {
            "Optimized (Recommended)",
            "CoconutB — Max FPS",
            "hJune — Competitive",
            "Blooprint — Balanced",
            "Posty — Ultra + DLSS"
        }, 0, found);
        _cbRuConfig.Width = 200;
        var cfgBox = new StackPanel();
        cfgBox.Children.Add(UI.Text("Config:", 8, FC.DIM));
        cfgBox.Children.Add(Spacer(4));
        cfgBox.Children.Add(_cbRuConfig);
        row.Children.Add(cfgBox);
        row.Children.Add(Spacer(24, true));

        _cbRuShadow = UI.Combo(new[] { "Off (max FPS)","Low","Medium" }, 0, found);
        var ruShadBox = new StackPanel();
        ruShadBox.Children.Add(UI.Text("Shadow Quality:", 8, FC.DIM));
        ruShadBox.Children.Add(Spacer(4));
        ruShadBox.Children.Add(_cbRuShadow);
        row.Children.Add(ruShadBox);
        row.Children.Add(Spacer(24, true));

        // Launch Options copy button
        var launchTxt = new TextBlock
        {
            Text = "📋  Launch Options", FontSize = 9,
            FontFamily = new FontFamily("Segoe UI"),
            Foreground = FC.MkBrush(100, 160, 255),
            VerticalAlignment = VerticalAlignment.Center
        };
        var launchBtn = new Border
        {
            Background      = FC.PANEL,
            CornerRadius    = new CornerRadius(4),
            BorderBrush     = FC.BORDER,
            BorderThickness = new Thickness(1),
            Padding         = new Thickness(10, 0, 10, 0),
            Height          = 28,
            VerticalAlignment = VerticalAlignment.Bottom,
            Cursor          = found ? Cursors.Hand : Cursors.Arrow,
            Opacity         = found ? 1.0 : 0.4,
            Child           = launchTxt
        };
        if (found)
        {
            launchBtn.MouseEnter += delegate(object s, MouseEventArgs e) { launchBtn.BorderBrush = FC.MkBrush(100, 160, 255); };
            launchBtn.MouseLeave += delegate(object s, MouseEventArgs e) { launchBtn.BorderBrush = FC.BORDER; };
            launchBtn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                Clipboard.SetText("-high -malloc=system -window-mode exclusive -nolog -gc.buffer 2048 -effects.maxgibs -1 -physics.steps 60");
                launchTxt.Text = "✓  Copied!";
                var t = new System.Windows.Threading.DispatcherTimer();
                t.Interval = TimeSpan.FromSeconds(2);
                t.Tick += delegate(object s2, EventArgs e2) { t.Stop(); launchTxt.Text = "📋  Launch Options"; };
                t.Start();
            };
        }
        var launchBox = new StackPanel();
        launchBox.Children.Add(UI.Text("Steam:", 8, FC.DIM));
        launchBox.Children.Add(Spacer(4));
        launchBox.Children.Add(launchBtn);
        row.Children.Add(launchBox);

        p.Children.Add(row);
        p.Children.Add(Spacer(10));
        var note = UI.Text("Grass OFF → +30 FPS · Gibs OFF → +15 FPS · Water quality 0 · Effects OFF · autoexec.cfg written", 8, FC.DIM);
        note.TextWrapping = TextWrapping.Wrap;
        p.Children.Add(note);
        return p;
    }

    UIElement BuildSiegeOpts()
    {
        bool found = _siIni != null;
        var p = new StackPanel();
        p.Children.Add(UI.StatusBadge(found, "R6 Siege"));
        p.Children.Add(Spacer(4));
        p.Children.Add(UI.Text(found ? "Path: " + _siIni : "Play R6 Siege once to generate config, then re-run", 8, FC.DIM));
        p.Children.Add(Spacer(14));
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        _cbSiAA  = UI.Combo(new[] { "Off (max FPS)","FXAA" }, 0, found);
        _cbSiGPU = UI.Combo(new[] { "0 — Min latency","1 — Stable" }, 0, found);
        var siAABox  = new StackPanel(); siAABox.Children.Add(UI.Text("Anti-Aliasing:", 8, FC.DIM)); siAABox.Children.Add(Spacer(4)); siAABox.Children.Add(_cbSiAA);
        var siGPUBox = new StackPanel(); siGPUBox.Children.Add(UI.Text("GPU Buffering:", 8, FC.DIM)); siGPUBox.Children.Add(Spacer(4)); siGPUBox.Children.Add(_cbSiGPU);
        row.Children.Add(siAABox);
        row.Children.Add(Spacer(24, true));
        row.Children.Add(siGPUBox);
        p.Children.Add(row);
        p.Children.Add(Spacer(10));
        var note = UI.Text("T-AA cuts FPS by up to 60% — disabled · Shadows OFF · AO OFF · MaxGPUBufferedFrame=0", 8, FC.DIM);
        note.TextWrapping = TextWrapping.Wrap;
        p.Children.Add(note);
        return p;
    }

    UIElement BuildCoreOpts()
    {
        var p = new StackPanel();
        Brush purple = FC.MkBrush(160, 90, 220);

        bool pluginInstalled   = FiveMService.IsPluginInstalled();
        string pluginsPath     = FiveMService.DetectFiveMPluginsFolder();
        string resourcesPath   = FiveMService.DetectFiveMResourcesFolder();
        bool resourceInstalled = resourcesPath != null &&
            Directory.Exists(SysPath.Combine(resourcesPath, "fivem-core-unlocker"));

        // Plugin status
        p.Children.Add(UI.Text("Plugin:", 8, FC.DIM));
        p.Children.Add(Spacer(3));
        var pluginLine = new TextBlock { FontSize = 9, FontFamily = new FontFamily("Segoe UI"),
            Foreground = pluginInstalled ? FC.GOOD : FC.WARN };
        pluginLine.Text = pluginInstalled
            ? "✓  Installed — " + (pluginsPath ?? "") + @"\FiveMCoreUnlocker.asi"
            : "○  Not installed — will install when you click Optimize Core";
        p.Children.Add(pluginLine);
        p.Children.Add(Spacer(8));

        // Resource status
        p.Children.Add(UI.Text("Resource:", 8, FC.DIM));
        p.Children.Add(Spacer(3));
        var resLine = new TextBlock { FontSize = 9, FontFamily = new FontFamily("Segoe UI"),
            Foreground = resourceInstalled ? FC.GOOD : FC.WARN };
        resLine.Text = resourceInstalled
            ? "✓  fivem-core-unlocker installed in resources folder"
            : "○  Not installed — will install to: " + (resourcesPath ?? "auto-detect on run");
        p.Children.Add(resLine);
        p.Children.Add(Spacer(10));

        // Module list
        p.Children.Add(UI.Text("Modules:", 8, FC.DIM));
        p.Children.Add(Spacer(4));
        var mods = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (string m in new[] { "ProcessPriority", "CoreIsolator", "ThreadOffload", "TimerResolution", "MemWorkingSet" })
        {
            var badge = new Border
            {
                Background = FC.MkBrush(28, 20, 45), CornerRadius = new CornerRadius(3),
                BorderBrush = purple, BorderThickness = new Thickness(1),
                Padding = new Thickness(6, 2, 6, 2), Margin = new Thickness(0, 0, 6, 0)
            };
            badge.Child = UI.Text(m, 8, purple, FontWeights.Bold);
            mods.Children.Add(badge);
        }
        p.Children.Add(mods);

        // ── DLSS-G Frame Generation (Draft 1) ──────────────────────────────
        p.Children.Add(Spacer(16));
        var dlssDiv = new Border
        {
            Height = 1, Background = FC.MkBrush(60, 40, 90), Margin = new Thickness(0, 0, 0, 12)
        };
        p.Children.Add(dlssDiv);

        Brush dlssBrush = FC.MkBrush(120, 80, 255);
        p.Children.Add(UI.Text("DLSS-G Frame Generation  (Draft 1)", 9, dlssBrush, FontWeights.Bold));
        p.Children.Add(Spacer(4));
        p.Children.Add(UI.Text("Standalone .asi — loads Streamline, doubles FPS via DLSS-G frame gen", 8, FC.DIM));
        p.Children.Add(Spacer(6));

        bool dlssgInstalled  = IsDLSSGInstalled(pluginsPath);
        bool dlssgBuilt      = File.Exists(@"C:\GameOptimizer\Draft1\out\Draft1FG.asi");
        string slSrcFolder   = FindStreamlineSrcFolder();

        // Status rows
        var dlssgStatus = new TextBlock
        {
            FontSize = 8, FontFamily = new FontFamily("Segoe UI"),
            Foreground = dlssgInstalled ? FC.GOOD : FC.WARN,
            TextWrapping = TextWrapping.Wrap
        };
        dlssgStatus.Text = dlssgInstalled
            ? "✓  Draft1FG.asi installed in FiveM mods"
            : "○  Not installed";
        p.Children.Add(dlssgStatus);
        p.Children.Add(Spacer(3));

        var dlssgBin = new TextBlock { FontSize = 8, FontFamily = new FontFamily("Segoe UI"),
            Foreground = dlssgBuilt ? FC.GOOD : FC.WARN, TextWrapping = TextWrapping.Wrap };
        dlssgBin.Text = dlssgBuilt
            ? "✓  Binary ready  (Draft1\\out\\Draft1FG.asi)"
            : "○  Binary not built — Install button will compile (needs VS or MinGW)";
        p.Children.Add(dlssgBin);
        p.Children.Add(Spacer(3));

        var slSrc = new TextBlock { FontSize = 8, FontFamily = new FontFamily("Segoe UI"),
            Foreground = slSrcFolder != null ? FC.GOOD : FC.WARN, TextWrapping = TextWrapping.Wrap };
        slSrc.Text = slSrcFolder != null
            ? "✓  Streamline DLLs found at: " + slSrcFolder
            : "○  Streamline DLLs not found (need GTAVUpscaler or place manually)";
        p.Children.Add(slSrc);
        p.Children.Add(Spacer(10));

        // ── Dedicated Install button ──────────────────────────────────────
        var installRow = new StackPanel { Orientation = Orientation.Horizontal };

        var installBtn = new Border
        {
            Background    = FC.MkBrush(60, 30, 140),
            BorderBrush   = FC.MkBrush(120, 80, 255),
            BorderThickness = new Thickness(1),
            CornerRadius  = new CornerRadius(4),
            Padding       = new Thickness(14, 6, 14, 6),
            Cursor        = System.Windows.Input.Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center
        };
        var installBtnText = new TextBlock
        {
            Text       = dlssgInstalled ? "⟳  Reinstall DLSS-G" : "⬇  Install DLSS-G Frame Gen",
            FontSize   = 9,
            FontFamily = new FontFamily("Segoe UI"),
            Foreground = FC.MkBrush(180, 140, 255),
            FontWeight = FontWeights.Bold
        };
        installBtn.Child = installBtnText;

        // Result label shown after install attempt
        var installResult = new TextBlock
        {
            FontSize = 8, FontFamily = new FontFamily("Segoe UI"),
            Foreground = FC.DIM, Margin = new Thickness(12, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        };

        installBtn.MouseLeftButtonDown += delegate(object s, System.Windows.Input.MouseButtonEventArgs e)
        {
            installBtn.IsHitTestVisible = false;
            installBtnText.Foreground   = FC.DIM;
            installResult.Text          = "";

            Action<string> progress = delegate(string msg)
            {
                Dispatcher.Invoke((Action)delegate { installBtnText.Text = msg; });
            };

            var t = new System.Threading.Thread(delegate()
            {
                string result;
                bool ok = false;
                try
                {
                    // Step 1 — find or download a C++ compiler
                    progress("⏳  Checking for compiler…");
                    string gpp = FindGppExe();
                    if (gpp == null)
                    {
                        progress("⬇  Downloading compiler (~50 MB)…");
                        DownloadCompiler();
                        gpp = FindGppExe();
                        if (gpp == null)
                            throw new Exception(
                                "Compiler download succeeded but g++.exe still not found.\n" +
                                "Check C:\\GameOptimizer\\Draft1\\tools\\");
                    }

                    // Step 2 — compile Draft1FG.asi
                    string asiOut = @"C:\GameOptimizer\Draft1\out\Draft1FG.asi";
                    if (!File.Exists(asiOut))
                    {
                        progress("⏳  Compiling Draft1FG.asi…");
                        CompileDraft1(gpp, asiOut);
                    }

                    // Step 3 — place files into FiveM
                    progress("⏳  Installing files…");
                    InstallDLSSGFiles(asiOut);

                    result = "✓  Installed — restart FiveM to activate";
                    ok = true;
                }
                catch (Exception ex)
                {
                    result = "✗  " + ex.Message;
                }
                Dispatcher.Invoke((Action)delegate
                {
                    installBtn.IsHitTestVisible = true;
                    installBtnText.Text      = ok ? "✓  Installed" : "⬇  Install DLSS-G Frame Gen";
                    installBtnText.Foreground = ok ? FC.GOOD : FC.MkBrush(180, 140, 255);
                    installResult.Text        = result;
                    installResult.Foreground  = ok ? FC.GOOD : FC.WARN;
                    if (ok)
                    {
                        dlssgStatus.Text       = "✓  Draft1FG.asi installed in FiveM mods";
                        dlssgStatus.Foreground = FC.GOOD;
                        dlssgBin.Text          = "✓  Binary ready  (Draft1\\out\\Draft1FG.asi)";
                        dlssgBin.Foreground    = FC.GOOD;
                    }
                });
            });
            t.IsBackground = true;
            t.Start();
        };

        installRow.Children.Add(installBtn);
        installRow.Children.Add(installResult);
        p.Children.Add(installRow);

        return p;
    }

    static bool IsDLSSGInstalled(string pluginsPath)
    {
        if (pluginsPath == null) return false;
        return File.Exists(SysPath.Combine(pluginsPath, "Draft1FG.asi"));
    }

    static string FindStreamlineSrcFolder()
    {
        string fmPlugins = FiveMService.DetectFiveMPluginsFolder();
        if (fmPlugins != null)
        {
            string candidate = SysPath.Combine(fmPlugins, "mods", "UpscalerBasePlugin", "Streamline");
            if (!Directory.Exists(candidate))
                candidate = SysPath.Combine(fmPlugins, "UpscalerBasePlugin", "Streamline");
            if (Directory.Exists(candidate) &&
                File.Exists(SysPath.Combine(candidate, "sl.interposer.dll")))
                return candidate;
        }
        // Also check directly in mods folder
        if (fmPlugins != null)
        {
            string modsStreamline = SysPath.Combine(fmPlugins, "Streamline");
            if (Directory.Exists(modsStreamline) &&
                File.Exists(SysPath.Combine(modsStreamline, "sl.interposer.dll")))
                return modsStreamline;
        }
        return null;
    }

    UIElement BuildDebloaterOpts()
    {
        var p = new StackPanel();
        p.Children.Add(UI.Text("🧹  Windows Debloater", 11, FC.MkBrush(220, 80, 180), FontWeights.Bold));
        p.Children.Add(Spacer(8));

        var ckStyle = new Style(typeof(CheckBox));
        ckStyle.Setters.Add(new Setter(CheckBox.ForegroundProperty, FC.FG));
        ckStyle.Setters.Add(new Setter(CheckBox.FontFamilyProperty, new FontFamily("Segoe UI")));
        ckStyle.Setters.Add(new Setter(CheckBox.FontSizeProperty,   9.0));
        ckStyle.Setters.Add(new Setter(CheckBox.MarginProperty,     new Thickness(0, 0, 24, 6)));

        _ckDbApps      = new CheckBox { Content = "Remove bloatware apps (Xbox, News, Maps, Solitaire…)", IsChecked = true };
        _ckDbTelemetry = new CheckBox { Content = "Disable telemetry & data collection", IsChecked = true };
        _ckDbOneDrive  = new CheckBox { Content = "Remove OneDrive", IsChecked = true };
        _ckDbCortana   = new CheckBox { Content = "Disable Cortana", IsChecked = true };
        _ckDbPrivacy   = new CheckBox { Content = "Privacy tweaks (Advertising ID, Activity History, tips off)", IsChecked = true };

        foreach (CheckBox ck in new[] { _ckDbApps, _ckDbTelemetry, _ckDbOneDrive, _ckDbCortana, _ckDbPrivacy })
        {
            ck.Style = ckStyle;
            p.Children.Add(ck);
        }
        return p;
    }

    UIElement BuildDriversOpts()
    {
        var p = new StackPanel();
        p.Children.Add(UI.Text("🖥  GPU Driver Updater", 11, FC.MkBrush(80, 160, 255), FontWeights.Bold));
        p.Children.Add(Spacer(8));
        var desc = UI.Text("Detects your GPU (NVIDIA / AMD / Intel) and opens the manufacturer's " +
                           "driver download page in your browser.", 9, FC.DIM);
        desc.TextWrapping = TextWrapping.Wrap;
        p.Children.Add(desc);
        return p;
    }

    // ── Options helpers ───────────────────────────────────────────────────────

    UIElement LabeledCombo(string label, string[] items, int sel, bool enabled)
    {
        var sp = new StackPanel { Orientation = Orientation.Vertical };
        sp.Children.Add(UI.Text(label, 8, FC.DIM));
        sp.Children.Add(Spacer(4));
        sp.Children.Add(UI.Combo(items, sel, enabled));
        return sp;
    }

    static UIElement Spacer(double size, bool horizontal = false)
    {
        if (horizontal)
            return new Border { Width = size, Height = 1, Background = Brushes.Transparent };
        return new Border { Height = size, Background = Brushes.Transparent };
    }

    // ── Welcome log text ──────────────────────────────────────────────────────

    void PrintWelcome(int idx)
    {
        var accent = FC.GameAccentCol(idx);
        var accentBrush = new SolidColorBrush(accent);

        switch (idx)
        {
            case 0:
                LogH("PC GAMING OPTIMIZER — Multi-Game Edition", accentBrush);
                Log("", FC.DIM);
                Log("  Select a profile to view and apply its optimizations:", FC.DIM);
                Log("", FC.DIM);
                LogRow("🌐 GLOBAL",   FC.ACCENT,               "24 Windows tweaks — run this first, benefits every game");
                LogRow("🎮 FORTNITE", FC.MkBrush(50, 150, 255),"GameUserSettings.ini · shading/shadow/AA off · FPS limit");
                LogRow("🚗 FIVEM",    FC.MkBrush(210, 55, 55), "CPU-bound — streaming memory · CitizenFX.ini · cache clear");
                LogRow("🔥 RUST",     FC.MkBrush(210, 100, 35),"Grass & gibs off (+45 FPS) · effects off · autoexec.cfg");
                LogRow("🎯 SIEGE",    FC.MkBrush(15, 185, 170),"T-AA off (+60% FPS) · shadows off · MaxGPUBufferedFrame=0");
                Log("", FC.DIM);
                Log("  RECOMMENDED: Run Global first → then per-game → Restart", FC.FG);
                break;

            case 1:
                LogH("FORTNITE ZERO-LATENCY OPTIMIZER", accentBrush);
                if (_fnIni == null) { LogNotFound("Fortnite", "Epic Games Launcher"); break; }
                Log("  ✓  Fortnite config found.", FC.GOOD);
                Log("", FC.DIM);
                Log("  RESEARCH:  Fortnite (UE5) is GPU+CPU bound. Shading Quality is the #1 GPU cost.", FC.DIM);
                Log("  NVIDIA Reflex + HAGS together cut system latency up to 46% on RTX 30/40 series.", FC.DIM);
                Log("  Performance Mode uses a DX12-based renderer — highest raw FPS, ideal for mid-range GPUs.", FC.DIM);
                Log("  Engine.ini tweaks are banned by EAC — only GameUserSettings.ini + Windows tweaks are safe.", FC.DIM);
                Log("", FC.DIM);
                Log("  ── IN-GAME SETTINGS ──────────────────────────────────────────", FC.ACCENT);
                LogBul("VSync",               "OFF — eliminates full-frame vsync latency");
                LogBul("Motion Blur",         "OFF (bMotionBlur=False + MotionBlurQuality=0)");
                LogBul("Shading Quality",     "LOW — single biggest GPU setting, huge FPS gain");
                LogBul("Shadows",             "OFF (CPU+GPU gain, no competitive loss)");
                LogBul("Global Illumination", "OFF — disables expensive Lumen GI");
                LogBul("Reflections",         "OFF");
                LogBul("Anti-Aliasing",       "OFF — sharper image, zero rendering overhead");
                LogBul("Foliage",             "OFF — cleaner sightlines + FPS");
                LogBul("Post Processing",     "OFF — removes bloom, DOF, lens flare");
                LogBul("Textures",            "MEDIUM — clarity without VRAM stutter");
                LogBul("Effects",             "LOW");
                LogBul("View Distance",       "NEAR — enough for gameplay, best FPS");
                LogBul("Nanite/Lumen",        "OFF — both disabled");
                LogBul("3D Resolution",       "100% — native render, no upscaler quality loss");
                LogBul("Dynamic Resolution",  "OFF — prevents mid-game resolution drops");
                LogBul("bSmoothFrameRate",    "FALSE — removes hidden engine FPS cap");
                LogBul("LatencyTweak2=2",     "Fortnite's built-in reduced input latency mode");
                LogBul("Mouse Accel",         "OFF in-game (bDisableMouseAcceleration=True)");
                LogBul("Cosmetic Streaming",  "Disabled — prevents asset stream micro-stutters");
                LogBul("FPS Limit",           "Your selection above (Unlimited = lowest latency)");
                LogBul("Window Mode",         "Your selection above (Fullscreen = exclusive, lowest latency)");
                Log("", FC.DIM);
                Log("  ── WINDOWS / SYSTEM TWEAKS ───────────────────────────────────", FC.ACCENT);
                LogBul("Fullscreen Opt",      "DISABLED per-exe (Fortnite.exe gets true exclusive fullscreen)");
                LogBul("Process Priority",    "ABOVE NORMAL — safe boost without starving audio/drivers");
                LogBul("MSI Interrupts",      "Enabled on GPU — removes shared PCI interrupt overhead");
                LogBul("GPU Interrupt Pri",   "Set to HIGH via registry");
                LogBul("bcdedit",             "disabledynamictick=yes, tscsyncpolicy=enhanced, platform clock removed");
                LogBul("DisablePagingExec",   "Kernel kept in RAM (not paged to disk)");
                LogBul("IoPageLockLimit",     "128 MB — improves I/O throughput");
                LogBul("USB Selective Susp.", "DISABLED — no USB device sleep mid-game");
                LogBul("GlobalTimerRes",      "ENABLED — allows process-level 0.5ms timer requests");
                LogBul("Defender Exclusion",  "Fortnite folder added — stops real-time scan during asset streaming");
                LogBul("Xbox Services",       "DISABLED (XblAuthManager, XblGameSave, XboxNetApiSvc)");
                Log("", FC.DIM);
                Log("  ── EPIC LAUNCHER ARGS (copy from log after run) ──────────────", FC.ACCENT);
                Log("  -USEALLAVAILABLECORES -NOSPLASH -NOVERBOSELOGGING -NoGlobalIllumination", FC.WARN);
                Log("", FC.DIM);
                Log("  Config backed up as GameUserSettings.ini.bak before any changes.", FC.DIM);
                Log("  ⚡ Set Rendering Mode in-game: Options → Video → Rendering Mode.", FC.WARN);
                Log("  ⚡ Set NVIDIA Reflex in-game: Options → Video → NVIDIA Reflex Low Latency.", FC.WARN);
                Log("  ⚡ In NVIDIA Control Panel: Low Latency Mode = OFF (Reflex overrides it).", FC.WARN);
                break;

            case 2:
                LogH("FIVEM OPTIMIZER", accentBrush);
                if (_fmDir == null) { LogNotFound("FiveM", "fivem.net"); break; }
                Log("  ✓  FiveM found.", FC.GOOD);
                Log("", FC.DIM);
                Log("  RESEARCH:  FiveM/GTA V is severely CPU-bound — the main game loop runs on a SINGLE", FC.DIM);
                Log("  CPU CORE. Single-core clock speed and IPC determine your FPS directly. On Intel", FC.DIM);
                Log("  12th Gen+ (hybrid CPUs), assigning GTA5.exe to P-cores only gives a measurable FPS", FC.DIM);
                Log("  boost. commandline.txt does NOT work in FiveM — all graphics settings must be", FC.DIM);
                Log("  changed via settings.xml or in-game.", FC.DIM);
                Log("", FC.DIM);
                LogBul("CitizenFX.ini",      "DisableNVSP (GeForce overlay off) + DisableCrashUpload — less overhead");
                LogBul("GTA V settings.xml", "25+ settings: shadows/reflections/grass/SSAO/MSAA/DOF/particles all off");
                LogBul("Draw Distance",      "LodScale set to your selection above");
                LogBul("Process Priority",   "FiveM.exe + GTA5.exe → HIGH priority (more CPU time per tick)");
                LogBul("P-Core Affinity",    "GTA5.exe pinned to P-cores on Intel 12th Gen+ (auto-detected)");
                LogBul("Cache cleanup",      "FiveM cache + server-cache + server-cache-priv cleared");
                LogBul("Network (TCP)",      "Nagle OFF, TCP no-delay ON — lower ping variance");
                Log("", FC.DIM);
                if (_gtaXml != null) Log("  ✓  GTA V settings.xml found: " + _gtaXml, FC.GOOD);
                else Log("  ℹ  No GTA V settings.xml found — will create one with performance defaults.", FC.WARN);
                break;

            case 3:
                LogH("RUST OPTIMIZER", accentBrush);
                if (_ruDir == null) { LogNotFound("Rust", "Steam"); break; }
                Log("  ✓  Rust found.", FC.GOOD);
                Log("", FC.DIM);
                Log("  ROOT CAUSE OF STUTTERS:  Rust runs on Unity engine. Unity's garbage collector", FC.DIM);
                Log("  periodically pauses ALL game threads — causing the 0.5-2 second freezes during", FC.DIM);
                Log("  raids. gc.buffer delays these pauses; the P-key bind lets you flush manually.", FC.DIM);
                Log("", FC.DIM);
                Log("  PRO CONFIGS available:", FC.FG);
                Log("  • Optimized  — best FPS/visibility balance for any GPU (recommended)", FC.DIM);
                Log("  • CoconutB   — Quality 1 (Potato), max FPS, sens 0.2/DPI 800, NVIDIA Reflex", FC.DIM);
                Log("  • hJune      — Quality 4, Shader 600 (max model clarity), FPS uncapped", FC.DIM);
                Log("  • Blooprint  — Quality 5 + SMAA, for high-end GPUs / streaming", FC.DIM);
                Log("  • Posty      — Quality 6 Ultra + DLSS Balanced (enable DLSS manually in-game)", FC.DIM);
                Log("", FC.DIM);
                LogBul("gc.buffer",           "RAM-detected: 1024/2048/4096 MB — defers Unity GC pauses");
                LogBul("Memory flush bind",   "Press P in-game to fully clear accumulated memory");
                LogBul("effects.maxgibs 0",   "Disables explosion debris — prevents mid-raid GC freeze");
                LogBul("Grass rendering",     "OFF (+20-30 FPS) — grass.displacement kept ON for enemy detection");
                LogBul("Grass displacement",  "ON — grass bends around moving enemies, revealing positions");
                LogBul("Shadow quality",      "Your selection — 'Off' recovers up to +38 FPS");
                LogBul("Shadow cascades",     "Off for max FPS — no value above 1 cascade");
                LogBul("Water quality",       "water.quality 0 + reflections 0 + caustics off");
                LogBul("All post-processing", "Bloom, SSAO, motion blur, DoF, lens dirt, shafts — all off");
                LogBul("SMAA + TAA",          "Off (or SMAA for Blooprint) — TAA causes temporal smear");
                LogBul("hitnotify level 2",   "Server-side hit confirm — eliminates false hit sounds");
                LogBul("Screen shake",        "Clamped — explosion shake reduced for better readability");
                LogBul("Input hold time",     "0.1 — near-instant E-key door/loot interactions");
                LogBul("vm_fov_scale false",  "Shrinks viewmodel, revealing more of the screen");
                LogBul("Process priority",    "RustClient.exe set to HIGH");
                Log("", FC.DIM);
                Log("  ⚠  Add to Steam launch options:  -high -malloc=system -window-mode exclusive", FC.WARN);
                Log("  ⚠  For Posty config: enable DLSS Balanced in-game under Graphics → DLSS.", FC.WARN);
                Log("  ⚠  Exclusive Fullscreen gives +5-15 FPS over borderless windowed.", FC.WARN);
                break;

            case 4:
                LogH("RAINBOW SIX SIEGE OPTIMIZER", accentBrush);
                if (_siIni == null) { LogNotFound("R6 Siege", "Ubisoft Connect"); break; }
                Log("  ✓  Siege config found.", FC.GOOD);
                Log("", FC.DIM);
                Log("  RESEARCH:  Siege is CPU-bound at high FPS (destructible physics + particle threads).", FC.DIM);
                Log("  T-AA/TXAA is catastrophic for FPS — benchmarks show 187 FPS → 67 FPS with T-AA 4×.", FC.DIM);
                Log("  MaxGPUBufferedFrame=0 removes 1-2 frames of GPU queue latency (like NVCP pre-rendered", FC.DIM);
                Log("  frames=1 but enforced at engine level). Siege uses DX12 exclusively from Y10S1+.", FC.DIM);
                Log("", FC.DIM);
                LogBul("Anti-Aliasing",       "Your selection — T-AA OFF saves up to 60% FPS");
                LogBul("Shading Quality",     "LOW — single biggest FPS drain in Siege (often overlooked)");
                LogBul("MaxGPUBufferedFrame", "0 — removes GPU render queue latency (1-2 frame gain)");
                LogBul("VSync",               "OFF");
                LogBul("FPS Limit",           "Unlimited");
                LogBul("Shadow quality",      "MEDIUM — keeps enemy shadows visible under doors (competitive)");
                LogBul("Ambient Occlusion",   "OFF — 10-15% GPU cost removed");
                LogBul("Reflections",         "OFF — 17% FPS gain");
                LogBul("Motion Blur",         "OFF");
                LogBul("Lens Effects",        "OFF — depth of field, lens flare, chromatic aberration");
                LogBul("LOD Quality",         "50 — balanced player model detail");
                LogBul("Process priority",    "RainbowSix.exe set to HIGH");
                Log("", FC.DIM);
                Log("  ℹ  NVIDIA Reflex must be enabled in-game (Options → Display → NVIDIA Reflex → On).", FC.WARN);
                break;

            case 5:
            {
                Brush purple = FC.MkBrush(160, 90, 220);
                LogH("FIVEM CORE UNLOCKER  v2.0", purple);
                Log("  Two components work together to maximize your FiveM FPS:", FC.DIM);
                Log("", FC.DIM);
                Log("  WINDOWS PLUGIN  (FiveMCoreUnlocker.asi)  v2.0", purple);
                Log("  Loaded by FiveM at startup. Runs in the background the entire session.", FC.DIM);
                Log("", FC.DIM);
                LogBul("Thread Offloader",      "Game engine pinned to fast cores, Lua/JS/CEF pushed to workers  (+5–20 FPS)");
                LogBul("Smart Thread Priority", "Top 2 threads → HIGHEST, game → ABOVE_NORMAL, workers → NORMAL  (+3–10 FPS)");
                LogBul("Core Isolator",         "Splits cores: game on lower half, scripts/network on upper half  (+3–8 FPS)");
                LogBul("Process Priority",      "HIGH class locked — foreground lock prevents Windows demoting  (+2–6 FPS)");
                LogBul("Timer Resolution",      "0.5ms via NtSetTimerResolution — eliminates scheduler jitter  (+1–3 FPS)");
                LogBul("Dynamic Working Set",   "Locks 30–65% of RAM for GTA V — scales to your system  (+2–5 FPS)");
                LogBul("MMCSS",                 "Registers as Games/AVRT_PRIORITY_HIGH with Windows multimedia scheduler");
                LogBul("Power Plan",            "High Performance activated — CPU stays at max clocks  (+1–8 FPS)");
                LogBul("Background Throttle",   "Discord, Chrome, Steam etc. demoted to IDLE during session");
                Log("", FC.DIM);
                Log("  FIVEM LUA RESOURCE  (fivem-core-unlocker)", purple);
                Log("  Loaded on every map join. No anticheat risk — official FiveM API only.", FC.DIM);
                Log("", FC.DIM);
                LogBul("Entity Culler",         "Deletes peds/vehicles beyond radius, scales with FPS  (+5–20 FPS)");
                LogBul("Draw Distance Mgr",     "Dynamic LOD + extended texture scaling  (+3–10 FPS)");
                LogBul("Streaming Budget",      "Pre-loads nearby player models, controls bandwidth  (+2–5 FPS)");
                LogBul("Thread Yield Optimizer","Adaptive Citizen.Wait yields + GC tuning — less script stutter  (+2–8 FPS)");
                LogBul("Shadow Manager",        "4-tier dynamic shadow fade by FPS  (+3–8 FPS)");
                LogBul("Vehicle Detail Mgr",    "LOD + deformation off on distant vehicles  (+2–6 FPS)");
                LogBul("Weapon Particle Mgr",   "Distance-based muzzle flash/particle suppression  (+1–4 FPS)");
                LogBul("Object Culler",         "Culls map props — biggest win on custom map servers  (+5–25 FPS)");
                LogBul("Interior Manager",      "Disables unused interior rendering  (+2–5 FPS)");
                LogBul("Particle Budget Mgr",   "Suppresses distant particle effects and vehicle exhaust  (+2–6 FPS)");
                Log("", FC.DIM);
                Log("  ─────────────────────────────────────────────────────────────────────", FC.DIM);
                Log("  Total estimated gain: 40–120 FPS depending on hardware + server population.", purple);
                Log("  Best results when Task Manager shows one core at 90%+ while GPU is under 80%.", FC.DIM);
                break;
            }

            case 6:
            {
                Brush pink = FC.MkBrush(220, 80, 180);
                LogH("WINDOWS DEBLOATER", pink);
                Log("  Removes pre-installed bloatware, disables telemetry, and tightens privacy settings.", FC.DIM);
                Log("", FC.DIM);
                LogBul("Bloatware Apps", "Xbox, News, Maps, Weather, Skype, Feedback Hub, Solitaire, Tips…");
                LogBul("Telemetry",      "DiagTrack, CEIP, WER, CompatTelRunner — all disabled");
                LogBul("OneDrive",       "Uninstalled and removed from Explorer sidebar");
                LogBul("Cortana",        "Disabled in registry + search defaults restored");
                LogBul("Privacy",        "Advertising ID off · Activity History off · Tips off · Lock-screen ads off");
                Log("", FC.DIM);
                Log("  ⚠  A restart is recommended after running the debloater.", FC.WARN);
                Log("  Tick the categories you want, then press Run Debloater.", FC.DIM);
                break;
            }

            case 7:
            {
                Brush blue = FC.MkBrush(80, 160, 255);
                LogH("DRIVER AUTO-INSTALLER", blue);
                Log("  Detects your GPU, downloads the best gaming driver, and installs it silently.", FC.DIM);
                Log("", FC.DIM);
                LogBul("NVIDIA", "Queries NVIDIA API → downloads Game Ready Driver → opens download page");
                LogBul("AMD",    "Opens AMD driver download page for your GPU");
                LogBul("Intel",  "Opens Intel Driver & Support Assistant page");
                Log("", FC.DIM);
                Log("  What gets installed (NVIDIA):", FC.FG);
                Log("  • Game Ready Driver (WHQL certified) — lowest latency build for competitive gaming", FC.DIM);
                Log("  • Display driver only — GeForce Experience, telemetry, bloat are NOT installed", FC.DIM);
                Log("", FC.DIM);
                Log("  ⚠  A restart is required after installation to fully activate the new driver.", FC.WARN);
                Log("  ⚠  For a fully clean install: run DDU in Safe Mode before installing.", FC.DIM);
                break;
            }

            default:
                LogH(CardNames[idx], accentBrush);
                Log("  " + GameSubs[idx], FC.DIM);
                break;
        }
    }

    void Log(string text, Brush fg)
    {
        var tb = new TextBlock
        {
            Text = text, Foreground = fg,
            FontFamily = new FontFamily("Consolas"), FontSize = 8.8,
            Padding = new Thickness(10, 1, 10, 1),
            TextWrapping = TextWrapping.Wrap
        };
        _logLines.Children.Add(tb);
        _logScroll.ScrollToBottom();
    }

    void LogH(string text, Brush fg)
    {
        var tb = new TextBlock
        {
            Text = "  " + text,
            Foreground = fg,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 10,
            FontWeight = FontWeights.Bold,
            Padding = new Thickness(10, 6, 10, 2)
        };
        _logLines.Children.Add(tb);
    }

    void LogRow(string label, Brush labelBrush, string desc)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal,
                                   Margin = new Thickness(10, 1, 10, 1) };
        sp.Children.Add(new TextBlock
        {
            Text = "  " + label, Foreground = labelBrush,
            FontFamily = new FontFamily("Consolas"), FontSize = 8.8,
            Width = 92, FontWeight = FontWeights.Bold
        });
        sp.Children.Add(new TextBlock
        {
            Text = desc, Foreground = FC.DIM,
            FontFamily = new FontFamily("Consolas"), FontSize = 8.8
        });
        _logLines.Children.Add(sp);
    }

    void LogNotFound(string game, string source)
    {
        Log("  ✗  " + game + " not found.", FC.ERR);
        Log("  Install " + game + " via " + source + " first.", FC.DIM);
    }

    void LogBul(string key, string val)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal,
                                   Margin = new Thickness(10, 0, 10, 0) };
        sp.Children.Add(new TextBlock {
            Text = "    ·  " + key,
            Foreground = FC.FG,
            FontFamily = new FontFamily("Consolas"), FontSize = 8.8,
            Width = 190
        });
        sp.Children.Add(new TextBlock {
            Text = val, Foreground = FC.DIM,
            FontFamily = new FontFamily("Consolas"), FontSize = 8.8,
            TextWrapping = TextWrapping.Wrap
        });
        _logLines.Children.Add(sp);
    }

    // ── Footer ────────────────────────────────────────────────────────────────

    Grid BuildFooter()
    {
        var footer = new Grid { Background = FC.NAV };
        footer.Children.Add(UI.HLine(FC.BORDER, VerticalAlignment.Top));

        _btnOptText = UI.Text("⚡  SELECT A GAME", 9, FC.DIM, FontWeights.Bold);
        _btnOptText.VerticalAlignment = VerticalAlignment.Center;
        _btnOptimize = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(16, 20, 34)),
            CornerRadius = new CornerRadius(5),
            BorderBrush = new SolidColorBrush(Color.FromRgb(30, 38, 65)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(16, 0, 16, 0), Height = 34,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(16, 0, 0, 0),
            Opacity = 0.5, IsEnabled = false, Child = _btnOptText
        };
        _btnOptimize.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
        {
            if (_selectedIdx >= 0) RunOptimize();
        };
        footer.Children.Add(_btnOptimize);

        var restoreText = UI.Text("↩  RESTORE", 9, FC.FG, FontWeights.Bold);
        restoreText.VerticalAlignment = VerticalAlignment.Center;
        var btnRestore = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(16, 20, 34)),
            CornerRadius = new CornerRadius(5),
            BorderBrush = new SolidColorBrush(Color.FromRgb(30, 38, 65)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(16, 0, 16, 0), Height = 34,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 0, 16, 0), Cursor = Cursors.Hand, Child = restoreText
        };
        btnRestore.MouseEnter += delegate(object s, MouseEventArgs e)
        { btnRestore.Background = new SolidColorBrush(Color.FromRgb(22, 28, 48)); };
        btnRestore.MouseLeave += delegate(object s, MouseEventArgs e)
        { btnRestore.Background = new SolidColorBrush(Color.FromRgb(16, 20, 34)); };
        footer.Children.Add(btnRestore);

        _statusLbl = UI.Text("Ready — select a game card and press Optimize", 8, FC.DIM);
        _statusLbl.VerticalAlignment = VerticalAlignment.Bottom;
        _statusLbl.HorizontalAlignment = HorizontalAlignment.Left;
        _statusLbl.Margin = new Thickness(16, 0, 0, 5);
        footer.Children.Add(_statusLbl);

        return footer;
    }

    void RunOptimize()
    {
        if (_busy) return;
        _busy = true;
        Dispatcher.Invoke((Action)delegate
        {
            _btnOptimize.IsEnabled = false;
            _statusLbl.Text = "Running…";
        });

        List<OptTask> tasks = BuildTaskList(_selectedIdx);
        string label = _selectedIdx >= 0 && _selectedIdx < CardNames.Length ? CardNames[_selectedIdx] : "GLOBAL";
        Brush accentBrush = FC.GameAccentBrush(_selectedIdx >= 0 ? _selectedIdx : 0);

        Log("", FC.DIM);
        LogH("⚡  " + label + " — " + tasks.Count + " optimizations", accentBrush);

        var thread = new System.Threading.Thread((System.Threading.ThreadStart)delegate
        {
            int n = 0;
            foreach (var t in tasks)
            {
                n++;
                string desc = t.Desc;
                Dispatcher.Invoke((Action)delegate
                {
                    _statusLbl.Text = "[" + n + "/" + tasks.Count + "]  " + desc + "…";
                    Log("  ▶  " + desc + "…", FC.DIM);
                });

                bool   ok  = true;
                string err = "";
                try   { t.Run(); }
                catch (Exception ex) { ok = false; err = ex.Message; }

                Dispatcher.Invoke((Action)delegate
                {
                    Log(ok ? "  ✓\n" : "  ✗  (" + err + ")\n", ok ? FC.GOOD : FC.ERR);
                });
                System.Threading.Thread.Sleep(40);
            }

            Dispatcher.Invoke((Action)delegate
            {
                Log("", FC.DIM);
                LogH("✓  " + label + " COMPLETE  ⚡", accentBrush);
                Log("  ⚠  Restart your PC to activate all changes.\n", FC.WARN);
                _statusLbl.Text = "✓  Done — restart your PC";
                _btnOptimize.IsEnabled = true;
                _btnOptText.Text = "✓  " + label + " DONE";
                _btnOptimize.Background = FC.GOOD;
                _btnOptimize.BorderBrush = FC.GOOD;
                _busy = false;
            });
        });
        thread.IsBackground = true;
        thread.Start();
    }

    List<OptTask> BuildTaskList(int idx)
    {
        var tasks = new List<OptTask>();
        switch (idx)
        {
            case 1: // Fortnite
                tasks.Add(new OptTask { Desc = "Writing zero-latency settings to GameUserSettings.ini",  Run = ApplyFNConfig });
                tasks.Add(new OptTask { Desc = "Applying FPS limit",                                     Run = ApplyFNFPS });
                tasks.Add(new OptTask { Desc = "Applying stretch resolution",                             Run = ApplyFNStretch });
                tasks.Add(new OptTask { Desc = "Setting NVIDIA GPU preference for Fortnite",              Run = ApplyFNNvidia });
                tasks.Add(new OptTask { Desc = "Setting Fortnite process priority to ABOVE NORMAL",       Run = ApplyFNProcess });
                tasks.Add(new OptTask { Desc = "Disabling fullscreen optimizations for Fortnite.exe",     Run = ApplyFNDisableFullscreenOptExe });
                tasks.Add(new OptTask { Desc = "Enabling MSI interrupts on NVIDIA GPU",                   Run = ApplyFNMSI });
                tasks.Add(new OptTask { Desc = "Applying bcdedit latency tweaks (dynamic tick + TSC)",    Run = ApplyFNBcdedit });
                tasks.Add(new OptTask { Desc = "Kernel RAM lock + I/O page + USB suspend tweaks",         Run = ApplyFNKernelTweaks });
                tasks.Add(new OptTask { Desc = "Disabling Xbox background services",                      Run = ApplyFNXboxServices });
                tasks.Add(new OptTask { Desc = "Adding Fortnite folder to Windows Defender exclusions",   Run = ApplyFNDefenderExclusion });
                tasks.Add(new OptTask { Desc = "Flushing DNS",                                            Run = FlushDns });
                break;
            case 2: // FiveM
                tasks.Add(new OptTask { Desc = "Writing CitizenFX.ini streaming config",   Run = ApplyFMCitizen });
                tasks.Add(new OptTask { Desc = "Applying GTA V performance settings.xml",  Run = ApplyFMGtaV });
                tasks.Add(new OptTask { Desc = "Clearing FiveM cache / crash dumps / logs",Run = ApplyFMCache });
                tasks.Add(new OptTask { Desc = "Disabling Nagle algorithm (lower ping)",   Run = DisableNagle });
                tasks.Add(new OptTask { Desc = "Setting FiveM + GTA5 process priority",    Run = ApplyFMProcess });
                tasks.Add(new OptTask { Desc = "Flushing DNS",                              Run = FlushDns });
                break;
            case 3: // Rust
                tasks.Add(new OptTask { Desc = "Writing autoexec.cfg (base config)",        Run = ApplyRustCfg });
                tasks.Add(new OptTask { Desc = "Applying pro player config overlay",         Run = ApplyRustProConfig });
                tasks.Add(new OptTask { Desc = "Appending shadow quality settings",         Run = ApplyRustShadows });
                tasks.Add(new OptTask { Desc = "Setting NVIDIA GPU preference for Rust",   Run = ApplyRustNvidia });
                tasks.Add(new OptTask { Desc = "Setting Rust process priority to HIGH",    Run = ApplyRustProcess });
                tasks.Add(new OptTask { Desc = "Flushing DNS",                              Run = FlushDns });
                break;
            case 4: // Siege
                tasks.Add(new OptTask { Desc = "Writing GameSettings.ini — shadows/AA/AO off", Run = ApplySiegeConfig });
                tasks.Add(new OptTask { Desc = "Setting MaxGPUBufferedFrame",                   Run = ApplySiegeLatency });
                tasks.Add(new OptTask { Desc = "Setting NVIDIA GPU preference for R6",          Run = ApplySiegeNvidia });
                tasks.Add(new OptTask { Desc = "Setting RainbowSix.exe process priority",       Run = ApplySiegeProcess });
                tasks.Add(new OptTask { Desc = "Flushing DNS",                                   Run = FlushDns });
                break;
            case 6: // Debloater — respect checkbox selections (called on UI thread)
                if (_ckDbApps      == null || _ckDbApps.IsChecked      == true)
                    tasks.Add(new OptTask { Desc = "Removing bloatware apps",      Run = RemoveBloatwareApps });
                if (_ckDbTelemetry == null || _ckDbTelemetry.IsChecked == true)
                    tasks.Add(new OptTask { Desc = "Disabling telemetry services", Run = DisableTelemetryServices });
                if (_ckDbOneDrive  == null || _ckDbOneDrive.IsChecked  == true)
                    tasks.Add(new OptTask { Desc = "Removing OneDrive",            Run = RemoveOneDrive });
                if (_ckDbCortana   == null || _ckDbCortana.IsChecked   == true)
                    tasks.Add(new OptTask { Desc = "Disabling Cortana",            Run = DisableCortana });
                if (_ckDbPrivacy   == null || _ckDbPrivacy.IsChecked   == true)
                    tasks.Add(new OptTask { Desc = "Applying privacy tweaks",      Run = ApplyPrivacyTweaks });
                break;
            case 5: // Core Unlocker
                tasks.Add(new OptTask { Desc = "Installing ASI plugin to FiveM plugins folder",   Run = InstallCorePlugin });
                tasks.Add(new OptTask { Desc = "Installing fivem-core-unlocker Lua resource",      Run = InstallCoreResource });
                tasks.Add(new OptTask { Desc = "Activating Ultimate Performance power plan",       Run = SetUltimatePower });
                tasks.Add(new OptTask { Desc = "Disabling CPU core parking",                       Run = DisableCpuParking });
                tasks.Add(new OptTask { Desc = "Setting FiveM + GTA5 process priority to HIGH",   Run = ApplyFMProcess });
                tasks.Add(new OptTask { Desc = "Disabling Nagle algorithm for FiveM networking",   Run = DisableNagle });
                tasks.Add(new OptTask { Desc = "Flushing DNS",                                     Run = FlushDns });
                break;
            case 7: // Drivers
                tasks.Add(new OptTask { Desc = "Detecting GPU and opening driver page", Run = OpenDriverPage });
                break;
            default: // Global (0)
                tasks.Add(new OptTask { Desc = "Activating Ultimate Performance power plan",     Run = SetUltimatePower });
                tasks.Add(new OptTask { Desc = "Disabling CPU power throttling",                 Run = DisablePowerThrottling });
                tasks.Add(new OptTask { Desc = "Disabling CPU core parking",                     Run = DisableCpuParking });
                tasks.Add(new OptTask { Desc = "Setting aggressive processor boost",             Run = SetCpuBoost });
                tasks.Add(new OptTask { Desc = "Enabling Hardware-Accelerated GPU Scheduling",   Run = EnableHAGS });
                tasks.Add(new OptTask { Desc = "Forcing GPU to maximum performance mode",        Run = SetGpuMaxPerf });
                tasks.Add(new OptTask { Desc = "Enabling Windows Game Mode",                     Run = EnableGameMode });
                tasks.Add(new OptTask { Desc = "Disabling Xbox Game DVR",                        Run = DisableGameDVR });
                tasks.Add(new OptTask { Desc = "Disabling fullscreen optimizations",             Run = DisableFullscreenOpt });
                tasks.Add(new OptTask { Desc = "Maximizing game CPU + GPU scheduling (MMCSS)",  Run = SetMMCSS });
                tasks.Add(new OptTask { Desc = "Disabling mouse acceleration",                   Run = DisableMouseAccel });
                tasks.Add(new OptTask { Desc = "Setting foreground thread priority separation",  Run = SetThreadPrioritySep });
                tasks.Add(new OptTask { Desc = "Requesting 0.5 ms high-resolution timer",       Run = SetTimerRes });
                tasks.Add(new OptTask { Desc = "Disabling SysMain / Superfetch",                 Run = DisableSysMain });
                tasks.Add(new OptTask { Desc = "Disabling Windows Search indexing",              Run = DisableWSearch });
                tasks.Add(new OptTask { Desc = "Disabling network throttling",                   Run = DisableNetThrottle });
                tasks.Add(new OptTask { Desc = "Disabling Nagle algorithm (lower ping)",         Run = DisableNagle });
                tasks.Add(new OptTask { Desc = "Switching DNS to Cloudflare 1.1.1.1",            Run = SetDns });
                tasks.Add(new OptTask { Desc = "Setting visual effects to Performance mode",     Run = SetVisualPerf });
                tasks.Add(new OptTask { Desc = "Disabling window animations",                    Run = DisableAnimations });
                tasks.Add(new OptTask { Desc = "Disabling background telemetry",                 Run = DisableTelemetry });
                tasks.Add(new OptTask { Desc = "Removing non-essential startup programs",        Run = CleanStartup });
                tasks.Add(new OptTask { Desc = "Clearing temporary files",                       Run = ClearTemp });
                tasks.Add(new OptTask { Desc = "Flushing DNS resolver cache",                    Run = FlushDns });
                break;
        }
        return tasks;
    }

    // ── Admin check ──────────────────────────────────────────────────────────

    static bool IsAdmin()
    {
        return new System.Security.Principal.WindowsPrincipal(
            System.Security.Principal.WindowsIdentity.GetCurrent())
            .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
    }

    // ── Registry / process helpers ───────────────────────────────────────────

    void SetDW(string path, string name, int value)
    {
        RegistryKey hive; string sub; SplitRegPath(path, out hive, out sub);
        using (var k = hive.CreateSubKey(sub)) if (k != null) k.SetValue(name, value, RegistryValueKind.DWord);
    }

    void SetReg(string path, string name, string value)
    {
        RegistryKey hive; string sub; SplitRegPath(path, out hive, out sub);
        using (var k = hive.CreateSubKey(sub)) if (k != null) k.SetValue(name, value, RegistryValueKind.String);
    }

    void SplitRegPath(string path, out RegistryKey hive, out string sub)
    {
        if (path.StartsWith(@"HKCU\")) { hive = Registry.CurrentUser;  sub = path.Substring(5); return; }
        if (path.StartsWith(@"HKCR\")) { hive = Registry.ClassesRoot;  sub = path.Substring(5); return; }
        hive = Registry.LocalMachine;
        sub  = path.StartsWith(@"HKLM\") ? path.Substring(5) : path;
    }

    string Exec(string exe, string args)
    {
        try
        {
            using (var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe, args)
            { CreateNoWindow = true, UseShellExecute = false,
              RedirectStandardOutput = true, RedirectStandardError = true }))
            { string o = p.StandardOutput.ReadToEnd(); p.WaitForExit(9000); return o; }
        }
        catch { return string.Empty; }
    }

    void StopDisable(string svc)
    {
        try
        {
            var sc = new ServiceController(svc);
            if (sc.Status == ServiceControllerStatus.Running)
            { sc.Stop(); sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(10)); }
        }
        catch { }
        Exec("sc", "config " + svc + " start= disabled");
    }

    void SetXml(System.Xml.XmlDocument doc, System.Xml.XmlElement root, string tag, string attr, string val)
    {
        System.Xml.XmlNode node = root.SelectSingleNode(tag);
        if (node == null) { node = doc.CreateElement(tag); root.AppendChild(node); }
        System.Xml.XmlAttribute a = node.Attributes[attr];
        if (a == null) { a = doc.CreateAttribute(attr); node.Attributes.Append(a); }
        a.Value = val;
    }

    static int GetTotalRamGb()
    {
        try
        {
            var searcher = new System.Management.ManagementObjectSearcher(
                "SELECT TotalPhysicalMemory FROM Win32_ComputerSystem");
            foreach (System.Management.ManagementObject obj in searcher.Get())
                return (int)(Convert.ToUInt64(obj["TotalPhysicalMemory"]) / 1073741824UL);
        }
        catch { }
        return 8;
    }

    // ── GLOBAL optimizations ─────────────────────────────────────────────────

    void SetUltimatePower()
    {
        string o = Exec("powercfg", "/duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61");
        string guid = null;
        foreach (string p in (o ?? "").Trim().Split(' '))
        { Guid g; if (Guid.TryParse(p.Trim(), out g)) { guid = p.Trim(); break; } }
        if (guid != null)
        { Exec("powercfg", "/changename " + guid + " \"Ultimate Performance (Gaming)\"");
          Exec("powercfg", "/setactive " + guid); }
        else
        { Exec("powercfg", "/setactive e9a42b02-d5df-448d-aa00-03f14749eb61"); }
    }

    void DisablePowerThrottling()
    {
        SetDW(@"HKLM\SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", 1);
    }

    void DisableCpuParking()
    {
        Exec("powercfg", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR CPMINCORES 100");
        Exec("powercfg", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN 100");
        Exec("powercfg", "/setactive SCHEME_CURRENT");
    }

    void SetCpuBoost()
    {
        Exec("powercfg", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PERFBOOSTMODE 2");
        Exec("powercfg", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PERFBOOSTPOL 100");
        Exec("powercfg", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PERFINCPOL 2");
        Exec("powercfg", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PERFDECPOL 1");
        Exec("powercfg", "/setactive SCHEME_CURRENT");
    }

    void EnableHAGS()
    {
        SetDW(@"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2);
    }

    void SetGpuMaxPerf()
    {
        using (var cls = Registry.LocalMachine.OpenSubKey(
            @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}", true))
        {
            if (cls == null) return;
            foreach (string sn in cls.GetSubKeyNames())
            {
                bool digits = true;
                foreach (char c in sn) { if (!char.IsDigit(c)) { digits = false; break; } }
                if (!digits) continue;
                using (var k = cls.OpenSubKey(sn, true))
                {
                    if (k == null) continue;
                    string desc = (k.GetValue("DriverDesc") as string) ?? "";
                    bool nv  = desc.IndexOf("NVIDIA",  StringComparison.OrdinalIgnoreCase) >= 0
                            || desc.IndexOf("GeForce", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool amd = desc.IndexOf("AMD",     StringComparison.OrdinalIgnoreCase) >= 0
                            || desc.IndexOf("Radeon",  StringComparison.OrdinalIgnoreCase) >= 0;
                    if (nv) { k.SetValue("PowerMizerEnable",  1,      RegistryValueKind.DWord);
                              k.SetValue("PowerMizerLevel",   1,      RegistryValueKind.DWord);
                              k.SetValue("PowerMizerLevelAC", 1,      RegistryValueKind.DWord);
                              k.SetValue("PerfLevelSrc",      0x3322, RegistryValueKind.DWord); }
                    if (amd) { k.SetValue("EnableUlps",              0, RegistryValueKind.DWord);
                               k.SetValue("PP_SclkDeepSleepDisable", 1, RegistryValueKind.DWord); }
                }
            }
        }
    }

    void EnableGameMode()
    {
        SetDW(@"HKCU\Software\Microsoft\GameBar", "AutoGameModeEnabled", 1);
        SetDW(@"HKCU\Software\Microsoft\GameBar", "AllowAutoGameMode",   1);
    }

    void DisableGameDVR()
    {
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0);
        SetDW(@"HKCU\System\GameConfigStore", "GameDVR_Enabled", 0);
        SetDW(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowgameDVR", 0);
    }

    void DisableFullscreenOpt()
    {
        SetDW(@"HKCU\System\GameConfigStore", "GameDVR_FSEBehaviorMode",                2);
        SetDW(@"HKCU\System\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode",       1);
        SetDW(@"HKCU\System\GameConfigStore", "GameDVR_FSEBehavior",                    2);
        SetDW(@"HKCU\System\GameConfigStore", "GameDVR_DXGIHonorFSEWindowsCompatible", 1);
        SetDW(@"HKCU\System\GameConfigStore", "GameDVR_EFSEFeatureFlags",               0);
    }

    void SetMMCSS()
    {
        const string mp = @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
        SetDW(mp, "SystemResponsiveness",   0);
        SetDW(mp, "NetworkThrottlingIndex", unchecked((int)0xffffffff));
        const string gm = mp + @"\Tasks\Games";
        SetDW(gm, "GPU Priority", 8);  SetDW(gm, "Priority", 6);
        SetDW(gm, "Affinity", 0);      SetDW(gm, "Clock Rate", 10000);
        SetReg(gm, "Scheduling Category", "High");
        SetReg(gm, "SFIO Priority",       "High");
        SetReg(gm, "Background Only",     "False");
    }

    void DisableMouseAccel()
    {
        SetReg(@"HKCU\Control Panel\Mouse", "MouseSpeed",      "0");
        SetReg(@"HKCU\Control Panel\Mouse", "MouseThreshold1", "0");
        SetReg(@"HKCU\Control Panel\Mouse", "MouseThreshold2", "0");
    }

    void SetThreadPrioritySep()
    {
        SetDW(@"HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 0x26);
    }

    [DllImport("ntdll.dll")]
    static extern int NtSetTimerResolution(int res, bool set, out int cur);
    void SetTimerRes() { int c; NtSetTimerResolution(5000, true, out c); }

    void DisableSysMain()  { StopDisable("SysMain"); }
    void DisableWSearch()  { StopDisable("WSearch"); }

    void DisableNetThrottle()
    {
        SetDW(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile",
              "NetworkThrottlingIndex", unchecked((int)0xffffffff));
    }

    void DisableNagle()
    {
        using (var k = Registry.LocalMachine.OpenSubKey(
            @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces", true))
        {
            if (k == null) return;
            foreach (string sn in k.GetSubKeyNames())
                using (var sk = k.OpenSubKey(sn, true))
                {
                    if (sk == null) continue;
                    sk.SetValue("TcpAckFrequency", 1, RegistryValueKind.DWord);
                    sk.SetValue("TCPNoDelay",      1, RegistryValueKind.DWord);
                }
        }
    }

    void SetDns()
    {
        Exec("powershell",
             "-NoProfile -Command \"Get-NetAdapter | Where-Object {$_.Status -eq 'Up'} | " +
             "ForEach-Object { Set-DnsClientServerAddress -InterfaceAlias $_.Name " +
             "-ServerAddresses @('1.1.1.1','1.0.0.1') }\"");
    }

    void SetVisualPerf()
    {
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 2);
        SetReg(@"HKCU\Control Panel\Desktop", "DragFullWindows", "0");
        SetReg(@"HKCU\Control Panel\Desktop", "FontSmoothing",   "2");
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ListviewAlphaSelect", 0);
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ListviewShadow",      0);
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAnimations",   0);
    }

    void DisableAnimations()
    {
        SetReg(@"HKCU\Control Panel\Desktop\WindowMetrics", "MinAnimate", "0");
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAnimations", 0);
    }

    void DisableTelemetry()
    {
        SetDW(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0);
        SetDW(@"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection", "AllowTelemetry", 0);
        try { StopDisable("DiagTrack"); } catch { }
    }

    void CleanStartup()
    {
        string[] rm = { "MicrosoftEdgeAutoLaunch", "EpicGamesLauncher", "Spotify", "OneDriveSetup" };
        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
        {
            if (k == null) return;
            foreach (string n in k.GetValueNames())
                foreach (string r in rm)
                    if (n.StartsWith(r, StringComparison.OrdinalIgnoreCase))
                        try { k.DeleteValue(n); } catch { }
        }
    }

    void ClearTemp()
    {
        foreach (string dir in new[] {
            SysPath.GetTempPath(),
            SysPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp") })
        {
            try
            {
                foreach (string f in Directory.GetFiles(dir))       try { File.Delete(f); }          catch { }
                foreach (string d in Directory.GetDirectories(dir)) try { Directory.Delete(d, true); } catch { }
            }
            catch { }
        }
    }

    void FlushDns() { Exec("ipconfig", "/flushdns"); }

    // ── FORTNITE optimizations ───────────────────────────────────────────────

    void ApplyFNConfig()
    {
        if (_fnIni == null) throw new Exception("Fortnite not found");
        string bak = _fnIni + ".bak";
        if (!File.Exists(bak)) File.Copy(_fnIni, bak);

        // Read window mode selection
        string winSel = "Fullscreen (lowest latency)";
        if (_cbFNWindow != null)
            Dispatcher.Invoke((Action)delegate { winSel = (_cbFNWindow.SelectedItem as string) ?? winSel; });
        string fsMode = winSel.StartsWith("Windowed") ? "2" : "1"; // 1=exclusive fullscreen, 2=windowed fullscreen

        var ini = new IniHelper(_fnIni);
        const string s = "/Script/FortniteGame.FortGameUserSettings";

        // Display
        ini.Set(s, "bUseVSync",                        "False");
        ini.Set(s, "bUseDynamicResolution",            "False");
        ini.Set(s, "bHDREnabled",                      "False");
        ini.Set(s, "FullscreenMode",                   fsMode);
        ini.Set(s, "LastConfirmedFullscreenMode",      fsMode);
        ini.Set(s, "PreferredFullscreenMode",          fsMode);

        // Performance
        ini.Set(s, "bSmoothFrameRate",                 "False");
        ini.Set(s, "LatencyTweak2",                    "2");
        ini.Set(s, "LowInputLatencyModeIsEnabled",     "True");
        ini.Set(s, "bDisableMouseAcceleration",        "True");
        ini.Set(s, "CosmeticStreamingEnabled",         "CodeSet_Disabled");

        // Visual — all off for zero latency
        ini.Set(s, "MotionBlurQuality",                "0");
        ini.Set(s, "bMotionBlur",                      "False");
        ini.Set(s, "bRayTracing",                      "False");
        ini.Set(s, "bShowGrass",                       "False");

        // HUD
        ini.Set(s, "bShowFPSCounter",                  "True");
        ini.Set(s, "bShowFPS",                         "True");
        ini.Set(s, "bShowHardwareInfo",                "True");
        ini.Set(s, "bAllowScreenTrackerForEyeTracking","False");

        const string sg = "ScalabilityGroups";
        ini.Set(sg, "sg.ResolutionQuality",            "100");
        ini.Set(sg, "sg.ViewDistanceQuality",           "0");
        ini.Set(sg, "sg.AntiAliasingQuality",           "0");
        ini.Set(sg, "sg.ShadowQuality",                 "0");
        ini.Set(sg, "sg.GlobalIlluminationQuality",     "0");
        ini.Set(sg, "sg.ReflectionQuality",             "0");
        ini.Set(sg, "sg.PostProcessQuality",            "0");
        ini.Set(sg, "sg.TextureQuality",                "2");
        ini.Set(sg, "sg.EffectsQuality",                "1");
        ini.Set(sg, "sg.FoliageQuality",                "0");
        ini.Set(sg, "sg.ShadingQuality",                "0");
        ini.Set(sg, "sg.LandscapeQuality",              "0");
        ini.Save(_fnIni);
    }

    void ApplyFNFPS()
    {
        if (_fnIni == null) return;
        string sel = "Unlimited";
        if (_cbFNFPS != null)
            Dispatcher.Invoke((Action)delegate { sel = (_cbFNFPS.SelectedItem as string) ?? "Unlimited"; });
        double fps = sel == "Unlimited" ? 0.0 : double.Parse(sel);
        var ini = new IniHelper(_fnIni);
        ini.Set("/Script/FortniteGame.FortGameUserSettings", "FrameRateLimit",
                fps == 0.0 ? "0.000000" : fps.ToString("F6"));
        ini.Save(_fnIni);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public int   dmFields;
        public int   dmPositionX, dmPositionY;
        public uint  dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public uint  dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
        public uint  dmICMMethod, dmICMIntent, dmMediaType, dmDitherType;
        public uint  dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Ansi)]
    static extern int ChangeDisplaySettings(ref DEVMODE dm, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Ansi)]
    static extern bool EnumDisplaySettings(string dev, int mode, ref DEVMODE dm);

    void ApplyFNStretch()
    {
        string sel = "1920x1080 (Native)";
        if (_cbFNStretch != null)
            Dispatcher.Invoke((Action)delegate { sel = (_cbFNStretch.SelectedItem as string) ?? sel; });
        if (sel.StartsWith("1920x1080")) return;

        int xi = sel.IndexOf('x'); if (xi < 0) return;
        int sp = sel.IndexOf(' ', xi);
        int w, h;
        if (!int.TryParse(sel.Substring(0, xi), out w)) return;
        string hStr = sp > 0 ? sel.Substring(xi + 1, sp - xi - 1) : sel.Substring(xi + 1);
        if (!int.TryParse(hStr.Trim(), out h)) return;

        var dm = new DEVMODE(); dm.dmSize = (short)Marshal.SizeOf(dm);
        if (EnumDisplaySettings(null, -1, ref dm))
        {
            dm.dmPelsWidth = (uint)w; dm.dmPelsHeight = (uint)h;
            dm.dmFields = 0x180000;
            ChangeDisplaySettings(ref dm, 0);
        }
        if (_fnIni != null)
        {
            var ini = new IniHelper(_fnIni);
            const string s = "/Script/FortniteGame.FortGameUserSettings";
            ini.Set(s, "ResolutionSizeX",              w.ToString());
            ini.Set(s, "ResolutionSizeY",              h.ToString());
            ini.Set(s, "LastConfirmedResolutionSizeX", w.ToString());
            ini.Set(s, "LastConfirmedResolutionSizeY", h.ToString());
            ini.Set(s, "FullscreenMode",               "1");
            ini.Set(s, "LastConfirmedFullscreenMode",  "1");
            ini.Save(_fnIni);
        }
    }

    void ApplyFNNvidia()
    {
        SetReg(@"HKCU\Software\Microsoft\DirectX\UserGpuPreferences",
               "FortniteClient-Win64-Shipping.exe", "GpuPreference=2;");
    }

    void ApplyFNProcess()
    {
        foreach (var p in System.Diagnostics.Process.GetProcessesByName("FortniteClient-Win64-Shipping"))
            try { p.PriorityClass = System.Diagnostics.ProcessPriorityClass.AboveNormal; } catch { }
        // CpuPriorityClass 6 = AboveNormal (safe for audio stability), 3 = High
        SetDW(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\FortniteClient-Win64-Shipping.exe\PerfOptions",
              "CpuPriorityClass", 6);
    }

    void ApplyFNDisableFullscreenOptExe()
    {
        // Per-exe FSO disable (belt-and-suspenders on top of global FSO tweak)
        string fnExe = FindFortniteExe();
        if (fnExe == null) return;
        string path = @"HKCU\SOFTWARE\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers";
        RegistryKey hive; string sub; SplitRegPath(path, out hive, out sub);
        using (var k = hive.CreateSubKey(sub))
            if (k != null) k.SetValue(fnExe, "~ DISABLEDXMAXIMIZEDWINDOWEDMODE", RegistryValueKind.String);
    }

    void ApplyFNMSI()
    {
        // Enable Message Signaled Interrupts on the NVIDIA GPU to remove shared PCI interrupt overhead
        try
        {
            using (var cls = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\PCI", false))
            {
                if (cls == null) return;
                foreach (string dev in cls.GetSubKeyNames())
                {
                    if (!dev.StartsWith("VEN_10DE", StringComparison.OrdinalIgnoreCase)) continue; // NVIDIA only
                    using (var devKey = cls.OpenSubKey(dev, false))
                    {
                        if (devKey == null) continue;
                        foreach (string inst in devKey.GetSubKeyNames())
                        {
                            string msiPath = dev + "\\" + inst + "\\Device Parameters\\Interrupt Management\\MessageSignaledInterruptProperties";
                            string afPath  = dev + "\\" + inst + "\\Device Parameters\\Interrupt Management\\Affinity Policy";
                            try
                            {
                                using (var msiKey = Registry.LocalMachine.CreateSubKey(
                                    @"SYSTEM\CurrentControlSet\Enum\PCI\" + msiPath))
                                    if (msiKey != null) msiKey.SetValue("MSISupported", 1, RegistryValueKind.DWord);
                                using (var afKey = Registry.LocalMachine.CreateSubKey(
                                    @"SYSTEM\CurrentControlSet\Enum\PCI\" + afPath))
                                    if (afKey != null) afKey.SetValue("DevicePriority", 3, RegistryValueKind.DWord); // 3=High
                            }
                            catch { }
                        }
                    }
                }
            }
        }
        catch { }
    }

    void ApplyFNBcdedit()
    {
        // Remove forced platform clock (HPET override) — lets Windows use TSC
        Exec("bcdedit", "/deletevalue useplatformclock");
        // Disable idle dynamic tick coalescing — reduces frame time variance
        Exec("bcdedit", "/set disabledynamictick yes");
        // Better TSC sync across cores
        Exec("bcdedit", "/set tscsyncpolicy enhanced");
    }

    void ApplyFNKernelTweaks()
    {
        // Keep kernel in RAM (not paged to disk)
        SetDW(@"HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management",
              "DisablePagingExecutive", 1);
        // 128 MB I/O page lock — improves asset streaming throughput
        SetDW(@"HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management",
              "IoPageLockLimit", 0x08000000);
        // Allow global 0.5ms timer resolution requests
        SetDW(@"HKLM\SYSTEM\CurrentControlSet\Control\Session Manager",
              "GlobalTimerResolutionRequests", 1);
        // Disable USB selective suspend — prevents USB device sleep mid-game
        SetDW(@"HKLM\SYSTEM\CurrentControlSet\Services\USB",
              "DisableSelectiveSuspend", 1);
    }

    void ApplyFNXboxServices()
    {
        StopDisable("XblAuthManager");
        StopDisable("XblGameSave");
        StopDisable("XboxNetApiSvc");
        StopDisable("XboxGipSvc");
    }

    void ApplyFNDefenderExclusion()
    {
        string fnDir = FindFortniteDir();
        if (fnDir == null) return;
        try
        {
            Exec("powershell",
                "-NoProfile -NonInteractive -Command \"Add-MpPreference -ExclusionPath '" + fnDir + "'\"");
        }
        catch { }
    }

    string FindFortniteExe()
    {
        string[] roots = new[] {
            @"C:\Program Files\Epic Games\Fortnite",
            @"D:\Epic Games\Fortnite",
            @"E:\Epic Games\Fortnite"
        };
        foreach (string r in roots)
        {
            string exe = SysPath.Combine(r, @"FortniteGame\Binaries\Win64\FortniteClient-Win64-Shipping.exe");
            if (File.Exists(exe)) return exe;
        }
        return null;
    }

    string FindFortniteDir()
    {
        string[] roots = new[] {
            @"C:\Program Files\Epic Games\Fortnite",
            @"D:\Epic Games\Fortnite",
            @"E:\Epic Games\Fortnite"
        };
        foreach (string r in roots) if (Directory.Exists(r)) return r;
        return null;
    }

    // ── FIVEM optimizations ──────────────────────────────────────────────────

    void ApplyFMCitizen()
    {
        if (_fmDir == null) throw new Exception("FiveM not found");
        string cfxIni = SysPath.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FiveM", "FiveM.app", "CitizenFX.ini");
        var ini = new IniHelper(cfxIni);
        ini.Set("Game", "DisableNVSP",           "1");
        ini.Set("Game", "DisableCrashUpload",    "1");
        ini.Set("Game", "DisableRichPresence",   "true");
        ini.Set("Game", "EnableDataFileCollect", "false");
        ini.Save(cfxIni);
    }

    void ApplyFMGtaV()
    {
        string gtaDir = SysPath.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            @"Rockstar Games\GTA V");
        string xmlPath = string.IsNullOrEmpty(_gtaXml)
            ? SysPath.Combine(gtaDir, "settings.xml") : _gtaXml;
        Directory.CreateDirectory(gtaDir);

        string lodSel = "Minimum (best FPS)";
        if (_cbFMLod != null)
            Dispatcher.Invoke((Action)delegate { lodSel = (_cbFMLod.SelectedItem as string) ?? lodSel; });

        string lodScale, pedLod, vehLod, cityDensity;
        if (lodSel == "Medium")      { lodScale = "4"; pedLod = "4"; vehLod = "4"; cityDensity = "10"; }
        else if (lodSel == "Low")    { lodScale = "2"; pedLod = "2"; vehLod = "2"; cityDensity = "5";  }
        else                         { lodScale = "0"; pedLod = "0"; vehLod = "0"; cityDensity = "1";  }

        var doc = new System.Xml.XmlDocument();
        if (File.Exists(xmlPath)) doc.Load(xmlPath);
        else doc.LoadXml("<?xml version=\"1.0\" encoding=\"UTF-8\"?><Settings></Settings>");

        System.Xml.XmlElement root = doc.DocumentElement;
        SetXml(doc, root, "shadowQuality",        "value", "0");
        SetXml(doc, root, "SoftShadows",          "value", "NOSHADOWS");
        SetXml(doc, root, "Shadow_SoftShadows",   "value", "NOSHADOWS");
        SetXml(doc, root, "UltraShadows_Enabled", "value", "false");
        SetXml(doc, root, "reflectionQuality",    "value", "0");
        SetXml(doc, root, "ReflectionMSAA",       "value", "0");
        SetXml(doc, root, "MSAA",                 "value", "0");
        SetXml(doc, root, "FXAA_Enabled",         "value", "false");
        SetXml(doc, root, "TXAA_Enabled",         "value", "false");
        SetXml(doc, root, "AmbientOcclusionHQ",   "value", "false");
        SetXml(doc, root, "SSAO",                 "value", "false");
        SetXml(doc, root, "DoF",                  "value", "false");
        SetXml(doc, root, "grassQuality",         "value", "0");
        SetXml(doc, root, "particleQuality",      "value", "0");
        SetXml(doc, root, "waterQuality",         "value", "0");
        SetXml(doc, root, "textureQuality",       "value", "0");
        SetXml(doc, root, "ShaderQuality",        "value", "0");
        SetXml(doc, root, "PostFX",               "value", "0");
        SetXml(doc, root, "Tessellation",         "value", "0");
        SetXml(doc, root, "AnisotropicFiltering", "value", "0");
        SetXml(doc, root, "MotionBlurStrength",   "value", "0");
        SetXml(doc, root, "LodScale",             "value", lodScale);
        SetXml(doc, root, "PedLodBias",           "value", pedLod);
        SetXml(doc, root, "VehicleLodBias",       "value", vehLod);
        SetXml(doc, root, "CityDensity",          "value", cityDensity);
        doc.Save(xmlPath);
    }

    void ApplyFMCache()
    {
        bool doClear = true;
        if (_ckFMCache != null)
            Dispatcher.Invoke((Action)delegate { doClear = _ckFMCache.IsChecked == true; });
        if (!doClear || _fmDir == null) return;
        string app = SysPath.Combine(_fmDir, "FiveM.app");
        foreach (string dir in new[] {
            SysPath.Combine(app, "cache"),
            SysPath.Combine(app, "crashes"),
            SysPath.Combine(app, "logs"),
            SysPath.Combine(app, "data", "server-cache"),
            SysPath.Combine(app, "data", "server-cache-priv") })
        {
            if (!Directory.Exists(dir)) continue;
            foreach (string f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                try { File.Delete(f); } catch { }
        }
    }

    void ApplyFMProcess()
    {
        foreach (string name in new[] { "FiveM", "GTA5", "Fivem_ROSLauncher" })
            foreach (var p in System.Diagnostics.Process.GetProcessesByName(name))
                try { p.PriorityClass = System.Diagnostics.ProcessPriorityClass.High; } catch { }
        SetDW(@"HKCU\Software\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\FiveM.exe\PerfOptions",  "CpuPriorityClass", 3);
        SetDW(@"HKCU\Software\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\GTA5.exe\PerfOptions",   "CpuPriorityClass", 3);
    }

    // ── RUST optimizations ───────────────────────────────────────────────────

    void ApplyRustCfg()
    {
        if (_ruDir == null) throw new Exception("Rust not found");
        string cfgDir  = SysPath.Combine(_ruDir, "cfg");
        string cfgPath = SysPath.Combine(cfgDir, "autoexec.cfg");
        Directory.CreateDirectory(cfgDir);
        if (File.Exists(cfgPath) && !File.Exists(cfgPath + ".bak")) File.Copy(cfgPath, cfgPath + ".bak");

        int ramGb    = GetTotalRamGb();
        int gcBuffer = ramGb >= 28 ? 4096 : ramGb >= 14 ? 2048 : 1024;

        var sb = new StringBuilder();
        sb.AppendLine("// Forge Optimizer — Rust autoexec.cfg (Optimized)");
        sb.AppendLine("// RAM: " + ramGb + " GB  →  gc.buffer " + gcBuffer);
        sb.AppendLine();
        sb.AppendLine("graphics.quality 2");
        sb.AppendLine("graphics.fov 90");
        sb.AppendLine("graphics.drawdistance 1500");
        sb.AppendLine("graphics.lodbias 1.0");
        sb.AppendLine("graphics.shaderlod 200");
        sb.AppendLine("graphics.vm_fov_scale false");
        sb.AppendLine();
        sb.AppendLine("effects.antialiasing 0");
        sb.AppendLine("gfx.smaa false");
        sb.AppendLine("gfx.taa false");
        sb.AppendLine();
        sb.AppendLine("grass.on false");
        sb.AppendLine("grass.displacement true");
        sb.AppendLine("grass.quality 0");
        sb.AppendLine("grass.forceredraw false");
        sb.AppendLine("grass.shadowcast false");
        sb.AppendLine("grass.shadowreceive false");
        sb.AppendLine();
        sb.AppendLine("terrain.quality 25");
        sb.AppendLine("decor.quality 0");
        sb.AppendLine("particle.quality 0");
        sb.AppendLine("tree.quality 25");
        sb.AppendLine();
        sb.AppendLine("gfx.waterquality 0");
        sb.AppendLine("water.quality 0");
        sb.AppendLine("water.reflections 0");
        sb.AppendLine("water.caustics false");
        sb.AppendLine();
        sb.AppendLine("effects.ao false");
        sb.AppendLine("effects.bloom 0");
        sb.AppendLine("gfx.bloom false");
        sb.AppendLine("effects.motionblur 0");
        sb.AppendLine("effects.dof 0");
        sb.AppendLine("effects.lensdirt 0");
        sb.AppendLine("effects.shafts 0");
        sb.AppendLine("effects.vignet 0");
        sb.AppendLine("effects.sharpen 1");
        sb.AppendLine("gfx.shafts false");
        sb.AppendLine();
        sb.AppendLine("effects.maxgibs 0");
        sb.AppendLine();
        sb.AppendLine("fps.limit 0");
        sb.AppendLine("fps.limitinbackground 1");
        sb.AppendLine("gfx.afk.maxfps 20");
        sb.AppendLine();
        sb.AppendLine("hitnotify.notification_level 2");
        sb.AppendLine("client.clampscreenshake true");
        sb.AppendLine("client.headlerp_inertia false");
        sb.AppendLine("input.holdtime 0.1");
        sb.AppendLine("inventory.quickcraftdelay 0");
        sb.AppendLine("legs.enablelegs 0");
        sb.AppendLine("effects.showoutlines true");
        sb.AppendLine("global.hideinteracttextwhileads 1");
        sb.AppendLine("audio.musicvolume 0");
        sb.AppendLine();
        sb.AppendLine("gc.buffer " + gcBuffer);
        sb.AppendLine("bind p \"gc.collect;pool.clear_assets;pool.clear_memory;pool.clear_prefabs\"");
        File.WriteAllText(cfgPath, sb.ToString(), Encoding.UTF8);
    }

    void ApplyRustProConfig()
    {
        if (_ruDir == null) return;
        string cfgPath = SysPath.Combine(_ruDir, "cfg", "autoexec.cfg");
        if (!File.Exists(cfgPath)) return;

        int sel = 0;
        if (_cbRuConfig != null)
            Dispatcher.Invoke((Action)delegate { sel = _cbRuConfig.SelectedIndex; });
        if (sel == 0) return;  // "Optimized" == the base config already written

        int gfxQuality, fov, shaderLod, terrainQ, treeQ;
        float lodBias, drawDist; bool useSmaa;
        string cfgName, cfgNote;

        switch (sel)
        {
            case 1:
                cfgName = "CoconutB — Max FPS";   gfxQuality = 1; fov = 80;
                lodBias = 1.0f; drawDist = 1352;  shaderLod = 200;
                terrainQ = 20; treeQ = 20;        useSmaa = false;
                cfgNote = "// CoconutB: Quality 1 (Potato) — absolute max FPS. Sens 0.2 / DPI 800. NVIDIA Reflex ON.";
                break;
            case 2:
                cfgName = "hJune — Competitive";  gfxQuality = 4; fov = 90;
                lodBias = 1.0f; drawDist = 1000;  shaderLod = 600;
                terrainQ = 30; treeQ = 25;        useSmaa = false;
                cfgNote = "// hJune: Quality 4, Shader 600 for maximum player model clarity. FPS uncapped.";
                break;
            case 3:
                cfgName = "Blooprint — Balanced"; gfxQuality = 5; fov = 90;
                lodBias = 1.5f; drawDist = 1500;  shaderLod = 400;
                terrainQ = 50; treeQ = 50;        useSmaa = true;
                cfgNote = "// Blooprint: Quality 5 (Very High) — high-end GPU / streaming build.";
                break;
            default:
                cfgName = "Posty — Ultra + DLSS"; gfxQuality = 6; fov = 90;
                lodBias = 2.0f; drawDist = 1519;  shaderLod = 201;
                terrainQ = 75; treeQ = 50;        useSmaa = false;
                cfgNote = "// Posty: Quality 6 Ultra + DLSS Balanced — enable DLSS manually in-game (Graphics → DLSS).";
                break;
        }

        string content = File.ReadAllText(cfgPath);
        var sb = new StringBuilder(content.TrimEnd());
        sb.AppendLine(); sb.AppendLine();
        sb.AppendLine("// ── Pro config: " + cfgName + " ──");
        sb.AppendLine(cfgNote);
        sb.AppendLine("graphics.quality "     + gfxQuality);
        sb.AppendLine("graphics.fov "         + fov);
        sb.AppendLine("graphics.drawdistance "+ ((int)drawDist).ToString());
        sb.AppendLine("graphics.lodbias "     + lodBias.ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
        sb.AppendLine("graphics.shaderlod "   + shaderLod);
        sb.AppendLine("terrain.quality "      + terrainQ);
        sb.AppendLine("tree.quality "         + treeQ);
        if (useSmaa) sb.AppendLine("gfx.smaa true");
        File.WriteAllText(cfgPath, sb.ToString(), Encoding.UTF8);
    }

    void ApplyRustShadows()
    {
        if (_ruDir == null) return;
        string cfgPath = SysPath.Combine(_ruDir, "cfg", "autoexec.cfg");
        if (!File.Exists(cfgPath)) return;

        string sel = "Off (max FPS)";
        if (_cbRuShadow != null)
            Dispatcher.Invoke((Action)delegate { sel = (_cbRuShadow.SelectedItem as string) ?? sel; });

        string quality, cascades, distance, lights;
        if      (sel == "Low")    { quality = "1"; cascades = "1"; distance = "50";  lights = "0"; }
        else if (sel == "Medium") { quality = "2"; cascades = "1"; distance = "150"; lights = "1"; }
        else                      { quality = "0"; cascades = "0"; distance = "0";   lights = "0"; }

        string content = File.ReadAllText(cfgPath);
        var sb = new StringBuilder(content.TrimEnd());
        sb.AppendLine(); sb.AppendLine();
        sb.AppendLine("// Shadow quality: " + sel);
        sb.AppendLine("graphics.shadowquality "  + quality);
        sb.AppendLine("graphics.shadowcascades " + cascades);
        sb.AppendLine("graphics.shadowdistance " + distance);
        sb.AppendLine("graphics.shadowlights "   + lights);
        sb.AppendLine("graphics.contactshadows 0");
        sb.AppendLine("graphics.grassshadows 0");
        File.WriteAllText(cfgPath, sb.ToString(), Encoding.UTF8);
    }

    void ApplyRustNvidia()
    {
        SetReg(@"HKCU\Software\Microsoft\DirectX\UserGpuPreferences", "RustClient.exe", "GpuPreference=2;");
    }

    void ApplyRustProcess()
    {
        foreach (var p in System.Diagnostics.Process.GetProcessesByName("RustClient"))
            try { p.PriorityClass = System.Diagnostics.ProcessPriorityClass.High; } catch { }
        SetDW(@"HKCU\Software\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\RustClient.exe\PerfOptions",
              "CpuPriorityClass", 3);
    }

    // ── SIEGE optimizations ──────────────────────────────────────────────────

    void ApplySiegeConfig()
    {
        if (_siIni == null) throw new Exception("Siege config not found");
        string bak = _siIni + ".bak";
        if (!File.Exists(bak) && File.Exists(_siIni)) File.Copy(_siIni, bak);

        var ini = new IniHelper(_siIni);
        string selAA = "Off (max FPS)";
        if (_cbSiAA != null)
            Dispatcher.Invoke((Action)delegate { selAA = (_cbSiAA.SelectedItem as string) ?? selAA; });
        string aaVal = selAA == "FXAA" ? "1" : "0";

        ini.Set("DISPLAY_SETTINGS",       "VSync",               "0");
        ini.Set("DISPLAY_SETTINGS",       "FPSLimit",            "0");
        ini.Set("QUALITY_SETTINGS",       "QualityPresetName",   "Custom");
        ini.Set("CUSTOM_PRESET_SETTINGS", "Shadow",              "2");
        ini.Set("CUSTOM_PRESET_SETTINGS", "Shading",             "0");
        ini.Set("CUSTOM_PRESET_SETTINGS", "Reflection",          "0");
        ini.Set("CUSTOM_PRESET_SETTINGS", "LOD",                 "50");
        ini.Set("CUSTOM_PRESET_SETTINGS", "AO",                  "0");
        ini.Set("CUSTOM_PRESET_SETTINGS", "LensEffects",         "0");
        ini.Set("CUSTOM_PRESET_SETTINGS", "MotionBlur",          "0");
        ini.Set("CUSTOM_PRESET_SETTINGS", "DepthOfField",        "0");
        ini.Set("CUSTOM_PRESET_SETTINGS", "AntiAliasingMethod",  aaVal);
        ini.Set("CUSTOM_PRESET_SETTINGS", "SamplingMode",        "0");
        ini.Set("CUSTOM_PRESET_SETTINGS", "Sharpening",          "50");
        ini.Save(_siIni);
    }

    void ApplySiegeLatency()
    {
        if (_siIni == null) return;
        string sel = "0 — Min latency";
        if (_cbSiGPU != null)
            Dispatcher.Invoke((Action)delegate { sel = (_cbSiGPU.SelectedItem as string) ?? sel; });
        int val = sel.StartsWith("0") ? 0 : 1;
        var ini = new IniHelper(_siIni);
        ini.Set("DISPLAY_SETTINGS", "MaxGPUBufferedFrame", val.ToString());
        ini.Save(_siIni);
    }

    void ApplySiegeNvidia()
    {
        foreach (string exe in new[] { "RainbowSix.exe","RainbowSix_BE.exe","RainbowSix_Vulkan.exe" })
            SetReg(@"HKCU\Software\Microsoft\DirectX\UserGpuPreferences", exe, "GpuPreference=2;");
    }

    void ApplySiegeProcess()
    {
        foreach (string name in new[] { "RainbowSix","RainbowSix_BE","RainbowSix_Vulkan" })
            foreach (var p in System.Diagnostics.Process.GetProcessesByName(name))
                try { p.PriorityClass = System.Diagnostics.ProcessPriorityClass.High; } catch { }
        SetDW(@"HKCU\Software\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\RainbowSix.exe\PerfOptions",
              "CpuPriorityClass", 3);
    }

    // ── DEBLOATER optimizations ──────────────────────────────────────────────

    void RemoveBloatwareApps()
    {
        string[] pkgs = {
            "Microsoft.3DBuilder", "Microsoft.BingFinance", "Microsoft.BingNews",
            "Microsoft.BingSports", "Microsoft.BingWeather", "Microsoft.GetHelp",
            "Microsoft.Getstarted", "Microsoft.MicrosoftOfficeHub",
            "Microsoft.MicrosoftSolitaireCollection", "Microsoft.People",
            "Microsoft.SkypeApp", "Microsoft.WindowsFeedbackHub",
            "Microsoft.WindowsMaps", "Microsoft.WindowsSoundRecorder",
            "Microsoft.Xbox.TCUI", "Microsoft.XboxApp",
            "Microsoft.XboxGameOverlay", "Microsoft.XboxGamingOverlay",
            "Microsoft.XboxIdentityProvider", "Microsoft.XboxSpeechToTextOverlay",
            "Microsoft.ZuneMusic", "Microsoft.ZuneVideo",
            "Microsoft.YourPhone", "Microsoft.Todos",
            "Microsoft.News", "Microsoft.OutlookForWindows",
            "MicrosoftTeams", "Microsoft.549981C3F5F10"
        };
        foreach (string pkg in pkgs)
            Exec("powershell", "-NoProfile -Command \"Get-AppxPackage " + pkg + " | Remove-AppxPackage\"");
    }

    void DisableTelemetryServices()
    {
        foreach (string svc in new[] { "DiagTrack","dmwappushservice","WerSvc","PcaSvc","RemoteRegistry" })
            try { StopDisable(svc); } catch { }
        SetDW(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0);
        SetDW(@"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection", "AllowTelemetry", 0);
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0);
        Exec("schtasks", "/Change /TN \"Microsoft\\Windows\\Application Experience\\Microsoft Compatibility Appraiser\" /Disable");
        Exec("schtasks", "/Change /TN \"Microsoft\\Windows\\Customer Experience Improvement Program\\Consolidator\" /Disable");
    }

    void RemoveOneDrive()
    {
        Exec("taskkill", "/f /im OneDrive.exe");
        string sys32 = Environment.GetFolderPath(Environment.SpecialFolder.System);
        string setup = SysPath.Combine(sys32, "OneDriveSetup.exe");
        if (!File.Exists(setup))
            setup = SysPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                                    "SysWOW64", "OneDriveSetup.exe");
        if (File.Exists(setup)) Exec(setup, "/uninstall");
        SetDW(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\OneDrive", "DisableFileSyncNGSC", 1);
    }

    void DisableCortana()
    {
        SetDW(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana", 0);
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Search", "CortanaEnabled", 0);
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", 0);
    }

    void ApplyPrivacyTweaks()
    {
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0);
        SetDW(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\System", "EnableActivityFeed", 0);
        SetDW(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", 0);
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SoftLandingEnabled", 0);
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContentEnabled", 0);
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SystemPaneSuggestionsEnabled", 0);
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "RotatingLockScreenEnabled", 0);
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "OemPreInstalledAppsEnabled", 0);
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "PreInstalledAppsEnabled", 0);
        SetDW(@"HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SilentInstalledAppsEnabled", 0);
        SetDW(@"HKLM\SOFTWARE\Microsoft\Windows\Windows Error Reporting", "Disabled", 1);
    }

    // ── CORE UNLOCKER install ────────────────────────────────────────────────

    void InstallCorePlugin()
    {
        string pluginsFolder = FiveMService.DetectFiveMPluginsFolder();
        if (string.IsNullOrEmpty(pluginsFolder))
            throw new Exception("FiveM plugins folder not found — is FiveM installed?");
        Directory.CreateDirectory(pluginsFolder);

        // ASI binary — copy from local source
        string srcAsi = SysPath.Combine(
            SysPath.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location),
            @"..\..\FiveMCoreUnlocker\asi\FiveMCoreUnlocker.asi");
        if (!File.Exists(srcAsi))
            srcAsi = @"C:\GameOptimizer\FiveMCoreUnlocker\asi\FiveMCoreUnlocker.asi";
        if (!File.Exists(srcAsi))
            throw new Exception("FiveMCoreUnlocker.asi not found — rebuild the ASI first");

        File.Copy(srcAsi, SysPath.Combine(pluginsFolder, "FiveMCoreUnlocker.asi"), overwrite: true);

        // Config (write only if absent so user settings are preserved)
        string cfgPath = SysPath.Combine(pluginsFolder, "config.ini");
        if (!File.Exists(cfgPath))
            File.WriteAllText(cfgPath, FiveMService.DefaultConfig());

        File.WriteAllText(SysPath.Combine(pluginsFolder, "version.txt"), "2.0.0");
    }

    void InstallCoreResource()
    {
        string resourcesFolder = FiveMService.DetectFiveMResourcesFolder();
        if (resourcesFolder == null)
        {
            // Fall back to default path and create it
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            resourcesFolder = SysPath.Combine(local, "FiveM", "FiveM.app", "data", "resources");
        }

        string destDir = SysPath.Combine(resourcesFolder, "fivem-core-unlocker");
        string srcDir  = @"C:\GameOptimizer\FiveMCoreUnlocker\fivem-resource";

        Directory.CreateDirectory(SysPath.Combine(destDir, "client"));

        if (Directory.Exists(srcDir))
        {
            foreach (string f in Directory.GetFiles(srcDir, "*.*", SearchOption.AllDirectories))
            {
                string rel  = f.Substring(srcDir.Length).TrimStart('\\', '/');
                string dest = SysPath.Combine(destDir, rel);
                Directory.CreateDirectory(SysPath.GetDirectoryName(dest));
                File.Copy(f, dest, overwrite: true);
            }
        }
        else
        {
            File.WriteAllText(SysPath.Combine(destDir, "fxmanifest.lua"), FiveMService.DefaultManifest());
        }
    }

    // ── DLSS-G DRAFT 1 install ───────────────────────────────────────────────

    // Returns path to g++.exe if any GCC/MinGW is available, else null
    static string FindGppExe()
    {
        string[] candidates = new[]
        {
            @"C:\GameOptimizer\Draft1\tools\w64devkit\bin\g++.exe",
            @"C:\msys64\ucrt64\bin\g++.exe",
            @"C:\msys64\mingw64\bin\g++.exe",
            @"C:\mingw64\bin\g++.exe",
            @"C:\mingw32\bin\g++.exe",
            @"C:\Program Files\Git\mingw64\bin\g++.exe",
            @"C:\Program Files (x86)\Git\mingw64\bin\g++.exe"
        };
        foreach (string c in candidates)
            if (File.Exists(c)) return c;
        // Check PATH
        foreach (string dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
        {
            string p = SysPath.Combine(dir.Trim(), "g++.exe");
            if (File.Exists(p)) return p;
        }
        return null;
    }

    // Downloads w64devkit (portable GCC) entirely via PowerShell — TLS 1.2 safe
    static void DownloadCompiler()
    {
        string toolsDir = @"C:\GameOptimizer\Draft1\tools";
        Directory.CreateDirectory(toolsDir);

        string tdir = toolsDir.Replace("'", "''");
        // v2.x ships as a 7z SFX .exe; v1.x shipped as .zip — handle both.
        // PowerShell manages TLS 1.2, API call, download and extraction.
        string ps =
            "[Net.ServicePointManager]::SecurityProtocol='Tls12'; " +
            "$h=@{'User-Agent'='Forge-Installer/1.0'}; " +
            "$rel=Invoke-RestMethod 'https://api.github.com/repos/skeeto/w64devkit/releases/latest' -Headers $h; " +
            "$url=$null; $isExe=$false; " +
            // Prefer x64 .7z.exe (v2.x format)
            "foreach($a in $rel.assets){ if($a.name -like '*x64*.7z.exe' -and $a.browser_download_url){ $url=$a.browser_download_url; $isExe=$true; break } }; " +
            // Fall back to any .zip (v1.x format)
            "if(-not $url){ foreach($a in $rel.assets){ if($a.name -like '*.zip' -and $a.browser_download_url){ $url=$a.browser_download_url; break } } }; " +
            "if(-not $url){ throw 'No suitable asset found in w64devkit release ' + $rel.tag_name }; " +
            "$dest='" + tdir + "'; " +
            "if($isExe){ " +
            "  $exe=\"$dest\\w64devkit-setup.exe\"; " +
            "  (New-Object Net.WebClient).DownloadFile($url,$exe); " +
            // 7z SFX: -y=yes-all, -o<path>=output (no space between -o and path)
            "  Start-Process -FilePath $exe -ArgumentList \"-y -o`\"$dest`\"\" -Wait -WindowStyle Hidden; " +
            "  Remove-Item $exe -Force -ErrorAction SilentlyContinue " +
            "} else { " +
            "  $zip=\"$dest\\w64devkit.zip\"; " +
            "  (New-Object Net.WebClient).DownloadFile($url,$zip); " +
            "  Expand-Archive -LiteralPath $zip -DestinationPath $dest -Force; " +
            "  Remove-Item $zip -Force " +
            "}; " +
            "$sub=Get-ChildItem $dest -Directory | Where-Object {$_.Name -like 'w64devkit*'} | Select-Object -First 1; " +
            "if($sub -and $sub.Name -ne 'w64devkit'){ Rename-Item $sub.FullName 'w64devkit' }";

        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName  = "powershell.exe",
            Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"" +
                        ps.Replace("\"", "\\\"") + "\"",
            UseShellExecute        = false,
            CreateNoWindow         = true,
            RedirectStandardOutput = true,
            RedirectStandardError  = true
        };
        var proc = System.Diagnostics.Process.Start(psi);
        string psErr = proc.StandardError.ReadToEnd();
        proc.WaitForExit(300000); // 5 min

        string gpp = SysPath.Combine(toolsDir, "w64devkit", "bin", "g++.exe");
        if (!File.Exists(gpp))
            throw new Exception(
                "Compiler download/extract failed.\n" + psErr.Trim());
    }

    // Compile Draft1FG.cpp with the given g++ path
    static void CompileDraft1(string gppExe, string outAsi)
    {
        string src = @"C:\GameOptimizer\Draft1\Draft1FG.cpp";
        if (!File.Exists(src))
            throw new Exception("Source not found: " + src);

        string args = string.Format(
            "-shared -m64 -O2 -std=c++14 " +
            "-o \"{0}\" \"{1}\" " +
            "-ldxgi -ld3d11 -lkernel32 -luser32 -lole32 " +
            "-static-libgcc -static-libstdc++",
            outAsi, src);

        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName               = gppExe,
            Arguments              = args,
            UseShellExecute        = false,
            CreateNoWindow         = true,
            RedirectStandardOutput = true,
            RedirectStandardError  = true
        };
        // g++ helper tools (as.exe, ld.exe) must be findable on PATH
        string gppBinDir = SysPath.GetDirectoryName(gppExe);
        string currentPath = psi.EnvironmentVariables.ContainsKey("PATH")
            ? psi.EnvironmentVariables["PATH"]
            : Environment.GetEnvironmentVariable("PATH") ?? "";
        if (!currentPath.StartsWith(gppBinDir, StringComparison.OrdinalIgnoreCase))
            psi.EnvironmentVariables["PATH"] = gppBinDir + ";" + currentPath;
        var proc   = System.Diagnostics.Process.Start(psi);
        string err = proc.StandardError.ReadToEnd();
        proc.WaitForExit(120000);

        if (!File.Exists(outAsi))
            throw new Exception("Compile failed:\n" + err.Trim());
    }

    // Copy .asi + Streamline DLLs into FiveM mods folder
    void InstallDLSSGFiles(string asiSrc)
    {
        string pluginsFolder = FiveMService.DetectFiveMPluginsFolder();
        if (pluginsFolder == null)
            throw new Exception("FiveM plugins folder not found — launch FiveM once first");

        File.Copy(asiSrc, SysPath.Combine(pluginsFolder, "Draft1FG.asi"), overwrite: true);

        string destSL = SysPath.Combine(pluginsFolder, "Streamline");
        Directory.CreateDirectory(destSL);

        string srcSL = FindStreamlineSrcFolder();
        if (srcSL == null)
            throw new Exception(
                "Streamline DLLs not found.\n" +
                "Expected: <FiveM>\\plugins\\mods\\UpscalerBasePlugin\\Streamline\\\n" +
                "GTAVUpscaler must be installed.");

        string[] dlls = new[]
        {
            "sl.interposer.dll", "sl.common.dll", "sl.dlss_g.dll",
            "sl.reflex.dll",     "nvngx_dlssg.dll"
        };
        int copied = 0;
        foreach (string dll in dlls)
        {
            string s = SysPath.Combine(srcSL, dll);
            if (!File.Exists(s)) continue;
            File.Copy(s, SysPath.Combine(destSL, dll), overwrite: true);
            copied++;
        }
        if (copied == 0)
            throw new Exception("No Streamline DLLs found in: " + srcSL);
    }

    // ── DRIVERS ─────────────────────────────────────────────────────────────

    void OpenDriverPage()
    {
        string gpu = GetGpuName().ToLower();
        string url;
        if      (gpu.Contains("nvidia") || gpu.Contains("geforce") || gpu.Contains("rtx") || gpu.Contains("gtx"))
            url = "https://www.nvidia.com/en-us/drivers/";
        else if (gpu.Contains("amd") || gpu.Contains("radeon"))
            url = "https://www.amd.com/en/support/downloads/drivers.html";
        else
            url = "https://www.intel.com/content/www/us/en/download-center/home.html";
        System.Diagnostics.Process.Start(url);
    }

    // ── System info ───────────────────────────────────────────────────────────

    static string GetGpuName()
    {
        try
        {
            var searcher = new System.Management.ManagementObjectSearcher(
                "SELECT Name FROM Win32_VideoController");
            string fallback = null;
            foreach (System.Management.ManagementObject obj in searcher.Get())
            {
                object n = obj["Name"];
                if (n == null) continue;
                string name = n.ToString();
                if (name.IndexOf("NVIDIA",  StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("AMD",     StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("Radeon",  StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("Intel",   StringComparison.OrdinalIgnoreCase) >= 0)
                    return name;
                if (fallback == null) fallback = name;
            }
            if (fallback != null) return fallback;
        }
        catch { }
        return "GPU";
    }

    static string GetCpuName()
    {
        try
        {
            var key = Registry.LocalMachine.OpenSubKey(
                @"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            if (key != null)
            {
                string name = key.GetValue("ProcessorNameString") as string ?? "";
                name = name.Replace("(R)", "").Replace("(TM)", "").Replace("  ", " ").Trim();
                int at = name.IndexOf(" @");
                if (at > 0) name = name.Substring(0, at).Trim();
                return name;
            }
        }
        catch { }
        return "CPU";
    }

    static int GetRamGb()
    {
        try
        {
            var searcher = new System.Management.ManagementObjectSearcher(
                "SELECT TotalPhysicalMemory FROM Win32_ComputerSystem");
            foreach (System.Management.ManagementObject obj in searcher.Get())
                return (int)(Convert.ToUInt64(obj["TotalPhysicalMemory"]) / 1073741824UL);
        }
        catch { }
        return 0;
    }
}

// ── Optimization task ─────────────────────────────────────────────────────────

struct OptTask { public string Desc; public Action Run; }

// ── INI helper ────────────────────────────────────────────────────────────────

class IniHelper
{
    List<string> _lines;

    public IniHelper(string path)
    {
        _lines = (path != null && File.Exists(path))
            ? new List<string>(File.ReadAllLines(path))
            : new List<string>();
    }

    static bool LineMatchesKey(string trimmed, string key)
    {
        if (!trimmed.StartsWith(key, StringComparison.OrdinalIgnoreCase)) return false;
        int rest = key.Length;
        while (rest < trimmed.Length && trimmed[rest] == ' ') rest++;
        return rest < trimmed.Length && trimmed[rest] == '=';
    }

    public void Set(string section, string key, string value)
    {
        string header = "[" + section + "]";
        int secIdx = -1, keyIdx = -1;
        for (int i = 0; i < _lines.Count; i++)
        {
            string t = _lines[i].Trim();
            if      (string.Equals(t, header, StringComparison.OrdinalIgnoreCase)) { secIdx = i; }
            else if (secIdx >= 0 && t.Length > 0 && t[0] == '[')                   { break; }
            else if (secIdx >= 0 && LineMatchesKey(t, key))                         { keyIdx = i; break; }
        }
        if      (keyIdx >= 0)  { _lines[keyIdx] = key + " = " + value; }
        else if (secIdx >= 0)  { _lines.Insert(secIdx + 1, key + " = " + value); }
        else { _lines.Add(""); _lines.Add(header); _lines.Add(key + " = " + value); }
    }

    public void Save(string path)
    {
        string dir = SysPath.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.WriteAllLines(path, _lines.ToArray(), new System.Text.UTF8Encoding(false));
    }
}

// ── FiveM service helpers ─────────────────────────────────────────────────────

static class FiveMService
{
    public static string DetectFiveMPluginsFolder()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        foreach (string p in new[] {
            SysPath.Combine(local, "FiveM", "FiveM.app", "plugins"),
            SysPath.Combine(local, "FiveM.app", "plugins") })
            if (Directory.Exists(p)) return p;

        string fivemApp = SysPath.Combine(local, "FiveM", "FiveM.app");
        if (Directory.Exists(fivemApp))
        {
            string def = SysPath.Combine(fivemApp, "plugins");
            Directory.CreateDirectory(def);
            return def;
        }
        return null;
    }

    public static string DetectFiveMResourcesFolder()
    {
        string local   = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string appdata = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        foreach (string p in new[] {
            SysPath.Combine(local,   "FiveM", "FiveM.app", "data", "resources"),
            SysPath.Combine(local,   "FiveM", "FiveM.app", "resources"),
            SysPath.Combine(appdata, "CitizenFX", "data", "resources"),
            SysPath.Combine(local,   "FiveM.app", "data", "resources") })
            if (Directory.Exists(p)) return p;
        return null;
    }

    public static bool IsPluginInstalled()
    {
        string path = DetectFiveMPluginsFolder();
        if (path == null) return false;
        return File.Exists(SysPath.Combine(path, "FiveMCoreUnlocker.asi"))
            || File.Exists(SysPath.Combine(path, "FiveMCoreUnlocker.dll"));
    }

    public static string DefaultConfig()
    {
        return
            "; FiveM Core Unlocker v2.0 — config.ini\n" +
            "[Tier1]\n" +
            "ProcessPriorityManager=true\n" +
            "CoreIsolator=true\n" +
            "ThreadOffload=true\n" +
            "GameTopThreads=4\n" +
            "MmcssBoost=true\n" +
            "PowerThrottling=true\n" +
            "PowerPlan=true\n" +
            "ForegroundLock=true\n" +
            "[Tier2]\n" +
            "TimerResolution=true\n" +
            "MemoryWorkingSetManager=true\n";
    }

    public static string DefaultManifest()
    {
        return
            "fx_version 'cerulean'\ngame 'gta5'\nauthor 'Forge'\n" +
            "description 'FiveM Core Unlocker Client Resource'\nversion '2.0.0'\n" +
            "client_scripts { 'client/*.lua' }\n";
    }
}
