namespace CrankoHub.Services;

/// <summary>
/// Andamento de uma carga demorada (episódios, busca): <see cref="Fracao"/> de 0 a 1 e a etapa atual,
/// para a barra da tela. Fração nula = não dá para medir (barra "indo e voltando").
/// </summary>
public record ProgressoCarga(double? Fracao, string Etapa)
{
    /// <summary>
    /// Repassa o andamento de uma parte do trabalho para o todo: a fração 0..1 da parte vira <paramref name="de"/>..<paramref name="ate"/>.
    /// </summary>
    public static IProgress<ProgressoCarga>? Parte(IProgress<ProgressoCarga>? todo, double de, double ate) =>
        todo is null ? null : new Repasse(p => todo.Report(p with { Fracao = p.Fracao is double f ? de + (ate - de) * Math.Clamp(f, 0, 1) : null }));

    /// <summary>Chama a ação na hora, na mesma thread (o <see cref="Progress{T}"/> do .NET atrasaria para o contexto).</summary>
    public sealed class Repasse(Action<ProgressoCarga> acao) : IProgress<ProgressoCarga>
    {
        public void Report(ProgressoCarga valor) => acao(valor);
    }
}
