using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace DesktopGadget;

public class TimeZoneItem
{
    public string DisplayName   { get; set; } = "";
    public string WindowsZoneId { get; set; } = "";
    public override string ToString() => DisplayName;
}

public partial class MainWindow : Window
{
    const int WM_MOUSEACTIVATE = 0x0021;
    const int MA_NOACTIVATE    = 3;

    private readonly DispatcherTimer _timer;
    private TimeZoneInfo _region1Zone = TimeZoneInfo.Utc;
    private TimeZoneInfo _region2Zone = TimeZoneInfo.Utc;

    private static readonly List<TimeZoneItem> TimeZones =
    [
        new() { DisplayName = "Honolulu       (UTC-10:00)", WindowsZoneId = "Hawaiian Standard Time"              },
        new() { DisplayName = "Anchorage      (UTC-09:00)", WindowsZoneId = "Alaskan Standard Time"               },
        new() { DisplayName = "Los Angeles    (UTC-08:00)", WindowsZoneId = "Pacific Standard Time"               },
        new() { DisplayName = "Vancouver      (UTC-08:00)", WindowsZoneId = "Pacific Standard Time"               },
        new() { DisplayName = "Denver         (UTC-07:00)", WindowsZoneId = "Mountain Standard Time"              },
        new() { DisplayName = "Mexico City    (UTC-06:00)", WindowsZoneId = "Central Standard Time (Mexico)"      },
        new() { DisplayName = "Chicago        (UTC-06:00)", WindowsZoneId = "Central Standard Time"               },
        new() { DisplayName = "New York       (UTC-05:00)", WindowsZoneId = "Eastern Standard Time"               },
        new() { DisplayName = "Toronto        (UTC-05:00)", WindowsZoneId = "Eastern Standard Time"               },
        new() { DisplayName = "Halifax        (UTC-04:00)", WindowsZoneId = "Atlantic Standard Time"              },
        new() { DisplayName = "São Paulo      (UTC-03:00)", WindowsZoneId = "E. South America Standard Time"      },
        new() { DisplayName = "Buenos Aires   (UTC-03:00)", WindowsZoneId = "Argentina Standard Time"             },
        new() { DisplayName = "Noronha        (UTC-02:00)", WindowsZoneId = "UTC-02"                              },
        new() { DisplayName = "Azores         (UTC-01:00)", WindowsZoneId = "Azores Standard Time"               },
        new() { DisplayName = "London         (UTC+00:00)", WindowsZoneId = "GMT Standard Time"                   },
        new() { DisplayName = "Lagos          (UTC+01:00)", WindowsZoneId = "W. Central Africa Standard Time"     },
        new() { DisplayName = "Paris          (UTC+01:00)", WindowsZoneId = "Romance Standard Time"               },
        new() { DisplayName = "Berlin         (UTC+01:00)", WindowsZoneId = "W. Europe Standard Time"             },
        new() { DisplayName = "Cairo          (UTC+02:00)", WindowsZoneId = "Egypt Standard Time"                 },
        new() { DisplayName = "Johannesburg   (UTC+02:00)", WindowsZoneId = "South Africa Standard Time"          },
        new() { DisplayName = "Helsinki       (UTC+02:00)", WindowsZoneId = "FLE Standard Time"                   },
        new() { DisplayName = "Istanbul       (UTC+03:00)", WindowsZoneId = "Turkey Standard Time"                },
        new() { DisplayName = "Moscow         (UTC+03:00)", WindowsZoneId = "Russian Standard Time"               },
        new() { DisplayName = "Nairobi        (UTC+03:00)", WindowsZoneId = "E. Africa Standard Time"             },
        new() { DisplayName = "Tehran         (UTC+03:30)", WindowsZoneId = "Iran Standard Time"                  },
        new() { DisplayName = "Dubai          (UTC+04:00)", WindowsZoneId = "Arabian Standard Time"               },
        new() { DisplayName = "Karachi        (UTC+05:00)", WindowsZoneId = "Pakistan Standard Time"              },
        new() { DisplayName = "Mumbai         (UTC+05:30)", WindowsZoneId = "India Standard Time"                 },
        new() { DisplayName = "Kathmandu      (UTC+05:45)", WindowsZoneId = "Nepal Standard Time"                 },
        new() { DisplayName = "Dhaka          (UTC+06:00)", WindowsZoneId = "Bangladesh Standard Time"            },
        new() { DisplayName = "Yangon         (UTC+06:30)", WindowsZoneId = "Myanmar Standard Time"               },
        new() { DisplayName = "Bangkok        (UTC+07:00)", WindowsZoneId = "SE Asia Standard Time"               },
        new() { DisplayName = "Singapore      (UTC+08:00)", WindowsZoneId = "Singapore Standard Time"             },
        new() { DisplayName = "Seoul          (UTC+09:00)", WindowsZoneId = "Korea Standard Time"                 },
        new() { DisplayName = "Tokyo          (UTC+09:00)", WindowsZoneId = "Tokyo Standard Time"                 },
        new() { DisplayName = "Adelaide       (UTC+09:30)", WindowsZoneId = "Cen. Australia Standard Time"        },
        new() { DisplayName = "Sydney         (UTC+10:00)", WindowsZoneId = "AUS Eastern Standard Time"           },
        new() { DisplayName = "Auckland       (UTC+12:00)", WindowsZoneId = "New Zealand Standard Time"           },
    ];

