using System;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using WinRT.Interop;

namespace Notchy.App;

public sealed partial class MainWindow : Window
{
    private const int GwlStyle = -16;
    private const int GwlExStyle = -20;

    private const long WsCaption = 0x00C00000L;
    private const long WsThickFrame = 0x00040000L;
    private const long WsMinimizeBox = 0x00020000L;
    private const long WsMaximizeBox = 0x00010000L;
    private const long WsSysMenu = 0x00080000L;
    private const long WsPopup = 0x80000000L;

    private const long WsExToolWindow = 0x00000080L;
    private const long WsExAppWindow = 0x00040000L;

    private const uint SwpNoActivate = 0x0010;
    private const uint SwpFrameChanged = 0x0020;
    private const uint SwpShowWindow = 0x0040;

    private const int SmCxScreen = 0;
    private static readonly IntPtr HwndTopmost = new(-1);

    private const int CompactWidth = 460;
    private const int CompactHeight = 54;
    private const int ExpandedWidth = 580;
    private const int ExpandedHeight = 300;

    private readonly DispatcherTimer _collapseTimer;
    private readonly DispatcherTimer _clockTimer;
    private bool _isExpanded;
    private bool _isPinned;

    public MainWindow()
    {
        InitializeComponent();
        Title = "Notchy";
        InitializePageNavigation();

        _collapseTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(420)
        };
        _collapseTimer.Tick += (_, _) =>
        {
            _collapseTimer.Stop();
            if (!_isPinned)
            {
                SetExpanded(false);
            }
        };

