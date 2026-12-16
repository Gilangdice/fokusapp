using System;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace FokusApp.Views
{
    public partial class SplashWindow : Window
    {
        private bool _navigated;

        public SplashWindow()
        {
            InitializeComponent();
            Loaded += SplashWindow_Loaded;
        }

        private void SplashWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (Resources["IntroStoryboard"] is Storyboard sb)
            {
                sb.Begin();
            }

            var timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(2.4)
            };

            timer.Tick += (_, _) =>
            {
                timer.Stop();
                if (_navigated) return;
                _navigated = true;

                var loginWindow = new LoginWindow();
                Application.Current.MainWindow = loginWindow;
                loginWindow.Show();
                Close();
            };

            timer.Start();
        }
    }
}