    public MainWindow()
    {
        InitializeComponent();

        Left = SystemParameters.WorkArea.Right - Width - 20;
        Top  = SystemParameters.WorkArea.Bottom - Height - 20;

        LocalCityText.Text = "📍 " + GetLocalCityName();

        // 기본값: New York / London
        SelectZone(Region1SearchBox, Region1Popup, ref _region1Zone, TimeZones[7]);
        SelectZone(Region2SearchBox, Region2Popup, ref _region2Zone, TimeZones[14]);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => UpdateDisplay();
        _timer.Start();
        UpdateDisplay();
    }

    // ── 검색 필터 ──────────────────────────────────────────

    private void Region1Search_TextChanged(object sender, TextChangedEventArgs e)
        => FilterList(Region1SearchBox, Region1Popup, Region1ListBox);

    private void Region2Search_TextChanged(object sender, TextChangedEventArgs e)
        => FilterList(Region2SearchBox, Region2Popup, Region2ListBox);

    private static void FilterList(TextBox searchBox, Popup popup, ListBox listBox)
    {
        var text = searchBox.Text.Trim();
        if (text.Length == 0) { popup.IsOpen = false; return; }

        var filtered = TimeZones
            .Where(z => z.DisplayName.Contains(text, StringComparison.OrdinalIgnoreCase))
            .ToList();

        listBox.ItemsSource = filtered;
        popup.IsOpen = filtered.Count > 0;
    }

    // ── 목록 클릭 ──────────────────────────────────────────

