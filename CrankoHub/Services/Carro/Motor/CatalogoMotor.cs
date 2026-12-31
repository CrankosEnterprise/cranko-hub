using CrankoHub.Models;

namespace CrankoHub.Services;

/// <summary>Opção de uma lista de peças. <paramref name="Dica"/> explica a escolha na tela.</summary>
public record OpcaoPeca(string Chave, string Nome, string? Dica = null);

/// <summary>
/// Motor de fábrica. Potência/torque/rotação e medidas são os da ficha do carro; <paramref name="Aprox"/> marca os que
/// não foram conferidos numa ficha. Nos turbinados, <paramref name="Aspirado"/> é o equivalente sem pressão (base da simulação).
/// </summary>
public record MotorBase(string Chave, string Nome, string Grupo, double Diametro, double Curso, double Biela, double Altura, double Taxa,
    string Cabecote, string Comando, double Cv, double RpmCv, double Torque, double RpmTorque, string Combustivel, string Sistema,
    double Corte, string Cambio, bool Ap = true, int Cilindros = 4, bool Aprox = false,
    (double Cv, double RpmCv, double Torque, double RpmTorque)? Aspirado = null, string? Turbina = null, double Pressao = 0)
{
    public double Litros => SimuladorMotor.Cilindrada(Diametro, Curso, Cilindros) / 1000;
}

/// <param name="Fluxo">Capacidade de respirar em relação ao 8V do AP 1.6/1.8 (1,0).</param>
public record CabecoteBase(string Chave, string Nome, string Grupo, double Adm, double Esc, double Fluxo, string Comando, string Dica);

/// <param name="Aprox">Valores de referência: o cartão do comando manda.</param>
public record ComandoBase(string Chave, string Nome, string Grupo, double DurAdm, double DurEsc, double LevAdm, double LevEsc, double Lobe,
    string Tucho, string Uso, bool Aprox = false, bool Original = false);

public record TurbinaBase(string Chave, string Nome, double RotorFrio, double ArFria, double RotorQuente, double ArQuente, string Geracao, string Mancal);

/// <param name="TorqueMax">Torque que a caixa original aguenta na prática (kgfm).</param>
public record CambioBase(string Chave, string Nome, double[] Marchas, double Diferencial, double TorqueMax, string? Dica = null);

/// <param name="LimiteTaxa">Taxa equivalente (com a pressão) que aguenta sem bater pino.</param>
/// <param name="Consumo">Consumo específico no aspirado (lb/hp·h).</param>
public record CombustivelMotor(string Chave, string Nome, double Potencia, double LimiteTaxa, double Consumo, double Densidade);

/// <summary>
/// Peças da aba Motor. Foco no VW EA827/AP (e nos parentes: 16V, fluxo cruzado, 1.8 20V Turbo); para os outros carros
/// existe o motor "outro", montado pela ficha.
/// Fontes: fichas dos carros (fichacompleta.com.br), anúncios da Sam Cams e da Kuir (comandos) e da Master Power (R4449).
/// </summary>
public static class CatalogoMotor
{
    public const string Outro = "outro";

