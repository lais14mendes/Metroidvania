using UnityEngine;

// =====================================================================
//  TUTORIAL (TREINO OPCIONAL)
//  Três lições: Pular, Atacar o boneco e dar Parry no boneco.
//  - Completou tudo: ganha pontos e aparece uma RELÍQUIA de recompensa.
//  - Passou do "limiteTreinoX" sem terminar: o treino conta como pulado.
// =====================================================================
public class GerenciadorTutorial : MonoBehaviour
{
    public static GerenciadorTutorial Instancia { get; private set; }

    public enum Licao { Nenhuma, Pular, Atacar, Parry }

    [Header("Metas do treino")]
    public int metaPulos = 3;
    public int metaAcertos = 5;
    public int metaParries = 2;

    [Header("Área do treino")]
    [Tooltip("Se o jogador passar deste X sem terminar, o treino conta como 'pulado'")]
    public float limiteTreinoX = 46.5f;

    [Header("Recompensa por terminar o treino")]
    [Tooltip("Fica escondida até o treino acabar")]
    public GameObject recompensa;
    public int pontosRecompensa = 100;

    public int Pulos { get; private set; }
    public int Acertos { get; private set; }
    public int Parries { get; private set; }
    public bool Concluido { get; private set; }
    public bool Pulado { get; private set; }

    public static bool TreinoConcluido
    {
        get { return Instancia != null && Instancia.Concluido; }
    }

    // O HUD mostra a lista do treino enquanto o jogador está na área de treino.
    public bool MostrarChecklist
    {
        get
        {
            Jogador j = Jogador.Instancia;
            return !Concluido && j != null && j.transform.position.x < limiteTreinoX;
        }
    }

    void Awake()
    {
        Instancia = this;
        if (recompensa != null) recompensa.SetActive(false);
    }

    void Update()
    {
        if (Concluido || Pulado) return;
        Jogador j = Jogador.Instancia;
        if (j != null && j.transform.position.x > limiteTreinoX)
        {
            Pulado = true;
            HUD.MostrarMensagem("TREINO PULADO", "Os primeiros inimigos estão logo à frente. Boa sorte!", 3f, new Color(1f, 0.62f, 0.45f));
        }
    }

    public static bool LicaoFeita(Licao licao)
    {
        GerenciadorTutorial i = Instancia;
        if (i == null) return false;
        switch (licao)
        {
            case Licao.Pular:  return i.Pulos >= i.metaPulos;
            case Licao.Atacar: return i.Acertos >= i.metaAcertos;
            case Licao.Parry:  return i.Parries >= i.metaParries;
            default:           return false;
        }
    }

    public static void RegistrarPulo()           { if (Instancia != null) Instancia.Registrar(Licao.Pular); }
    public static void RegistrarAcertoNoBoneco() { if (Instancia != null) Instancia.Registrar(Licao.Atacar); }
    public static void RegistrarParry()          { if (Instancia != null) Instancia.Registrar(Licao.Parry); }

    void Registrar(Licao licao)
    {
        if (Concluido) return;
        bool jaEstavaFeita = LicaoFeita(licao);
        switch (licao)
        {
            case Licao.Pular:  Pulos++; break;
            case Licao.Atacar: Acertos++; break;
            case Licao.Parry:  Parries++; break;
        }
        if (jaEstavaFeita || !LicaoFeita(licao)) return;

        HUD.MostrarMensagem("Lição concluída!", NomeDaLicao(licao), 2f, new Color(0.6f, 1f, 0.65f));
        GerenciadorAudio.Tocar(Som.Sucesso, 1f, 0f);
        if (LicaoFeita(Licao.Pular) && LicaoFeita(Licao.Atacar) && LicaoFeita(Licao.Parry)) Concluir();
    }

    static string NomeDaLicao(Licao licao)
    {
        switch (licao)
        {
            case Licao.Pular:  return "Pulo";
            case Licao.Atacar: return "Ataque";
            case Licao.Parry:  return "Parry";
            default:           return "";
        }
    }

    void Concluir()
    {
        Concluido = true;
        DadosJogo.AdicionarPontos(pontosRecompensa);
        HUD.MostrarMensagem("TREINO CONCLUÍDO!", "+" + pontosRecompensa + " pontos  -  uma relíquia apareceu!", 3.5f, new Color(1f, 0.85f, 0.3f));
        GerenciadorAudio.Tocar(Som.Reliquia, 1f, 0f);
        if (recompensa != null)
        {
            recompensa.SetActive(true);
            GerenciadorEfeitos.Particulas(recompensa.transform.position, new Color(1f, 0.85f, 0.3f), 30, 7f, 0.2f, 4f, 0.8f);
        }
    }
}
