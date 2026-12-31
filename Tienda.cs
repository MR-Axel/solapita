using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Windows.ApplicationModel;
// Lo distinto cuando viene de Microsoft Store: ahí Windows se ocupa de actualizar, del arranque y de dónde van los datos
static class Tienda {
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetCurrentPackageFullName(ref int n, StringBuilder b);
    static bool Mirar() { try { int n = 0; return GetCurrentPackageFullName(ref n, null) != 15700; } catch (Exception) { return false; } }
    public static readonly bool Es = Mirar();
    // aparte, para no cargar estas clases de Windows si no hace falta
    public static string Datos(string deAntes) {
        string d = Path.Combine(Windows.Storage.ApplicationData.Current.LocalFolder.Path, "Solapita");
        if (!Directory.Exists(d) && Directory.Exists(deAntes)) try { Copiar(deAntes, d); } catch (IOException) { } // trae las notas de la versión en ZIP, sin tocarlas
        return d;
    }
    static void Copiar(string de, string a) {
        Directory.CreateDirectory(a); foreach (string f in Directory.GetFiles(de)) File.Copy(f, Path.Combine(a, Path.GetFileName(f)), true);
        foreach (string c in Directory.GetDirectories(de)) { string n = Path.GetFileName(c); if (n != "web" && n != "pagina") Copiar(c, Path.Combine(a, n)); }
    }
    static Task<R> Tarea<R>(Windows.Foundation.IAsyncOperation<R> o) {
        TaskCompletionSource<R> t = new TaskCompletionSource<R>();
        o.Completed = delegate(Windows.Foundation.IAsyncOperation<R> x, Windows.Foundation.AsyncStatus e) { try { if (e == Windows.Foundation.AsyncStatus.Completed) t.TrySetResult(x.GetResults()); else t.TrySetException(x.ErrorCode ?? new Exception("cancelado")); } catch (Exception y) { t.TrySetException(y); } };
        return t.Task;
    }
    public static bool Prendido;
    static bool Si(StartupTaskState s) { return Prendido = s == StartupTaskState.Enabled || s == StartupTaskState.EnabledByPolicy; }
    public static async Task Leer() { Si((await Tarea(StartupTask.GetAsync("Solapita"))).State); }
    // false si la persona lo apagó desde Windows: solo se puede volver a prender desde ahí
    public static async Task<bool> Arrancar(bool si) {
        StartupTask t = await Tarea(StartupTask.GetAsync("Solapita")); if (!si) { t.Disable(); Prendido = false; return true; }
        return Si(await Tarea(t.RequestEnableAsync()));
    }
}
