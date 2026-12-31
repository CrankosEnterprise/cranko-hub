using System.Globalization;
using System.Text.RegularExpressions;
using CrankoHub.Models;

namespace CrankoHub.Services;

public enum NivelAviso { Info, Atencao, Critico }

public record AvisoMotor(NivelAviso Nivel, string Titulo, string Texto);

/// <summary>Quanto um grupo de peças mudou, já somado aos anteriores.</summary>
public record EtapaMotor(string Nome, double Cv, double Torque);

public record PontoCurva(double Rpm, double Cv, double Torque);

public record DesempenhoMotor(double? ZeroACem, double? Quatrocentos, double Final, IReadOnlyList<double> VelocidadePorMarcha);

public record ResultadoMotor(
    MotorBase Original, MotorBase Motor,
    double CvOriginal, double TorqueOriginal, double RpmCvOriginal, double RpmTorqueOriginal,
    double Cv, double Torque, double RpmCv, double RpmTorque,
    IReadOnlyList<PontoCurva> CurvaOriginal, IReadOnlyList<PontoCurva> Curva,
    IReadOnlyList<EtapaMotor> Etapas, IReadOnlyList<AvisoMotor> Avisos,
    double Litros, double Taxa, double? AlturaPistao, double? RelacaoRl, double VelocidadePistao, double Corte,
    double Pressao, double? RpmPressaoCheia, double? LimiteTurbina,
    double BicoLbH, double BombaLh, double? CvDosBicos,
    DesempenhoMotor? DesempenhoOriginal, DesempenhoMotor? Desempenho)
{
    /// <summary>Potência na roda: perda de ~14% na transmissão.</summary>
    public double CvRoda => Cv * SimuladorMotor.Rendimento;

    public double TorqueEm(double rpm) => SimuladorMotor.TorqueEm(Curva, rpm);
    public double TorqueOriginalEm(double rpm) => SimuladorMotor.TorqueEm(CurvaOriginal, rpm);
}

/// <summary>
/// Estima a curva de potência e torque de um <see cref="ProjetoMotor"/>. Parte do cv e do torque de fábrica (os da ficha) e
/// desloca a curva conforme as peças:
/// <list type="bullet">
/// <item>cilindrada, taxa, combustível e enchimento mudam a altura do torque;</item>
/// <item>cabeçote, comando, coletores e corte mudam em que giro ele aparece;</item>
/// <item>a pressão multiplica o torque a partir do giro em que a turbina enche, até o limite de vazão das duas caixas;</item>
/// <item>borboleta e escape pequenos seguram a potência em alta.</item>
/// </list>
/// É uma estimativa para comparar receitas: o acerto e o dinamômetro é que dão o número final. Sem peças trocadas, o
/// resultado é exatamente o original.
/// </summary>
public static partial class SimuladorMotor
{
    /// <summary>Monoponto (original, remapeada ou escolhida): um bico só, no corpo de borboleta.</summary>
    public static bool BicoUnico(MotorBase m, ProjetoMotor p) =>
        (p.Alimentacao.Sistema ?? m.Sistema) == "monoponto" || (m.Sistema == "monoponto" && p.Alimentacao.Sistema == "chip");

    public static int BicosDe(MotorBase m, ProjetoMotor p) => p.Alimentacao.Bicos is int n and > 0 ? n : BicoUnico(m, p) ? 1 : m.Cilindros;

    /// <summary>cv = kgfm × rpm / 716,2</summary>
    private const double K = 716.2;
    public const double Rendimento = .86;
    private const double Atm = 1.013;

    public static double Cilindrada(double diametroMm, double cursoMm, int cilindros) => Math.PI / 4 * diametroMm * diametroMm * cursoMm * cilindros / 1000;

    /// <summary>Taxa de compressão pelas medidas: volume do cilindro sobre o que sobra em cima (câmara + junta + pistão + folga).</summary>
    public static double? TaxaPelasMedidas(double diametro, double curso, double? camaraCc, double? juntaMm, double? pistaoCc, double? deckMm)
    {
        if (camaraCc is not > 0) return null;
        var area = Math.PI / 4 * diametro * diametro / 1000; // cm³ por mm
        var morto = camaraCc.Value + area * ((juntaMm ?? 1.6) + (deckMm ?? 0)) + (pistaoCc ?? 0);
        return morto > 0 ? (area * curso + morto) / morto : null;
    }

    public static double TorqueEm(IReadOnlyList<PontoCurva> curva, double rpm)
    {
        if (curva.Count == 0 || rpm > curva[^1].Rpm) return 0;
        var i = 0;
        while (i < curva.Count && curva[i].Rpm < rpm) i++;
        if (i == 0) return curva[0].Torque;
        var (a, b) = (curva[i - 1], curva[i]);
        return a.Torque + (b.Torque - a.Torque) * (rpm - a.Rpm) / (b.Rpm - a.Rpm);
    }

    // ----- Curva -----

