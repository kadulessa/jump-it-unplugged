// Jump IT Unplugged - Lenovo LOQ 15IAX9E (83ME)
// 1) Na bateria, se a RTX nao desligar sozinha, reinicia o servico da NVIDIA que a mantem acordada.
// 2) Apaga a luz do teclado quando a tela apaga e acende quando ela volta.
// Compila com o csc do .NET Framework 4 (C# 5): veja build.ps1.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Management;
using System.Reflection;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Jump IT Unplugged")]
[assembly: AssemblyProduct("Jump IT Unplugged")]
[assembly: AssemblyCompany("Jump IT")]

static class Util
{
    public const string Nome = "Jump IT Unplugged";
    public static readonly string Exe = Assembly.GetExecutingAssembly().Location;
    static readonly string arquivoLog = Path.Combine(Path.GetDirectoryName(Exe), "unplugged.log");
    static readonly object trava = new object();

    public static string ArquivoLog { get { return arquivoLog; } }

    public static void Log(string texto)
    {
        lock (trava)
        {
            try
            {
                var f = new FileInfo(arquivoLog);
                if (f.Exists && f.Length > 300000) f.Delete();
                File.AppendAllText(arquivoLog, DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss ") + texto + "\r\n", Encoding.UTF8);
            }
            catch { }
        }
    }

    public static int Rodar(string exe, string args)
    {
        var i = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true };
        using (var p = Process.Start(i)) { p.WaitForExit(30000); return p.HasExited ? p.ExitCode : -1; }
    }
}

static class Config
{
    const string Chave = @"Software\Jump IT\Unplugged";

    public static int Ler(string nome, int padrao)
    {
        using (var k = Registry.CurrentUser.OpenSubKey(Chave))
        {
            object v = k == null ? null : k.GetValue(nome);
            return v is int ? (int)v : padrao;
        }
    }

    public static void Gravar(string nome, int valor)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(Chave)) k.SetValue(nome, valor, RegistryValueKind.DWord);
    }

    // Marca que fomos nos que paramos o servico: se o programa for interrompido, ele e religado depois.
    public static bool ServicoParado
    {
        get { using (var k = Registry.LocalMachine.OpenSubKey(Chave)) return k != null && (k.GetValue("ServicoParado") as int? ?? 0) == 1; }
        set { using (var k = Registry.LocalMachine.CreateSubKey(Chave)) k.SetValue("ServicoParado", value ? 1 : 0, RegistryValueKind.DWord); }
    }
}

static class Notebook
{
    public static string Modelo()
    {
        using (var k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS"))
            return k == null ? "" : Convert.ToString(k.GetValue("SystemProductName"));
    }

    public static bool Compativel() { return Modelo().StartsWith("83ME", StringComparison.OrdinalIgnoreCase); }

    public static bool NaBateria() { return SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline; }

    // Gasto em watts; -1 quando nao esta na bateria ou nao deu para ler.
    public static double Watts()
    {
        try
        {
            using (var s = new ManagementObjectSearcher(@"root\WMI", "SELECT DischargeRate, PowerOnline FROM BatteryStatus"))
                foreach (ManagementObject o in s.Get())
                    using (o) if (!(bool)o["PowerOnline"]) return Convert.ToInt32(o["DischargeRate"]) / 1000.0;
        }
        catch { }
        return -1;
    }
}

static class Teclado
{
    public const int Apagada = 1, Minimo = 2, Maximo = 3;