    public static readonly MotorBase[] Motores =
    [
        new("ap16", "AP 1.6 carburado (gasolina)", "AP 1.6 · 8V", 81, 77.4, 144, 220, 8.5, "8v", "orig18", 80, 5600, 12.7, 2600, "gasolina", "carburador", 6200, "long5"),
        new("ap16a", "AP 1.6 carburado (álcool)", "AP 1.6 · 8V", 81, 77.4, 144, 220, 12, "8v", "orig18", 90, 5600, 13.5, 2600, "etanol", "carburador", 6200, "long5"),
        new("ap16i", "AP 1.6i monoponto — Gol CLi (95 e 96)", "AP 1.6 · 8V", 81, 77.4, 144, 220, 10, "8v", "orig18", 76, 5500, 12.3, 3500, "gasolina", "monoponto", 6200, "long5"),
        new("ap16mi", "AP 1.6 Mi — Gol, Parati, Saveiro (97 a 99)", "AP 1.6 · 8V", 81, 77.4, 144, 220, 10, "8v", "orig18", 88.5, 5500, 13.2, 3250, "gasolina", "injecao", 6300, "long5"),
        new("ap16mi2", "AP 1.6 Mi — Gol, Parati, Saveiro (2000 a 2002)", "AP 1.6 · 8V", 81, 77.4, 144, 220, 10, "8v", "orig18", 92, 5500, 13.8, 3000, "gasolina", "injecao", 6300, "long5"),
        new("ap16flex", "AP 1.6 Power / Total Flex (2003 em diante)", "AP 1.6 · 8V", 81, 77.4, 144, 220, 10, "8v", "orig18", 99, 5750, 14.3, 3000, "etanol", "injecao", 6300, "long5"),
        new("ap18", "AP 1.8 carburado (gasolina)", "AP 1.8 · 8V", 81, 86.4, 144, 220, 8.5, "8v", "orig18", 96, 5400, 14.9, 3200, "gasolina", "carburador", 6300, "long5"),
        new("ap18a", "AP 1.8 carburado (álcool)", "AP 1.8 · 8V", 81, 86.4, 144, 220, 12, "8v", "orig18", 94, 5000, 15.2, 3400, "etanol", "carburador", 6300, "long5"),
        new("ap18s", "AP 1.8 S — GTS (gasolina)", "AP 1.8 · 8V", 81, 86.4, 144, 220, 8.5, "8v", "49g", 97, 5600, 14.7, 3600, "gasolina", "carburador", 6300, "long5"),
        new("ap18sa", "AP 1.8 S — GTS, XR3 (álcool)", "AP 1.8 · 8V", 81, 86.4, 144, 220, 12.3, "8v", "49g", 99, 5600, 14.9, 3600, "etanol", "carburador", 6300, "long5"),
        new("ap18i", "AP 1.8i monoponto — Gol e Parati CLi, GLi, TSi, Atlanta (95 e 96)", "AP 1.8 · 8V", 81, 86.4, 144, 220, 10, "8v", "orig18", 90.6, 5500, 14.3, 3500, "gasolina", "monoponto", 6300, "long5"),
        new("ap18il", "AP 1.8i monoponto — Logus, Pointer (94 a 97)", "AP 1.8 · 8V", 81, 86.4, 144, 220, 8.5, "8v", "orig18", 88.6, 5500, 14.5, 2500, "gasolina", "monoponto", 6300, "long5"),
        new("ap18if", "AP 1.8i monoponto — Escort, Verona (94 a 96)", "AP 1.8 · 8V", 81, 86.4, 144, 220, 8.5, "8v", "orig18", 90.7, 5500, 14.9, 3000, "gasolina", "monoponto", 6300, "long5"),
        new("ap18is", "AP 1.8i monoponto — Santana, Quantum, Versailles (93 a 96)", "AP 1.8 · 8V", 81, 86.4, 144, 220, 8.5, "8v", "orig18", 93, 5500, 14.7, 3500, "gasolina", "monoponto", 6300, "long5"),
        new("ap18isa", "AP 1.8i monoponto — Santana, Quantum (álcool)", "AP 1.8 · 8V", 81, 86.4, 144, 220, 12.3, "8v", "orig18", 99.3, 5600, 15.5, 3600, "etanol", "monoponto", 6300, "long5"),
        new("golf18", "1.8i monoponto — Golf GL (95 a 98)", "AP 1.8 · 8V", 81, 86.4, 144, 220, 10, "8v", "orig18", 89.7, 5500, 14.9, 2500, "gasolina", "monoponto", 6300, "cambio020"),
        new("golf18mi", "1.8 Mi — Golf GL (97)", "AP 1.8 · 8V", 81, 86.4, 144, 220, 10, "8v", "orig18", 96, 5500, 14.7, 3500, "gasolina", "injecao", 6300, "cambio020", Aprox: true),
        new("ap18mi", "AP 1.8 Mi", "AP 1.8 · 8V", 81, 86.4, 144, 220, 10, "8v", "orig18", 98, 5500, 15, 3000, "gasolina", "injecao", 6300, "long5"),
        new("ap18flex", "AP 1.8 Total Flex", "AP 1.8 · 8V", 81, 86.4, 144, 220, 10, "8v", "orig18", 106, 5250, 16, 3000, "etanol", "injecao", 6300, "long5"),
        new("ap20c", "AP 2.0 carburado — Santana, Quantum, Versailles, Logus GLS", "AP 2.0 · 8V", 82.5, 92.8, 144, 220, 9, "8v20", "orig20", 108, 5400, 17.2, 3400, "gasolina", "carburador", 6300, "long5"),
        new("ap2089", "AP 2.0i — Gol GTI (89 a 91), Versailles (até 94)", "AP 2.0 · 8V", 82.5, 92.8, 144, 220, 10, "8v20", "orig20", 120, 5600, 17.5, 3400, "gasolina", "injecao", 6300, "long5"),
        new("ap20", "AP 2.0i — Gol GTI (92 a 94), Santana e Quantum GLi/GLSi", "AP 2.0 · 8V", 82.5, 92.8, 144, 220, 10, "8v20", "orig20", 112, 5600, 17.5, 3400, "gasolina", "injecao", 6300, "long5"),
        new("ap20gti95", "AP 2.0i — Gol GTI, Parati GLSi (95 e 96)", "AP 2.0 · 8V", 82.5, 92.8, 144, 220, 10, "8v20", "orig20", 109, 5250, 17, 3000, "gasolina", "injecao", 6300, "long5"),
        new("ap20p", "AP 2.0i — Pointer GLi/GTI", "AP 2.0 · 8V", 82.5, 92.8, 144, 220, 10.5, "8v20", "orig20", 116, 5600, 17.4, 3000, "gasolina", "injecao", 6300, "long5"),
        new("ap20f", "AP 2.0i — Escort XR3, Verona, Logus GLSi", "AP 2.0 · 8V", 82.5, 92.8, 144, 220, 10, "8v20", "orig20", 116, 5600, 17.7, 3200, "gasolina", "injecao", 6300, "long5"),
        new("ap20fa", "AP 2.0i — Escort XR3, Verona (álcool)", "AP 2.0 · 8V", 82.5, 92.8, 144, 220, 12, "8v20", "orig20", 122.4, 5250, 18.4, 3000, "etanol", "injecao", 6300, "long5"),
        new("ap20mi", "AP 2.0 Mi — Gol, Santana, Parati", "AP 2.0 · 8V", 82.5, 92.8, 144, 220, 10, "8v20", "orig20", 114, 5250, 17.5, 3000, "gasolina", "injecao", 6300, "long5"),
        new("ap2016v", "2.0 16V — Gol e Parati GTI 16V", "Bloco alto e 16V", 82.5, 92.8, 159, 236, 10.5, "16v", "orig16", 141, 6250, 17.8, 4500, "gasolina", "injecao", 7000, "long5gti"),
        new("golf20", "2.0 8V fluxo cruzado — Golf GLX/GTI (95 a 98)", "Bloco alto e 16V", 82.5, 92.8, 159, 236, 10, "8vx", "orig20x", 114, 5400, 16.7, 3200, "gasolina", "injecao", 6300, "cambio020"),
        new("golf20b", "2.0 8V fluxo cruzado — Golf (99 em diante)", "Bloco alto e 16V", 82.5, 92.8, 159, 236, 10, "8vx", "orig20x", 116, 5200, 17.3, 2400, "gasolina", "injecao", 6300, "cambio02j"),
        new("18t150", "1.8 20V Turbo 150 cv — Golf GTI, A3", "1.8 20V Turbo", 81, 86.4, 144, 220, 9.5, "20v", "orig20v", 150, 5700, 21.4, 1750, "gasolina", "injecao", 6700, "cambio02j",
            Aspirado: (123, 6200, 16.8, 4100), Turbina: "k03", Pressao: .55),
        new("18t180", "1.8 20V Turbo 180 cv — Golf GTI, A3", "1.8 20V Turbo", 81, 86.4, 144, 220, 9.5, "20v", "orig20v", 180, 5500, 24, 1950, "gasolina", "injecao", 6700, "cambio02j",
            Aspirado: (123, 6200, 16.8, 4100), Turbina: "k03s", Pressao: .8),
        new("ae1600", "AE-1600 (CHT) carburado — Gol, Voyage, Escort 1.6", "Não é AP", 77, 83.5, 0, 0, 9, "8v", "orig18", 76, 5600, 13.3, 3200, "gasolina", "carburador", 5800, "long5", Ap: false),
    ];

