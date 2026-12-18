using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using DesktopIconManager.Interop;
using DesktopIconManager.Models;
using DesktopIconManager.Services;
using DesktopIconManager.ViewModels;
using Microsoft.Win32;

namespace DesktopIconManager.Views;

public partial class BoxWindow : Window
{
    private readonly DesktopBox _box;
    private readonly BoxManager _manager;
    private readonly ObservableCollection<IconViewModel> _icons = new();
    private Point _dragStart;
    private IconViewModel? _dragCandidate;
    private bool _suppressPersist;

    public BoxWindow(DesktopBox box, BoxManager manager)
    {
        InitializeComponent();
        _box = box;
        _manager = manager;

        IconsControl.ItemsSource = _icons;
        ApplyModel();
        SetOpacity(manager.Opacity);
        RefreshIcons();

        SourceInitialized += (_, _) =>
        {
            ApplyToolWindowStyle();
            var helper = new WindowInteropHelper(this);
            HwndSource.FromHwnd(helper.Handle)?.AddHook(WndProc);
        };
        LocationChanged += (_, _) => PersistPosition();
        SizeChanged += (_, _) => PersistSize();
        StateChanged += (_, _) => KeepVisibleOnShowDesktop();
    }

    public DesktopBox Box => _box;

    public void RefreshIcons()
    {
        _icons.Clear();
        foreach (var item in _box.Icons)
        {
            _icons.Add(new IconViewModel(item));
        }
    }

    public void RefreshTitle()
    {
        TitleText.Text = _box.Title;
    }

    public void SetOpacity(double value)
    {
        byte alpha = (byte)Math.Clamp(value * 255, 0, 255);
        RootBorder.Background = new SolidColorBrush(Color.FromArgb(alpha, 30, 30, 30));
    }

    /// <summary>
    /// Raises the box above other application windows.
    /// </summary>
    public void BringToFront()
    {
        var helper = new WindowInteropHelper(this);
        IntPtr hwnd = helper.Handle;

        // Move to the top of the z-order and activate so it is visible above the foreground app.
        NativeMethods.SetWindowPos(
            hwnd,
            NativeMethods.HWND_TOP,
            0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE);

        NativeMethods.BringWindowToTop(hwnd);
        NativeMethods.SetForegroundWindow(hwnd);
    }

    public void ApplyBoundsFromModel()
    {
        _suppressPersist = true;
        Left = _box.X;
        Top = _box.Y;
        Width = _box.Width;
        Height = _box.Height;
        _suppressPersist = false;
    }

    private void ApplyModel()
    {
        _suppressPersist = true;
        Left = _box.X;
        Top = _box.Y;
        Width = _box.Width;
        Height = _box.Height;
        TitleText.Text = _box.Title;
        _suppressPersist = false;
    }

    private void PersistPosition()
    {
        if (_suppressPersist)
        {
            return;
        }

        if (Math.Abs(_box.X - Left) < 0.5 && Math.Abs(_box.Y - Top) < 0.5)
        {
            return;
        }

        _box.X = Left;
        _box.Y = Top;
        _box.PositionCustomized = true;
        _manager.ScheduleSave();
    }

    private void PersistSize()
    {
        if (_suppressPersist)
        {
            return;
        }

        if (Math.Abs(_box.Width - Width) < 0.5 && Math.Abs(_box.Height - Height) < 0.5)
        {
            return;
        }

        _box.Width = Width;
        _box.Height = Height;
        _box.PositionCustomized = true;
        _manager.ScheduleSave();
    }

