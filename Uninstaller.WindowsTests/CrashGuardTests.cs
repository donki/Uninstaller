using Microsoft.Maui.Dispatching;
using SocShared;

namespace Uninstaller.WindowsTests;

/// <summary>
/// El gestor de excepciones comun (Mobile\Shared\CrashGuard.cs) en Windows, sobre el hilo de XAML de
/// verdad: lo que se lanza dentro de un despacho a la cola de WinUI cerraria el proceso con
/// 0xc000027b sin pasar por Application.UnhandledException; con CrashGuard se registra y la cola sigue.
/// (Sin CrashGuard estas pruebas tumbarian el proceso de pruebas: no hay prueba «sin».)
/// </summary>
[Collection("Windows")]
public sealed class CrashGuardTests
{
    public CrashGuardTests()
    {
        WinUIHost.Ensure();
        CrashGuard.GuardDispatchers();
    }

    private static string Marker() => "marca-" + Guid.NewGuid().ToString("N");

    /// <summary>El registro entero: al pasar de 256 KB lo anterior se aparta a crash.log.old.
    /// Se lee sin cerrar el paso a quien escribe (otro banco puede estar escribiendo en el mismo).</summary>
    private static string Log() =>
        string.Concat(new[] { CrashGuard.LogPath + ".old", CrashGuard.LogPath }.Select(Read));