    public static readonly CabecoteBase[] Cabecotes =
    [
        new("8v", "8V fluxo contrário — AP 1.6/1.8", "8v", 38, 33, 1.00, "orig18", "Admissão e escape do mesmo lado. O mais comum e barato de preparar."),
        new("8v20", "8V fluxo contrário — AP 2.0", "8v", 40, 33, 1.06, "orig20", "Válvula de admissão maior. Encaixa direto nos blocos AP 8V."),
        new("8vx", "8V fluxo cruzado — Golf 2.0", "8v", 40, 33, 1.12, "orig20x", "Admissão de um lado e escape do outro: enche melhor. Pede coletores próprios; confira as galerias de água e óleo no bloco baixo."),
        new("16v", "16V — Gol GTI 16V (família ABF)", "16v", 32, 28, 1.35, "orig16", "Duplo comando. No bloco baixo ou de 8V pede pistão com cava de válvula, correia e coletores próprios."),
        new("16vkr", "16V — Golf GTI 1.8 16V importado (KR/PL)", "16v", 32, 28, 1.30, "orig16", "Duplo comando dos anos 80. Mesmos cuidados do ABF."),
        new("20v", "20V — 1.8 Turbo / A3 20V", "20v", 26.9, 29.9, 1.38, "orig20v", "3 válvulas de admissão e 2 de escape. No bloco AP pede adaptar galerias, correia e pistões (o \"AP 20V\")."),
        new(Outro, "Outro cabeçote", "8v", 38, 32, 1.10, "orig18", "Informe os diâmetros das válvulas."),
    ];