    private void ApplyToolWindowStyle()
    {
        var helper = new WindowInteropHelper(this);
        IntPtr hwnd = helper.Handle;
        IntPtr exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE);
        long value = exStyle.ToInt64() | NativeMethods.WS_EX_TOOLWINDOW;
        NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(value));
    }

    private void KeepVisibleOnShowDesktop()
    {
        if (WindowState == WindowState.Minimized)
        {
            // "Show Desktop" (Win+D) minimizes every window; keep this box on the desktop.
            Dispatcher.BeginInvoke(new Action(() => WindowState = WindowState.Normal));
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_SYSCOMMAND &&
            (wParam.ToInt64() & 0xFFF0) == NativeMethods.SC_MINIMIZE)
        {
            handled = true;
        }

        return IntPtr.Zero;
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1 && e.ButtonState == MouseButtonState.Pressed)
        {
            try
            {
                DragMove();
            }
            catch (InvalidOperationException)
            {
                // Ignore drag attempts that occur before the window is fully shown.
            }
        }
    }

    private void TitleText_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            e.Handled = true;
            RenameBox();
        }
    }

    private void RenameBox()
    {
        var prompt = new PromptWindow("Ubah Judul Box", "Judul:", _box.Title) { Owner = this };
        if (prompt.ShowDialog() != true)
        {
            return;
        }

        string title = prompt.ResponseText.Trim();
        if (string.IsNullOrEmpty(title) || string.Equals(title, _box.Title, StringComparison.Ordinal))
        {
            return;
        }

        if (_manager.RenameBox(_box, title, out string? error))
        {
            TitleText.Text = _box.Title;
            RefreshIcons();
        }
        else if (!string.IsNullOrEmpty(error))
        {
            MessageBox.Show(this, error, "Desktop Icon Manager", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void AddItem_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu();
        var fileItem = new MenuItem { Header = "Add File / Shortcut..." };
        fileItem.Click += (_, _) => AddFile();
        var folderItem = new MenuItem { Header = "Add Folder..." };
        folderItem.Click += (_, _) => AddFolder();
        menu.Items.Add(fileItem);
        menu.Items.Add(folderItem);

        if (sender is FrameworkElement element)
        {
            menu.PlacementTarget = element;
        }

        menu.IsOpen = true;
    }

    private void AddFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Pilih file atau shortcut",
            Filter = "Shortcut & Aplikasi|*.lnk;*.exe;*.url;*.bat;*.cmd|Semua file|*.*",
            Multiselect = true
        };

        if (dialog.ShowDialog(this) == true)
        {
            foreach (string file in dialog.FileNames)
            {
                AddPath(file);
            }
        }
    }

    private void AddFolder()
    {
        var dialog = new OpenFolderDialog { Title = "Pilih folder" };
        if (dialog.ShowDialog(this) == true)
        {
            AddPath(dialog.FolderName);
        }
    }

    private void AddPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        if (_box.Icons.Any(i => string.Equals(i.Path, path, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        _box.Icons.Add(new IconItem
        {
            Name = ShortcutService.GetDisplayName(path),
            Path = path
        });

        RefreshIcons();
        _manager.ScheduleSave();
    }

    private void DeleteBox_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(
            this,
            $"Hapus box \"{_box.Title}\"?\nItem di dalamnya tidak akan dihapus dari disk.",
            "Hapus Box",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            _manager.RemoveBox(_box);
        }
    }

    private void ResizeThumb_DragDelta(object sender, DragDeltaEventArgs e)
    {
        Width = Math.Max(MinWidth, ActualWidth + e.HorizontalChange);
        Height = Math.Max(MinHeight, ActualHeight + e.VerticalChange);
    }

    private void Icon_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement element || element.DataContext is not IconViewModel viewModel)
        {
            return;
        }

        if (e.ClickCount == 2)
        {
            e.Handled = true;
            _dragCandidate = null;
            Launch(viewModel);
            return;
        }

        _dragStart = e.GetPosition(this);
        _dragCandidate = viewModel;
        element.CaptureMouse();
        e.Handled = true;
    }

    private void Icon_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement element)
        {
            element.ReleaseMouseCapture();
        }

        _dragCandidate = null;
    }

    private void Icon_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _dragCandidate is null)
        {
            return;
        }

        Point position = e.GetPosition(this);
        if (Math.Abs(position.X - _dragStart.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(position.Y - _dragStart.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        var data = new IconDragData(_box.Id, _dragCandidate.Item);
        _dragCandidate = null;

        if (sender is FrameworkElement element)
        {
            element.ReleaseMouseCapture();
        }

        if (sender is DependencyObject source)
        {
            DragDrop.DoDragDrop(source, new DataObject(IconDragData.Format, data), DragDropEffects.Move);
        }
    }

    private void Box_DragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop) ||
            e.Data.GetDataPresent(IconDragData.Format))
        {
            e.Effects = DragDropEffects.Move;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }

        e.Handled = true;
    }

    private void Box_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop) &&
            e.Data.GetData(DataFormats.FileDrop) is string[] paths)
        {
            HandleFileDrop(paths);
            e.Handled = true;
            return;
        }

        if (e.Data.GetData(IconDragData.Format) is IconDragData data && data.SourceBoxId != _box.Id)
        {
            _manager.MoveIcon(data.SourceBoxId, _box.Id, data.Item);
        }

        e.Handled = true;
    }

    private void HandleFileDrop(string[] paths)
    {
        if (paths.Length == 0)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(_box.SourceFolder) && Directory.Exists(_box.SourceFolder))
        {
            bool movedAny = false;

            foreach (string path in paths)
            {
                try
                {
                    if (FileMoveService.MoveIntoFolder(path, _box.SourceFolder) is not null)
                    {
                        movedAny = true;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        this,
                        $"Gagal memindahkan {Path.GetFileName(path)}: {ex.Message}",
                        "Desktop Icon Manager",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }

            if (movedAny)
            {
                _box.Icons = DesktopScannerService.CollectFolderItems(_box.SourceFolder);
                RefreshIcons();
                _manager.ScheduleSave();
            }

            return;
        }

        foreach (string path in paths)
        {
            AddPath(path);
        }
    }

    private void IconOpen_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: IconViewModel viewModel })
        {
            Launch(viewModel);
        }
    }

    private void IconRemove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: IconViewModel viewModel })
        {
            _box.Icons.Remove(viewModel.Item);
            RefreshIcons();
            _manager.ScheduleSave();
        }
    }

    private void Launch(IconViewModel viewModel)
    {
        if (!ItemLauncher.TryOpen(viewModel.Item.Path, out string? error))
        {
            MessageBox.Show(
                this,
                error ?? "Item tidak tersedia.",
                "Desktop Icon Manager",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}
