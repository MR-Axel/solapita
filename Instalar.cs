using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;
[assembly: AssemblyTitle("Instalador de Solapita")]
static class Instalar {
    [STAThread]
    static int Main(string[] a) {
        bool callado = a.Length > 0 && a[0] == "/S";
        try {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Solapita"), exe = Path.Combine(d, "Solapita.exe");
            foreach (Process p in Process.GetProcessesByName("Solapita")) { p.Kill(); p.WaitForExit(5000); }
            System.Threading.Thread.Sleep(800);
            using (ZipArchive z = new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("solapita.zip")))
                foreach (ZipArchiveEntry e in z.Entries) { string f = Path.Combine(d, e.FullName); Directory.CreateDirectory(Path.GetDirectoryName(f)); e.ExtractToFile(f, true); }
            dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic l = s.CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Solapita.lnk")); l.TargetPath = exe; l.WorkingDirectory = d; l.Save();
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Solapita")) {
                k.SetValue("DisplayName", "Solapita"); k.SetValue("DisplayVersion", "1.11"); k.SetValue("DisplayIcon", exe); k.SetValue("InstallLocation", d);
                k.SetValue("UninstallString", "\"" + exe + "\" --desinstalar"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); }
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) k.SetValue("Solapita", "\"" + exe + "\"");
            Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = d, UseShellExecute = true });
            if (!callado) MessageBox.Show("Listo. Solapita ya está en el escritorio y arranca con Windows.\n\nPara traerla al frente: Ctrl+Alt+B.", "Solapita");
            return 0;
        } catch (Exception x) { if (!callado) MessageBox.Show("No se pudo instalar:\n" + x.Message, "Solapita"); else Console.Error.WriteLine(x); return 1; }
    }
}
