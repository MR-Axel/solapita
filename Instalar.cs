using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;
[assembly: AssemblyTitle("Instalador de Solapita")]
static class Instalar {
    // en Windows 11 ya viene; en algunas PC con Windows 10, no
    static bool TieneMotor() {
        const string c = @"Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}";
        foreach (RegistryKey r in new[] { Registry.LocalMachine, Registry.CurrentUser }) foreach (string b in new[] { @"SOFTWARE\WOW6432Node\", @"SOFTWARE\" })
            using (RegistryKey k = r.OpenSubKey(b + c)) { string v = k == null ? null : k.GetValue("pv") as string; if (!string.IsNullOrEmpty(v) && v != "0.0.0.0") return true; }
        return false;
    }
    static string BajarMotor() {
        System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12; string f = Path.Combine(Path.GetTempPath(), "Solapita-" + Guid.NewGuid().ToString("N") + ".exe");
        using (System.Net.WebClient w = new System.Net.WebClient()) w.DownloadFile("https://go.microsoft.com/fwlink/p/?LinkId=2124703", f); return f;
    }
    [STAThread]
    static int Main(string[] a) {
        bool callado = a.Length > 0 && a[0] == "/S";
        if (Environment.OSVersion.Version.Build < 19041) { if (!callado) MessageBox.Show("Solapita necesita Windows 10 versión 2004 o más nuevo, o Windows 11.", "Solapita"); return 2; }
        try {
            if (!TieneMotor()) {
                if (!callado && MessageBox.Show("Falta WebView2, el motor web de Microsoft que usa Solapita.\n\n¿Lo bajo de Microsoft y lo instalo?", "Solapita", MessageBoxButtons.OKCancel) != DialogResult.OK) return 3;
                string b = BajarMotor(); using (Process p = Process.Start(new ProcessStartInfo(b, "/silent /install") { UseShellExecute = false })) p.WaitForExit(); try { File.Delete(b); } catch (IOException) { }
                if (!TieneMotor()) throw new Exception("No se pudo instalar WebView2. Bajalo de https://aka.ms/webview2 y probá de nuevo.");
            }
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Solapita"), exe = Path.Combine(d, "Solapita.exe");
            foreach (Process p in Process.GetProcessesByName("Solapita")) { p.Kill(); p.WaitForExit(5000); }
            System.Threading.Thread.Sleep(800);
            using (ZipArchive z = new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("solapita.zip")))
                foreach (ZipArchiveEntry e in z.Entries) { string f = Path.Combine(d, e.FullName); Directory.CreateDirectory(Path.GetDirectoryName(f)); e.ExtractToFile(f, true); }
            dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic l = s.CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Solapita.lnk")); l.TargetPath = exe; l.WorkingDirectory = d; l.Save();
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Solapita")) {
                k.SetValue("DisplayName", "Solapita"); k.SetValue("DisplayVersion", "1.13"); k.SetValue("DisplayIcon", exe); k.SetValue("InstallLocation", d);
                k.SetValue("UninstallString", "\"" + exe + "\" --desinstalar"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); }
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) k.SetValue("Solapita", "\"" + exe + "\"");
            Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = d, UseShellExecute = true });
            if (!callado) MessageBox.Show("Listo. Solapita ya está en el escritorio y arranca con Windows.\n\nPara traerla al frente: Ctrl+Alt+B.", "Solapita");
            return 0;
        } catch (Exception x) { if (!callado) MessageBox.Show("No se pudo instalar:\n" + x.Message, "Solapita"); else Console.Error.WriteLine(x); return 1; }
    }
}
