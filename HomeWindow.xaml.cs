using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;

namespace EcoClipsPro
{
    public partial class HomeWindow : Window
    {
        private readonly TaskCompletionSource<bool> _ready = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task ReadyTask => _ready.Task;
        
        // Bandera para evitar que se abran 2 ventanas del editor
        private bool _isOpeningEditor = false;

        public HomeWindow()
        {
            InitializeComponent();
            SizeToScreen();

            // Mientras carga, la ventana está fuera de la pantalla (no oculta),
            // así WebView2 se crea con su tamaño real y puede dibujar.
            Left = -32000;
            Top = -32000;
            ShowInTaskbar = false;
            ShowActivated = false;

            // Al maximizar, Windows deja la ventana unos píxeles fuera de la pantalla
            StateChanged += (_, __) => RootGrid.Margin = new Thickness(WindowState == WindowState.Maximized ? 8 : 4);

            InitializeAsync();
        }

        void SizeToScreen()
        {
            var work = SystemParameters.WorkArea;
            Width = work.Width * 0.70;
            Height = work.Height * 0.70;
        }

        public void Reveal()
        {
            var work = SystemParameters.WorkArea;
            Left = work.Left + (work.Width - Width) / 2;
            Top = work.Top + (work.Height - Height) / 2;
            ShowInTaskbar = true;
            Activate();
        }

        // Esquinas redondeadas (Windows 11; en Windows 10 se ignora)
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            int round = 2; // DWMWCP_ROUND
            DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 33, ref round, sizeof(int));
        }

        async void InitializeAsync()
        {
            try
            {
                var userDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EcoClipsPro", "WebView2");
                var env = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
                await webView.EnsureCoreWebView2Async(env);

                string wwwrootPath = Path.Combine(AppContext.BaseDirectory, "wwwroot");
                webView.CoreWebView2.SetVirtualHostNameToFolderMapping("app.example", wwwrootPath, CoreWebView2HostResourceAccessKind.DenyCors);
                webView.CoreWebView2.Settings.IsWebMessageEnabled = true;
                // Permite arrastrar la ventana desde la barra superior del HTML
                webView.CoreWebView2.Settings.IsNonClientRegionSupportEnabled = true;
                webView.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = false; // F5, Ctrl+P…
                webView.CoreWebView2.Settings.IsZoomControlEnabled = false;

                webView.CoreWebView2.WebMessageReceived += (_, args) =>
                {
                    string? msg = null;
                    try { msg = args.TryGetWebMessageAsString(); } catch { }
                    if (string.IsNullOrEmpty(msg)) return;

                    Dispatcher.Invoke(() =>
                    {
                        if (msg == "minimize") WindowState = WindowState.Minimized;
                        else if (msg == "maximize") ToggleMax();
                        else if (msg == "close") Close();
                        else if (msg!.StartsWith("openEditor:"))
                        {
                            // Evitar doble clic accidental
                            if (_isOpeningEditor) return; 
                            _isOpeningEditor = true;
                            
                            var id = msg.Substring("openEditor:".Length);
                            OpenEditor(id);
                        }
                        else if (msg == "ready") _ready.TrySetResult(true);
                    });
                };

                webView.CoreWebView2.Navigate("https://app.example/home.html");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al iniciar WebView2: " + ex.Message);
                _ready.TrySetResult(false);
            }
        }

        void ToggleMax()
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        void OpenEditor(string projectId)
        {
            var editor = new EditorWindow(projectId);
            editor.Show();
            this.Hide();
            
            editor.Closed += (_, __) =>
            {
                // Restaurar la bandera cuando se cierre el editor
                _isOpeningEditor = false;
                
                this.Show();
                this.Activate();
                webView.CoreWebView2.ExecuteScriptAsync("if(typeof renderHome === 'function') renderHome();");
            };
        }
    }
}