    /// <summary>Comandos. Durações anunciadas (cada marca mede de um jeito); os marcados como aproximados não têm cartão conferido.</summary>
    public static readonly ComandoBase[] Comandos =
    [
        new("orig18", "Original AP 1.6/1.8", "8v", 256, 256, 10.0, 10.0, 110, "hidraulico", "Marcha lenta lisa e torque em baixa.", true, true),
        new("orig20", "Original AP 2.0", "8v", 260, 260, 10.4, 10.4, 110, "hidraulico", "Torque cheio desde cedo.", true, true),
        new("orig20x", "Original Golf 2.0 fluxo cruzado", "8v", 258, 258, 10.4, 10.4, 110, "hidraulico", "Suave, de carro de passeio.", true, true),
        new("49g", "49G (049G, o do GTS)", "8v", 272, 272, 10.9, 10.9, 110, "hidraulico", "O clássico: acorda o motor sem estragar a marcha lenta.", true, false),
        new("266", "266° rua / turbo leve", "8v", 266, 266, 11.15, 11.15, 110, "hidraulico", "Pouco cruzamento: bom com turbo pequeno.", true),
        new("272", "272° hidráulico", "8v", 272, 272, 11.0, 11.0, 110, "hidraulico", "Rua, de 3.000 a 6.000 rpm; serve aspirado ou turbo.", true),
        new("276h", "276° hidráulico (Kuir/Aspro 276AH)", "8v", 276, 276, 11.2, 11.2, 109, "hidraulico", "Aspirado de rua mais bravo."),
        new("276m", "276° mecânico (Sam Cams 031)", "8v", 276, 276, 11.2, 11.2, 109, "mecanico", "Aspirado de rua com tucho mecânico."),
        new("288h", "288° hidráulico (SPA)", "8v", 288, 288, 11.7, 11.7, 110, "hidraulico", "Potência em alta, marcha lenta embaralhada.", true),
        new("288m", "288° mecânico (Sam Cams 032)", "8v", 288, 288, 11.0, 11.0, 107, "mecanico", "Muito cruzamento (42°): aspirado de alta."),
        new("294t", "294/290° turbo mecânico (SPA)", "8v", 294, 290, 11.8, 11.6, 113, "mecanico", "Turbo forte, acima de 4.000 rpm.", true),
        new("300", "300° mecânico (Sam Cams CSS)", "8v", 300, 300, 12.1, 12.1, 110, "mecanico", "Pista. Quase não anda abaixo de 3.500 rpm.", true),
        new("312", "312° competição", "8v", 312, 312, 12.8, 12.8, 106, "mecanico", "Arrancada e pista, com taxa alta e corte acima de 7.500 rpm.", true),

        new("orig16", "Original 16V", "16v", 252, 252, 10.2, 10.0, 112, "hidraulico", "O de fábrica.", true, true),
        new("16v268", "268° rua", "16v", 268, 264, 10.8, 10.6, 110, "hidraulico", "Mais giro mantendo a marcha lenta.", true),
        new("16v276", "276° esportivo", "16v", 276, 272, 11.2, 11.0, 109, "hidraulico", "Aspirado forte de rua.", true),
        new("16v288", "288° mecânico", "16v", 288, 284, 11.6, 11.4, 107, "mecanico", "Pista, até uns 8.000 rpm.", true),
        new("16v304", "304° competição", "16v", 304, 300, 12.2, 12.0, 105, "mecanico", "Só competição.", true),

        new("orig20v", "Original 20V", "20v", 230, 234, 7.7, 9.1, 113, "hidraulico", "O de fábrica.", true, true),
        new("20v252", "252° rua / turbo", "20v", 252, 252, 9.0, 9.6, 112, "hidraulico", "Mais fôlego acima de 5.000 rpm.", true),
        new("20v260", "260° turbo forte", "20v", 260, 264, 9.8, 10.2, 110, "hidraulico", "Turbina grande e giro alto; pede molas.", true),
    ];

