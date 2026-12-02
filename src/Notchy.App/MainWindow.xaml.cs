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
    private Storyboard? _surfaceStoryboard;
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
        _surfaceStoryboard?.Stop();

        int targetWidth = expanded ? ExpandedWidth : CompactWidth;
        int targetHeight = expanded ? ExpandedHeight : CompactHeight;

        // The HWND grows before the visual expands so the animated surface
        // always has room. When collapsing, shrink the HWND only after the
        // visual animation completes to avoid clipping the rounded edge.
        if (expanded)
        {
            ResizeAndCenter(ExpandedWidth, ExpandedHeight);
        }

        if (expanded)
        {
            Header.Visibility = Visibility.Collapsed;
            ExpandedPanel.Visibility = Visibility.Visible;
        }

        StateText.Text = expanded ? "QUICK GLANCE" : "AT A GLANCE";
        UpdateIslandShape(targetWidth, targetHeight);
        AnimateSurface(targetWidth, targetHeight, expanded);
    }

    private void UpdateIslandShape(int width, int height)
    {
        const double topRadius = 28;
        const double bottomRadius = 26;
        const double inverseDepth = 13;
        const double curve = 14;

        var figure = new PathFigure
        {
            StartPoint = new Windows.Foundation.Point(topRadius, 0),
            IsClosed = true
        };

        // Top-right inverse corner: the curve turns inward before meeting
        // the side wall, creating the concave shoulder of the notch.
        figure.Segments.Add(new LineSegment
        {
            Point = new Windows.Foundation.Point(width - topRadius, 0)
        });
        figure.Segments.Add(new BezierSegment
        {
            Point1 = new Windows.Foundation.Point(width - topRadius, topRadius - inverseDepth),
            Point2 = new Windows.Foundation.Point(width - inverseDepth, topRadius),
            Point3 = new Windows.Foundation.Point(width, topRadius)
        });

        figure.Segments.Add(new LineSegment
        {
            Point = new Windows.Foundation.Point(width, height - bottomRadius)
        });
        figure.Segments.Add(new BezierSegment
        {
            Point1 = new Windows.Foundation.Point(width, height - bottomRadius + curve),
            Point2 = new Windows.Foundation.Point(width - bottomRadius + curve, height),
            Point3 = new Windows.Foundation.Point(width - bottomRadius, height)
        });
        figure.Segments.Add(new LineSegment
        {
            Point = new Windows.Foundation.Point(bottomRadius, height)
        });
        figure.Segments.Add(new BezierSegment
        {
            Point1 = new Windows.Foundation.Point(bottomRadius - curve, height),
            Point2 = new Windows.Foundation.Point(0, height - bottomRadius + curve),
            Point3 = new Windows.Foundation.Point(0, height - bottomRadius)
        });
        figure.Segments.Add(new LineSegment
        {
            Point = new Windows.Foundation.Point(0, topRadius)
        });

        // Top-left inverse corner mirrors the right-hand shoulder.
        figure.Segments.Add(new BezierSegment
        {
            Point1 = new Windows.Foundation.Point(0, inverseDepth),
            Point2 = new Windows.Foundation.Point(topRadius - inverseDepth, 0),
            Point3 = new Windows.Foundation.Point(topRadius, 0)
        });

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        IslandShape.Data = geometry;
    }

    private void AnimateSurface(double width, double height, bool expanded)
    {
        const double durationMs = 360;

        double currentWidth = IslandSurface.Width;
        double currentHeight = IslandSurface.Height;

        if (double.IsNaN(currentWidth) || currentWidth <= 0)
        {
            currentWidth = CompactWidth;
        }

        if (double.IsNaN(currentHeight) || currentHeight <= 0)
        {
            currentHeight = CompactHeight;
        }

        var easing = new CubicEase
        {
            EasingMode = EasingMode.EaseInOut
        };

        var storyboard = new Storyboard();
        var widthAnimation = new DoubleAnimation
        {
            From = currentWidth,
            To = width,
            Duration = new Duration(TimeSpan.FromMilliseconds(durationMs)),
            EasingFunction = easing
        };
        Storyboard.SetTarget(widthAnimation, IslandSurface);
        Storyboard.SetTargetProperty(widthAnimation, "Width");
        storyboard.Children.Add(widthAnimation);

        var heightAnimation = new DoubleAnimation
        {
            From = currentHeight,
            To = height,
            Duration = new Duration(TimeSpan.FromMilliseconds(durationMs)),
            EasingFunction = easing
        };
        Storyboard.SetTarget(heightAnimation, IslandSurface);
        Storyboard.SetTargetProperty(heightAnimation, "Height");
        storyboard.Children.Add(heightAnimation);

        var opacityAnimation = new DoubleAnimation
        {
            From = expanded ? 0 : ExpandedPanel.Opacity,
            To = expanded ? 1 : 0,
            Duration = new Duration(TimeSpan.FromMilliseconds(expanded ? 260 : 150)),
            BeginTime = TimeSpan.FromMilliseconds(expanded ? 100 : 0),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(opacityAnimation, ExpandedPanel);
        Storyboard.SetTargetProperty(opacityAnimation, "Opacity");
        storyboard.Children.Add(opacityAnimation);

        storyboard.Completed += (_, _) =>
        {
            if (!expanded)
            {
                ExpandedPanel.Visibility = Visibility.Collapsed;
                Header.Visibility = Visibility.Visible;
                ResizeAndCenter(CompactWidth, CompactHeight);
            }
        };

        _surfaceStoryboard = storyboard;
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
