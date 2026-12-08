using Microsoft.Extensions.Logging;

namespace CrankoHub.Services;

/// <summary>
/// Grava em erros.log (na pasta local do app) os erros que o Blazor registra, como o que mostra a barra
/// "Ocorreu um erro inesperado na interface". Sem isso a exceção se perde e só sobra o botão Recarregar.
/// </summary>
public sealed class LogEmArquivo : ILoggerProvider
{
    private const long TamanhoMaximo = 512 * 1024;
    private static readonly Lock Trava = new();

    public static string Caminho => Path.Combine(ArmazenamentoService.PastaLocal, "erros.log");

    public ILogger CreateLogger(string categoria) => new Registrador(categoria);

    public void Dispose() { }

    private sealed class Registrador(string categoria) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel nivel) => nivel >= LogLevel.Error;

        public void Log<TState>(LogLevel nivel, EventId id, TState estado, Exception? erro, Func<TState, Exception?, string> formatar)
        {
            if (!IsEnabled(nivel)) return;
            var texto = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {nivel} {categoria}: {formatar(estado, erro)}\n{erro}\n\n";
            try
            {
                lock (Trava)
                {
                    Directory.CreateDirectory(ArmazenamentoService.PastaLocal);
                    // Não deixa o arquivo crescer para sempre: passado do limite, recomeça
                    if (File.Exists(Caminho) && new FileInfo(Caminho).Length > TamanhoMaximo) File.Delete(Caminho);
                    File.AppendAllText(Caminho, texto);
                }
            }
            catch { /* o registro de erros nunca pode derrubar o app */ }
        }
    }
}
