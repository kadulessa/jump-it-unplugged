// Janela "Sobre": quem fez, o que e, e os links da Jump IT.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

class Sobre : Form
{
    static Sobre aberta;

    public static void Mostrar()
    {
        if (aberta == null || aberta.IsDisposed) aberta = new Sobre(Tema.Escuro());
        aberta.Show();
        aberta.Activate();
    }

    public Sobre(bool escuro)
    {
        Color fundo = escuro ? Color.FromArgb(32, 32, 32) : Color.FromArgb(249, 249, 249), texto = escuro ? Color.White : Color.FromArgb(27, 27, 27),
              apagado = escuro ? Color.FromArgb(180, 180, 180) : Color.FromArgb(96, 96, 96);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Sobre o " + Util.Nome;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = fundo; ForeColor = texto;
        ClientSize = new Size(400, 452);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Controls.Add(new PictureBox { Image = Desenho(), SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(164, 22, 72, 72) });
        Rotulo(Util.Nome, 15f, FontStyle.Bold, texto, 100, 32);
        Rotulo("Versão " + Atualizacao.Atual, 9f, FontStyle.Regular, apagado, 132, 20);
        Rotulo("Mais bateria no Lenovo LOQ 15IAX9E: desliga a RTX e apaga o teclado junto com a tela.\nCriado por Kadu Lessa, da Jump IT.", 9.75f, FontStyle.Regular, texto, 160, 60);
        Link("Jump IT  ·  jumpit.com.br", "https://jumpit.com.br", 230, escuro, true);
        Link("Jump IT Promoções  ·  promo.jumpit.com.br", "https://promo.jumpit.com.br", 270, escuro, false);
        Link("Página do programa no GitHub", "https://github.com/" + Atualizacao.Repo, 310, escuro, false);
        Rotulo("Aplicativo independente e gratuito, sem vínculo com a Lenovo, a NVIDIA ou a Microsoft. As marcas citadas pertencem aos seus donos. Use por sua conta e risco.", 8.5f, FontStyle.Regular, apagado, 354, 54);
        var fechar = new Button { DialogResult = DialogResult.Cancel, Bounds = new Rectangle(-200, 0, 10, 10), TabStop = false };
        fechar.Click += delegate { Close(); };
        Controls.Add(fechar);
        CancelButton = fechar; // Esc fecha
        Tema.BarraDeTitulo(this, escuro);
    }

    static Image Desenho()
    {
        using (var s = typeof(Sobre).Assembly.GetManifestResourceStream("icone.png"))
            if (s != null) using (var i = Image.FromStream(s)) return new Bitmap(i, 144, 144);
        using (var i = Icon.ExtractAssociatedIcon(Application.ExecutablePath)) return i.ToBitmap();
    }

    void Rotulo(string t, float tamanho, FontStyle estilo, Color cor, int y, int altura)
    {
        Controls.Add(new Label { Text = t, Font = Tema.Fonte(tamanho, estilo), ForeColor = cor, TextAlign = ContentAlignment.MiddleCenter, Bounds = new Rectangle(28, y, 344, altura) });
    }

    void Link(string t, string endereco, int y, bool escuro, bool principal)
    {
        Color cor = escuro ? Color.FromArgb(52, 52, 52) : Color.White;
        var b = new Button { Text = t, Font = Tema.Fonte(9.75f, principal ? FontStyle.Bold : FontStyle.Regular), FlatStyle = FlatStyle.Flat, BackColor = principal ? Color.FromArgb(20, 115, 75) : cor,
            ForeColor = principal ? Color.White : ForeColor, Bounds = new Rectangle(50, y, 300, 33), Cursor = Cursors.Hand, UseVisualStyleBackColor = false };
        b.FlatAppearance.BorderColor = principal ? b.BackColor : escuro ? Color.FromArgb(75, 75, 75) : Color.FromArgb(210, 210, 210);
        // pelo Explorer: o navegador abre sem os direitos de administrador deste programa
        b.Click += delegate { Process.Start("explorer.exe", "\"" + endereco + "\""); };
        Controls.Add(b);
    }
}