    public static bool Luz(int nivel)
    {
        for (int i = 0; i < 3; i++)
        {
            try
            {
                using (var s = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM LENOVO_LIGHTING_METHOD"))
                    foreach (ManagementObject o in s.Get())
                        using (o)
                        {
                            var p = o.GetMethodParameters("Set_Lighting_Current_Status");
                            p["Lighting_ID"] = (byte)0;
                            p["Current_State_Type"] = (byte)0;
                            p["Current_Brightness_Level"] = (byte)nivel;
                            o.InvokeMethod("Set_Lighting_Current_Status", p, null);
                            Util.Log("teclado: luz no nivel " + nivel);
                            return true;
                        }
                Util.Log("teclado: controle da Lenovo nao encontrado");
                return false;
            }
            catch (Exception e) { Util.Log("teclado: erro " + e.Message); Thread.Sleep(700); }
        }
        return false;
    }
}

static class Rtx
{
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_ID_List_SizeW(out int tam, string filtro, int flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_ID_ListW(string filtro, char[] buf, int tam, int flags);

    public const string Servico = "NVDisplay.ContainerLocalSystem";
    const int EnumeradorPresente = 0x1 | 0x100;

    // Consulta so a lista do Windows: nao acorda a placa.
    public static bool Presente()
    {
        int tam;
        if (CM_Get_Device_ID_List_SizeW(out tam, "PCI", EnumeradorPresente) != 0) return false;
        var buf = new char[tam];
        if (CM_Get_Device_ID_ListW("PCI", buf, tam, EnumeradorPresente) != 0) return false;
        return new string(buf).IndexOf(@"PCI\VEN_10DE", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // 2 = hibrido automatico (o notebook desconecta a placa na bateria); -1 = nao deu para ler.
    public static int ModoHibrido()
    {
        try
        {
            using (var s = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM LENOVO_GAMEZONE_DATA"))
                foreach (ManagementObject o in s.Get())
                    using (o) using (var r = o.InvokeMethod("GetIGPUModeStatus", null, null)) return Convert.ToInt32(r["Data"]);
        }
        catch { }
        return -1;
    }

    static bool MonitorExterno()
    {
        using (var s = new ManagementObjectSearcher(@"root\WMI", "SELECT Active, VideoOutputTechnology FROM WmiMonitorConnectionParams"))
            foreach (ManagementObject o in s.Get())
                using (o)
                {
                    long t = Convert.ToInt64(o["VideoOutputTechnology"]);
                    // 6/11/13 e 0x80000000 = tela interna; 16/17 = telas virtuais
                    bool interna = t == 6 || t == 11 || t == 13 || t == 0x80000000L || t == -2147483648L;
                    if ((bool)o["Active"] && !interna && t != 16 && t != 17) return true;
                }
        return false;
    }

    static double MemoriaEmUsoMB()
    {
        double soma = 0; int n = 0;
        using (var s = new ManagementObjectSearcher(@"root\CIMV2", "SELECT DedicatedUsage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUAdapterMemory"))
            foreach (ManagementObject o in s.Get()) using (o) { soma += Convert.ToDouble(o["DedicatedUsage"]); n++; }
        if (n == 0) throw new InvalidOperationException("sem leitura da memoria de video");
        return soma / 1048576.0;
    }

    // Motivo para nao mexer na placa agora; null = pode.
    public static string Bloqueio()
    {
        try
        {
            if (!Notebook.Compativel()) return "modelo diferente do LOQ 15IAX9E";
            int modo = ModoHibrido();
            if (modo != 2) return "ative o modo híbrido automático no Lenovo Vantage (leitura " + modo + ")";
            if (MonitorExterno()) return "monitor externo ligado";
            double mb = MemoriaEmUsoMB();
            if (mb > 200) return "placa em uso por um programa (" + mb.ToString("0") + " MB)";
            using (var sc = new ServiceController(Servico))
                if (sc.Status != ServiceControllerStatus.Running) return "serviço da NVIDIA não está rodando";
            return null;
        }
        catch (Exception e) { return "não consegui verificar: " + e.Message; }
    }

    public static void ReligarServico()
    {
        try
        {
            using (var sc = new ServiceController(Servico))
            {
                sc.Refresh();
                if (sc.Status == ServiceControllerStatus.StopPending) sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20));
                sc.Refresh();
                if (sc.Status == ServiceControllerStatus.Stopped) sc.Start();
                sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20));
            }
            Config.ServicoParado = false;
        }
        catch (Exception e) { Util.Log("rtx: erro ao religar o servico da NVIDIA: " + e.Message); }
    }

