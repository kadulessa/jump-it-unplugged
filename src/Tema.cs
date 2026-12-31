// Aparencia do menu: segue o tema (claro/escuro) e a cor de destaque do Windows.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

// Icone, nome e versao no alto do menu.
class Topo : ToolStripMenuItem
{
    public readonly string Versao;
    public Topo(string nome, string versao) : base(nome) { Versao = versao; Enabled = false; }
}

// Linha de situacao, com uma bolinha colorida.
class Estado : ToolStripMenuItem
{
    public static readonly Color Verde = Color.FromArgb(46, 190, 120), Amarelo = Color.FromArgb(240, 170, 30), Cinza = Color.FromArgb(140, 140, 140);
    public Color Ponto = Cinza;
    public Estado(string texto) : base(texto) { Enabled = false; }
}

// Opcao com chave liga/desliga. Os espacos no lugar do atalho reservam a largura da chave.
class Chave : ToolStripMenuItem
{
    public Chave(string texto, bool ligada) : base(texto) { CheckOnClick = true; Checked = ligada; ShortcutKeyDisplayString = "              "; }
}

class Tema : ToolStripProfessionalRenderer
{
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr h, int atributo, ref int valor, int tamanho);

    static readonly Font normal = Fonte(9.75f, FontStyle.Regular), titulo = Fonte(11f, FontStyle.Bold), pequena = Fonte(8.5f, FontStyle.Regular);
    readonly Color fundo, texto, apagado, linha, realce, destaque;

    public static Font Fonte(float tamanho, FontStyle estilo)
    {
        var f = new Font("Segoe UI Variable Text", tamanho, estilo);
        return f.Name == "Segoe UI Variable Text" ? f : new Font("Segoe UI", tamanho, estilo);
    }

    Tema(bool escuro, Color cor)
    {
        RoundedEdges = false;
        fundo = escuro ? Color.FromArgb(43, 43, 43) : Color.FromArgb(249, 249, 249);
        texto = escuro ? Color.White : Color.FromArgb(27, 27, 27);
        apagado = escuro ? Color.FromArgb(180, 180, 180) : Color.FromArgb(96, 96, 96);
        linha = escuro ? Color.FromArgb(66, 66, 66) : Color.FromArgb(225, 225, 225);
        realce = escuro ? Color.FromArgb(58, 58, 58) : Color.FromArgb(236, 236, 236);
        // cor de destaque parecida com o fundo sumiria: aproxima do texto ate dar para ver
        for (int i = 0; i < 20 && Contraste(cor, realce) < 3; i++) cor = Misturar(cor, texto, 0.15);
        destaque = cor;
    }

    static double Luminancia(Color c)
    {
        Func<int, double> f = v => { double x = v / 255.0; return x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); };
        return 0.2126 * f(c.R) + 0.7152 * f(c.G) + 0.0722 * f(c.B);
    }

    static double Contraste(Color a, Color b)
    {
        double x = Luminancia(a), y = Luminancia(b);
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    static Color Misturar(Color a, Color b, double p)
    {
        return Color.FromArgb((int)(a.R + (b.R - a.R) * p), (int)(a.G + (b.G - a.G) * p), (int)(a.B + (b.B - a.B) * p));
    }

    static object Registro(string chave, string nome)
    {
        try { return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\" + chave, nome, null); }
        catch { return null; }
    }

    // Como o Windows 11: tom mais claro do destaque no tema escuro e mais fechado no claro.
    public static Color Destaque(bool escuro)
    {
        var p = Registro(@"CurrentVersion\Explorer\Accent", "AccentPalette") as byte[];
        int i = escuro ? 4 : 16;
        return p != null && p.Length >= 32 ? Color.FromArgb(p[i], p[i + 1], p[i + 2]) : Color.FromArgb(0, 120, 212);
    }

    // Uma vez so: espacamento, fonte e chaves que nao fecham o menu.
    public static void Preparar(ContextMenuStrip menu)
    {
        menu.ShowImageMargin = false;
        menu.ShowCheckMargin = false;
        Espacar(menu);
        menu.Closing += (o, e) =>
        {
            if (e.CloseReason != ToolStripDropDownCloseReason.ItemClicked) return;
            foreach (ToolStripItem i in menu.Items) if (i is Chave && i.Selected) e.Cancel = true;
        };
    }

    static void Espacar(ToolStripDropDown d)
    {
        d.Font = normal;
        d.Padding = new Padding(4, 6, 4, 6);
        foreach (ToolStripItem i in d.Items)
        {
            var m = i as ToolStripMenuItem;
            if (m == null) continue;
            m.Padding = m is Topo ? new Padding(4, 13, 4, 13) : m is Estado ? new Padding(4, 3, 4, 3) : new Padding(4, 6, 4, 6);
            if (m.HasDropDownItems) Espacar(m.DropDown);
        }
    }

    public static void Aplicar(ContextMenuStrip menu)
    {
        if (SystemInformation.HighContrast) { Vestir(menu, new Tema(SystemColors.Menu.GetBrightness() < 0.5, SystemColors.Highlight), SystemColors.Menu, SystemColors.MenuText); return; }
        bool escuro = Escuro();
        Aplicar(menu, escuro, Destaque(escuro));
    }

    public static void Aplicar(ContextMenuStrip menu, bool escuro, Color cor)
    {
        var t = new Tema(escuro, cor);
        Vestir(menu, t, t.fundo, t.texto);
    }

    static void Vestir(ToolStripDropDown d, Tema t, Color fundo, Color texto)
    {
        d.Renderer = t; d.BackColor = fundo; d.ForeColor = texto;
        // cantos arredondados e contorno na cor certa no Windows 11; o Windows 10 ignora
        int cantos = 2, borda = t.linha.R | t.linha.G << 8 | t.linha.B << 16;
        try { DwmSetWindowAttribute(d.Handle, 33, ref cantos, 4); DwmSetWindowAttribute(d.Handle, 34, ref borda, 4); } catch { }
        foreach (ToolStripItem i in d.Items)
        {
            var m = i as ToolStripMenuItem;
            if (m != null && m.HasDropDownItems) Vestir(m.DropDown, t, fundo, texto);
        }
    }

    // O item pode ser mais largo que o menu: conta so a parte visivel, com a mesma folga dos dois lados.
    static int Largura(ToolStripItem i) { return i.Owner == null ? i.Width : Math.Min(i.Width, i.Owner.Width - 2 * i.Bounds.X); }

    public static bool Escuro()
    {
        object claro = Registro(@"CurrentVersion\Themes\Personalize", "SystemUsesLightTheme");
        return claro is int && (int)claro == 0;
    }

    public static void BarraDeTitulo(Form f, bool escuro)
    {
        int v = escuro ? 1 : 0;
        try { DwmSetWindowAttribute(f.Handle, 20, ref v, 4); } catch { }
    }

    static GraphicsPath Arredondado(RectangleF r, float raio)
    {
        var p = new GraphicsPath(); float d = raio * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) { using (var b = new SolidBrush(fundo)) e.Graphics.FillRectangle(b, e.AffectedBounds); }
    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        var g = e.Graphics; float k = g.DpiX / 96f; int w = Largura(e.Item), h = e.Item.Height;
        var modo = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias;
        if (e.Item.Enabled && (e.Item.Selected || e.Item.Pressed))
            using (var p = Arredondado(new RectangleF(2 * k, 1, w - 4 * k, h - 2), 5 * k)) using (var b = new SolidBrush(realce)) g.FillPath(b, p);
        var topo = e.Item as Topo; var estado = e.Item as Estado; var chave = e.Item as Chave;
        if (topo != null)
        {
            int lado = (int)(32 * k), x = (int)(12 * k);
            using (var icone = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
            using (var img = icone.ToBitmap()) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(img, x, (h - lado) / 2, lado, lado); }
            int tx = x + lado + (int)(10 * k), a = titulo.Height, b = pequena.Height, y = (h - a - b) / 2;
            const TextFormatFlags junto = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, topo.Text, titulo, new Point(tx, y), texto, junto);
            TextRenderer.DrawText(g, topo.Versao, pequena, new Point(tx, y + a), apagado, junto);
        }
        if (estado != null)
            using (var b = new SolidBrush(estado.Ponto)) g.FillEllipse(b, 14 * k, (h - 8 * k) / 2, 8 * k, 8 * k);
        if (chave != null)
        {
            float cw = 36 * k, ch = 18 * k, bola = (chave.Checked ? 12 : 10) * k;
            var r = new RectangleF(w - cw - 12 * k, (h - ch) / 2, cw, ch);
            using (var p = Arredondado(r, ch / 2 - 0.1f))
                if (chave.Checked) using (var b = new SolidBrush(destaque)) g.FillPath(b, p);
                else using (var c = new Pen(apagado, k)) g.DrawPath(c, p);
            float folga = (ch - bola) / 2, bx = chave.Checked ? r.Right - folga - bola : r.X + folga;
            using (var b = new SolidBrush(chave.Checked ? (Contraste(destaque, Color.Black) > Contraste(destaque, Color.White) ? Color.Black : Color.White) : apagado)) g.FillEllipse(b, bx, r.Y + folga, bola, bola);
        }
        g.SmoothingMode = modo;
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if (e.Item is Topo || e.Text.Trim().Length == 0) return;
        float k = e.Graphics.DpiX / 96f;
        int x = e.Item.Owner is ContextMenuStrip ? (int)((e.Item is Estado ? 30 : 12) * k) : e.TextRectangle.X;
        TextRenderer.DrawText(e.Graphics, e.Text, normal, new Rectangle(x, 0, Largura(e.Item) - x, e.Item.Height), e.Item is Estado || e.Item.Enabled ? texto : apagado,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        float k = e.Graphics.DpiX / 96f, l = 14 * k, x = e.ImageRectangle.X + (e.ImageRectangle.Width - l) / 2, y = (e.Item.Height - l) / 2;
        var modo = e.Graphics.SmoothingMode; e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var p = new Pen(destaque, 1.8f * k) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            e.Graphics.DrawLines(p, new[] { new PointF(x + l * 0.15f, y + l * 0.52f), new PointF(x + l * 0.4f, y + l * 0.76f), new PointF(x + l * 0.85f, y + l * 0.26f) });
        e.Graphics.SmoothingMode = modo;
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        float k = e.Graphics.DpiX / 96f, x = Largura(e.Item) - 20 * k, y = e.Item.Height / 2f;
        var modo = e.Graphics.SmoothingMode; e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var p = new Pen(apagado, 1.4f * k)) e.Graphics.DrawLines(p, new[] { new PointF(x, y - 4 * k), new PointF(x + 4 * k, y), new PointF(x, y + 4 * k) });
        e.Graphics.SmoothingMode = modo;
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using (var p = new Pen(linha)) e.Graphics.DrawLine(p, 10, e.Item.Height / 2, Largura(e.Item) - 10, e.Item.Height / 2);
    }
}