    /// <summary>Tudo o que a curva usa, já resolvido (peça do projeto ou original).</summary>
    private sealed record Conta(double[] Rpm, double[] Torque, double Taxa, double TaxaEquivalente, double LimiteTaxa, double Pressao, double? RpmCheia, double? Limite, double RpmPotencia, double MaxBorboleta, double MaxEscape)
    {
        public (double Cv, double RpmCv, double Tq, double RpmTq) Picos(Func<double, double> ajuste)
        {
            double cv = 0, rc = 0, tq = 0, rt = 0;
            for (var i = 0; i < Rpm.Length; i++)
            {
                var t = Torque[i] * ajuste(Rpm[i]);
                var p = t * Rpm[i] / K;
                if (p > cv) (cv, rc) = (p, Rpm[i]);
                if (t > tq) (tq, rt) = (t, Rpm[i]);
            }
            return (cv, rc, tq, rt);
        }
    }

    /// <summary>Mínimo "macio": a potência encosta no limite em vez de bater nele.</summary>
    private static double Limitar(double valor, double limite, double dureza) => valor <= 0 ? 0 : valor / Math.Pow(1 + Math.Pow(valor / limite, dureza), 1 / dureza);

    private static Conta Calcular(MotorBase m, ProjetoMotor p)
    {
        var na = m.Aspirado ?? (m.Cv, m.RpmCv, m.Torque, m.RpmTorque);
        double mT = 1, nP = na.RpmCv, nT = na.RpmTorque;
        // r: torque no giro da potência ÷ torque máximo (o quanto a curva cai em alta)
        var r = Math.Clamp(na.Cv * K / na.RpmCv / na.Torque, .55, .97);
        var tMax = na.Cv * K / na.RpmCv / r;

        // Bloco: mais cilindrada = mais torque, mas o mesmo cabeçote enche menos em alta
        var b = p.Bloco;
        var cil = Cilindrada(b.Diametro ?? m.Diametro, b.Curso ?? m.Curso, m.Cilindros) / Cilindrada(m.Diametro, m.Curso, m.Cilindros);
        mT *= cil;
        nP *= Math.Pow(cil, -.35);
        nT *= Math.Pow(cil, -.35);

        // Taxa: rendimento do ciclo (com desconto, porque atrito e perdas também sobem)
        var taxa = Math.Clamp(b.Taxa ?? m.Taxa, 5, 20);
        static double Eta(double x) => 1 - Math.Pow(x, -.3);
        mT *= Math.Pow(Eta(taxa) / Eta(m.Taxa), .7);

        // Cabeçote
        var cabOrig = CatalogoMotor.CabecoteDe(m.Cabecote);
        var cab = CatalogoMotor.CabecoteDe(p.Cabecote.Tipo ?? m.Cabecote);
        var dutos = p.Cabecote.Dutos switch { "polido" => 1.04, "trabalhado" => 1.10, "competicao" => 1.18, _ => 1 };
        var valvulas = Math.Pow((p.Cabecote.ValvulaAdm ?? cab.Adm) / cab.Adm, .8) * Math.Pow((p.Cabecote.ValvulaEsc ?? cab.Esc) / cab.Esc, .4);
        var fluxo = cab.Fluxo / cabOrig.Fluxo * dutos * valvulas;
        mT *= Math.Pow(fluxo, .2);
        nP *= Math.Pow(fluxo, .6);
        nT *= Math.Pow(fluxo, .7);

        // Comando, comparado com o original daquele cabeçote
        var refCmd = CatalogoMotor.ComandoDe(p.Cabecote.Tipo is null || p.Cabecote.Tipo == m.Cabecote ? m.Comando : cab.Comando)!;
        var c = p.Comando;
        var dur = (.65 * (c.DuracaoAdm ?? refCmd.DurAdm) + .35 * (c.DuracaoEsc ?? refCmd.DurEsc)) / (.65 * refCmd.DurAdm + .35 * refCmd.DurEsc);
        var lev = (.65 * (c.LevanteAdm ?? refCmd.LevAdm) + .35 * (c.LevanteEsc ?? refCmd.LevEsc)) / (.65 * refCmd.LevAdm + .35 * refCmd.LevEsc);
        nP *= Math.Pow(dur, .75);
        nT *= Math.Pow(dur, 2);
        mT *= Math.Pow(lev, .25) * (1 + ((refCmd.Lobe - (c.Lobe ?? refCmd.Lobe)) * .003));
        var giro = 1 - (c.Enquadramento ?? 0) * .006; // avançar enche antes; atrasar joga para cima
        nP *= giro;
        nT *= giro;

        // Admissão
        double ganhoAlta = p.Admissao.Filtro switch { "inbox" => 1.005, "conico" => 1.008, "frio" => 1.015, _ => 1 };
        switch (p.Admissao.Coletor)
        {
            case "longo": mT *= 1.02; nP *= .98; nT *= .96; break;
            case "curto": mT *= .995; nP *= 1.05; nT *= 1.08; break;
            case "plenum_turbo": nP *= 1.03; nT *= 1.03; break;
        }

        // Alimentação e ignição
        var comb = CatalogoMotor.CombustivelDe(p.Alimentacao.Combustivel ?? m.Combustivel);
        mT *= comb.Potencia / CatalogoMotor.CombustivelDe(m.Combustivel).Potencia;
        var sistema = p.Alimentacao.Sistema ?? m.Sistema;
        double Sis(string s) => s switch { "carburador" => .97, "weber40" => 1.02, "weber44" => 1.03, "monoponto" => .975, "chip" => 1.03, "programavel" => 1.03, "itb" => 1.06, _ => 1 };
        mT *= Math.Sqrt(Sis(sistema) / Sis(m.Sistema));
        ganhoAlta *= Math.Sqrt(Sis(sistema) / Sis(m.Sistema));
        mT *= p.Alimentacao.Ignicao switch { "modulo" => 1.003, "roda_fonica" => 1.008, "individual" => 1.01, _ => 1 };

        // Sobrealimentação
        var s = p.Sobre;
        var tipo = s.Tipo ?? (m.Turbina is null ? "aspirado" : "turbo");
        var turbo = tipo == "turbo";
        var deFabrica = s.Tipo is null;
        var pressao = tipo == "aspirado" ? 0 : Math.Clamp(s.Pressao ?? (deFabrica ? m.Pressao : .8), 0, 5);

        // Escape: coletor dimensionado só vale sem turbina
        if (!turbo)
            switch (p.Escape.Coletor)
            {
                case "4x1": mT *= 1.02; nP *= 1.03; nT *= 1.04; break;
                case "4x2x1": mT *= 1.035; nP *= 1.015; break;
            }
        ganhoAlta *= p.Escape.Sistema switch { "esportivo" => 1.015, "livre" => 1.025, "reto" => 1.03, _ => 1 };

        // Detonação: taxa "equivalente" com a pressão contra o que o combustível aguenta
        var intercooler = s.Intercooler ?? (deFabrica && pressao > 0 ? "pequeno" : null);
        var quente = pressao > 0 && intercooler is null ? 1.06 : 1;
        var equivalente = taxa * Math.Sqrt(1 + pressao / Atm) * quente;
        var equivalenteOrig = m.Taxa * Math.Sqrt(1 + m.Pressao / Atm);
        var limiteOrig = CatalogoMotor.CombustivelDe(m.Combustivel).LimiteTaxa;
        // Se o motor já passa do limite de fábrica (injeção direta, sensor de detonação), o limite dele é o dele
        var limite = comb.LimiteTaxa + (cab.Grupo == "8v" ? 0 : .4) + Math.Max(0, equivalenteOrig - limiteOrig);
        var excesso = Math.Max(0, equivalente - limite);
        mT *= Math.Max(.7, 1 - .05 * excesso); // ponto atrasado para não bater

        // Turbina: quanto as duas caixas deixam passar e em que giro enche
        double? limiteTurbo = null, cheia = null;
        var litros = Cilindrada(b.Diametro ?? m.Diametro, b.Curso ?? m.Curso, m.Cilindros) / 1000;
        if (turbo && pressao > 0)
        {
            var t = CatalogoMotor.TurbinaDe(s.Turbina ?? m.Turbina ?? "t42_48")!;
            double frio = s.RotorFrio ?? t.RotorFrio, arF = s.ArFria ?? t.ArFria, quenteMm = s.RotorQuente ?? t.RotorQuente, arQ = s.ArQuente ?? t.ArQuente;
            var ger = (s.Geracao ?? t.Geracao) switch { "gt" => .172, "billet" => .20, "g" => .228, _ => .165 };
            var maxFrio = ger * frio * frio * Math.Pow(arF / .5, .12);
            var maxQuente = 460 * Math.Pow(quenteMm / 55, 2) * Math.Sqrt(arQ / .63) * (s.ColetorTurbo is "tubular" or "pulsativo" ? 1.05 : 1);
            limiteTurbo = Math.Min(maxFrio, maxQuente);
            cheia = 3300 * Math.Pow(maxQuente / 338, .7) * Math.Pow(2 / litros, .8) * Math.Pow(frio / 47, .3)
                    * Math.Pow(Math.Max(pressao, .3), .2)
                    * ((s.Mancal ?? t.Mancal) == "rolamento" ? .95 : 1)
                    * (s.ColetorTurbo switch { "pulsativo" => .90, "tubular" => .97, _ => 1 })
                    * (cab.Grupo == "8v" ? 1 : .96);
        }
        var etaPressao = intercooler switch { "pequeno" => .76, "grande" => .84, "agua" => .87, _ => .66 };

        // Restrições, em relação ao que o motor original já pedia
        var pr = 1 + pressao / Atm;
        var maxBorboleta = (p.Admissao.BorboletaMm is double mm and > 0 ? .075 * mm * mm : 2.2 * na.Cv) * pr;
        if ((sistema != m.Sistema || BicoUnico(m, p)) && p.Admissao.BorboletaMm is null)
            maxBorboleta = (BicoUnico(m, p) ? "monoponto" : sistema) switch { "carburador" => 150 * pr, "monoponto" => 160 * pr, "weber40" => 230 * pr, "weber44" => 300 * pr, "itb" => 400 * pr, _ => maxBorboleta };
        var maxEscape = p.Escape.Polegadas is double pol and > 0 ? 58 * pol * pol : 1.9 * m.Cv;

        var corte = Math.Clamp(p.Corte ?? m.Corte, 3000, 12000);
        nT = Math.Min(nT, nP * .92);
        var queda = Math.Max(1.2, r * (nP - nT) / nP / (1 - r)); // expoente que põe o pico de potência em nP
        var n = (int)((corte - 1000) / 50) + 1;
        double[] rpm = new double[n], tq = new double[n];
        for (var i = 0; i < n; i++)
        {
            var x = rpm[i] = 1000 + i * 50;
            var baixa = (nT - x) / nT;
            var t = x <= nT ? 1 - .5 * baixa * baixa : 1 - (1 - r) * Math.Pow((x - nT) / (nP - nT), queda);
            t = Math.Max(t, 0) * tMax * mT;
            t *= 1 + (ganhoAlta - 1) * Math.Clamp((x - 1500) / 3500, 0, 1);

            if (pressao > 0)
            {
                var bar = tipo switch
                {
                    "volumetrico" => pressao * Math.Min(1, x / 1800),
                    "centrifugo" => pressao * Math.Min(1, Math.Pow(x / corte, 2)),
                    _ => pressao / (1 + Math.Exp(-(x - (cheia!.Value - 700)) / 230)),
                };
                t *= 1 + bar / Atm * etaPressao;
                if (tipo is "volumetrico") t *= .95; // a polia rouba parte da potência
                if (tipo is "centrifugo") t *= 1 - .06 * Math.Pow(x / corte, 2);
            }

            var pot = t * x / K;
            if (limiteTurbo is double lt) pot = Limitar(pot, lt, 8);
            pot = Limitar(Limitar(pot, maxBorboleta, 6), maxEscape, 6);
            // O nitro leva o próprio oxigênio: não depende da borboleta nem da turbina
            if (p.NitroCv is double shot and > 0) pot += shot * Math.Clamp((x - 2500) / 500, 0, 1);
            tq[i] = pot * K / x;
        }
        return new(rpm, tq, taxa, equivalente, limite, pressao, cheia, limiteTurbo, nP, maxBorboleta, maxEscape);
    }

