// Atualizacao: consulta (sem enviar dados do usuario) o release publico no GitHub, baixa o instalador, confere e executa.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

class VersaoNova
{
    public Version Versao;
    public string Link, Sha256;
    public long Tamanho;
}

static class Atualizacao
{
    public const string Repo = "kadulessa/jump-it-unplugged";
    const string Arquivo = "JumpIT-Unplugged-Setup.exe";
    // Fica em Arquivos de Programas: so administrador grava, entao ninguem troca o arquivo depois da conferencia.
    static readonly string pasta = Path.Combine(Path.GetDirectoryName(Util.Exe), "atualizacao");
    static int ocupado;
    static DateTime proxima = DateTime.UtcNow.AddSeconds(45);

    public static volatile VersaoNova Nova;
    public static volatile string Situacao; // baixando ou instalando
    public static volatile string Aviso;    // texto para o balao, consumido pela janela

    public static Version Atual { get { return Normal(new Version(Application.ProductVersion)); } }
    static Version Normal(Version v) { return new Version(v.Major, v.Minor, Math.Max(v.Build, 0)); }

    // Chamada pelo relogio do programa: verifica depois de abrir e a cada 6 horas.
    public static void Periodica()
    {
        if (DateTime.UtcNow < proxima) return;
        proxima = DateTime.UtcNow.AddHours(6);
        Verificar(false);
    }

    public static void Verificar(bool pedida)
    {
        EmFundo(delegate
        {
            try
            {
                var v = Buscar(Repo, Arquivo);
                bool nova = v != null && v.Versao > Atual, jaAvisada = Nova != null && nova && Nova.Versao == v.Versao;
                Nova = nova ? v : null;
                if (nova && (pedida || !jaAvisada)) { Util.Log("atualizacao: disponivel " + v.Versao); Aviso = "Versão " + v.Versao + " disponível. Clique no ícone para atualizar."; }
                else if (pedida) Aviso = "Você já está na versão mais recente.";
            }
            catch (Exception e)
            {
                Util.Log("atualizacao: nao consegui verificar: " + e.Message);
                if (pedida) Aviso = "Não consegui verificar atualizações. Confira a internet.";
            }
        });
    }

    public static void Instalar()
    {
        var v = Nova;
        if (v == null) return;
        EmFundo(delegate
        {
            try
            {
                Situacao = "Baixando a versão " + v.Versao + "...";
                string f = Baixar(v, pasta, Repo, p => Situacao = "Baixando a versão " + v.Versao + ": " + p + "%");
                Situacao = "Instalando a versão " + v.Versao + "...";
                Util.Log("atualizacao: instalando " + v.Versao);
                Config.Gravar("AvisarAtualizado", 1);
                // o instalador fecha este programa, troca o arquivo e abre a versao nova
                using (var p = Process.Start(new ProcessStartInfo(f, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART") { UseShellExecute = false }))
                {
                    p.WaitForExit(120000);
                    throw new Exception("o instalador terminou sem trocar a versão" + (p.HasExited ? ", código " + p.ExitCode : ""));
                }
            }
            catch (Exception e)
            {
                Config.Gravar("AvisarAtualizado", 0);
                Util.Log("atualizacao: erro: " + e.Message);
                Aviso = "Não consegui atualizar: " + e.Message;
            }
            finally { Situacao = null; }
        });
    }

    // Ao abrir: apaga o instalador usado e conta que atualizou.
    public static void AoAbrir()
    {
        if (Config.Ler("AvisarAtualizado", 0) == 1)
        {
            Config.Gravar("AvisarAtualizado", 0);
            Aviso = "Atualizado para a versão " + Atual + ".";
        }
        ThreadPool.QueueUserWorkItem(delegate
        {
            for (int i = 0; i < 20 && Directory.Exists(pasta) && ocupado == 0; i++)
                try { Directory.Delete(pasta, true); } catch { Thread.Sleep(3000); } // o instalador ainda esta fechando
        });
    }

    static void EmFundo(Action a)
    {
        if (Interlocked.CompareExchange(ref ocupado, 1, 0) != 0) return;
        ThreadPool.QueueUserWorkItem(delegate { try { a(); } finally { Interlocked.Exchange(ref ocupado, 0); } });
    }

    static HttpWebRequest Pedido(string link)
    {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
        var r = (HttpWebRequest)WebRequest.Create(link);
        r.UserAgent = "JumpITUnplugged";
        r.Timeout = r.ReadWriteTimeout = 20000;
        return r;
    }

    public static VersaoNova Buscar(string repo, string arquivo)
    {
        string json;
        try
        {
            using (var r = Pedido("https://api.github.com/repos/" + repo + "/releases/latest").GetResponse())
            using (var l = new StreamReader(r.GetResponseStream())) json = l.ReadToEnd();
        }
        catch (WebException e)
        {
            var h = e.Response as HttpWebResponse;
            if (h != null && h.StatusCode == HttpStatusCode.NotFound) return null; // nada publicado
            throw;
        }
        var d = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(json);
        foreach (Dictionary<string, object> a in (IEnumerable)d["assets"])
        {
            if ((string)a["name"] != arquivo) continue;
            object sha; a.TryGetValue("digest", out sha);
            return new VersaoNova
            {
                Versao = Normal(new Version(((string)d["tag_name"]).TrimStart('v', 'V'))),
                Link = (string)a["browser_download_url"], Tamanho = Convert.ToInt64(a["size"]), Sha256 = sha as string ?? ""
            };
        }
        return null;
    }

    public static string Baixar(VersaoNova v, string pasta, string repo, Action<int> andamento)
    {
        if (!v.Link.StartsWith("https://github.com/" + repo + "/releases/download/", StringComparison.Ordinal) || !Regex.IsMatch(v.Sha256, "^sha256:[0-9a-fA-F]{64}$"))
            throw new Exception("não dá para conferir a origem do arquivo");
        if (Directory.Exists(pasta)) Directory.Delete(pasta, true);
        Directory.CreateDirectory(pasta);
        string f = Path.Combine(pasta, "instalador.exe");
        try
        {
            long total = 0; int mostrado = -1;
            using (var sha = SHA256.Create())
            {
                using (var r = Pedido(v.Link).GetResponse())
                using (var de = r.GetResponseStream())
                using (var para = File.Create(f))
                {
                    var b = new byte[65536]; int n;
                    while ((n = de.Read(b, 0, b.Length)) > 0)
                    {
                        para.Write(b, 0, n); sha.TransformBlock(b, 0, n, null, 0);
                        if ((total += n) > v.Tamanho) break;
                        int p = (int)(total * 100 / v.Tamanho);
                        if (p != mostrado) andamento(mostrado = p);
                    }
                }
                sha.TransformFinalBlock(new byte[0], 0, 0);
                string lido = "sha256:" + BitConverter.ToString(sha.Hash).Replace("-", "");
                if (total != v.Tamanho || !lido.Equals(v.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new Exception("o download veio incompleto ou diferente do original");
            }
            return f;
        }
        catch { try { Directory.Delete(pasta, true); } catch { } throw; }
    }
}