    // Para o servico, espera o notebook desconectar a placa e sempre religa o servico.
    public static bool Desligar()
    {
        try
        {
            Config.ServicoParado = true;
            using (var sc = new ServiceController(Servico))
            {
                sc.Stop();
                sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20));
            }
            var fim = DateTime.UtcNow.AddSeconds(60);
            while (DateTime.UtcNow < fim && Presente() && Notebook.NaBateria()) Thread.Sleep(1000);
            if (!Presente()) Thread.Sleep(5000);
        }
        catch (Exception e) { Util.Log("rtx: erro " + e.Message); }
        finally { ReligarServico(); }
        Thread.Sleep(3000);
        return !Presente();
    }
}

static class Tarefa
{
    // Inicia com o Windows, ja como administrador, para quem for administrador do notebook.
    const string Xml = @"<?xml version=""1.0"" encoding=""UTF-16""?>
<Task version=""1.2"" xmlns=""http://schemas.microsoft.com/windows/2004/02/mit/task"">
  <RegistrationInfo><Author>Jump IT</Author><Description>Desliga a RTX na bateria e apaga a luz do teclado junto com a tela.</Description></RegistrationInfo>
  <Triggers><LogonTrigger><Enabled>true</Enabled></LogonTrigger></Triggers>
  <Principals><Principal id=""Author""><GroupId>S-1-5-32-544</GroupId><RunLevel>HighestAvailable</RunLevel></Principal></Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <RestartOnFailure><Interval>PT1M</Interval><Count>3</Count></RestartOnFailure>
    <Enabled>true</Enabled>
  </Settings>
  <Actions Context=""Author""><Exec><Command>""{0}""</Command></Exec></Actions>
</Task>";

    static void Encerrar(string processo)
    {
        int eu = Process.GetCurrentProcess().Id;
        foreach (var p in Process.GetProcessesByName(processo))
            using (p) try { if (p.Id != eu) { p.Kill(); p.WaitForExit(5000); } } catch { }
    }

    public static int Instalar()
    {
        // substitui a primeira versao do programa dos LEDs
        Util.Rodar("schtasks.exe", "/delete /tn \"Luz do teclado com a tela\" /f");
        Encerrar("luz-teclado");
        string f = Path.Combine(Path.GetDirectoryName(Util.Exe), "tarefa.xml");
        File.WriteAllText(f, Xml.Replace("{0}", System.Security.SecurityElement.Escape(Util.Exe)), Encoding.Unicode);
        int r = Util.Rodar("schtasks.exe", "/create /tn \"" + Util.Nome + "\" /xml \"" + f + "\" /f");
        File.Delete(f);
        if (r == 0) r = Util.Rodar("schtasks.exe", "/run /tn \"" + Util.Nome + "\"");
        Util.Log("instalacao: codigo " + r);
        return r;
    }

    public static int Remover(bool manterTarefa)
    {
        Encerrar(Path.GetFileNameWithoutExtension(Util.Exe));
        if (!manterTarefa) Util.Rodar("schtasks.exe", "/delete /tn \"" + Util.Nome + "\" /f");
        if (Config.ServicoParado) Rtx.ReligarServico();
        return 0;
    }
}

// Janela invisivel que recebe o aviso do Windows de tela apagada/acesa.
class AvisoDeTela : NativeWindow
{
    [DllImport("user32.dll", SetLastError = true)]
    static extern IntPtr RegisterPowerSettingNotification(IntPtr h, ref Guid g, int f);
    static Guid estadoDaTela = new Guid("6fe69556-704a-47a0-8f24-c28d936fda47");
    bool apagueiEu;

    public AvisoDeTela()
    {
        CreateHandle(new CreateParams());
        if (RegisterPowerSettingNotification(Handle, ref estadoDaTela, 0) == IntPtr.Zero)
            Util.Log("teclado: nao consegui receber avisos da tela, erro " + Marshal.GetLastWin32Error());
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x218 && m.WParam.ToInt64() == 0x8013)
        {
            int tela = Marshal.ReadInt32(m.LParam, 20);
            if (tela == 0 && Config.Ler("Teclado", 1) == 1) apagueiEu = Teclado.Luz(Teclado.Apagada);
            else if (tela == 1 && apagueiEu) apagueiEu = !Teclado.Luz(Config.Ler("BrilhoAoVoltar", Teclado.Minimo));
        }
        base.WndProc(ref m);
    }
}