    public static readonly TurbinaBase[] Turbinas =
    [
        new("k03", "KKK K03 (1.8T 150)", 38, .42, 42, .42, "convencional", "bucha"),
        new("k03s", "KKK K03S (1.8T 180)", 40, .45, 45, .45, "convencional", "bucha"),
        new("t42_36", "T3 .42 / .36 (pega cedo)", 44, .42, 49, .36, "convencional", "bucha"),
        new("t42_48", "T3 .42 / .48 (Master Power R4449)", 44, .42, 49, .48, "convencional", "bucha"),
        new("t50_48", "T3 .50 / .48", 50, .50, 51, .48, "convencional", "bucha"),
        new("t50_63", "T3 .50 / .63", 50, .50, 51, .63, "convencional", "bucha"),
        new("t60_63", "T3/T4 .60 / .63", 54, .60, 56, .63, "convencional", "bucha"),
        new("t70_63", "T3/T4 .70 / .63", 57, .70, 58, .63, "convencional", "bucha"),
        new("t70_82", "T4 .70 / .82", 61, .70, 62, .82, "convencional", "bucha"),
        new("gt2860", "Garrett GT2860RS", 47, .60, 47, .64, "gt", "rolamento"),
        new("gt3071", "Garrett GT3071R", 53, .50, 55, .63, "gt", "rolamento"),
        new("gtx3071", "Garrett GTX3071R", 54, .60, 55, .63, "billet", "rolamento"),
        new("gt3076", "Garrett GT3076R", 57, .60, 55, .82, "gt", "rolamento"),
        new("gt3582", "Garrett GT3582R", 61, .70, 62, .82, "gt", "rolamento"),
        new(Outro, "Outra (digitar as medidas)", 50, .50, 51, .63, "convencional", "bucha"),
    ];

    public static readonly CambioBase[] Cambios =
    [
        new("long5", "Longitudinal 5 marchas — PV (Gol, Voyage, Parati, Saveiro)", [3.45, 1.94, 1.29, .97, .80], 4.11, 28, "Relações do câmbio PV, do Gol GTS."),
        new("long5l", "Longitudinal 5 marchas longo (Santana)", [3.45, 1.94, 1.29, .91, .73], 4.11, 28, "Aproximado: confira o código da sua caixa."),
        new("long4", "Longitudinal 4 marchas", [3.45, 1.94, 1.29, .91], 4.11, 26, "Aproximado: confira o código da sua caixa."),
        new("long5gti", "Longitudinal 5 marchas — Gol GTI 16V", [3.50, 1.94, 1.29, .97, .80], 4.11, 30, "Aproximado: confira o código da sua caixa."),
        new("cambio020", "Transversal 020 — Golf (95 a 98)", [3.45, 1.94, 1.29, .97, .80], 3.94, 22, "Aproximado. É a caixa mais fraca da turma: rebite do diferencial é o ponto crítico."),
        new("cambio02a", "Transversal 02A — Golf GTI 16V / VR6 (cabo)", [3.78, 2.12, 1.46, 1.03, .84], 3.39, 36, "Aproximado. Troca comum para quem passa de 25 kgfm."),
        new("cambio02j", "Transversal 02J — Golf (99 em diante), A3", [3.30, 1.94, 1.31, 1.03, .84], 3.94, 34, "Aproximado: confira o código da sua caixa."),
        new(Outro, "Outro câmbio (digitar as relações)", [3.60, 2.05, 1.40, 1.03, .82], 4.10, 30, "Digite as relações do manual."),
    ];

    public static readonly CombustivelMotor[] Combustiveis =
    [
        new("gasolina", "Gasolina comum / aditivada", 1.00, 12.0, .50, .75),
        new("podium", "Gasolina de alta octanagem", 1.005, 13.2, .50, .75),
        new("corrida", "Gasolina de competição", 1.02, 15.0, .50, .75),
        new("etanol", "Etanol", 1.04, 15.8, .74, .80),
        new("metanol", "Metanol", 1.09, 18.0, 1.05, .79),
        new("gnv", "GNV", .88, 16.0, .45, 0),
    ];

    // ---- Listas simples (a primeira é sempre a original, guardada como null) ----