        _clockTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _clockTimer.Tick += (_, _) => UpdateClock();
        UpdateClock();
        _clockTimer.Start();
    }

    /// <summary>
    /// Configures a borderless, topmost classic notch centered on the primary display.
    /// </summary>
    public void ConfigureNotchWindow()
    {
        IntPtr hwnd = WindowNative.GetWindowHandle(this);
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        long style = GetWindowLongPtrW(hwnd, GwlStyle).ToInt64();
        style &= ~(WsCaption | WsThickFrame | WsMinimizeBox | WsMaximizeBox | WsSysMenu);
        style |= WsPopup;
        SetWindowLongPtrW(hwnd, GwlStyle, new IntPtr(style));

        long extendedStyle = GetWindowLongPtrW(hwnd, GwlExStyle).ToInt64();
        extendedStyle &= ~WsExAppWindow;
        extendedStyle |= WsExToolWindow;
        SetWindowLongPtrW(hwnd, GwlExStyle, new IntPtr(extendedStyle));

        var margins = new Margins
        {
            Left = -1,
            Right = -1,
            Top = -1,
            Bottom = -1
        };
        DwmExtendFrameIntoClientArea(hwnd, ref margins);

        // Ask DWM to antialias the native window corners. The XAML Path
        // supplies the larger visual radius; HRGN clipping is intentionally
        // avoided because it rasterizes the edge on integer pixels.
        const int DwmwaWindowCornerPreference = 33;
        const int DwmwcpRound = 2;
        int cornerPreference = DwmwcpRound;
        DwmSetWindowAttribute(
            hwnd,
            DwmwaWindowCornerPreference,
            ref cornerPreference,
            sizeof(int));

        UpdateIslandShape(CompactWidth, CompactHeight);
        ResizeAndCenter(CompactWidth, CompactHeight);
    }

    private void OnPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        _collapseTimer.Stop();
        SetExpanded(true);
    }

    private void OnPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (!_isPinned)
        {
            _collapseTimer.Stop();
            _collapseTimer.Start();
        }
    }

    private void OnHeaderTapped(object sender, TappedRoutedEventArgs e)
    {
        _collapseTimer.Stop();
        _isPinned = !_isPinned;
        PinButton.Content = _isPinned ? "Unpin" : "Keep open";
        InteractionHint.Text = _isPinned
            ? "Notchy will stay expanded until you unpin it"
            : "Hover to preview · click the header to keep open";

        if (_isPinned)
        {
            SetExpanded(true);
        }
        else
        {
            SetExpanded(false);
        }
    }

    private void OnPinClicked(object sender, RoutedEventArgs e)
    {
        _isPinned = !_isPinned;
        PinButton.Content = _isPinned ? "Unpin" : "Keep open";
        InteractionHint.Text = _isPinned
            ? "Notchy will stay expanded until you unpin it"
            : "Hover to preview · click the header to keep open";

        if (_isPinned)
        {
            _collapseTimer.Stop();
            SetExpanded(true);
        }
        else
        {
            SetExpanded(false);
        }
    }

    private void OnCollapseClicked(object sender, RoutedEventArgs e)
    {
        _isPinned = false;
        PinButton.Content = "Keep open";
        SetExpanded(false);
    }

    private void SetExpanded(bool expanded)
    {
        if (_isExpanded == expanded)
        {
            return;
        }

        _isExpanded = expanded;
        int targetWidth = expanded ? ExpandedWidth : CompactWidth;
        int targetHeight = expanded ? ExpandedHeight : CompactHeight;

        IslandSurface.Height = targetHeight;
        Header.Visibility = expanded ? Visibility.Collapsed : Visibility.Visible;
        ExpandedPanel.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
        UpdateIslandShape(targetWidth, targetHeight);
        ExpandedPanel.Opacity = expanded ? 1 : 0;
        StateText.Text = expanded ? "QUICK GLANCE" : "AT A GLANCE";

        ResizeAndCenter(targetWidth, targetHeight);
        AnimateSurface(targetWidth, targetHeight);
    }

    private void UpdateIslandShape(int width, int height)
    {
        // Geometry follows the user's SVG path (viewBox 0 0 320 44).
        // X is scaled to the window width; the top ear curves keep their
        // 12px / 26px profile while the side walls grow with expanded height.
        double sx = width / 320.0;
        double x72 = 72 * sx;
        double x84 = 84 * sx;
        double x96 = 96 * sx;
        double x224 = 224 * sx;
        double x236 = 236 * sx;
        double x248 = 248 * sx;

        const double topCurveEnd = 12;
        const double sideStart = 26;
        const double bottomInset = 6;
        const double bottomCornerRadius = 12;

        double bottomY = Math.Max(sideStart + bottomCornerRadius, height - bottomInset);
        double cornerStartY = bottomY - bottomCornerRadius;

        var figure = new PathFigure
        {
            StartPoint = new Windows.Foundation.Point(x72, 0),
            IsClosed = true
        };

        // Left inverse ear: Q 84 0 84 12, then a short vertical wall.
        figure.Segments.Add(new QuadraticBezierSegment
        {
            Point1 = new Windows.Foundation.Point(x84, 0),
            Point2 = new Windows.Foundation.Point(x84, topCurveEnd)
        });
        figure.Segments.Add(new LineSegment
        {
            Point = new Windows.Foundation.Point(x84, cornerStartY)
        });

        // Lower-left rounded transition into the bottom edge.
        figure.Segments.Add(new QuadraticBezierSegment
        {
            Point1 = new Windows.Foundation.Point(x84, bottomY),
            Point2 = new Windows.Foundation.Point(x96, bottomY)
        });
        figure.Segments.Add(new LineSegment
        {
            Point = new Windows.Foundation.Point(x224, bottomY)
        });

        // Mirrored lower-right rounded transition and side wall.
        figure.Segments.Add(new QuadraticBezierSegment
        {
            Point1 = new Windows.Foundation.Point(x236, bottomY),
            Point2 = new Windows.Foundation.Point(x236, cornerStartY)
        });
        figure.Segments.Add(new LineSegment
        {
            Point = new Windows.Foundation.Point(x236, sideStart)
        });

        figure.Segments.Add(new LineSegment
        {
            Point = new Windows.Foundation.Point(x236, topCurveEnd)
        });

        // Right inverse ear: Q 236 0 248 0.
        figure.Segments.Add(new QuadraticBezierSegment
        {
            Point1 = new Windows.Foundation.Point(x236, 0),
            Point2 = new Windows.Foundation.Point(x248, 0)
        });

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        IslandShape.Data = geometry;
    }

    private void AnimateSurface(double width, double height)
    {
        var storyboard = new Storyboard
        {
            Duration = new Duration(TimeSpan.FromMilliseconds(180))
        };
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };

        var widthAnimation = new DoubleAnimation
        {
            To = width,
            Duration = new Duration(TimeSpan.FromMilliseconds(180)),
            EasingFunction = easing
        };
        Storyboard.SetTarget(widthAnimation, IslandSurface);
        Storyboard.SetTargetProperty(widthAnimation, "Width");
        storyboard.Children.Add(widthAnimation);

        storyboard.Begin();
    }

    private void ResizeAndCenter(int width, int height)
    {
        IntPtr hwnd = WindowNative.GetWindowHandle(this);
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        int screenWidth = GetSystemMetrics(SmCxScreen);
        int left = Math.Max(0, (screenWidth - width) / 2);

        SetWindowPos(
            hwnd,
            HwndTopmost,
            left,
            0,
            width,
            height,
            SwpNoActivate | SwpFrameChanged | SwpShowWindow);
    }

    private void UpdateClock()
    {
        DateTime now = DateTime.Now;
        ClockText.Text = now.ToString("HH:mm");
        DateText.Text = now.ToString("dddd, d MMMM");
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins
    {
        public int Left;
        public int Right;
        public int Top;
        public int Bottom;
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtrW(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtrW(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int x,
        int y,
        int cx,
        int cy,
        uint uFlags);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hWnd, ref Margins pMarInset);

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd,
        int attribute,
        ref int attributeValue,
        int attributeSize);
}