    private static string Read(string path)
    {
        for (var i = 0; ; i++)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var reader = new StreamReader(stream);
                return reader.ReadToEnd();
            }
            catch (FileNotFoundException) { return ""; }
            catch (IOException) when (i < 20) { Thread.Sleep(10); }
        }
    }

    private static bool Logged(string text) => Log().Contains(text);

    private static void WaitLogged(string text)
    {
        for (var i = 0; i < 100 && !Logged(text); i++)
            Thread.Sleep(30);
        Assert.True(Logged(text), "No se ha registrado: " + text);
    }

    /// <summary>Espera a que el hilo de XAML atienda todo lo encolado antes (sigue vivo).</summary>
    private static void Drain() => Assert.Equal(1, WinUIHost.Run(() => 1));

    [Fact]
    public void Los_despachadores_de_MAUI_salen_envueltos_y_son_siempre_el_mismo()
    {
        CrashGuard.GuardDispatchers();   // repetirlo no envuelve dos veces
        Assert.IsType<CrashGuard.GuardedDispatcherProvider>(DispatcherProvider.Current);
        Assert.IsNotType<CrashGuard.GuardedDispatcherProvider>(((CrashGuard.GuardedDispatcherProvider)DispatcherProvider.Current).Inner);
        var (first, second, required) = WinUIHost.Run(() =>
        {
            var a = Dispatcher.GetForCurrentThread();
            var b = Dispatcher.GetForCurrentThread();
            return (a, b, a!.IsDispatchRequired);
        });
        Assert.IsType<CrashGuard.GuardedDispatcher>(first);
        Assert.Same(first, second);
        Assert.False(required);
        Assert.True(first!.IsDispatchRequired);   // desde el hilo de la prueba, si
        Assert.Null(Dispatcher.GetForCurrentThread());   // el hilo de la prueba no tiene cola
    }

    [Fact]
    public void Un_error_en_Dispatch_y_DispatchDelayed_se_registra_y_la_app_sigue()
    {
        var dispatcher = WinUIHost.Run(() => Dispatcher.GetForCurrentThread()!);
        var now = Marker();
        var later = Marker();
        var ran = 0;
        Assert.True(dispatcher.Dispatch(() => throw new InvalidOperationException(now)));
        Assert.True(dispatcher.Dispatch(() => Interlocked.Increment(ref ran)));
        Assert.True(dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(20), () => throw new InvalidOperationException(later)));
        WaitLogged(now);
        WaitLogged(later);
        Drain();
        Assert.Equal(1, ran);
        var log = Log();
        Assert.Contains("Dispatcher.Dispatch: System.InvalidOperationException", log);
        Assert.Contains("Dispatcher.DispatchDelayed: System.InvalidOperationException", log);
    }

    [Fact]
    public void Un_error_en_el_Tick_de_un_temporizador_se_registra_y_sigue_contando()
    {
        var dispatcher = WinUIHost.Run(() => Dispatcher.GetForCurrentThread()!);
        var marker = Marker();
        var ticks = 0;
        var timer = dispatcher.CreateTimer();
        Assert.IsType<CrashGuard.GuardedTimer>(timer);
        timer.Interval = TimeSpan.FromMilliseconds(15);
        timer.IsRepeating = true;
        Assert.True(timer.IsRepeating);
        Assert.Equal(TimeSpan.FromMilliseconds(15), timer.Interval);
        timer.Tick += (sender, _) =>
        {
            Assert.Same(timer, sender);
            if (Interlocked.Increment(ref ticks) == 1)
                throw new InvalidOperationException(marker);
        };
        WinUIHost.Run(() => { timer.Start(); return 0; });
        Assert.True(timer.IsRunning);
        WaitLogged(marker);
        for (var i = 0; i < 100 && Volatile.Read(ref ticks) < 3; i++)
            Thread.Sleep(15);
        WinUIHost.Run(() => { timer.Stop(); return 0; });
        Assert.False(timer.IsRunning);
        Assert.True(ticks >= 3);
        Assert.Contains("DispatcherTimer.Tick: System.InvalidOperationException", Log());
    }

    [Fact]
    public void TryEnqueueGuarded_y_BeginInvokeOnMainThread_registran_con_su_origen()
    {
        var queue = WinUIHost.Run(() => Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread());
        var marker = Marker();
        Assert.True(queue.TryEnqueueGuarded(() => throw new InvalidOperationException(marker), "Prueba: cola"));
        WaitLogged(marker);
        Assert.Contains("Prueba: cola: System.InvalidOperationException", Log());
        Assert.Throws<ArgumentNullException>(() => CrashGuard.TryEnqueueGuarded(null!, () => { }));

        // MainThread desde el propio hilo de XAML (su cola es la del hilo).
        var main = Marker();
        WinUIHost.Run(() => { CrashGuard.BeginInvokeOnMainThread(() => throw new InvalidOperationException(main)); return 0; });
        WaitLogged(main);
        Drain();
    }

    [Fact]
    public void Guard_ejecuta_la_accion_y_registra_lo_que_lance()
    {
        var ran = false;
        CrashGuard.Guard(() => ran = true, "x")();
        Assert.True(ran);
        var marker = Marker();
        CrashGuard.Guard(() => throw new FormatException(marker), "Prueba: guard")();   // no sale
        Assert.True(Logged(marker));
        Assert.Throws<ArgumentNullException>(() => CrashGuard.Guard(null!, "x"));
    }

    [Fact]
    public void Sin_mensajes_solo_tipo_HResult_y_pila()
    {
        Exception original;
        try
        {
            try { throw new FormatException("clave 'secreta-123'"); }
            catch (Exception inner) { throw new InvalidOperationException("otra 'secreta-123'", inner); }
        }
        catch (Exception ex) { original = ex; }
        var aggregate = new AggregateException(original, new ArgumentException("secreta-123"));
        var text = CrashGuard.Redact(aggregate);
        Assert.DoesNotContain("secreta-123", text);
        Assert.Contains("System.AggregateException (HResult 0x", text);
        Assert.Contains("---> System.InvalidOperationException", text);
        Assert.Contains("---> System.FormatException", text);
        Assert.Contains("---> System.ArgumentException", text);
        Assert.Contains(nameof(Sin_mensajes_solo_tipo_HResult_y_pila), text);   // la pila, si

        // Una cadena sin fin se corta a los 8 niveles.
        Exception deep = new Exception("0");
        for (var i = 1; i < 15; i++)
            deep = new Exception(i.ToString(), deep);
        Assert.Equal(8, CrashGuard.Redact(deep).Split('\n').Count(l => l.Contains("--->")));

        // Describe sigue la opcion; Log tambien.
        var redact = CrashGuard.RedactMessages;
        try
        {
            CrashGuard.RedactMessages = false;
            Assert.Contains("secreta-123", CrashGuard.Describe(original));
            CrashGuard.RedactMessages = true;
            Assert.DoesNotContain("secreta-123", CrashGuard.Describe(original));
            var marker = Marker();
            CrashGuard.Log(new InvalidOperationException(marker), "Prueba: sin mensaje");
            Assert.False(Logged(marker));
            Assert.True(Logged("Prueba: sin mensaje: System.InvalidOperationException"));
        }
        finally
        {
            CrashGuard.RedactMessages = redact;
        }
    }

    [Fact]
    public void Sin_Application_de_WinUI_no_engancha_y_si_falla_lo_apunta()
    {
        CrashGuard.HookWinUI(() => null);
        var marker = Marker();
        CrashGuard.HookWinUI(() => throw new InvalidOperationException(marker));
        Assert.True(Logged("CrashGuard.Install (Windows)"));
    }
}
