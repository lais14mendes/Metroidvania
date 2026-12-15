using UnityEngine;

// Habilidades que o jogador vai ganhando ao longo das fases.
public enum Habilidade { Escalada, Dash, Magia }

// Dados que continuam existindo quando você troca de fase (pontos, gemas, relíquias, habilidades).
public static class DadosJogo
{
    public static int Pontos;
    public static int Gemas;
    public static int ReliquiasFase;        // relíquias pegas nesta fase
    public static int ReliquiasNaFase = 3;  // quantas existem nesta fase
    public static int ReliquiasTotal;       // relíquias pegas no jogo todo (aparece no fim do jogo)

    public static bool TemEscalada;         // ganha na Fase 2 (Luvas de Escalada)
    public static bool TemDash;             // ganha na Fase 3 (Botas do Vento)
    public static bool TemMagia;            // aprende no Capítulo 2 (o treino com a Friren): corte mágico

    // A ESCOLHA NA PORTA (capítulo 2, a transformação do Espectro Glacial): fica guardada para a história usar depois.
    // 0 = ainda não escolheu | PORTA_ENTRAR | PORTA_AINDA_NAO  (o save também guarda)
    public const int PORTA_ENTRAR = 1, PORTA_AINDA_NAO = 2;
    public static int EscolhaDaPorta;
    public static bool EscolheuEntrar { get { return EscolhaDaPorta == PORTA_ENTRAR; } }

    static int pontosNoInicio;
    static int gemasNoInicio;
    static int reliquiasTotalNoInicio;
    static bool escaladaNoInicio, dashNoInicio, magiaNoInicio;

    // Zera tudo quando o jogo começa (inclusive ao apertar Play no editor).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ZerarAoIniciarJogo()
    {
        ZerarTudo();
    }

    // Volta tudo para o começo (usado também quando o jogo acaba e recomeça)
    public static void ZerarTudo()
    {
        Pontos = 0;
        ReliquiasTotal = 0;
        reliquiasTotalNoInicio = 0;
        Gemas = 0;
        ReliquiasFase = 0;
        ReliquiasNaFase = 3;
        TemEscalada = false;
        TemDash = false;
        TemMagia = false;
        EscolhaDaPorta = 0;
        pontosNoInicio = 0;
        gemasNoInicio = 0;
        escaladaNoInicio = false;
        dashNoInicio = false;
        magiaNoInicio = false;
    }

    public static void IniciarFase(int reliquiasNaFase)
    {
        ReliquiasNaFase = reliquiasNaFase;
        ReliquiasFase = 0;
        pontosNoInicio = Pontos;
        gemasNoInicio = Gemas;
        reliquiasTotalNoInicio = ReliquiasTotal;
        escaladaNoInicio = TemEscalada;
        dashNoInicio = TemDash;
        magiaNoInicio = TemMagia;
    }

    // Usado pelo "R" do menu de pausa: volta tudo para como estava no começo da fase.
    public static void ReiniciarFase()
    {
        Pontos = pontosNoInicio;
        Gemas = gemasNoInicio;
        ReliquiasTotal = reliquiasTotalNoInicio;
        ReliquiasFase = 0;
        TemEscalada = escaladaNoInicio;
        TemDash = dashNoInicio;
        TemMagia = magiaNoInicio;
    }

    public static void AdicionarPontos(int quantidade)
    {
        Pontos += quantidade;
    }

    public static bool TemHabilidade(Habilidade h)
    {
        if (h == Habilidade.Magia) return TemMagia;
        return h == Habilidade.Escalada ? TemEscalada : TemDash;
    }

    public static void LiberarHabilidade(Habilidade h)
    {
        if (h == Habilidade.Escalada) TemEscalada = true;
        else if (h == Habilidade.Magia) TemMagia = true;
        else TemDash = true;
    }
}
