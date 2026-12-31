using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;
// lo que hay que mirar antes de abrir, con un mensaje claro en vez de un error de Windows
static class Previo {
    static bool TieneMotor() { // en Windows 11 ya viene; en algunas PC con Windows 10, no
        const string c = @"Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}";
        foreach (RegistryKey r in new[] { Registry.LocalMachine, Registry.CurrentUser }) foreach (string b in new[] { @"SOFTWARE\WOW6432Node\", @"SOFTWARE\" })
            using (RegistryKey k = r.OpenSubKey(b + c)) { string v = k == null ? null : k.GetValue("pv") as string; if (!string.IsNullOrEmpty(v) && v != "0.0.0.0") return true; }
        return false;
    }
    public static bool Listo() {
        string d = Application.StartupPath;
        if (!File.Exists(Path.Combine(d, @"web\index.html")) || !File.Exists(Path.Combine(d, "Microsoft.Web.WebView2.Core.dll"))) {
            MessageBox.Show(Idi.T("Primero descomprimí el ZIP: clic derecho, \"Extraer todo\".\n\nDespués abrí Solapita.exe desde esa carpeta."), "Solapita"); return false; }
        if (Environment.OSVersion.Version.Build < 19041) { MessageBox.Show(Idi.T("Solapita necesita Windows 10 versión 2004 o más nuevo, o Windows 11."), "Solapita"); return false; }
        if (TieneMotor()) return true;
        if (MessageBox.Show(Idi.T("Falta WebView2, el motor web de Microsoft que usa Solapita.\n\nAceptá para abrir la descarga oficial. Instalalo y volvé a abrir Solapita."), "Solapita", MessageBoxButtons.OKCancel) == DialogResult.OK)
            Process.Start(new ProcessStartInfo("https://developer.microsoft.com/microsoft-edge/webview2/") { UseShellExecute = true });
        return false;
    }
}