    // ----- Projeto -----

    /// <summary>Potência e torque de fábrica do carro: os da ficha; o que faltar vem do catálogo, na mesma proporção.</summary>
    public static MotorBase MotorOriginal(Veiculo v, string? chave)
    {
        var f = v.Ficha;
        chave ??= CatalogoMotor.Identificar(v);
        var m = CatalogoMotor.Motor(chave) ?? CatalogoMotor.MotorDaFicha(f);
        return ComFicha(m, f?.PotenciaCv, f?.TorqueKgfm);
    }

    private static MotorBase ComFicha(MotorBase m, double? cv, double? torque)
    {
        if (cv is not > 0) cv = null;
        if (torque is not > 0) torque = null;
        var cvN = cv ?? m.Cv * (torque / m.Torque ?? 1);
        var tqN = torque ?? m.Torque * (cv / m.Cv ?? 1);
        return m with
        {
            Cv = cvN, Torque = tqN,
            Aspirado = m.Aspirado is { } a ? (a.Cv * cvN / m.Cv, a.RpmCv, a.Torque * tqN / m.Torque, a.RpmTorque) : null,
        };
    }

    public static ResultadoMotor Simular(Veiculo v, ProjetoMotor p)
    {
        var original = MotorOriginal(v, p.MotorOriginal);
        var trocou = p.Motor is not null && p.Motor != original.Chave;
        var motor = !trocou ? original
            : ComFicha(CatalogoMotor.Motor(p.Motor) ?? CatalogoMotor.MotorDaFicha(null, p.MotorCv, p.MotorTorque), p.MotorCv, p.MotorTorque);

        var (curvaOrig, _) = Curva(original, new ProjetoMotor());
        var fabrica = Resumo(original, new ProjetoMotor());

        // Soma um grupo de peças por vez: a diferença entre um passo e o anterior é o que aquele grupo rendeu
        var parcial = new ProjetoMotor { Corte = trocou ? null : p.Corte };
        var etapas = new List<EtapaMotor>();
        var antes = (original.Cv, original.Torque);
        void Etapa(string nome, Action? aplicar = null)
        {
            aplicar?.Invoke();
            var a = Resumo(motor, parcial);
            var (dCv, dTq) = (a.Cv - antes.Cv, a.Tq - antes.Torque);
            if (Math.Abs(dCv) >= .05 || Math.Abs(dTq) >= .005) etapas.Add(new(nome, dCv, dTq));
            antes = (a.Cv, a.Tq);
        }
        Etapa(trocou ? "Troca de motor" : "Corte de giro");
        if (trocou && p.Corte is not null) Etapa("Corte de giro", () => parcial.Corte = p.Corte);
        Etapa("Bloco e taxa", () => parcial.Bloco = p.Bloco);
        Etapa("Cabeçote", () => parcial.Cabecote = p.Cabecote);
        Etapa("Comando", () => parcial.Comando = p.Comando);
        Etapa("Admissão", () => parcial.Admissao = p.Admissao);
        Etapa("Alimentação, combustível e ignição", () => parcial.Alimentacao = p.Alimentacao);
        Etapa("Escape", () => parcial.Escape = p.Escape);
        Etapa("Turbo / compressor", () => parcial.Sobre = p.Sobre);
        Etapa("Nitro", () => parcial.NitroCv = p.NitroCv);

        var (curva, conta) = Curva(motor, p);
        var final = Resumo(motor, p);

        // Medidas
        var b = p.Bloco;
        double diam = b.Diametro ?? motor.Diametro, curso = b.Curso ?? motor.Curso, biela = b.Biela ?? motor.Biela, altura = b.Altura ?? motor.Altura;
        var corte = conta.Rpm[^1];
        double? alturaPistao = biela > 0 && altura > 0 ? altura - curso / 2 - biela : null;
        double? rl = biela > 0 ? curso / 2 / biela : null;

        // Combustível: bico com 85% de abertura; com pressão a mistura é mais rica
        var comb = CatalogoMotor.CombustivelDe(p.Alimentacao.Combustivel ?? motor.Combustivel);
        var consumo = comb.Consumo * (conta.Pressao > 0 ? 1.2 : 1);
        var nBicos = BicosDe(motor, p);
        var lbHora = final.Cv * .986 * consumo;
        var bico = lbHora / nBicos / .85;
        var bomba = comb.Densidade > 0 ? lbHora * .4536 / comb.Densidade * 1.2 : 0;
        double? cvDosBicos = p.Alimentacao.BicoLbH is double lb and > 0 ? lb * nBicos * .85 / consumo / .986 : null;

        var cambioOrig = CatalogoMotor.CambioDe(original.Cambio);
        var peso = v.Ficha?.PesoKg;
        var tr = p.Transmissao;
        var desOrig = Desempenho(curvaOrig, cambioOrig.Marchas, cambioOrig.Diferencial, null, null, peso);
        var cambio = CatalogoMotor.CambioDe(tr.Cambio ?? original.Cambio);
        var des = Desempenho(curva, tr.Marchas is { Count: > 0 } ms ? [.. ms] : cambio.Marchas, tr.Diferencial ?? cambio.Diferencial, tr.Pneu, tr.TipoPneu, tr.PesoKg ?? peso, tr.Bloqueio);

        var res = new ResultadoMotor(original, motor, original.Cv, original.Torque, fabrica.RpmCv, fabrica.RpmTq, final.Cv, final.Tq, final.RpmCv, final.RpmTq,
            curvaOrig, curva, etapas, [], Cilindrada(diam, curso, motor.Cilindros) / 1000, conta.Taxa, alturaPistao, rl, 2 * curso * corte / 60000, corte,
            conta.Pressao, conta.RpmCheia, conta.Limite, bico, bomba, cvDosBicos, desOrig, des);
        return res with { Avisos = Avisos(p, res, conta, cambio, trocou) };
    }

