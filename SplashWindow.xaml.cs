using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace EcoClipsPro
{
    public partial class SplashWindow : Window
    {
        public SplashWindow()
        {
            InitializeComponent();
            SizeToScreen();
            LoadBackgroundImage();
        }

        void SizeToScreen()
        {
            var work = SystemParameters.WorkArea;
            double targetW = work.Width * 0.60;
            double aspect = 1308.0 / 862.0;
            double targetH = targetW / aspect;
            double maxH = work.Height * 0.80;
            if (targetH > maxH)
            {
                targetH = maxH;
                targetW = targetH * aspect;
            }
            Width = targetW;
            Height = targetH;
        }

        void LoadBackgroundImage()
        {
            try
            {
                string wwwrootPath = Path.Combine(AppContext.BaseDirectory, "wwwroot");
                string imgPath = Path.Combine(wwwrootPath, "assets", "img", "inicio-img-01.png");
                if (File.Exists(imgPath))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(imgPath, UriKind.Absolute);
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    bmp.Freeze();
                    bgImage.Source = bmp;
                }
            }
            catch { }
        }
    }
}