    public static readonly OpcaoPeca[] Pistoes =
        [new("", "Originais"), new("fundido", "Fundidos novos (reposição)"), new("forjado", "Forjados", "Necessários com turbo forte ou nitro."), new("forjado_top", "Forjados competição")];
    public static readonly OpcaoPeca[] Bielas =
        [new("", "Originais"), new("arp", "Originais com parafusos de alta resistência"), new("forjada_i", "Forjadas, perfil I"), new("forjada_h", "Forjadas, perfil H / X")];
    public static readonly OpcaoPeca[] Virabrequins =
        [new("", "Original"), new("balanceado", "Original balanceado"), new("forjado", "Forjado"), new("billet", "Usinado de tarugo (billet)")];
    public static readonly OpcaoPeca[] Juntas =
        [new("", "Original"), new("aco", "Aço multicamadas (MLS)"), new("prisioneiros", "Original com prisioneiros"), new("aco_prisioneiros", "Aço (MLS) com prisioneiros"), new("oring", "Bloco com O-ring e prisioneiros")];
    public static readonly OpcaoPeca[] Volantes =
        [new("", "Original"), new("aliviado", "Original aliviado", "Não muda o cv: o motor sobe e desce de giro mais rápido."), new("aluminio", "Alumínio / cromo leve", "Não muda o cv: giro mais solto, saída mais difícil.")];
    public static readonly OpcaoPeca[] Lubrificacoes =
        [new("", "Original"), new("radiador", "Radiador de óleo"), new("carter", "Cárter com defletores + radiador de óleo"), new("seco", "Cárter seco")];
    public static readonly OpcaoPeca[] Arrefecimentos =
        [new("", "Original"), new("maior", "Radiador maior + eletroventilador"), new("aluminio", "Radiador de alumínio")];

    public static readonly OpcaoPeca[] Dutos =
        [new("", "Originais"), new("polido", "Limpos e polidos"), new("trabalhado", "Trabalhados (dutos e sedes)"), new("competicao", "Competição (fluxometria)")];
    public static readonly OpcaoPeca[] Molas =
        [new("", "Originais"), new("reforcada", "Reforçadas"), new("dupla", "Duplas com pratos leves")];
    public static readonly OpcaoPeca[] Tuchos =
        [new("", "Do comando escolhido"), new("hidraulico", "Hidráulicos"), new("mecanico", "Mecânicos")];

    public static readonly OpcaoPeca[] Filtros =
        [new("", "Original"), new("inbox", "Esportivo na caixa original"), new("conico", "Cônico no cofre"), new("frio", "Cônico com captação de ar frio")];
    public static readonly OpcaoPeca[] ColetoresAdmissao =
        [new("", "Original"), new("longo", "Dutos longos", "Mais torque em média."), new("curto", "Dutos curtos com plenum", "Mais potência em alta, menos torque embaixo."), new("plenum_turbo", "Plenum fabricado para turbo")];

    public static readonly OpcaoPeca[] Sistemas =
    [
        new("", "Original"), new("carburador", "Carburador (2E, 3E, TLDZ)"), new("weber40", "Dupla Weber 40"), new("weber44", "Dupla Weber 44/48"),
        new("monoponto", "Injeção monoponto"), new("injecao", "Injeção multiponto original de outro carro"), new("chip", "Injeção original remapeada (chip)"),
        new("programavel", "Injeção programável (FuelTech, Pandoo, MegaSquirt...)"), new("itb", "Programável com borboletas individuais (ITB)"),
    ];
    public static readonly OpcaoPeca[] Ignicoes =
        [new("", "Original"), new("modulo", "Módulo de alta energia (tipo MSD)"), new("roda_fonica", "Roda fônica com bobina dupla"), new("individual", "Roda fônica com bobinas individuais")];

    public static readonly OpcaoPeca[] ColetoresEscape =
        [new("", "Original"), new("4x1", "Dimensionado 4x1", "Mais potência em alta."), new("4x2x1", "Dimensionado 4x2x1", "Mais torque em média.")];
    public static readonly OpcaoPeca[] SistemasEscape =
        [new("", "Original"), new("esportivo", "Esportivo com catalisador"), new("livre", "Livre com abafador"), new("reto", "Reto, sem abafador")];

    public static readonly OpcaoPeca[] TiposSobre =
        [new("", "Como saiu de fábrica"), new("aspirado", "Aspirado (tirar a turbina)"), new("turbo", "Turbo"), new("volumetrico", "Compressor volumétrico (blower)"), new("centrifugo", "Compressor centrífugo")];
    public static readonly OpcaoPeca[] Geracoes =
        [new("convencional", "Rotor convencional"), new("gt", "Rotor GT (geração 2)"), new("billet", "Rotor usinado (billet / GTX)"), new("g", "Última geração (G-Series, EFR)")];
    public static readonly OpcaoPeca[] Mancais = [new("bucha", "Buchas"), new("rolamento", "Rolamentos (roletada)")];
    public static readonly OpcaoPeca[] ColetoresTurbo =
        [new("", "Fundido"), new("tubular", "Tubular dimensionado"), new("pulsativo", "Pulsativo (caixa quente dupla)")];
    public static readonly OpcaoPeca[] Intercoolers =
        [new("", "Sem intercooler"), new("pequeno", "Ar-ar pequeno"), new("grande", "Ar-ar grande, frontal"), new("agua", "Água-ar / gelo")];
    public static readonly OpcaoPeca[] Alivios = [new("", "Sem válvula de alívio"), new("espirro", "Válvula de espirro (blow-off)"), new("recirculo", "Válvula de recirculação")];

