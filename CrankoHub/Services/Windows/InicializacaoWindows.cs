using Microsoft.Win32;

namespace CrankoHub.Services;

/// <summary>Liga/desliga a abertura do CrankoHub junto com o Windows (só para o usuário atual).</summary>
public static class InicializacaoWindows
{
    private const string Chave = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Nome = "CrankoHub";

    /// <summary>Argumento usado ao iniciar com o Windows: abre direto na bandeja.</summary>
    public const string ArgMinimizado = "--minimizado";

    /// <summary>Na versão Dev não mexe no registro: a entrada é do CrankoHub oficial (senão o Windows passaria a abrir a Dev).</summary>
    public static void Aplicar(bool ligado)
    {
        if (Identidade.Dev) return;
        using var run = Registry.CurrentUser.CreateSubKey(Chave);
        if (ligado && Environment.ProcessPath is string exe)
            run.SetValue(Nome, $"\"{exe}\" {ArgMinimizado}");
        else
            run.DeleteValue(Nome, throwOnMissingValue: false);
    }
}
