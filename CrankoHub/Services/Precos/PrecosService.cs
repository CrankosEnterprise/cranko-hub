using System.Net.Http;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using CrankoHub.Models;

namespace CrankoHub.Services;

/// <summary>
/// Verificador de Preços: lê do Supabase o que o servidor apurou (precos_estado, precos_historico e precos_diario,
/// supabase/migrations/0017_precos.sql) e chama a Edge Function verificar-preco para o "Testar link" e o "Verificar agora".
/// Quem verifica de tempos em tempos é o servidor (pg_cron), não o app: funciona com tudo desligado.
/// O que foi baixado fica em precos.json na pasta da conta, para a página abrir sem internet.
/// </summary>
public class PrecosService(SupabaseCliente supabase, ContaService conta)
{
    public const string Funcao = "verificar-preco";

    private static readonly string Caminho = Path.Combine(ArmazenamentoService.PastaDados, "precos.json");

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private DadosPrecos? _dados;

    /// <summary>O último que foi baixado (do arquivo, até a primeira atualização).</summary>
    public DadosPrecos Dados => _dados ??= Ler();

    /// <summary>As tabelas ainda não existem no servidor (falta rodar a 0017).</summary>
    public bool FaltaMigration { get; private set; }

    public bool Atualizando { get; private set; }

    /// <summary>Problema da última atualização (sem internet...). null = tudo certo.</summary>
    public string? Problema { get; private set; }

    /// <summary>Baixa de novo o estado, o histórico e o resumo de todos os produtos. Nunca lança.</summary>
    public async Task Atualizar()
    {
        if (Atualizando) return;
#if DEBUG
        if (DadosDemo.Ativo) { _dados = DadosDemo.Precos(); return; } // modo demonstração: não mexe na conta
#endif
        Atualizando = true;
        try
        {
            if (!await conta.GarantirSessao())
            {
                Problema = "Sem conexão com o servidor. Mostrando o último histórico baixado.";
                return;
            }
            var novo = new DadosPrecos
            {
                Estados = await Todas<EstadoPreco>("precos_estado", "produto_id.asc"),
                Historico = await Todas<MudancaPreco>("precos_historico", "produto_id.asc,desde.asc"),
                Diario = await Todas<DiaPreco>("precos_diario", "produto_id.asc,dia.asc"),
                BaixadoEm = DateTime.Now,
            };
            _dados = novo;
            FaltaMigration = false;
            Problema = null;
            Gravar(novo);
        }
        catch (SupabaseErro ex) when (ex.Status == 404 || ex.Codigo is "PGRST205" or "42P01")
        {
            FaltaMigration = true;
            Problema = null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            Problema = "Sem conexão com o servidor. Mostrando o último histórico baixado.";
        }
        catch (Exception ex)
        {
            Problema = $"Não foi possível baixar o histórico: {ex.Message}";
        }
        finally { Atualizando = false; }
    }

    private async Task<List<T>> Todas<T>(string tabela, string ordem)
    {
        var r = new List<T>();
        const int Pagina = 1000;
        for (var inicio = 0; ; inicio += Pagina)
        {
            var linhas = (await supabase.Enviar(HttpMethod.Get, $"/rest/v1/{tabela}?select=*&order={ordem}&limit={Pagina}&offset={inicio}"))?.AsArray() ?? [];
            r.AddRange(linhas.Select(l => l.Deserialize<T>(Json)!));
            if (linhas.Count < Pagina) return r;
        }
    }

    /// <summary>
    /// Abre o link pela Edge Function e devolve o preço que ela achou (ou o motivo de não ter achado).
    /// Não grava nada: para gravar, <see cref="Registrar"/>.
    /// </summary>
    public async Task<LeituraPreco> Ler(string url)
    {
        try
        {
            if (!await conta.GarantirSessao()) return Falha("Sem conexão com o servidor.");
            var resposta = await supabase.Funcao(Funcao, new JsonObject { ["url"] = url });
            return resposta.Deserialize<LeituraPreco>(Json) ?? Falha("Resposta vazia do servidor.");
        }
        catch (SupabaseErro ex) when (ex.Status == 404)
        {
            return Falha("A função verificar-preco ainda não foi publicada no Supabase (ver o item 25 de finalizados.md).");
        }
        catch (SupabaseErro ex)
        {
            return Falha($"O servidor recusou: {ex.Message}");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return Falha("Sem conexão com o servidor.");
        }
    }

    private static LeituraPreco Falha(string erro) => new(null, null, null, null, erro);

    /// <summary>
    /// Grava uma leitura no histórico do produto (mesma regra do servidor: só entra uma linha nova se o preço mudou).
    /// O produto já precisa estar no servidor (sincronizado). Devolve false se não deu.
    /// </summary>
    public async Task<bool> Registrar(string produtoId, LeituraPreco leitura)
    {
        try
        {
            var resultado = JsonSerializer.SerializeToNode(leitura, Json)!;
            await supabase.Enviar(HttpMethod.Post, "/rest/v1/rpc/precos_registrar",
                new JsonObject { ["p_produto"] = produtoId, ["p_resultado"] = resultado });
            return true;
        }
        catch (Exception ex) when (ex is SupabaseErro or HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }

    // ----- precos.json -----

    private static DadosPrecos Ler()
    {
        try
        {
            if (File.Exists(Caminho) && JsonSerializer.Deserialize<DadosPrecos>(File.ReadAllText(Caminho), Json) is { } d)
            {
                d.Estados ??= [];
                d.Historico ??= [];
                d.Diario ??= [];
                return d;
            }
        }
        catch { } // corrompido: baixa de novo
        return new DadosPrecos();
    }

    private static void Gravar(DadosPrecos d)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Caminho)!);
            var temporario = Caminho + ".tmp";
            File.WriteAllText(temporario, JsonSerializer.Serialize(d, Json));
            File.Move(temporario, Caminho, overwrite: true);
        }
        catch { } // sem o cache, só não abre sem internet
    }
}