    /// <summary>Correção para a curva bater com o cv e o torque de fábrica (nos aspirados já bate; nos turbinados falta acertar a pressão).</summary>
    private static Func<double, double> Ajuste(MotorBase m, out (double Cv, double RpmCv, double Tq, double RpmTq) fabrica)
    {
        var conta = Calcular(m, new ProjetoMotor());
        var bruto = conta.Picos(_ => 1);
        double kP = m.Cv / bruto.Cv, kT = m.Torque / bruto.Tq, x0 = bruto.RpmTq, x1 = Math.Max(bruto.RpmCv, bruto.RpmTq + 1);
        double Linear(double n) => kT + (kP - kT) * Math.Clamp((n - x0) / (x1 - x0), 0, 1);
        fabrica = conta.Picos(Linear);
        return Linear;
    }

    private static (double Cv, double RpmCv, double Tq, double RpmTq) Resumo(MotorBase m, ProjetoMotor p)
    {
        var ajuste = Ajuste(m, out var fab);
        var a = Calcular(m, p).Picos(ajuste);
        // Giros: nos aspirados, na proporção do giro da ficha; nos turbinados mexidos, o da própria curva
        var igual = Math.Abs(a.Cv - fab.Cv) < .01 && Math.Abs(a.Tq - fab.Tq) < .001;
        double Giro(double x, double x0, double ficha) => igual ? ficha : m.Aspirado is null ? Math.Min(Math.Round(ficha * x / x0 / 50) * 50, x + 300) : x;
        return (m.Cv * a.Cv / fab.Cv, Giro(a.RpmCv, fab.RpmCv, m.RpmCv), m.Torque * a.Tq / fab.Tq, Giro(a.RpmTq, fab.RpmTq, m.RpmTorque));
    }

