namespace CrankoHub.Models;

/// <summary>
/// Um produto acompanhado no Verificador de Preços (tabela precos_produtos, sincronizada como as outras).
/// O preço lido, o histórico e o resumo diário são escritos só pelo servidor (ver <see cref="DadosPrecos"/>).
/// </summary>
public class ProdutoPreco
{
    public string Id { get; set; } = "";

    public string Nome { get; set; } = "";

    /// <summary>Link da página do produto na loja.</summary>
    public string Url { get; set; } = "";

    /// <summary>Minutos entre as verificações (ver <see cref="Intervalos"/>).</summary>
    public int Intervalo { get; set; } = 60;

    /// <summary>Pausado: o servidor não verifica mais, mas o histórico fica.</summary>
    public bool Ativo { get; set; } = true;

    public DateOnly Criado { get; set; }

    public static readonly IReadOnlyList<(int Minutos, string Nome)> Intervalos =
    [
        (30, "A cada 30 minutos"),
        (60, "A cada 1 hora"),
        (120, "A cada 2 horas"),
        (180, "A cada 3 horas"),
        (360, "A cada 6 horas"),
        (720, "A cada 12 horas"),
        (1440, "Uma vez por dia"),
    ];

    public static string NomeIntervalo(int minutos) =>
        Intervalos.FirstOrDefault(i => i.Minutos == minutos).Nome ?? $"A cada {minutos} minutos";
}

/// <summary>
/// O que o servidor sabe dos produtos (tabelas precos_estado, precos_historico e precos_diario), baixado pela página
/// Preços e guardado em precos.json na pasta da conta, para abrir sem internet. Não entra no <see cref="EstadoApp"/>:
/// o app só lê.
/// </summary>
public class DadosPrecos
{
    public List<EstadoPreco> Estados { get; set; } = [];

    /// <summary>Só as mudanças de preço dos últimos 90 dias (e sempre a última de cada produto).</summary>
    public List<MudancaPreco> Historico { get; set; } = [];

    /// <summary>O que tem mais de 90 dias, um dia por linha.</summary>
    public List<DiaPreco> Diario { get; set; } = [];

    public DateTime? BaixadoEm { get; set; }
}

/// <summary>Última verificação de um produto.</summary>
public record EstadoPreco(
    string ProdutoId,
    double? Preco,
    string? Titulo,
    bool? Disponivel,
    DateTimeOffset? VerificadoEm,
    DateTimeOffset? OkEm,
    string? Erro,
    int ErrosSeguidos,
    DateTimeOffset ProximaEm,
    long? Requisicao);

/// <summary>Um preço: visto pela primeira vez em <paramref name="Desde"/> e pela última em <paramref name="Ate"/>.</summary>
public record MudancaPreco(string ProdutoId, DateTimeOffset Desde, DateTimeOffset Ate, double Preco);

/// <summary>Resumo de um dia antigo: menor e maior preço (com o horário) e o último preço do dia.</summary>
public record DiaPreco(string ProdutoId, DateOnly Dia, double Minimo, DateTimeOffset MinimoEm, double Maximo, DateTimeOffset MaximoEm, double Fechamento);

/// <summary>Resposta da Edge Function verificar-preco.</summary>
public record LeituraPreco(double? Preco, string? Titulo, bool? Disponivel, string? Fonte, string? Erro);
