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
        const double radius = 26;
        const double curve = 14;

        var figure = new PathFigure
        {
            StartPoint = new Windows.Foundation.Point(radius, 0),
            IsClosed = true
        };

        figure.Segments.Add(new LineSegment
        {
            Point = new Windows.Foundation.Point(width - radius, 0)
        });
        figure.Segments.Add(new BezierSegment
        {
            Point1 = new Windows.Foundation.Point(width - radius + curve, 0),
            Point2 = new Windows.Foundation.Point(width, radius - curve),
            Point3 = new Windows.Foundation.Point(width, radius)
        });
        figure.Segments.Add(new LineSegment
        {
            Point = new Windows.Foundation.Point(width, height - radius)
        });
        figure.Segments.Add(new BezierSegment
        {
            Point1 = new Windows.Foundation.Point(width, height - radius + curve),
            Point2 = new Windows.Foundation.Point(width - radius + curve, height),
            Point3 = new Windows.Foundation.Point(width - radius, height)
        });
        figure.Segments.Add(new LineSegment
        {
            Point = new Windows.Foundation.Point(radius, height)
        });
        figure.Segments.Add(new BezierSegment
        {
            Point1 = new Windows.Foundation.Point(radius - curve, height),
            Point2 = new Windows.Foundation.Point(0, height - radius + curve),
            Point3 = new Windows.Foundation.Point(0, height - radius)
        });
        figure.Segments.Add(new LineSegment
        {
            Point = new Windows.Foundation.Point(0, radius)
        });
        figure.Segments.Add(new BezierSegment
        {
            Point1 = new Windows.Foundation.Point(0, radius - curve),
            Point2 = new Windows.Foundation.Point(radius - curve, 0),
            Point3 = new Windows.Foundation.Point(radius, 0)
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

        // Clip the native HWND itself; a XAML Path alone cannot make the
        // WinUI window's rectangular surface transparent at its corners.
        IntPtr windowRegion = CreateRoundRectRgn(0, 0, width + 1, height + 1, 52, 52);
        if (windowRegion != IntPtr.Zero)
        {
            if (SetWindowRgn(hwnd, windowRegion, true) == 0)
            {
                DeleteObject(windowRegion);
            }
        }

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

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateRoundRectRgn(
        int left,
        int top,
        int right,
        int bottom,
        int ellipseWidth,
        int ellipseHeight);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool redraw);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hWnd, ref Margins pMarInset);
}