    private static (List<PontoCurva> Curva, Conta Conta) Curva(MotorBase m, ProjetoMotor p)
    {
        var ajuste = Ajuste(m, out _);
        var c = Calcular(m, p);
        return (c.Rpm.Select((n, i) => { var t = c.Torque[i] * ajuste(n); return new PontoCurva(n, t * n / K, t); }).ToList(), c);
    }

    // ----- Avisos -----

    private static List<AvisoMotor> Avisos(ProjetoMotor p, ResultadoMotor r, Conta conta, CambioBase cambio, bool trocou)
    {
        var l = new List<AvisoMotor>();
        void Info(string t, string x) => l.Add(new(NivelAviso.Info, t, x));
        void Atencao(string t, string x) => l.Add(new(NivelAviso.Atencao, t, x));
        void Critico(string t, string x) => l.Add(new(NivelAviso.Critico, t, x));
        string N(double v, int casas = 0) => Formatacao.Num(v, casas);
        var m = r.Motor;
        var b = p.Bloco;
        var ap = m.Ap;
        var forte = r.Cv > m.Cv * 1.02;

        // Detonação
        var excesso = conta.TaxaEquivalente - conta.LimiteTaxa;
        var comb = CatalogoMotor.CombustivelDe(p.Alimentacao.Combustivel ?? m.Combustivel);
        if (excesso > 1.5) Critico("Vai bater pino", $"Taxa {N(conta.Taxa, 1)}:1 {(conta.Pressao > 0 ? $"com {N(conta.Pressao, 1)} bar " : "")}é demais para {comb.Nome.ToLowerInvariant()}. Baixe a taxa ou a pressão, ou use etanol. A conta já supõe o ponto atrasado.");
        else if (excesso > .1) Atencao("No limite da detonação", $"Com {comb.Nome.ToLowerInvariant()} o ponto terá de ser atrasado. Um combustível de mais octanagem ou taxa menor dá folga.");

        // Resistência (limites práticos, não de fábrica)
        void Resistencia(string peca, double limite, string solucao)
        {
            if (!forte) return;
            if (r.Cv > limite * 1.15) Critico($"{peca}: acima do limite", $"Costumam aguentar perto de {N(limite)} cv. {solucao}");
            else if (r.Cv > limite * .92) Atencao($"{peca}: no limite", $"Costumam aguentar perto de {N(limite)} cv. {solucao}");
        }
        double Base(double doAp) => ap ? doAp : Math.Max(m.Cv * 1.6, 120) * doAp / 230;
        Resistencia("Pistões", b.Pistoes switch { "forjado" => 600, "forjado_top" => 900, _ => Base(230) }, "Pistões forjados resolvem.");
        Resistencia("Bielas", b.Bielas switch { "arp" => Base(300), "forjada_i" => 500, "forjada_h" => 850, _ => Base(260) }, "Use bielas forjadas.");
        Resistencia("Virabrequim", b.Virabrequim switch { "forjado" => 800, "billet" => 1200, _ => Base(450) }, "Use um forjado.");
        var pressaoJunta = b.Junta switch { "aco" => 1.6, "prisioneiros" => 1.5, "aco_prisioneiros" => 2.5, "oring" => 4, _ => Math.Max(1.0, m.Pressao + .3) };
        if (conta.Pressao > pressaoJunta) Atencao("Junta do cabeçote", $"Com {N(conta.Pressao, 1)} bar, use {(pressaoJunta < 1.6 ? "junta de aço (MLS) com prisioneiros" : "O-ring no bloco com prisioneiros")}.");

        // Medidas do bloco
        if (r.AlturaPistao is double h && (b.Diametro ?? b.Curso ?? b.Biela ?? b.Altura) is not null)
        {
            if (h < 25) Critico("Esse conjunto não monta", $"Sobram só {N(h, 1)} mm entre o pino e o topo do pistão. Use biela menor ou bloco alto.");
            else if (h > 41) Atencao("Pistão fica baixo no cilindro", $"Pediria um pistão com {N(h, 1)} mm de altura de compressão. No bloco alto, use biela de 159 mm.");
        }
        if (r.RelacaoRl is double rl && rl > .33) Atencao("Relação R/L alta", $"{N(rl, 3)}: força lateral no pistão e vibração em alta. Biela mais longa ajuda.");
        if (b.Diametro is double d && d > m.Diametro + 1.5) Atencao("Retífica grande", $"+{N(d - m.Diametro, 1)} mm sobre o original. Confira a espessura da parede ou encamise.");
        var forjados = b.Pistoes is "forjado" or "forjado_top";
        if (r.VelocidadePistao > 25) Critico("Giro alto demais para este curso", $"Pistão a {N(r.VelocidadePistao, 1)} m/s no corte. Acima de 25 m/s só com conjunto de competição.");
        else if (r.VelocidadePistao > 21.8 && !forjados) Atencao("Giro alto para peças originais", $"Pistão a {N(r.VelocidadePistao, 1)} m/s no corte.");

        // Comando e válvulas
        var cab = CatalogoMotor.CabecoteDe(p.Cabecote.Tipo ?? m.Cabecote);
        var cmd = CatalogoMotor.ComandoDe(p.Comando.Modelo);
        var dur = p.Comando.DuracaoAdm ?? 0;
        var lev = Math.Max(p.Comando.LevanteAdm ?? 0, p.Comando.LevanteEsc ?? 0);
        var molaOriginal = p.Cabecote.Molas is null;
        var refCmd = CatalogoMotor.ComandoDe(cab.Comando)!;
        if (lev > refCmd.LevAdm + 1.2 && molaOriginal) Atencao("Molas de válvula", $"Com {N(lev, 1)} mm de levante, a mola original pode encostar as espiras ou flutuar. Use reforçadas.");
        if (r.Corte > m.Corte + 500 && molaOriginal) Atencao("Corte alto com molas originais", "Acima do giro de fábrica as válvulas flutuam. Use molas reforçadas ou duplas.");
        if (lev > refCmd.LevAdm + 1.8) Atencao("Folga válvula-pistão", "Levante alto: confira a folga com massinha antes de fechar o motor, principalmente com cabeçote rebaixado.");
        var tucho = p.Cabecote.Tuchos ?? cmd?.Tucho;
        if (cmd is not null && p.Cabecote.Tuchos is { } tx && tx != cmd.Tucho)
            Atencao("Tuchos trocados", $"Este comando é para tucho {(cmd.Tucho == "mecanico" ? "mecânico" : "hidráulico")}.");
        if (tucho == "hidraulico" && r.Corte > 7300) Atencao("Tucho hidráulico em giro alto", "Acima de uns 7.200 rpm o tucho hidráulico bombeia. Use mecânico.");
        if (conta.RpmPotencia > r.Corte - 100) Atencao("O corte está segurando a potência", $"Pelas peças, o motor ainda sobe até perto de {N(Math.Round(conta.RpmPotencia / 100) * 100)} rpm. Suba o corte se o conjunto aguentar.");
        if (dur >= 284 && conta.Taxa < 10 && conta.Pressao == 0) Atencao("Comando bravo com taxa baixa", $"{N(dur)}° pede taxa maior; com {N(conta.Taxa, 1)}:1 o carro fica fraco embaixo.");
        if (conta.Pressao > 0 && dur >= 284 && (p.Comando.Lobe ?? 110) < 110) Atencao("Muito cruzamento para turbo", "A pressão escapa pelo escape. Prefira lobe center de 112° ou mais.");
        if (p.Cabecote.Tipo is not null && p.Cabecote.Tipo != m.Cabecote) Info("Cabeçote de outro motor", cab.Dica);

        // Alimentação
        var sistema = p.Alimentacao.Sistema ?? m.Sistema;
        var comBicos = sistema is "monoponto" or "injecao" or "chip" or "programavel" or "itb";
        if (forte && comBicos)
        {
            var precisa = $"Para {N(r.Cv)} cv {(BicosDe(m, p) == 1 ? "é 1 bico" : $"são {BicosDe(m, p)} bicos")} de {N(Math.Ceiling(r.BicoLbH))} lb/h ({N(r.BicoLbH * 10.5)} cc/min) ou mais.{(BicoUnico(m, p) ? " No monoponto um bico só alimenta os 4 cilindros: para ganho grande, passe para multiponto." : "")}";
            if (r.CvDosBicos is double cb) { if (cb < r.Cv) Critico("Bicos pequenos", $"Os bicos informados alimentam até {N(cb)} cv. {precisa}"); }
            else if (r.Cv > m.Cv * 1.25 || comb.Consumo > CatalogoMotor.CombustivelDe(m.Combustivel).Consumo * 1.2) Atencao("Confira os bicos", $"Os originais não devem dar conta. {precisa}");
        }
        if (p.Alimentacao.BombaLh is double bl && bl > 0 && bl < r.BombaLh) Critico("Bomba de combustível fraca", $"São necessários uns {N(r.BombaLh)} L/h na pressão de trabalho.");
        if (conta.Pressao > 0 && m.Turbina is null && p.Alimentacao.Sistema is null) Atencao("Alimentação original com pressão", "Precisa pelo menos de acerto para a pressão; o ideal é injeção programável.");
        if (conta.Pressao > 1 && (p.Alimentacao.Ignicao is null) && m.Turbina is null) Atencao("Ignição", "Acima de 1 bar a faísca original pode falhar. Use módulo de alta energia ou bobinas, e velas mais frias.");

        // Restrições: a partir de ~80% do limite a curva já começa a achatar
        if (forte && r.Cv > conta.MaxEscape * .8) Atencao("Escape segurando a potência", $"{(p.Escape.Polegadas is null ? "O cano original" : $"Este cano")} começa a prender perto de {N(conta.MaxEscape * .8)} cv. Para {N(r.Cv * 1.1)} cv, use {N(Math.Ceiling(Math.Sqrt(r.Cv * 1.1 / .75 / 58) * 4) / 4, 2)}\" ou mais.");
        if (forte && r.Cv > conta.MaxBorboleta * .8) Atencao("Admissão segurando a potência", BicoUnico(m, p) ? "O corpo da monoponto é pequeno para esta potência. Troque por multiponto." : "A borboleta (ou o carburador) está pequena para esta potência. Use uma maior.");

        // Turbo
        if (conta.Limite is double lim && r.Cv > lim * .88) Atencao("Turbina no limite", $"Este conjunto de caixas passa ar para uns {N(lim)} cv. Mais pressão só esquenta o ar: use caixas ou rotores maiores.");
        if (conta.RpmCheia is double ch && ch > r.Corte - 1800) Atencao("Turbina grande demais", $"Só enche perto de {N(Math.Round(ch / 100) * 100)} rpm, com corte em {N(r.Corte)}. Caixa quente menor ou mais cilindrada ajudam.");
        if (conta.Pressao > .7 && p.Sobre.Tipo is not null && p.Sobre.Intercooler is null) Atencao("Falta intercooler", "Acima de 0,7 bar o ar chega quente demais: perde potência e bate pino.");
        if (p.Sobre.Tipo == "turbo" && p.Sobre.WastegateMm is double wg && r.Cv > 0 && wg < 28 + r.Cv / 40) Atencao("Wastegate pequena", $"Para {N(r.Cv)} cv, use perto de {N(28 + r.Cv / 40)} mm ou mais, senão a pressão passa do ajuste.");
        if (conta.Pressao > 0 && p.Escape.Coletor is not null && (p.Sobre.Tipo == "turbo" || m.Turbina is not null)) Info("Coletor dimensionado", "Com turbina, o 4x1/4x2x1 não entra na conta: vale o coletor do turbo.");
        if (p.NitroCv is double nit && nit > m.Cv * .5 && !forjados) Critico("Nitro alto com pistões originais", "Acima de metade da potência do motor, use pistões forjados.");

        // Arrefecimento, óleo e transmissão
        if (r.Cv > m.Cv * 1.6 && b.Arrefecimento is null) Atencao("Arrefecimento", "Com essa potência, use radiador maior.");
        if (r.Cv > m.Cv * 1.6 && b.Lubrificacao is null) Atencao("Lubrificação", "Use radiador de óleo; em pista, cárter com defletores.");
        if (r.Torque > r.TorqueOriginal * 1.02)
        {
            var tCaixa = p.Transmissao.Engrenagens switch { "reforcada" => cambio.TorqueMax * 1.3, "forjada" => 65, "dog" => 85, _ => cambio.TorqueMax };
            if (r.Torque > tCaixa * 1.15) Critico("Câmbio acima do limite", $"{N(r.Torque, 1)} kgfm para uma caixa que costuma aguentar perto de {N(tCaixa)}. Use engrenagens forjadas.");
            else if (r.Torque > tCaixa * .92) Atencao("Câmbio no limite", $"Costuma aguentar perto de {N(tCaixa)} kgfm. Evite arrancadas.");
            var tEmb = p.Transmissao.Embreagem switch { "reforcada" => r.TorqueOriginal * 1.8, "ceramica" => 45, "bidisco" => 70, "multidisco" => 110, _ => r.TorqueOriginal * 1.3 };
            if (r.Torque > tEmb) Atencao("Embreagem vai patinar", $"A escolhida segura perto de {N(tEmb)} kgfm e o motor faz {N(r.Torque, 1)}.");
        }
        if (trocou) Info("Troca de motor", "Regularize no Detran (número do motor e cilindrada) e confira coxins, câmbio e chicote.");
        return [.. l.OrderByDescending(a => a.Nivel)];
    }

