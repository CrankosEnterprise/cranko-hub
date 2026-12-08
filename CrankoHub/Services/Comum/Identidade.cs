namespace CrankoHub.Services;

/// <summary>
/// Quem é este aplicativo para o Windows: nome, pasta de dados, instância única e identidade nas notificações.
/// O build de depuração do Windows (Debug, ou -p:CrankoDev=true) é o "CrankoHub Dev": outro app, com pasta,
/// ícone e instância próprios, para rodar ao lado do oficial instalado sem um mexer no outro.
/// Sem a constante DEV (publicação oficial, Linux e Android) tudo continua como "CrankoHub".
/// </summary>
public static class Identidade
{
#if DEV
    public static bool Dev => true;
    public static string Nome => "CrankoHub Dev";
    /// <summary>Usado em pastas, mutex e registro: não pode ter espaço.</summary>
    public static string Id => "CrankoHub-Dev";
#else
    public static bool Dev => false;
    public static string Nome => "CrankoHub";
    public static string Id => "CrankoHub";
#endif
}
