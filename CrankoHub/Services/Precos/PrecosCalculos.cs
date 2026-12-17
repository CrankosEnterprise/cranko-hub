using CrankoHub.Models;

namespace CrankoHub.Services;

/// <summary>Um preço num momento (para o gráfico em degraus e para mínimo e máximo).</summary>
public readonly record struct PontoPreco(DateTimeOffset Quando, double Preco);

/// <summary>Resumo de um produto para os cartões e o detalhe da página Preços.</summary>
public record ResumoPreco(
    ProdutoPreco Produto,
    EstadoPreco? Estado,
    IReadOnlyList<PontoPreco> Pontos,
    double? Atual,
    PontoPreco? Minimo,
    PontoPreco? Maximo,
    PontoPreco? Anterior,      // o preço de antes da última mudança
    DateTimeOffset? MudouEm)   // quando o preço atual começou
{
    /// <summary>Diferença do atual para o anterior (negativa = baixou).</summary>
    public double? Variacao => Atual is { } a && Anterior is { } ant ? a - ant.Preco : null;
}

public static class PrecosCalculos
{
    /// <summary>"kabum.com.br" (sem www.), ou o próprio texto se não for um link.</summary>
    public static string Loja(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) ? (u.Host.StartsWith("www.") ? u.Host[4..] : u.Host) : url;

    /// <summary>Link que o servidor aceita: http(s) com um domínio.</summary>
    public static bool LinkValido(string url) =>
        Uri.TryCreate(url.Trim(), UriKind.Absolute, out var u) && u.Scheme is "http" or "https" && u.Host.Contains('.');

    /// <summary>
    /// Os preços do produto em ordem de tempo. Dos dias resumidos (mais de 90 dias) entram o mínimo e o máximo no horário
    /// em que aconteceram e o último preço no fim do dia; das mudanças recentes, cada preço no início e no fim (última vez visto).
    /// </summary>
    public static List<PontoPreco> Pontos(string produtoId, DadosPrecos d)
    {
        var r = new List<PontoPreco>();
        foreach (var dia in d.Diario.Where(x => x.ProdutoId == produtoId))
        {
            r.Add(new(dia.MinimoEm, dia.Minimo));
            if (dia.MaximoEm != dia.MinimoEm) r.Add(new(dia.MaximoEm, dia.Maximo));
            var fim = new DateTimeOffset(dia.Dia.ToDateTime(new TimeOnly(23, 59)), TimeSpan.FromHours(-3));
            if (fim > dia.MinimoEm && fim > dia.MaximoEm) r.Add(new(fim, dia.Fechamento));
        }
        foreach (var m in d.Historico.Where(x => x.ProdutoId == produtoId))
        {
            r.Add(new(m.Desde, m.Preco));
            if (m.Ate > m.Desde) r.Add(new(m.Ate, m.Preco));
        }
        return [.. r.OrderBy(p => p.Quando)];
    }

    public static ResumoPreco Resumir(ProdutoPreco p, DadosPrecos d)
    {
        var estado = d.Estados.FirstOrDefault(e => e.ProdutoId == p.Id);
        var pontos = Pontos(p.Id, d);
        var atual = estado?.Preco ?? (pontos.Count > 0 ? pontos[^1].Preco : null);

        // Mudanças: cada vez que o preço ficou diferente do anterior
        var mudancas = new List<PontoPreco>();
        foreach (var x in pontos)
            if (mudancas.Count == 0 || Math.Abs(mudancas[^1].Preco - x.Preco) >= 0.005) mudancas.Add(x);

        // Quando o preço CHEGOU no menor/maior valor (início da mudança). Empate: a vez mais recente
        PontoPreco? min = mudancas.Count == 0 ? null : mudancas.Aggregate((a, b) => b.Preco <= a.Preco ? b : a);
        PontoPreco? max = mudancas.Count == 0 ? null : mudancas.Aggregate((a, b) => b.Preco >= a.Preco ? b : a);
        return new ResumoPreco(p, estado, pontos, atual, min, max,
            mudancas.Count >= 2 ? mudancas[^2] : null,
            mudancas.Count > 0 ? mudancas[^1].Quando : null);
    }