class Aplicativo : ApplicationContext
{
    const int EsperaNaBateria = 40, MaximoTentativas = 3;
    readonly NotifyIcon icone;
    readonly AvisoDeTela aviso;
    readonly System.Windows.Forms.Timer relogio;
    readonly ToolStripMenuItem linhaRtx, linhaGasto;
    DateTime? naBateriaDesde;
    DateTime proxima = DateTime.MinValue;
    int tentativas, ocupado;
    volatile string motivo;
    string ultimoLog;

    public Aplicativo()
    {
        if (Config.ServicoParado) Rtx.ReligarServico();
        aviso = new AvisoDeTela();
        linhaRtx = new ToolStripMenuItem("RTX") { Enabled = false };
        linhaGasto = new ToolStripMenuItem("Bateria") { Enabled = false };
        var menu = new ContextMenuStrip();
        menu.Items.AddRange(new ToolStripItem[] {
            new ToolStripMenuItem(Util.Nome + " " + Application.ProductVersion) { Enabled = false },
            linhaRtx, linhaGasto, new ToolStripSeparator(),
            Opcao("Desligar a RTX na bateria", "Rtx"),
            Opcao("Apagar o teclado junto com a tela", "Teclado"),
            MenuBrilho(), new ToolStripSeparator(),
            new ToolStripMenuItem("Tentar desligar a RTX agora", null, delegate { TentarAgora(); }),
            new ToolStripMenuItem("Abrir registro", null, delegate { Process.Start("explorer.exe", "\"" + Util.ArquivoLog + "\""); }),
            new ToolStripMenuItem("Sair", null, delegate { Sair(); }) });
        menu.Opening += delegate { Atualizar(); };
        icone = new NotifyIcon { Icon = Icon.ExtractAssociatedIcon(Util.Exe), Text = Util.Nome, ContextMenuStrip = menu, Visible = true };
        SystemEvents.PowerModeChanged += AoMudarEnergia;
        relogio = new System.Windows.Forms.Timer { Interval = 15000 };
        relogio.Tick += delegate { Verificar(); };
        relogio.Start();
        Util.Log("iniciado; versao " + Application.ProductVersion + "; modelo " + Notebook.Modelo() + "; RTX presente=" + Rtx.Presente());
        Verificar();
    }

    static ToolStripMenuItem Opcao(string texto, string chave)
    {
        var i = new ToolStripMenuItem(texto) { CheckOnClick = true, Checked = Config.Ler(chave, 1) == 1 };
        i.CheckedChanged += delegate { Config.Gravar(chave, i.Checked ? 1 : 0); };
        return i;
    }

    static ToolStripMenuItem MenuBrilho()
    {
        var pai = new ToolStripMenuItem("Brilho do teclado ao voltar");
        var min = new ToolStripMenuItem("Mínimo");
        var max = new ToolStripMenuItem("Máximo");
        Action marcar = delegate { bool m = Config.Ler("BrilhoAoVoltar", Teclado.Minimo) == Teclado.Maximo; max.Checked = m; min.Checked = !m; };
        min.Click += delegate { Config.Gravar("BrilhoAoVoltar", Teclado.Minimo); marcar(); };
        max.Click += delegate { Config.Gravar("BrilhoAoVoltar", Teclado.Maximo); marcar(); };
        marcar();
        pai.DropDownItems.Add(min);
        pai.DropDownItems.Add(max);
        return pai;
    }

    void Atualizar()
    {
        bool rtx = Rtx.Presente(), bat = Notebook.NaBateria();
        string m = motivo;
        linhaRtx.Text = !rtx ? "RTX desligada" : ocupado == 1 ? "RTX: desligando..." : "RTX ligada" + (bat && m != null ? ": " + m : "");
        double w = Notebook.Watts();
        linhaGasto.Text = !bat ? "Na tomada" : w > 0 ? "Na bateria: " + w.ToString("0.0") + " W" : "Na bateria";
    }

