using UnityEngine;
using UnityEngine.SceneManagement;

// =====================================================================
//  SALVAMENTO (save do jogo)
//  O jogo salva sozinho no COMEÇO de cada fase (e quando você termina
//  uma fase, já salva a próxima). "Continuar" no menu volta para o
//  começo da última fase alcançada, com os pontos, gemas, relíquias e
//  habilidades que você tinha naquela hora.
//  Fica guardado no computador (PlayerPrefs), mesmo fechando o jogo.
// =====================================================================
public static class Salvamento
{
    public const string CENA_MENU = "Menu";
    public const string PRIMEIRA_FASE = "Fase1";

    const string K_EXISTE = "save_existe";
    const string K_CENA = "save_cena";
    const string K_PONTOS = "save_pontos";
    const string K_GEMAS = "save_gemas";
    const string K_RELIQUIAS = "save_reliquias";
    const string K_ESCALADA = "save_escalada";
    const string K_DASH = "save_dash";
    const string K_MAGIA = "save_magia";
    const string K_PORTA = "save_porta";      // a escolha na porta do Espectro (DadosJogo.EscolhaDaPorta)

    public static bool Existe
    {
        get { return PlayerPrefs.GetInt(K_EXISTE, 0) == 1 && !string.IsNullOrEmpty(PlayerPrefs.GetString(K_CENA, "")); }
    }

    public static string CenaSalva { get { return PlayerPrefs.GetString(K_CENA, PRIMEIRA_FASE); } }

    // Nome bonito da fase salva (ex.: "Fase 3" ou "Capítulo 2")
    public static string NomeFaseSalva
    {
        get
        {
            string c = CenaSalva;
            string tipo = c.StartsWith("Capitulo") ? "Capítulo " : "Fase ";
            for (int i = c.Length - 1; i >= 0; i--)
                if (char.IsDigit(c[i])) return tipo + c[i];
            return c;
        }
    }

    public static int PontosSalvos { get { return PlayerPrefs.GetInt(K_PONTOS, 0); } }
    public static int GemasSalvas { get { return PlayerPrefs.GetInt(K_GEMAS, 0); } }

    // Guarda o progresso para começar a cena "cena" com os dados de agora
    public static void Salvar(string cena)
    {
        if (string.IsNullOrEmpty(cena) || cena == CENA_MENU) return;
        PlayerPrefs.SetInt(K_EXISTE, 1);
        PlayerPrefs.SetString(K_CENA, cena);
        PlayerPrefs.SetInt(K_PONTOS, DadosJogo.Pontos);
        PlayerPrefs.SetInt(K_GEMAS, DadosJogo.Gemas);
        PlayerPrefs.SetInt(K_RELIQUIAS, DadosJogo.ReliquiasTotal);
        PlayerPrefs.SetInt(K_ESCALADA, DadosJogo.TemEscalada ? 1 : 0);
        PlayerPrefs.SetInt(K_DASH, DadosJogo.TemDash ? 1 : 0);
        PlayerPrefs.SetInt(K_MAGIA, DadosJogo.TemMagia ? 1 : 0);
        PlayerPrefs.SetInt(K_PORTA, DadosJogo.EscolhaDaPorta);
        PlayerPrefs.Save();
    }

    // A escolha na porta fica registrada na hora (mesmo sem trocar de fase)
    public static void GuardarEscolhaDaPorta(int escolha)
    {
        DadosJogo.EscolhaDaPorta = escolha;
        PlayerPrefs.SetInt(K_PORTA, escolha);
        PlayerPrefs.Save();
    }

    public static void Apagar()
    {
        PlayerPrefs.DeleteKey(K_EXISTE);
        PlayerPrefs.DeleteKey(K_CENA);
        PlayerPrefs.DeleteKey(K_PONTOS);
        PlayerPrefs.DeleteKey(K_GEMAS);
        PlayerPrefs.DeleteKey(K_RELIQUIAS);
        PlayerPrefs.DeleteKey(K_ESCALADA);
        PlayerPrefs.DeleteKey(K_DASH);
        PlayerPrefs.DeleteKey(K_MAGIA);
        PlayerPrefs.DeleteKey(K_PORTA);
        PlayerPrefs.Save();
    }

    // Coloca os dados salvos de volta no jogo (antes de abrir a fase)
    public static void Carregar()
    {
        DadosJogo.ZerarTudo();
        DadosJogo.Pontos = PlayerPrefs.GetInt(K_PONTOS, 0);
        DadosJogo.Gemas = PlayerPrefs.GetInt(K_GEMAS, 0);
        DadosJogo.ReliquiasTotal = PlayerPrefs.GetInt(K_RELIQUIAS, 0);
        DadosJogo.TemEscalada = PlayerPrefs.GetInt(K_ESCALADA, 0) == 1;
        DadosJogo.TemDash = PlayerPrefs.GetInt(K_DASH, 0) == 1;
        DadosJogo.TemMagia = PlayerPrefs.GetInt(K_MAGIA, 0) == 1;
        DadosJogo.EscolhaDaPorta = PlayerPrefs.GetInt(K_PORTA, 0);
    }

    public static bool CenaExiste(string cena)
    {
        return !string.IsNullOrEmpty(cena) && Application.CanStreamedLevelBeLoaded(cena);
    }

    // ------------------------- ações do menu -------------------------
    public static void Continuar()
    {
        if (!Existe || !CenaExiste(CenaSalva))
        {
            NovoJogo();
            return;
        }
        Carregar();
        Tempo();
        SceneManager.LoadScene(CenaSalva);
    }

    public static void NovoJogo()
    {
        Apagar();
        DadosJogo.ZerarTudo();
        Tempo();
        if (CenaExiste(PRIMEIRA_FASE)) SceneManager.LoadScene(PRIMEIRA_FASE);
        else SceneManager.LoadScene(Mathf.Min(1, SceneManager.sceneCountInBuildSettings - 1));
    }

    public static void IrParaMenu()
    {
        Tempo();
        if (CenaExiste(CENA_MENU)) SceneManager.LoadScene(CENA_MENU);
        else SceneManager.LoadScene(0);
    }

    static void Tempo()
    {
        Time.timeScale = 1f;
    }
}
