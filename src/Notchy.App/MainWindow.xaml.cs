using System;
using System.Collections.Generic;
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

    private const double EarRadius = 32.0;
    private const double CompactNotchWidth = 152.0;
    private const double ExpandedNotchWidth = 516.0;
    private const int CompactHeight = 54;
    private const int ExpandedHeight = 300;
    private const int ShapeAnimationDurationMs = 260;

    private readonly DispatcherTimer _collapseTimer;
    private readonly DispatcherTimer _clockTimer;
    private readonly DispatcherTimer _shapeAnimationTimer;
    private DateTime _shapeAnimationStartedAt;
    private double _shapeAnimationStartWidth;
    private double _shapeAnimationStartHeight;
    private double _shapeAnimationTargetWidth;
    private double _shapeAnimationTargetHeight;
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

        _shapeAnimationTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };
        _shapeAnimationTimer.Tick += (_, _) => UpdateShapeAnimation();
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

        // Disable DWM's native rounded-window clipping so it cannot
        // round off the custom SVG-style upper ear silhouette.
        const int DwmwaWindowCornerPreference = 33;
        const int DwmwcpDoNotRound = 1;
        int cornerPreference = DwmwcpDoNotRound;
        DwmSetWindowAttribute(
            hwnd,
            DwmwaWindowCornerPreference,
            ref cornerPreference,
            sizeof(int));

        // Remove the native DWM outline; the notch is drawn only by IslandShape.
        const int DwmwaBorderColor = 34;
        int noBorderColor = unchecked((int)0xFFFFFFFE); // DWMWA_COLOR_NONE
        DwmSetWindowAttribute(
            hwnd,
            DwmwaBorderColor,
            ref noBorderColor,
            sizeof(int));

        IslandSurface.Width = CompactNotchWidth + (EarRadius * 2);
        IslandSurface.Height = CompactHeight;
        StateText.Visibility = Visibility.Collapsed;
        UpdateIslandShape(CompactNotchWidth, CompactHeight);
        ResizeAndCenter(
            (int)Math.Round(CompactNotchWidth + (EarRadius * 2)),
            CompactHeight);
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
        if (_isExpanded == expanded) return;
        _isExpanded = expanded;
        double targetNotchWidth = expanded ? ExpandedNotchWidth : CompactNotchWidth;
        double targetWindowWidth = targetNotchWidth + (EarRadius * 2);
        double targetHeight = expanded ? ExpandedHeight : CompactHeight;
        Header.Visibility = expanded ? Visibility.Collapsed : Visibility.Visible;
        ExpandedPanel.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
        ExpandedPanel.Opacity = expanded ? 1 : 0;
        StateText.Visibility = Visibility.Collapsed;
        AnimateSurface(targetWindowWidth, targetHeight);
    }

    private void UpdateIslandShape(double notchWidth, double surfaceHeight)
    {
        // notchWidth is the body width from drawNotch(), excluding both ears.
        double surfaceWidth = notchWidth + (EarRadius * 2);
        double centerX = surfaceWidth / 2.0;
        double leftX = centerX - (notchWidth / 2.0);
        double rightX = centerX + (notchWidth / 2.0);
        double topY = 0.0;
        double bottomY = topY + surfaceHeight;
        const double bottomRadius = 28.0;

        var figure = new PathFigure
        {
            StartPoint = new Windows.Foundation.Point(leftX - EarRadius, topY),
            IsClosed = true,
            IsFilled = true
        };
        figure.Segments.Add(new QuadraticBezierSegment
        {
            Point1 = new Windows.Foundation.Point(leftX, topY),
            Point2 = new Windows.Foundation.Point(leftX, topY + EarRadius)
        });
        figure.Segments.Add(new LineSegment
        {
            Point = new Windows.Foundation.Point(leftX, bottomY - bottomRadius)
        });
        figure.Segments.Add(new QuadraticBezierSegment
        {
            Point1 = new Windows.Foundation.Point(leftX, bottomY),
            Point2 = new Windows.Foundation.Point(leftX + bottomRadius, bottomY)
        });
        figure.Segments.Add(new LineSegment
        {
            Point = new Windows.Foundation.Point(rightX - bottomRadius, bottomY)
        });
        figure.Segments.Add(new QuadraticBezierSegment
        {
            Point1 = new Windows.Foundation.Point(rightX, bottomY),
            Point2 = new Windows.Foundation.Point(rightX, bottomY - bottomRadius)
        });
        figure.Segments.Add(new LineSegment
        {
            Point = new Windows.Foundation.Point(rightX, topY + EarRadius)
        });
        figure.Segments.Add(new QuadraticBezierSegment
        {
            Point1 = new Windows.Foundation.Point(rightX, topY),
            Point2 = new Windows.Foundation.Point(rightX + EarRadius, topY)
        });

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        IslandShape.Stretch = Stretch.None;
        IslandShape.Width = surfaceWidth;
        IslandShape.Height = surfaceHeight;
        IslandShape.Data = geometry;
    }

    private void AnimateSurface(double targetWidth, double targetHeight)
    {
        _shapeAnimationTimer.Stop();
        _shapeAnimationStartWidth = IslandSurface.Width;
        _shapeAnimationStartHeight = IslandSurface.Height;
        _shapeAnimationTargetWidth = targetWidth;
        _shapeAnimationTargetHeight = targetHeight;
        _shapeAnimationStartedAt = DateTime.UtcNow;
        _shapeAnimationTimer.Start();
    }

    private void UpdateShapeAnimation()
    {
        double elapsed = (DateTime.UtcNow - _shapeAnimationStartedAt).TotalMilliseconds;
        double progress = Math.Clamp(elapsed / ShapeAnimationDurationMs, 0.0, 1.0);
        double eased = 1.0 - Math.Pow(1.0 - progress, 3.0);
        double width = _shapeAnimationStartWidth
            + ((_shapeAnimationTargetWidth - _shapeAnimationStartWidth) * eased);
        double height = _shapeAnimationStartHeight
            + ((_shapeAnimationTargetHeight - _shapeAnimationStartHeight) * eased);

        IslandSurface.Width = width;
        IslandSurface.Height = height;
        UpdateIslandShape(width - (EarRadius * 2), height);
        ResizeAndCenter((int)Math.Round(width), (int)Math.Round(height));

        if (progress >= 1.0)
        {
            _shapeAnimationTimer.Stop();
            IslandSurface.Width = _shapeAnimationTargetWidth;
            IslandSurface.Height = _shapeAnimationTargetHeight;
            UpdateIslandShape(_shapeAnimationTargetWidth - (EarRadius * 2), _shapeAnimationTargetHeight);
            ResizeAndCenter(
                (int)Math.Round(_shapeAnimationTargetWidth),
                (int)Math.Round(_shapeAnimationTargetHeight));
        }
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

        // Clip the native HWND to the same silhouette drawn by IslandShape.
        // Without this, transparent XAML backgrounds can still leave a
        // rectangular WinUI window surface visible on some Windows builds.
        ApplyWindowRegion(hwnd, width, height);
    }

    private static void ApplyWindowRegion(IntPtr hwnd, int width, int height)
    {
        if (width <= (EarRadius * 2) || height <= 0)
        {
            return;
        }

        double leftX = EarRadius;
        double rightX = width - EarRadius;
        double bottomY = height;
        const double bottomRadius = 28.0;
        const int curveSteps = 16;
        var points = new List<NativePoint>(curveSteps * 4 + 8);

        AddPoint(points, 0, 0);
        AddQuadratic(points, 0, 0, leftX, 0, leftX, EarRadius, curveSteps);
        AddPoint(points, leftX, bottomY - bottomRadius);
        AddQuadratic(points, leftX, bottomY - bottomRadius, leftX, bottomY,
            leftX + bottomRadius, bottomY, curveSteps);
        AddPoint(points, rightX - bottomRadius, bottomY);
        AddQuadratic(points, rightX - bottomRadius, bottomY, rightX, bottomY,
            rightX, bottomY - bottomRadius, curveSteps);
        AddPoint(points, rightX, EarRadius);
        AddQuadratic(points, rightX, EarRadius, rightX, 0, width, 0, curveSteps);

        NativePoint[] polygon = points.ToArray();
        IntPtr region = CreatePolygonRgn(polygon, polygon.Length, 2); // WINDING
        if (region == IntPtr.Zero)
        {
            return;
        }

        // SetWindowRgn takes ownership of the HRGN when it succeeds.
        if (SetWindowRgn(hwnd, region, true) == 0)
        {
            DeleteObject(region);
        }
    }

    private static void AddPoint(List<NativePoint> points, double x, double y)
    {
        points.Add(new NativePoint
        {
            X = (int)Math.Round(x),
            Y = (int)Math.Round(y)
        });
    }

    private static void AddQuadratic(
        List<NativePoint> points,
        double x0, double y0,
        double x1, double y1,
        double x2, double y2,
        int steps)
    {
        for (int i = 1; i <= steps; i++)
        {
            double t = (double)i / steps;
            double oneMinusT = 1.0 - t;
            double x = (oneMinusT * oneMinusT * x0)
                + (2.0 * oneMinusT * t * x1)
                + (t * t * x2);
            double y = (oneMinusT * oneMinusT * y0)
                + (2.0 * oneMinusT * t * y1)
                + (t * t * y2);
            AddPoint(points, x, y);
        }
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

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreatePolygonRgn(
        [In] NativePoint[] points,
        int pointCount,
        int fillMode);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool redraw);

    [DllImport("gdi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr hObject);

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
