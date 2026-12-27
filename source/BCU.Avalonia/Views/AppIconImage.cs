using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using BCU.AvaloniaUI.Services;

namespace BCU.AvaloniaUI.Views
{
    /// <summary>
    ///     The icon of an application in a row. It is requested at its size times the display scale of the window, so
    ///     the bitmap has the pixels of the screen and is not stretched. While the bitmap is not there, and when the
    ///     application has no icon, <see cref="HasBitmap" /> is false and the row shows its letter tile.
    /// </summary>
    public sealed class AppIconImage : Image
    {
        public static readonly StyledProperty<string?> IconPathProperty =
            AvaloniaProperty.Register<AppIconImage, string?>(nameof(IconPath));

        public static readonly DirectProperty<AppIconImage, bool> HasBitmapProperty =
            AvaloniaProperty.RegisterDirect<AppIconImage, bool>(nameof(HasBitmap), x => x.HasBitmap);

        private bool _hasBitmap;
        private int _requestedPixels;
        private string? _requestedPath;
        private TopLevel? _topLevel;

        public AppIconImage()
        {
            Stretch = Stretch.Uniform;
            // The bitmap has the size of the control in pixels, so the drawing is one pixel to one pixel
            RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality);
        }

        /// <summary>The icon file with the index, as the uninstall data gives it. See <see cref="ApplicationIcons.Parse" />.</summary>
        public string? IconPath
        {
            get => GetValue(IconPathProperty);
            set => SetValue(IconPathProperty, value);
        }

        /// <summary>True while a bitmap of the icon is shown.</summary>
        public bool HasBitmap
        {
            get => _hasBitmap;
            private set => SetAndRaise(HasBitmapProperty, ref _hasBitmap, value);
        }

        /// <summary>The pixel size of the last request. 0 when none was made. A test reads it.</summary>
        public int RequestedPixels => _requestedPixels;

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            _topLevel = TopLevel.GetTopLevel(this);
            if (_topLevel != null) _topLevel.ScalingChanged += OnScalingChanged;
            Request();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            if (_topLevel != null) _topLevel.ScalingChanged -= OnScalingChanged;
            _topLevel = null;
            base.OnDetachedFromVisualTree(e);
        }

        private void OnScalingChanged(object? sender, EventArgs e) => Request();

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IconPathProperty || change.Property == WidthProperty) Request();
        }

        private void Request()
        {
            var path = IconPath;
            var size = Width;
            if (_topLevel == null || string.IsNullOrEmpty(path) || double.IsNaN(size) || size <= 0)
            {
                _requestedPath = null;
                Source = null;
                HasBitmap = false;
                return;
            }

            var pixels = ApplicationIcons.PixelSize(size, _topLevel.RenderScaling);
            if (pixels == _requestedPixels && path == _requestedPath) return;

            // The bitmap of another application or of another size does not stay while the new one loads
            if (path != _requestedPath)
            {
                Source = null;
                HasBitmap = false;
            }
            _requestedPixels = pixels;
            _requestedPath = path;
            Task.Run(() => ApplicationIcons.Get(path, pixels)).ContinueWith(task =>
            {
                // The row can have another application or another size by now: only the answer to the last request counts
                Dispatcher.UIThread.Post(() =>
                {
                    if (path != _requestedPath || pixels != _requestedPixels) return;
                    var bitmap = task.IsCompletedSuccessfully ? task.Result : null;
                    Source = bitmap;
                    HasBitmap = bitmap != null;
                });
            }, TaskScheduler.Default);
        }
    }
}
