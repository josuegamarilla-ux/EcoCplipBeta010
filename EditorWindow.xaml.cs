using System;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace EcoClipsPro
{
    public partial class EditorWindow : Window
    {
        private readonly string _projectId;
        private bool _loaded, _closing, _canClose;

        public EditorWindow(string projectId)
        {
            InitializeComponent();
            _projectId = projectId;
            var work = SystemParameters.WorkArea;
            Width = Math.Min(1280, work.Width * 0.95);
            Height = Math.Min(760, work.Height * 0.95);
            Closed += (_, __) => webView.Dispose();
            InitializeAsync();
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
                webView.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = false;
                webView.CoreWebView2.Settings.IsZoomControlEnabled = false;

                webView.CoreWebView2.WebMessageReceived += (_, args) =>
                {
                    string? msg = null;
                    try { msg = args.TryGetWebMessageAsString(); } catch { }
                    
                    if (msg == "backToHome") Dispatcher.BeginInvoke(new Action(() => { _canClose = true; Close(); }));
                    else if (msg == "ready") _loaded = true;
                    else if (msg != null && msg.StartsWith("openEditor:")) // «Nuevo proyecto» desde el editor
                    {
                        _loaded = false;
                        webView.CoreWebView2.Navigate(EditorUrl(msg.Substring("openEditor:".Length)));
                    }
                };

                webView.CoreWebView2.Navigate(EditorUrl(_projectId));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al iniciar WebView2: " + ex.Message);
                _canClose = true;
            }
        }

        static string EditorUrl(string id) => "https://app.example/editor.html?id=" + Uri.EscapeDataString(id ?? "");

        // Al cerrar con la X, primero se guarda el proyecto
        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_canClose && _loaded)
            {
                e.Cancel = true;
                if (!_closing) { _closing = true; SaveAndClose(); }
            }
            base.OnClosing(e);
        }

        async void SaveAndClose()
        {
            try
            {
                await webView.CoreWebView2.ExecuteScriptAsync("showHome()"); // guarda y envía "backToHome"
                await Task.Delay(8000);                                       // por si la página no responde
            }
            catch (Exception) { }
            if (!_canClose) { _canClose = true; Close(); }
        }
    }
}