    public static readonly OpcaoPeca[] Engrenagens =
        [new("", "Originais"), new("reforcada", "Originais com 1ª e 2ª reforçadas"), new("forjada", "Forjadas, dentes retos"), new("dog", "Forjadas com engate rápido (dog box)")];
    public static readonly OpcaoPeca[] Embreagens =
        [new("", "Original"), new("reforcada", "Platô reforçado, disco orgânico"), new("ceramica", "Cerâmica (4 ou 6 pastilhas)"), new("bidisco", "Bidisco"), new("multidisco", "Multidisco de competição")];
    public static readonly OpcaoPeca[] Bloqueios =
        [new("", "Aberto (original)"), new("blocante", "Autoblocante (Torsen, Quaife)"), new("discos", "Autoblocante de discos"), new("soldado", "Bloqueio total / spool")];
    public static readonly OpcaoPeca[] TiposPneu =
        [new("", "De rua"), new("semislick", "Semi-slick"), new("slick", "Slick de arrancada")];

    public static MotorBase? Motor(string? chave) => Motores.FirstOrDefault(m => m.Chave == chave);
    public static CabecoteBase CabecoteDe(string? chave) => Cabecotes.FirstOrDefault(c => c.Chave == chave) ?? Cabecotes[0];
    public static ComandoBase? ComandoDe(string? chave) => Comandos.FirstOrDefault(c => c.Chave == chave);
    public static TurbinaBase? TurbinaDe(string? chave) => Turbinas.FirstOrDefault(t => t.Chave == chave);
    public static CambioBase CambioDe(string? chave) => Cambios.FirstOrDefault(c => c.Chave == chave) ?? Cambios[^1];
    public static CombustivelMotor CombustivelDe(string? chave) => Combustiveis.FirstOrDefault(c => c.Chave == chave) ?? Combustiveis[0];

    private static readonly string[] ModelosAp =
        ["GOL", "PARATI", "SAVEIRO", "VOYAGE", "SANTANA", "QUANTUM", "PASSAT", "APOLO", "LOGUS", "POINTER", "CORDOBA", "IBIZA", "POLO CLASSIC",
         "ESCORT", "VERONA", "VERSAILLES", "ROYALE", "DEL REY", "BELINA", "PAMPA"];