    private void Region1List_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (GetItemAtPoint(Region1ListBox, e.GetPosition(Region1ListBox)) is { } item)
        {
            SelectZone(Region1SearchBox, Region1Popup, ref _region1Zone, item);
            UpdateDisplay();
            e.Handled = true;
        }
    }

    private void Region2List_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (GetItemAtPoint(Region2ListBox, e.GetPosition(Region2ListBox)) is { } item)
        {
            SelectZone(Region2SearchBox, Region2Popup, ref _region2Zone, item);
            UpdateDisplay();
            e.Handled = true;
        }
    }

    // ── 키보드 ─────────────────────────────────────────────

    private void Region1Search_PreviewKeyDown(object sender, KeyEventArgs e)
        => HandleSearchKey(e, Region1Popup, Region1ListBox, Region1SearchBox, ref _region1Zone);

    private void Region2Search_PreviewKeyDown(object sender, KeyEventArgs e)
        => HandleSearchKey(e, Region2Popup, Region2ListBox, Region2SearchBox, ref _region2Zone);

    private void HandleSearchKey(KeyEventArgs e, Popup popup, ListBox listBox,
                                 TextBox searchBox, ref TimeZoneInfo zone)
    {
        if (e.Key == Key.Escape)
        {
            popup.IsOpen = false;
        }
        else if (e.Key == Key.Down && listBox.Items.Count > 0)
        {
            listBox.Focus();
            listBox.SelectedIndex = 0;
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && listBox.SelectedItem is TimeZoneItem item)
        {
            SelectZone(searchBox, popup, ref zone, item);
            UpdateDisplay();
            e.Handled = true;
        }
    }

    // ── 팝업 외부 클릭 시 닫기 ─────────────────────────────

    private void Window_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        ClosePopupIfOutside(Region1Popup, Region1SearchBox, Region1ListBox, e);
        ClosePopupIfOutside(Region2Popup, Region2SearchBox, Region2ListBox, e);
    }

    private static void ClosePopupIfOutside(Popup popup, TextBox searchBox,
                                             ListBox listBox, MouseButtonEventArgs e)
    {
        if (!popup.IsOpen) return;
        var clicked = e.OriginalSource as DependencyObject;
        if (!IsChildOf(clicked, searchBox) && !IsChildOf(clicked, listBox))
            popup.IsOpen = false;
    }

    private static bool IsChildOf(DependencyObject? child, DependencyObject parent)
    {
        while (child != null)
        {
            if (child == parent) return true;
            child = VisualTreeHelper.GetParent(child);
        }
        return false;
    }

    // ── 공통 유틸 ──────────────────────────────────────────

    private static void SelectZone(TextBox searchBox, Popup popup,
                                   ref TimeZoneInfo zone, TimeZoneItem item)
    {
        zone = FindZone(item.WindowsZoneId);
        searchBox.Text = item.DisplayName.Trim();
        popup.IsOpen = false;
    }

    private static TimeZoneInfo FindZone(string id)
    {
        try   { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch { return TimeZoneInfo.Utc; }
    }

    private static TimeZoneItem? GetItemAtPoint(ListBox listBox, Point point)
    {
        var el = listBox.InputHitTest(point) as DependencyObject;
        while (el != null)
        {
            if (el is ListBoxItem lbi && lbi.Content is TimeZoneItem item) return item;
            el = VisualTreeHelper.GetParent(el);
        }
        return null;
    }

    private void UpdateDisplay()
    {
        var now = DateTime.Now;
        LocalTimeText.Text = now.ToString("HH : mm : ss");
        LocalDateText.Text = now.ToString("yyyy-MM-dd");

        var r1 = TimeZoneInfo.ConvertTime(now, _region1Zone);
        Region1TimeText.Text = r1.ToString("HH : mm : ss");
        Region1DateText.Text = r1.ToString("yyyy-MM-dd");

        var r2 = TimeZoneInfo.ConvertTime(now, _region2Zone);
        Region2TimeText.Text = r2.ToString("HH : mm : ss");
        Region2DateText.Text = r2.ToString("yyyy-MM-dd");
    }

    private static string GetLocalCityName()
    {
        var name = TimeZoneInfo.Local.DisplayName;
        var idx  = name.LastIndexOf(')');
        return idx >= 0 && idx < name.Length - 1
            ? name[(idx + 2)..].Trim()
            : TimeZoneInfo.Local.StandardName;
    }

    // TextBox 클릭 시에만 창 활성화 허용, 나머지는 포커스 비활성화
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_MOUSEACTIVATE)
        {
            var pos = Mouse.GetPosition(this);
            var el  = InputHitTest(pos) as DependencyObject;
            while (el != null)
            {
                if (el is TextBox) return IntPtr.Zero; // TextBox: 활성화 허용
                el = VisualTreeHelper.GetParent(el);
            }
            handled = true;
            return new IntPtr(MA_NOACTIVATE); // 그 외: 포커스 비활성화
        }
        return IntPtr.Zero;
    }

    private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => DragMove();
    private void CloseButton_Click(object sender, RoutedEventArgs e)               => Close();
}
