namespace CrankoHub.Models;

/// <summary>
/// Tudo o que o aplicativo guarda. O formato JSON é o mesmo do antigo ClaudeParameters (web),
/// então backups exportados de lá podem ser importados aqui sem conversão.
/// </summary>
public class EstadoApp
{
    public int Versao { get; set; } = 1;

    /// <summary>"light", "dark" ou null (segue o tema do Windows).</summary>
    public string? Tema { get; set; }

    public DadosDieta Dieta { get; set; } = new();

    public DadosCarro Carro { get; set; } = new();

    public List<Assinatura> Assinaturas { get; set; } = [];

    public List<ItemEntretenimento> Entretenimento { get; set; } = [];

    public DadosTarefas Tarefas { get; set; } = new();

    public DadosAgenda Agenda { get; set; } = new();

    /// <summary>Produtos do Verificador de Preços (o histórico vem do servidor, ver <see cref="DadosPrecos"/>).</summary>
    public List<ProdutoPreco> Precos { get; set; } = [];

    public Configuracoes Config { get; set; } = new();
}

public class DadosDieta
{
    public PerfilDieta Perfil { get; set; } = new();

    public List<RegistroPeso> Registros { get; set; } = [];
}

public class PerfilDieta
{
    /// <summary>Altura em centímetros.</summary>
    public double? Altura { get; set; }

    /// <summary>Peso meta em kg.</summary>
    public double? Meta { get; set; }

    /// <summary>Lembrar de pesar no Início depois de tantos dias sem registro (0 = não lembrar). Fica na engrenagem da Dieta.</summary>
    public int DiasLembretePeso { get; set; } = PadraoDiasLembretePeso;

    public const int PadraoDiasLembretePeso = 7;
}

public class DadosCarro
{
    public List<Veiculo> Veiculos { get; set; } = [];

    /// <summary>Id do veículo selecionado.</summary>
    public string Ativo { get; set; } = "";

    public List<Abastecimento> Abastecimentos { get; set; } = [];

    public List<Manutencao> Manutencoes { get; set; } = [];

    public List<DocumentoCarro> Documentos { get; set; } = [];
}