    void AoMudarEnergia(object o, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume) { naBateriaDesde = null; tentativas = 0; proxima = DateTime.MinValue; }
    }

    void Registrar(string t) { if (t != ultimoLog) { ultimoLog = t; Util.Log("rtx: " + t); } }

    void Verificar()
    {
        if (!Notebook.NaBateria()) { naBateriaDesde = null; tentativas = 0; proxima = DateTime.MinValue; motivo = null; ultimoLog = null; return; }
        if (naBateriaDesde == null) naBateriaDesde = DateTime.UtcNow;
        if (Config.Ler("Rtx", 1) != 1) return;
        if (!Rtx.Presente()) { motivo = null; Registrar("desligada na bateria"); return; }
        if ((DateTime.UtcNow - naBateriaDesde.Value).TotalSeconds < EsperaNaBateria || DateTime.UtcNow < proxima || tentativas >= MaximoTentativas) return;
        Disparar();
    }

    void TentarAgora()
    {
        if (!Notebook.NaBateria()) { icone.ShowBalloonTip(5000, Util.Nome, "Tire o cabo primeiro: a RTX só desliga na bateria.", ToolTipIcon.Info); return; }
        if (!Rtx.Presente()) { icone.ShowBalloonTip(5000, Util.Nome, "A RTX já está desligada.", ToolTipIcon.Info); return; }
        Disparar();
    }

    void Disparar()
    {
        if (Interlocked.CompareExchange(ref ocupado, 1, 0) != 0) return;
        var t = new Thread(delegate()
        {
            try
            {
                string b = Rtx.Bloqueio();
                motivo = b;
                if (b != null) { proxima = DateTime.UtcNow.AddMinutes(5); Registrar("nao mexi: " + b); return; }
                tentativas++;
                Registrar("ligada na bateria; tentativa " + tentativas);
                bool ok = Rtx.Desligar();
                proxima = DateTime.UtcNow.AddMinutes(10);
                if (!ok) motivo = "não desligou na tentativa " + tentativas;
                Registrar(ok ? "desligada depois da tentativa " + tentativas : "continua ligada depois da tentativa " + tentativas);
            }
            catch (Exception e) { Util.Log("rtx: erro " + e.Message); }
            finally { Interlocked.Exchange(ref ocupado, 0); }
        });
        t.Start(); // nao e thread de fundo: ao sair, termina de religar o servico
    }

    void Sair()
    {
        relogio.Stop();
        SystemEvents.PowerModeChanged -= AoMudarEnergia;
        icone.Visible = false;
        Util.Log("encerrado pelo menu");
        ExitThread();
    }
}

static class Programa
{
    static void Diagnostico(string arquivo)
    {
        var s = new StringBuilder();
        s.AppendLine("modelo=" + Notebook.Modelo() + " compativel=" + Notebook.Compativel());
        s.AppendLine("na bateria=" + Notebook.NaBateria() + " gasto=" + Notebook.Watts() + " W");
        s.AppendLine("RTX presente=" + Rtx.Presente() + " modo hibrido=" + Rtx.ModoHibrido());
        s.AppendLine("bloqueio=" + (Rtx.Bloqueio() ?? "nenhum"));
        File.WriteAllText(arquivo, s.ToString(), Encoding.UTF8);
    }

    [STAThread]
    static int Main(string[] a)
    {
        Application.EnableVisualStyles();
        string c = a.Length > 0 ? a[0] : "";
        if (c == "--instalar") return Tarefa.Instalar();
        if (c == "--desinstalar") return Tarefa.Remover(false);
        if (c == "--parar") return Tarefa.Remover(true);
        if (c == "--diagnostico" && a.Length > 1) { Diagnostico(a[1]); return 0; }
        bool novo;
        using (var m = new Mutex(true, "JumpITUnplugged", out novo))
        {
            if (!novo) { MessageBox.Show("O programa já está ativo. Procure o ícone perto do relógio.", Util.Nome); return 0; }
            if (!Notebook.Compativel())
            {
                MessageBox.Show("Este programa foi feito só para o Lenovo LOQ 15IAX9E (83ME).", Util.Nome);
                return 1;
            }
            Application.Run(new Aplicativo());
            return 0;
        }
    }
}
