using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace EcoClipsPro
{
    public partial class App : Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var splash = new SplashWindow();
            splash.Show();
            // Deja que el splash se dibuje antes de empezar a cargar el home
            await Dispatcher.Yield(DispatcherPriority.Background);

            var home = new HomeWindow();
            home.Show(); // se carga fuera de la pantalla

            // Si el home no avisa en 10 segundos, se muestra igual
            await Task.WhenAny(home.ReadyTask, Task.Delay(10000));

            home.Reveal();
            splash.Close();
        }
    }
}