    /// <summary>Só os pontos a partir de <paramref name="desde"/>, começando pelo preço que valia naquele momento.</summary>
    public static List<PontoPreco> Desde(IReadOnlyList<PontoPreco> pontos, DateTimeOffset? desde)
    {
        if (desde is not { } inicio) return [.. pontos];
        var r = pontos.Where(p => p.Quando >= inicio).ToList();
        if (pontos.LastOrDefault(p => p.Quando < inicio) is { Quando.Ticks: > 0 } antes) r.Insert(0, antes with { Quando = inicio });
        return r;
    }

    /// <summary>As mudanças de preço, da mais nova para a mais velha: preço, desde quando e até quando foi visto.</summary>
    public static List<(double Preco, DateTimeOffset Desde, DateTimeOffset Ate)> Mudancas(IReadOnlyList<PontoPreco> pontos)
    {
        var r = new List<(double Preco, DateTimeOffset Desde, DateTimeOffset Ate)>();
        foreach (var x in pontos)
        {
            if (r.Count > 0 && Math.Abs(r[^1].Preco - x.Preco) < 0.005) r[^1] = r[^1] with { Ate = x.Quando };
            else r.Add((x.Preco, x.Quando, x.Quando));
        }
        r.Reverse();
        return r;
    }

    /// <summary>"agora há pouco", "há 25 min", "há 3 h", "ontem às 14:05", "12/12 às 09:30".</summary>
    public static string Ha(DateTimeOffset? quando)
    {
        if (quando is not { } q) return "nunca";
        var local = q.ToLocalTime().DateTime;
        var passou = DateTime.Now - local;
        if (passou.TotalMinutes < 2) return "agora há pouco";
        if (passou.TotalMinutes < 60) return $"há {(int)passou.TotalMinutes} min";
        if (passou.TotalHours < 12 && local.Date == DateTime.Today) return $"há {(int)passou.TotalHours} h";
        return Quando(q);
    }

    /// <summary>Próxima verificação: "em instantes", "em 25 min", "em 3 h", "amanhã às 09:30".</summary>
    public static string Daqui(DateTimeOffset quando)
    {
        var falta = quando - DateTimeOffset.Now;
        if (falta.TotalMinutes < 5) return "em instantes"; // o servidor passa a cada 5 minutos
        if (falta.TotalMinutes < 60) return $"em {(int)Math.Ceiling(falta.TotalMinutes)} min";
        if (falta.TotalHours < 12) return $"em {(int)Math.Round(falta.TotalHours)} h";
        var local = quando.ToLocalTime().DateTime;
        return local.Date == DateTime.Today.AddDays(1) ? $"amanhã às {local:HH:mm}" : Quando(quando);
    }

    /// <summary>"hoje às 14:05", "ontem às 14:05", "12/12 às 09:30", "12/12/25 às 09:30".</summary>
    public static string Quando(DateTimeOffset quando)
    {
        var local = quando.ToLocalTime().DateTime;
        var dia = local.Date == DateTime.Today ? "hoje"
            : local.Date == DateTime.Today.AddDays(-1) ? "ontem"
            : local.Year == DateTime.Today.Year ? local.ToString("dd/MM") : local.ToString("dd/MM/yy");
        return $"{dia} às {local:HH:mm}";
    }

    /// <summary>"R$ 20,00 (−9,5%)": quanto e em que porcentagem mudou.</summary>
    public static string Diferenca(double de, double para)
    {
        var d = para - de;
        var pct = de > 0 ? d / de * 100 : 0;
        return $"{(d < 0 ? "−" : "+")}{Formatacao.Money(Math.Abs(d))} ({(pct < 0 ? "−" : "+")}{Formatacao.Num(Math.Abs(pct), 1)}%)";
    }
}