    /// <summary>
    /// Motor de fábrica provável, pela ficha. A FIPE só traz modelo, cilindrada, válvulas e ano (não diz "AP"),
    /// então é um palpite que o usuário pode trocar. "outro" quando não parece um AP.
    /// </summary>
    public static string Identificar(Veiculo v)
    {
        var f = v.Ficha ?? new FichaVeiculo();
        var texto = Formatacao.SemAcentos($" {f.Versao} {v.Nome} ").ToUpperInvariant().Replace('/', ' ');
        var marca = Formatacao.SemAcentos(v.Marca ?? "").ToUpperInvariant();
        if (!(marca.Contains("VOLKS") || marca is "VW" || marca.Contains("FORD") || marca.Contains("AUDI") || marca.Contains("SEAT"))) return Outro;
        // Sem os campos preenchidos, tira do texto da versão
        var lida = FipeService.LerVersao(texto);
        var litros = f.Cilindrada ?? lida.Cilindrada;
        var v16 = (f.Valvulas ?? lida.Valvulas) == 16;
        var turbo = f.Turbo == true || lida.Turbo == true;
        var ano = v.Ano ?? 0;
        var alcool = Formatacao.SemAcentos(f.Combustivel ?? "").ToUpperInvariant() is "ETANOL" or "ALCOOL";
        bool Tem(string nome) => texto.Contains($" {nome} ");

        if (Tem("GOLF") || (Tem("A3") && turbo))
        {
            if (litros == 1.8 && turbo && ano is >= 1997 and <= 2010) return f.PotenciaCv >= 165 || (f.PotenciaCv is null && ano >= 2002) ? "18t180" : "18t150";
            if (Tem("A3") || v16 || turbo) return Outro;
            if (litros == 2.0 && ano is >= 1994 and <= 2014) return ano <= 1998 ? "golf20" : "golf20b";
            if (litros == 1.8 && ano is >= 1994 and <= 1998) return ano == 1997 && Tem("MI") ? "golf18mi" : "golf18";
            return Outro;
        }
        if (turbo || !ModelosAp.Any(Tem) || ano is < 1985 or > 2009) return Outro;
        if (Tem("PASSAT") && ano > 1989) return Outro; // o B3 em diante tem outros motores
        if (marca.Contains("FORD") && ano > 1996) return Outro; // Escort Zetec
        if (v16) return litros is 2.0 ? "ap2016v" : Outro;

        // A injeção aparece no "i" do nome: CLi, GLi, GLSi, 1.8i. A FIPE junta versões ("CLi / CL"), por isso o ano também conta
        var ford = marca.Contains("FORD");
        bool santana = Tem("SANTANA") || Tem("QUANTUM") || Tem("VERSAILLES") || Tem("ROYALE"), pointer = Tem("POINTER") && !Tem("PASSAT"), logus = Tem("LOGUS");
        var injetado = new[] { "CLI", "GLI", "GLSI", "TSI", "GTI", "ATLANTA", "1.6I", "1.8I", "2.0I" }.Any(Tem);
        if (litros is 2.0)
        {
            if (pointer) return "ap20p";
            if (logus) return ano <= 1994 && !injetado ? "ap20c" : "ap20f";
            if (ford && !santana) return alcool ? "ap20fa" : "ap20f";
            if (santana) return ano <= 1994 && !injetado ? "ap20c" : ford && ano <= 1994 ? "ap2089" : ano <= 1996 ? "ap20" : "ap20mi";
            return ano <= 1991 ? "ap2089" : ano <= 1994 ? "ap20" : ano <= 1996 ? "ap20gti95" : "ap20mi";
        }
        if (litros is 1.8)
        {
            if (ano >= 2003) return "ap18flex";
            if (pointer || (logus && (ano >= 1997 || (ano >= 1994 && injetado)))) return "ap18il";
            if (ano >= 1997) return "ap18mi";
            if (injetado && santana && ano >= 1993) return alcool ? "ap18isa" : "ap18is";
            if (injetado && ford && ano >= 1994) return "ap18if";
            if (injetado && !ford && !santana && !logus && ano >= 1995) return "ap18i";
            var esportivo = Tem("GTS") || Tem("XR3") || Tem("SPORT");
            return alcool ? esportivo ? "ap18sa" : "ap18a" : esportivo ? "ap18s" : "ap18";
        }
        // 1.6: de 2009 em diante é o EA111 (VHT). O AE-1600 (CHT) de alguns Gol CL dos anos 90 não dá para distinguir pela FIPE
        if (litros is 1.6 && ano <= 2008)
            return ano >= 2003 ? "ap16flex" : ano >= 2000 ? "ap16mi2" : ano >= 1997 ? "ap16mi" : injetado && ano >= 1995 ? "ap16i" : alcool ? "ap16a" : "ap16";
        return Outro;
    }

    /// <summary>Motor fora do catálogo, montado com o que a ficha tiver (medidas estimadas pela cilindrada).</summary>
    public static MotorBase MotorDaFicha(FichaVeiculo? ficha, double? cv = null, double? torque = null)
    {
        var f = ficha ?? new FichaVeiculo();
        var lida = FipeService.LerVersao(f.Versao ?? ""); // campos vazios: tira do texto da versão
        var valvulas = f.Valvulas ?? lida.Valvulas ?? 0;
        var litros = (f.Cilindrada ?? lida.Cilindrada) is double l and > 0 and < 10 ? l : 1.6;
        var cilindros = valvulas is 6 or 12 && litros <= 1.5 ? 3 : litros >= 2.7 ? 6 : 4;
        var diametro = Math.Round(Math.Cbrt(4 * litros * 1e6 / cilindros / Math.PI / 1.05), 1);
        var curso = Math.Round(diametro * 1.05, 1);
        var turbo = (f.Turbo ?? lida.Turbo) == true;
        var multi = valvulas > 2 * cilindros;
        var (cvN, tqN) = (cv ?? f.PotenciaCv ?? litros * 60, torque ?? f.TorqueKgfm ?? litros * 9.3);
        var comb = Formatacao.SemAcentos(f.Combustivel ?? "").ToUpperInvariant() switch { "FLEX" or "ETANOL" or "ALCOOL" => "etanol", "GNV" => "gnv", _ => "gasolina" };
        return new(Outro, "Outro motor (pela ficha)", "Outros", diametro, curso, 0, 0, turbo ? 9.5 : 10.5, multi ? "16v" : "8v", multi ? "orig16" : "orig18",
            cvN, turbo ? 5500 : multi ? 6200 : 5500, tqN, turbo ? 1900 : multi ? 4300 : 3200, comb, "injecao", multi ? 6700 : 6300, Outro, Ap: false, Cilindros: cilindros,
            Aprox: true, Aspirado: turbo ? (cvN / 1.45, 6000, tqN / 1.5, 4000) : null, Turbina: turbo ? "k03s" : null, Pressao: turbo ? .7 : 0);
    }
}
