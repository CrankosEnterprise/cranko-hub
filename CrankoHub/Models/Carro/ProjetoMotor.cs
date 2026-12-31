namespace CrankoHub.Models;

/// <summary>
/// Um projeto de preparação do motor (aba "Motor" do Carro). Guarda só o que foi trocado: null = peça original.
/// As opções são chaves do <see cref="Services.CatalogoMotor"/>; a conta fica no <see cref="Services.SimuladorMotor"/>.
/// </summary>
public class ProjetoMotor
{
    public string Id { get; set; } = "";
    public string Nome { get; set; } = "";
    public string? Obs { get; set; }

    /// <summary>Motor de fábrica do carro (chave). Null = o que o app identificou pela ficha.</summary>
    public string? MotorOriginal { get; set; }

    /// <summary>Motor usado no projeto (chave). Null = o de fábrica; outro = troca de motor (swap).</summary>
    public string? Motor { get; set; }

    /// <summary>Potência e torque de fábrica do motor trocado, quando diferem do catálogo.</summary>
    public double? MotorCv { get; set; }
    public double? MotorTorque { get; set; }

    /// <summary>Corte de giro (rpm).</summary>
    public double? Corte { get; set; }

    public PecasBloco Bloco { get; set; } = new();
    public PecasCabecote Cabecote { get; set; } = new();
    public PecasComando Comando { get; set; } = new();
    public PecasAdmissao Admissao { get; set; } = new();
    public PecasAlimentacao Alimentacao { get; set; } = new();
    public PecasEscape Escape { get; set; } = new();
    public PecasSobrealimentacao Sobre { get; set; } = new();
    public PecasTransmissao Transmissao { get; set; } = new();

    /// <summary>Nitro: potência do "shot" (cv).</summary>
    public double? NitroCv { get; set; }
}

public class PecasBloco
{
    public double? Diametro { get; set; }
    public double? Curso { get; set; }
    public double? Biela { get; set; }
    /// <summary>Altura do bloco, do centro do virabrequim à face (mm). AP: 220 no baixo, 236 no alto.</summary>
    public double? Altura { get; set; }
    public double? Taxa { get; set; }

    // Só para a calculadora de taxa
    public double? CamaraCc { get; set; }
    public double? JuntaMm { get; set; }
    /// <summary>Volume na cabeça do pistão: positivo = cava, negativo = cabeçudo.</summary>
    public double? PistaoCc { get; set; }
    /// <summary>Distância do pistão à face do bloco no ponto morto superior.</summary>
    public double? DeckMm { get; set; }

    public string? Pistoes { get; set; }
    public string? Bielas { get; set; }
    public string? Virabrequim { get; set; }
    public string? Junta { get; set; }
    public string? Volante { get; set; }
    public string? Lubrificacao { get; set; }
    public string? Arrefecimento { get; set; }
}

public class PecasCabecote
{
    public string? Tipo { get; set; }
    public double? ValvulaAdm { get; set; }
    public double? ValvulaEsc { get; set; }
    public string? Dutos { get; set; }
    public string? Molas { get; set; }
    public string? Tuchos { get; set; }
}

public class PecasComando
{
    public string? Modelo { get; set; }
    public double? DuracaoAdm { get; set; }
    public double? DuracaoEsc { get; set; }
    public double? LevanteAdm { get; set; }
    public double? LevanteEsc { get; set; }
    public double? Lobe { get; set; }
    /// <summary>Polia regulável: graus de avanço (+) ou atraso (-).</summary>
    public double? Enquadramento { get; set; }
}

public class PecasAdmissao
{
    public string? Filtro { get; set; }
    public string? Coletor { get; set; }
    public double? BorboletaMm { get; set; }
}

public class PecasAlimentacao
{
    public string? Sistema { get; set; }
    public string? Combustivel { get; set; }
    public int? Bicos { get; set; }
    public double? BicoLbH { get; set; }
    public double? BombaLh { get; set; }
    public string? Ignicao { get; set; }
}

public class PecasEscape
{
    public string? Coletor { get; set; }
    public string? Sistema { get; set; }
    public double? Polegadas { get; set; }
}

public class PecasSobrealimentacao
{
    /// <summary>null = como o motor saiu de fábrica; "aspirado", "turbo", "volumetrico" ou "centrifugo".</summary>
    public string? Tipo { get; set; }
    public string? Turbina { get; set; }
    /// <summary>Menor diâmetro do rotor do compressor (mm).</summary>
    public double? RotorFrio { get; set; }
    public double? ArFria { get; set; }
    /// <summary>Menor diâmetro do rotor da turbina, o eixo (mm).</summary>
    public double? RotorQuente { get; set; }
    public double? ArQuente { get; set; }
    public string? Geracao { get; set; }
    public string? Mancal { get; set; }
    public string? ColetorTurbo { get; set; }
    /// <summary>Pressão de trabalho em bar (≈ kgf/cm²).</summary>
    public double? Pressao { get; set; }
    public string? Intercooler { get; set; }
    public double? WastegateMm { get; set; }
    public string? Alivio { get; set; }
}

public class PecasTransmissao
{
    public string? Cambio { get; set; }
    /// <summary>Relações da 1ª em diante. Null = as do câmbio escolhido.</summary>
    public List<double>? Marchas { get; set; }
    public double? Diferencial { get; set; }
    public string? Engrenagens { get; set; }
    public string? Embreagem { get; set; }
    public string? Bloqueio { get; set; }
    /// <summary>Medida do pneu de tração (ex.: "195/50 R15").</summary>
    public string? Pneu { get; set; }
    public string? TipoPneu { get; set; }
    public double? PesoKg { get; set; }
}
