using System;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Media.Imaging;
using AForge.Video;
using AForge.Video.DirectShow;
using ZXing;
using ZXing.Windows.Compatibility;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace CameraTray;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<string> _history = new();
    private FilterInfoCollection? _videoDevices;
    private VideoCaptureDevice? _videoSource;
    private readonly IBarcodeReader<Bitmap> _barcodeReader;
    private DateTime _lastDecodeTime = DateTime.MinValue;
    private string? _lastCode;
    private bool _isDecoding;
    private readonly NotifyIcon _trayIcon;
    private readonly ContextMenuStrip _trayMenu;
    private bool _exitRequested;

    public MainWindow()
    {
        InitializeComponent();

        HistoryList.ItemsSource = _history;
        _barcodeReader = new BarcodeReader
        {
            AutoRotate = true,
            Options = new ZXing.Common.DecodingOptions
            {
                TryHarder = true,
                TryInverted = true,
                PossibleFormats = new[]
                {
                    BarcodeFormat.QR_CODE,
                    // BarcodeFormat.CODE_128,
                    // BarcodeFormat.CODE_39,
                    // BarcodeFormat.EAN_13,
                    // BarcodeFormat.EAN_8,
                    // BarcodeFormat.UPC_A,
                    // BarcodeFormat.UPC_E,
                    // BarcodeFormat.ITF,
                    // BarcodeFormat.DATA_MATRIX,
                    // BarcodeFormat.PDF_417
                }
            }
        };


        _trayMenu = BuildTrayMenu();
        _trayIcon = new NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Visible = true,
            Text = "Camera Tray Scanner",
            ContextMenuStrip = _trayMenu
        };
        _trayIcon.DoubleClick += (_, _) => ShowFromTray();

        Loaded += (_, _) => RefreshCameras();
        StateChanged += (_, _) =>
        {
            if (WindowState == WindowState.Minimized)
            {
                HideToTray();
            }
        };
    }

    private ContextMenuStrip BuildTrayMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("显示", null, (_, _) => ShowFromTray());
        menu.Items.Add("开始", null, (_, _) => Dispatcher.Invoke(StartCamera));
        menu.Items.Add("停止", null, (_, _) => Dispatcher.Invoke(StopCamera));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => Dispatcher.Invoke(() =>
        {
            _exitRequested = true;
            Close();
        }));
        return menu;
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e) => RefreshCameras();

    private void RefreshCameras()
    {
        try
        {
            _videoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);
            CameraCombo.Items.Clear();
            foreach (FilterInfo device in _videoDevices)
            {
                CameraCombo.Items.Add(device.Name);
            }

            if (CameraCombo.Items.Count > 0)
            {
                CameraCombo.SelectedIndex = 0;
                StatusText.Text = "选择摄像头后点击开始";
                StartButton.IsEnabled = true;
            }
            else
            {
                StatusText.Text = "未找到摄像头";
                StartButton.IsEnabled = false;
            }
        }
        catch (Exception ex)
        {
            StatusText.Text = "枚举摄像头失败";
            MessageBox.Show(this, ex.Message, "摄像头错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void StartButton_Click(object sender, RoutedEventArgs e) => StartCamera();

    private void StartCamera()
    {
        if (_videoDevices == null || _videoDevices.Count == 0)
        {
            RefreshCameras();
            if (_videoDevices == null || _videoDevices.Count == 0)
            {
                return;
            }
        }

        if (CameraCombo.SelectedIndex < 0)
        {
            StatusText.Text = "请选择摄像头";
            return;
        }

        StopCamera();

        var device = _videoDevices[CameraCombo.SelectedIndex];
        _videoSource = new VideoCaptureDevice(device.MonikerString);
        // Prefer highest available resolution for clearer QR/barcode decoding
        if (_videoSource.VideoCapabilities?.Length > 0)
        {
            var best = _videoSource.VideoCapabilities
                .OrderByDescending(c => c.FrameSize.Width * c.FrameSize.Height)
                .First();
            _videoSource.VideoResolution = best;
        }
        _videoSource.NewFrame += VideoSourceOnNewFrame;
        _videoSource.Start();

        StartButton.IsEnabled = false;
        StopButton.IsEnabled = true;
        StatusText.Text = "摄像头已启动";
    }

    private void StopButton_Click(object sender, RoutedEventArgs e) => StopCamera();

    private void StopCamera()
    {
        if (_videoSource != null)
        {
            _videoSource.NewFrame -= VideoSourceOnNewFrame;
            if (_videoSource.IsRunning)
            {
                _videoSource.SignalToStop();
                _videoSource.WaitForStop();
            }
            _videoSource = null;
        }

        Dispatcher.Invoke(() =>
        {
            StartButton.IsEnabled = CameraCombo.Items.Count > 0;
            StopButton.IsEnabled = false;
            StatusText.Text = "已停止";
        });
    }

    private void VideoSourceOnNewFrame(object sender, NewFrameEventArgs eventArgs)
    {
        if (_isDecoding)
        {
            return;
        }

        _isDecoding = true;
        try
        {
            using var bitmap = (Bitmap)eventArgs.Frame.Clone();
            var now = DateTime.UtcNow;

            if (!Dispatcher.HasShutdownStarted && !Dispatcher.HasShutdownFinished)
            {
                using var previewBitmap = (Bitmap)bitmap.Clone();
                var previewImage = ToBitmapImage(previewBitmap);
                _ = Dispatcher.InvokeAsync(() => PreviewImage.Source = previewImage);
            }

            if (now - _lastDecodeTime < TimeSpan.FromMilliseconds(150))
            {
                return;
            }

            var text = DecodeBitmap(bitmap);
            if (text != null)
            {
                HandleDetectedCode(text, now);
            }
        }
        catch(Exception ex)
        {
            Console.WriteLine($"Decode error: {ex}");
            // 忽略单帧异常，避免打断解码循环
        }
        finally
        {
            _isDecoding = false;
        }
    }

    private string? DecodeBitmap(Bitmap bitmap)
    {
        try
        {
            var managedResult = _barcodeReader.Decode(bitmap);
            if (managedResult != null && !string.IsNullOrWhiteSpace(managedResult.Text))
            {
                return managedResult.Text;
            }
        }
        catch
        {
            
            // ignored
        }

        return null;
    }

    private void HandleDetectedCode(string text, DateTime timestampUtc)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var avoidDuplicates = false;
        if (!Dispatcher.HasShutdownStarted && !Dispatcher.HasShutdownFinished)
        {
            Dispatcher.Invoke(() => avoidDuplicates = AvoidDuplicatesCheck.IsChecked == true);
        }

        if (avoidDuplicates && _lastCode == text && timestampUtc - _lastDecodeTime < TimeSpan.FromSeconds(2))
        {
            return;
        }

        _lastCode = text;
        _lastDecodeTime = timestampUtc;

        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished)
        {
            return;
        }

        _ = Dispatcher.InvokeAsync(() =>
        {
            LastCodeText.Text = text;
            _history.Insert(0, text);
            while (_history.Count > 50)
            {
                _history.RemoveAt(_history.Count - 1);
            }

            StatusText.Text = "扫码成功";

            var shouldPaste = AutoPasteCheck.IsChecked == true;
            var shouldCopy = AutoCopyCheck.IsChecked == true || shouldPaste;
            if (shouldCopy)
            {
                try { System.Windows.Clipboard.SetText(text); } catch { /* clipboard busy */ }
            }

            if (shouldPaste)
            {
                try { SendKeys.SendWait("^v"); } catch { /* ignore if focus not ready */ }
            }

            if (PlaySoundCheck.IsChecked == true)
            {
                SystemSounds.Asterisk.Play();
            }

            try
            {
                if (!IsVisible || WindowState == WindowState.Minimized)
                {
                    _trayIcon.ShowBalloonTip(1000, "扫码成功", text.Length > 60 ? text[..60] + "..." : text, ToolTipIcon.Info);
                }
            }
            catch { /* ignore if tray disposed */ }
        });
    }

    private static BitmapImage ToBitmapImage(Bitmap bitmap)
    {
        using var memory = new MemoryStream();
        bitmap.Save(memory, ImageFormat.Bmp);
        memory.Position = 0;
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = memory;
        image.EndInit();
        image.Freeze();
        return image;
    }

    private void HideToTray()
    {
        Hide();
        ShowInTaskbar = false;
        _trayIcon.Visible = true;
    }

    private void ShowFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
        ShowInTaskbar = true;
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!_exitRequested && HideOnCloseCheck.IsChecked == true)
        {
            e.Cancel = true;
            HideToTray();
            _trayIcon.ShowBalloonTip(800, "仍在运行", "应用已最小化到托盘", ToolTipIcon.None);
            return;
        }

        StopCamera();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        base.OnClosing(e);
    }
}