    // ----- Desempenho -----

    [GeneratedRegex(@"(\d{3})\s*/\s*(\d{2})\s*[Rr\- ]*\s*(\d{2})")] private static partial Regex MedidaPneu();

    /// <summary>Raio do pneu em metros ("195/50 R15"). Null se a medida não for válida.</summary>
    public static double? RaioPneu(string? medida)
    {
        if (medida is null || MedidaPneu().Match(medida) is not { Success: true } x) return null;
        double V(int i) => double.Parse(x.Groups[i].Value, CultureInfo.InvariantCulture);
        return (V(3) * 25.4 / 2 + V(1) * V(2) / 100) / 1000;
    }

    public const string PneuPadrao = "185/60 R14";

    /// <summary>Velocidade em cada marcha no corte e, com o peso do carro, 0 a 100 km/h, 400 m e final.</summary>
    private static DesempenhoMotor? Desempenho(IReadOnlyList<PontoCurva> curva, double[] marchas, double diferencial, string? pneu, string? tipoPneu, double? peso, string? bloqueio = null)
    {
        if (marchas.Length == 0 || marchas.Any(m => m <= 0) || diferencial <= 0) return null;
        var raio = (RaioPneu(pneu) ?? RaioPneu(PneuPadrao)!.Value) * .97; // o pneu amassa com o peso
        var corte = curva[^1].Rpm;
        double Vel(double rpm, double marcha) => rpm / marcha / diferencial * 2 * Math.PI * raio / 60; // m/s
        var porMarcha = marchas.Select(m => Vel(corte, m) * 3.6).ToList();

        var massa = (peso is > 300 ? peso.Value : 1000) + 80;
        double Resistencia(double v) => .5 * 1.2 * .68 * v * v + .013 * massa * 9.81;
        double Forca(double v, int g, bool saida)
        {
            var rpm = v / (2 * Math.PI * raio) * 60 * marchas[g] * diferencial;
            if (rpm > corte) return 0;
            if (saida) rpm = Math.Max(rpm, 3500); // embreagem patinando na saída
            return TorqueEm(curva, Math.Max(rpm, 1000)) * 9.81 * marchas[g] * diferencial * Rendimento / raio;
        }

        double final = 0;
        for (var g = 0; g < marchas.Length; g++)
            for (var v = 10.0; v <= Vel(corte, marchas[g]); v += .25)
                if (v > final && Forca(v, g, false) >= Resistencia(v)) final = v;
        if (peso is not > 300) return new(null, null, final * 3.6, porMarcha);

        // Tração dianteira: a frente alivia na arrancada
        var aderencia = tipoPneu switch { "semislick" => 1.1, "slick" => 1.45, _ => .9 } * .54 * (bloqueio is null ? 1 : 1.08);
        const double dt = .01, troca = .25;
        double t = 0, vel = 0, dist = 0, pausa = 0;
        double? cem = null, quatro = null;
        var marcha = 0;
        while (t < 60 && (cem is null || quatro is null))
        {
            var noCorte = vel >= Vel(corte, marchas[marcha]) * .985;
            // Troca no corte, ou antes, se a marcha seguinte já empurra mais
            if (pausa <= 0 && marcha < marchas.Length - 1 && (noCorte || (vel > 8 && Forca(vel, marcha + 1, false) > Forca(vel, marcha, false)))) { marcha++; pausa = troca; }
            var f = pausa > 0 ? 0 : Math.Min(Forca(vel, marcha, marcha == 0), massa * 9.81 * aderencia);
            pausa -= dt;
            var rel = marchas[marcha] * diferencial;
            vel = Math.Max(0, vel + (f - Resistencia(vel)) / (massa * (1.04 + .0015 * rel * rel)) * dt);
            dist += vel * dt;
            t += dt;
            if (cem is null && vel >= 100 / 3.6) cem = t;
            if (quatro is null && dist >= 402) quatro = t;
        }
        return new(cem, quatro, final * 3.6, porMarcha);
    }
}
