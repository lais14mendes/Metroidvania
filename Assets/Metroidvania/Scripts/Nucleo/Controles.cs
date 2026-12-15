using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

// Ações do jogador que podem ter a tecla trocada no menu "Controles"
public enum Acao { Esquerda, Direita, Cima, Baixo, Pular, Atacar, Parry, Correr, Dash, Interagir, Magia }

// =====================================================================
//  CONTROLES (com teclas que o jogador pode TROCAR no menu)
//  Cada ação tem 2 teclas (principal e alternativa), salvas no
//  computador (PlayerPrefs). Funciona com o Input System NOVO (Unity 6)
//  e com o Input Manager ANTIGO.
//
//  Padrão:  A/D ou setas = andar | W/S ou setas = mirar / escalar
//           SHIFT = correr | ESPAÇO = pular | J ou clique esq. = atacar
//           K ou clique dir. = parry | L = dash | E ou ENTER = conversar
//           F = magia (corte mágico, depois de aprender no Capítulo 2)
//  Fixas:   ESC = pausa | R = reiniciar (na pausa) | M = menu (na pausa)
//           H ou F1 = mostrar/esconder controles
//  Controle (joystick), fixo: analógico/direcional = andar | A = pular
//           X = atacar | B = parry | RB = magia | LB/LT = correr | RT = dash
//           Y = conversar | START = pausa
//
//  Os textos do jogo (NPCs, placas, dicas) usam Controles.Traduzir, que
//  troca o nome das teclas padrão pelas teclas que o jogador escolheu.
// =====================================================================
public static class Controles
{
    public const int SLOTS = 2;

    static readonly KeyCode[,] PADRAO =
    {
        { KeyCode.A, KeyCode.LeftArrow },          // Esquerda
        { KeyCode.D, KeyCode.RightArrow },         // Direita
        { KeyCode.W, KeyCode.UpArrow },            // Cima
        { KeyCode.S, KeyCode.DownArrow },          // Baixo
        { KeyCode.Space, KeyCode.None },           // Pular
        { KeyCode.J, KeyCode.Mouse0 },             // Atacar
        { KeyCode.K, KeyCode.Mouse1 },             // Parry
        { KeyCode.LeftShift, KeyCode.RightShift }, // Correr
        { KeyCode.L, KeyCode.None },               // Dash
        { KeyCode.E, KeyCode.Return },             // Interagir
        { KeyCode.F, KeyCode.None },               // Magia (ações novas sempre no FINAL: as teclas salvas continuam valendo)
    };

    static KeyCode[,] teclas;
    static int versao = 1;

    // Muda toda vez que uma tecla é trocada (quem guarda textos traduzidos usa isso)
    public static int Versao { get { return versao; } }

    public static int NumAcoes { get { return PADRAO.GetLength(0); } }

    public static string NomeDaAcao(Acao a)
    {
        switch (a)
        {
            case Acao.Esquerda: return "Andar para a esquerda";
            case Acao.Direita: return "Andar para a direita";
            case Acao.Cima: return "Cima (subir / ataque para cima)";
            case Acao.Baixo: return "Baixo (descer / ataque para baixo)";
            case Acao.Pular: return "Pular";
            case Acao.Atacar: return "Atacar";
            case Acao.Parry: return "Parry (aparar)";
            case Acao.Correr: return "Correr";
            case Acao.Dash: return "Dash";
            case Acao.Magia: return "Magia (corte mágico)";
            default: return "Conversar / confirmar";
        }
    }

    // Teclas que não podem ser escolhidas (já têm função fixa)
    public static bool Reservada(KeyCode k)
    {
        return k == KeyCode.Escape || k == KeyCode.F1;
    }

    // ------------------------- carregar / salvar -------------------------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ZerarAoIniciarJogo()
    {
        teclas = null;
        traducoes.Clear();
    }

    static void Garantir()
    {
        if (teclas != null) return;
        int n = NumAcoes;
        teclas = new KeyCode[n, SLOTS];
        for (int a = 0; a < n; a++)
            for (int s = 0; s < SLOTS; s++)
            {
                int padrao = (int)PADRAO[a, s];
                int v = PlayerPrefs.GetInt(Chave(a, s), padrao);
                KeyCode k = (KeyCode)v;
                if (v != 0 && (Reservada(k) || !Suportada(k))) k = PADRAO[a, s];
                teclas[a, s] = k;
            }
        // ação nova (ex.: Magia) com a tecla padrão que o jogador já tinha escolhido para outra coisa: fica sem tecla
        for (int a = 0; a < n; a++)
            for (int s = 0; s < SLOTS; s++)
            {
                if (teclas[a, s] == KeyCode.None || PlayerPrefs.HasKey(Chave(a, s))) continue;
                for (int b = 0; b < n; b++)
                    for (int t = 0; t < SLOTS; t++)
                        if (b != a && teclas[b, t] == teclas[a, s] && PlayerPrefs.HasKey(Chave(b, t))) teclas[a, s] = KeyCode.None;
            }
    }

    static string Chave(int a, int s)
    {
        return "controle_" + ((Acao)a).ToString() + "_" + s;
    }

    static void Salvar()
    {
        for (int a = 0; a < NumAcoes; a++)
            for (int s = 0; s < SLOTS; s++)
                PlayerPrefs.SetInt(Chave(a, s), (int)teclas[a, s]);
        PlayerPrefs.Save();
        versao++;
        traducoes.Clear();
    }

    public static KeyCode Tecla(Acao a, int slot)
    {
        Garantir();
        return teclas[(int)a, Mathf.Clamp(slot, 0, SLOTS - 1)];
    }

    // Troca a tecla. Se ela já era usada em outra ação, sai de lá (retorna qual era, ou -1).
    public static int Definir(Acao a, int slot, KeyCode k)
    {
        Garantir();
        int tirouDe = -1;
        if (k != KeyCode.None)
        {
            for (int b = 0; b < NumAcoes; b++)
                for (int s = 0; s < SLOTS; s++)
                    if ((b != (int)a || s != slot) && teclas[b, s] == k)
                    {
                        teclas[b, s] = KeyCode.None;
                        if (b != (int)a) tirouDe = b;
                    }
        }
        teclas[(int)a, slot] = k;
        Salvar();
        return tirouDe;
    }

    public static void RestaurarPadrao()
    {
        Garantir();
        for (int a = 0; a < NumAcoes; a++)
            for (int s = 0; s < SLOTS; s++)
                teclas[a, s] = PADRAO[a, s];
        Salvar();
    }

    public static bool SemTecla(Acao a)
    {
        return Tecla(a, 0) == KeyCode.None && Tecla(a, 1) == KeyCode.None;
    }

    static bool Usada(KeyCode k)
    {
        Garantir();
        for (int a = 0; a < NumAcoes; a++)
            for (int s = 0; s < SLOTS; s++)
                if (teclas[a, s] == k) return true;
        return false;
    }

    // ------------------------- nomes das teclas -------------------------
    public static string NomeTecla(KeyCode k)
    {
        switch (k)
        {
            case KeyCode.None: return "—";
            case KeyCode.Space: return "ESPAÇO";
            case KeyCode.LeftShift: return "SHIFT";
            case KeyCode.RightShift: return "SHIFT DIR.";
            case KeyCode.LeftControl: return "CTRL";
            case KeyCode.RightControl: return "CTRL DIR.";
            case KeyCode.LeftAlt: return "ALT";
            case KeyCode.RightAlt: return "ALT GR";
            case KeyCode.Return: return "ENTER";
            case KeyCode.KeypadEnter: return "ENTER (num.)";
            case KeyCode.Tab: return "TAB";
            case KeyCode.Backspace: return "BACKSPACE";
            case KeyCode.Delete: return "DELETE";
            case KeyCode.Insert: return "INSERT";
            case KeyCode.Home: return "HOME";
            case KeyCode.End: return "END";
            case KeyCode.PageUp: return "PAGE UP";
            case KeyCode.PageDown: return "PAGE DOWN";
            case KeyCode.LeftArrow: return "←";
            case KeyCode.RightArrow: return "→";
            case KeyCode.UpArrow: return "↑";
            case KeyCode.DownArrow: return "↓";
            case KeyCode.Mouse0: return "CLIQUE ESQ.";
            case KeyCode.Mouse1: return "CLIQUE DIR.";
            case KeyCode.Mouse2: return "CLIQUE DO MEIO";
            case KeyCode.Comma: return ",";
            case KeyCode.Period: return ".";
            case KeyCode.Minus: return "-";
            case KeyCode.Equals: return "=";
        }
        int v = (int)k;
        if (v >= (int)KeyCode.A && v <= (int)KeyCode.Z) return ((char)('A' + v - (int)KeyCode.A)).ToString();
        if (v >= (int)KeyCode.Alpha0 && v <= (int)KeyCode.Alpha9) return ((char)('0' + v - (int)KeyCode.Alpha0)).ToString();
        if (v >= (int)KeyCode.Keypad0 && v <= (int)KeyCode.Keypad9) return "NUM " + (v - (int)KeyCode.Keypad0);
        if (v >= (int)KeyCode.F2 && v <= (int)KeyCode.F12) return "F" + (v - (int)KeyCode.F1 + 1);
        return k.ToString().ToUpperInvariant();
    }

    // Nome principal da ação (ex.: "ESPAÇO"); se a principal estiver vazia, usa a alternativa
    public static string Nome(Acao a)
    {
        KeyCode k = Tecla(a, 0);
        if (k == KeyCode.None) k = Tecla(a, 1);
        return k == KeyCode.None ? "(sem tecla)" : NomeTecla(k);
    }

    // As duas teclas (ex.: "J ou CLIQUE ESQ.")
    public static string NomeCompleto(Acao a)
    {
        KeyCode k0 = Tecla(a, 0), k1 = Tecla(a, 1);
        if (k0 != KeyCode.None && k1 != KeyCode.None) return NomeTecla(k0) + " ou " + NomeTecla(k1);
        return Nome(a);
    }

    public static string NomeAjuda { get { return Usada(KeyCode.H) ? "F1" : "H"; } }

    // ------------------------- traduzir os textos do jogo -------------------------
    // Os textos foram escritos com as teclas padrão ("aperte ESPAÇO", "PARRY (K)"...).
    // Aqui eles trocam para as teclas que o jogador escolheu. Tudo numa passada só,
    // para não trocar duas vezes (ex.: se J e K forem invertidas).
    static readonly Regex PADRAO_TEXTO = new Regex(
        @"A ?/ ?D| ?\(ou as setas\)| ?\(ou o clique esquerdo\)| ?\(ou o clique direito\)|ou  clique esq\.|ou  clique dir\.|ESPAÇO|SHIFT" +
        @"|(?<![A-Za-zÀ-ÿ])[JKLWS](?![A-Za-zÀ-ÿ])|(?<![A-Za-zÀ-ÿ])F(?![A-Za-zÀ-ÿ0-9])|(?<=Aperte )E(?![A-Za-zÀ-ÿ])|(?<![A-Za-zÀ-ÿ])E(?=:)|(?<![A-Za-zÀ-ÿ])E(?=\s+conversar)|<b>E</b>",
        RegexOptions.CultureInvariant);

    static readonly Dictionary<string, string> traducoes = new Dictionary<string, string>();

    public static string Traduzir(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return texto;
        string pronto;
        if (traducoes.TryGetValue(texto, out pronto)) return pronto;
        pronto = PADRAO_TEXTO.Replace(texto, TrocarTrecho);
        if (traducoes.Count > 400) traducoes.Clear();
        traducoes[texto] = pronto;
        return pronto;
    }

    static string Alternativa(Acao a, string semNada)
    {
        KeyCode k = Tecla(a, 1);
        if (Tecla(a, 0) == KeyCode.None || k == KeyCode.None) return semNada;
        return "(ou " + NomeTecla(k) + ")";
    }

    static string TrocarTrecho(Match m)
    {
        string t = m.Value;
        if (t.Length > 1 && t[0] == ' ' && t[1] == '(')
        {
            // "(ou ...)" com o espaço da frente: se a alternativa sumir, o espaço some junto
            string r = TrocarTrecho(t.Substring(1));
            return r.Length == 0 ? "" : " " + r;
        }
        return TrocarTrecho(t);
    }

    static string TrocarTrecho(string t)
    {
        if (t == "A / D" || t == "A/D" || t == "A /D" || t == "A/ D") return Nome(Acao.Esquerda) + " / " + Nome(Acao.Direita);
        switch (t)
        {
            case "(ou as setas)":
                if (Tecla(Acao.Esquerda, 1) == KeyCode.LeftArrow && Tecla(Acao.Direita, 1) == KeyCode.RightArrow) return t;
                if (Tecla(Acao.Esquerda, 0) == KeyCode.None || Tecla(Acao.Esquerda, 1) == KeyCode.None
                    || Tecla(Acao.Direita, 0) == KeyCode.None || Tecla(Acao.Direita, 1) == KeyCode.None) return "";
                return "(ou " + NomeTecla(Tecla(Acao.Esquerda, 1)) + " / " + NomeTecla(Tecla(Acao.Direita, 1)) + ")";
            case "(ou o clique esquerdo)": return Alternativa(Acao.Atacar, "");
            case "(ou o clique direito)": return Alternativa(Acao.Parry, "");
            case "ou  clique esq.": return Tecla(Acao.Atacar, 1) == KeyCode.None || Tecla(Acao.Atacar, 0) == KeyCode.None ? "" : "ou  " + NomeTecla(Tecla(Acao.Atacar, 1));
            case "ou  clique dir.": return Tecla(Acao.Parry, 1) == KeyCode.None || Tecla(Acao.Parry, 0) == KeyCode.None ? "" : "ou  " + NomeTecla(Tecla(Acao.Parry, 1));
            case "ESPAÇO": return Nome(Acao.Pular);
            case "SHIFT": return Nome(Acao.Correr);
            case "J": return Nome(Acao.Atacar);
            case "K": return Nome(Acao.Parry);
            case "L": return Nome(Acao.Dash);
            case "F": return Nome(Acao.Magia);
            case "W": return Nome(Acao.Cima);
            case "S": return Nome(Acao.Baixo);
            case "E": return Nome(Acao.Interagir);
            case "<b>E</b>": return "<b>" + Nome(Acao.Interagir) + "</b>";
        }
        return t;
    }

    // ------------------------- ler as teclas -------------------------
    static bool SegAcao(Acao a)
    {
        return Seg(Tecla(a, 0)) || Seg(Tecla(a, 1));
    }

    static bool ApertouAcao(Acao a)
    {
        return Apertou(Tecla(a, 0)) || Apertou(Tecla(a, 1));
    }

    public static float Horizontal
    {
        get
        {
            float x = 0f;
            if (SegAcao(Acao.Esquerda)) x -= 1f;
            if (SegAcao(Acao.Direita)) x += 1f;
            float gx = AnalogicoX();
            if (Mathf.Abs(gx) > 0.4f) x += Mathf.Sign(gx);
            return Mathf.Clamp(x, -1f, 1f);
        }
    }

    public static float Vertical
    {
        get
        {
            float y = 0f;
            if (SegAcao(Acao.Baixo)) y -= 1f;
            if (SegAcao(Acao.Cima)) y += 1f;
            float gy = AnalogicoY();
            if (Mathf.Abs(gy) > 0.5f) y += Mathf.Sign(gy);
            return Mathf.Clamp(y, -1f, 1f);
        }
    }

    public static bool PuloPressionado { get { return ApertouAcao(Acao.Pular) || PadApertou(BotaoPad.Sul); } }
    public static bool PuloSegurado { get { return SegAcao(Acao.Pular) || PadSeg(BotaoPad.Sul); } }
    public static bool AtaquePressionado { get { return ApertouAcao(Acao.Atacar) || PadApertou(BotaoPad.Oeste); } }
    public static bool ApararPressionado { get { return ApertouAcao(Acao.Parry) || PadApertou(BotaoPad.Leste); } }
    public static bool CorrerSegurado { get { return SegAcao(Acao.Correr) || PadSeg(BotaoPad.LB) || PadSeg(BotaoPad.LT); } }
    public static bool DashPressionado { get { return ApertouAcao(Acao.Dash) || PadApertou(BotaoPad.RT); } }
    public static bool MagiaPressionado { get { return ApertouAcao(Acao.Magia) || PadApertou(BotaoPad.RB); } }
    public static bool InteragirPressionado { get { return ApertouAcao(Acao.Interagir) || PadApertou(BotaoPad.Norte); } }
    public static bool InteragirSegurado { get { return SegAcao(Acao.Interagir) || PadSeg(BotaoPad.Norte); } }
    public static bool PausaPressionado { get { return Apertou(KeyCode.Escape) || PadApertou(BotaoPad.Start); } }
    public static bool ReiniciarPressionado { get { return Apertou(KeyCode.R) || PadApertou(BotaoPad.Select); } }
    public static bool MenuPressionado { get { return Apertou(KeyCode.M); } }
    public static bool AjudaPressionado { get { return Apertou(KeyCode.F1) || (!Usada(KeyCode.H) && Apertou(KeyCode.H)); } }

    // ------------- navegação nos menus (setas sempre funcionam) -------------
    public static bool MenuCima { get { return Apertou(KeyCode.UpArrow) || ApertouAcao(Acao.Cima) || PadDirecao(0, 1); } }
    public static bool MenuBaixo { get { return Apertou(KeyCode.DownArrow) || ApertouAcao(Acao.Baixo) || PadDirecao(0, -1); } }
    public static bool MenuEsquerda { get { return Apertou(KeyCode.LeftArrow) || ApertouAcao(Acao.Esquerda) || PadDirecao(-1, 0); } }
    public static bool MenuDireita { get { return Apertou(KeyCode.RightArrow) || ApertouAcao(Acao.Direita) || PadDirecao(1, 0); } }
    public static bool MenuConfirmar
    {
        get { return Apertou(KeyCode.Return) || Apertou(KeyCode.KeypadEnter) || Apertou(KeyCode.Space) || ApertouAcao(Acao.Interagir) || PadApertou(BotaoPad.Sul); }
    }
    public static bool MenuVoltar { get { return Apertou(KeyCode.Escape) || PadApertou(BotaoPad.Leste); } }
    public static bool CancelarPressionado { get { return Apertou(KeyCode.Escape); } }
    public static bool ApagarPressionado { get { return Apertou(KeyCode.Delete) || Apertou(KeyCode.Backspace); } }

    // Lista das teclas que o jogador pode escolher
    static KeyCode[] candidatas;

    public static KeyCode[] Candidatas
    {
        get
        {
            if (candidatas == null)
            {
                List<KeyCode> l = new List<KeyCode>();
                for (int v = (int)KeyCode.A; v <= (int)KeyCode.Z; v++) l.Add((KeyCode)v);
                for (int v = (int)KeyCode.Alpha0; v <= (int)KeyCode.Alpha9; v++) l.Add((KeyCode)v);
                for (int v = (int)KeyCode.Keypad0; v <= (int)KeyCode.Keypad9; v++) l.Add((KeyCode)v);
                l.AddRange(new KeyCode[]
                {
                    KeyCode.Space, KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Tab, KeyCode.Backspace,
                    KeyCode.LeftShift, KeyCode.RightShift, KeyCode.LeftControl, KeyCode.RightControl, KeyCode.LeftAlt, KeyCode.RightAlt,
                    KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow,
                    KeyCode.Insert, KeyCode.Delete, KeyCode.Home, KeyCode.End, KeyCode.PageUp, KeyCode.PageDown,
                    KeyCode.Comma, KeyCode.Period, KeyCode.Minus, KeyCode.Equals,
                    KeyCode.F2, KeyCode.F3, KeyCode.F4, KeyCode.F5, KeyCode.F6, KeyCode.F7, KeyCode.F8, KeyCode.F9, KeyCode.F10, KeyCode.F11, KeyCode.F12,
                    KeyCode.Mouse0, KeyCode.Mouse1, KeyCode.Mouse2
                });
                l.RemoveAll(k => !Suportada(k));
                candidatas = l.ToArray();
            }
            return candidatas;
        }
    }

    // Qual tecla foi apertada agora (para o menu de trocar teclas). None = nenhuma.
    public static KeyCode TeclaApertadaAgora()
    {
        KeyCode[] c = Candidatas;
        for (int i = 0; i < c.Length; i++)
            if (Apertou(c[i])) return c[i];
        return KeyCode.None;
    }

    public static bool AlgumaTeclaSegurada()
    {
        KeyCode[] c = Candidatas;
        for (int i = 0; i < c.Length; i++)
            if (Seg(c[i])) return true;
        return Seg(KeyCode.Escape);
    }

    enum BotaoPad { Sul, Oeste, Leste, Norte, LB, RB, LT, RT, Start, Select }

#if ENABLE_INPUT_SYSTEM
    // ------------------------- INPUT SYSTEM NOVO -------------------------
    static readonly Dictionary<KeyCode, Key> mapa = new Dictionary<KeyCode, Key>();
    static readonly HashSet<KeyCode> semMapa = new HashSet<KeyCode>();

    static bool ParaKey(KeyCode k, out Key key)
    {
        key = Key.None;
        if (mapa.TryGetValue(k, out key)) return true;
        if (semMapa.Contains(k)) return false;
        string n = k.ToString();
        if (n.StartsWith("Alpha")) n = "Digit" + n.Substring(5);
        else if (n.StartsWith("Keypad") && n.Length == 7) n = "Numpad" + n.Substring(6);
        else if (n == "KeypadEnter") n = "NumpadEnter";
        else if (n == "Return") n = "Enter";
        else if (n == "LeftControl") n = "LeftCtrl";
        else if (n == "RightControl") n = "RightCtrl";
        Key r;
        if (System.Enum.TryParse(n, out r) && r != Key.None)
        {
            mapa[k] = r;
            key = r;
            return true;
        }
        semMapa.Add(k);
        return false;
    }

    static ButtonControl Botao(KeyCode k)
    {
        if (k == KeyCode.None) return null;
        if (k == KeyCode.Mouse0 || k == KeyCode.Mouse1 || k == KeyCode.Mouse2)
        {
            Mouse m = Mouse.current;
            if (m == null) return null;
            return k == KeyCode.Mouse0 ? m.leftButton : (k == KeyCode.Mouse1 ? m.rightButton : m.middleButton);
        }
        Keyboard t = Keyboard.current;
        Key key;
        if (t == null || !ParaKey(k, out key)) return null;
        return t[key];
    }

    static bool Suportada(KeyCode k)
    {
        if (k == KeyCode.None || k == KeyCode.Mouse0 || k == KeyCode.Mouse1 || k == KeyCode.Mouse2) return true;
        Key key;
        return ParaKey(k, out key);
    }

    static bool Seg(KeyCode k)
    {
        ButtonControl b = Botao(k);
        return b != null && b.isPressed;
    }

    static bool Apertou(KeyCode k)
    {
        ButtonControl b = Botao(k);
        return b != null && b.wasPressedThisFrame;
    }

    static ButtonControl BotaoDoPad(BotaoPad b)
    {
        Gamepad g = Gamepad.current;
        if (g == null) return null;
        switch (b)
        {
            case BotaoPad.Sul: return g.buttonSouth;
            case BotaoPad.Oeste: return g.buttonWest;
            case BotaoPad.Leste: return g.buttonEast;
            case BotaoPad.Norte: return g.buttonNorth;
            case BotaoPad.LB: return g.leftShoulder;
            case BotaoPad.RB: return g.rightShoulder;
            case BotaoPad.LT: return g.leftTrigger;
            case BotaoPad.RT: return g.rightTrigger;
            case BotaoPad.Start: return g.startButton;
            default: return g.selectButton;
        }
    }

    static bool PadSeg(BotaoPad b) { ButtonControl c = BotaoDoPad(b); return c != null && c.isPressed; }
    static bool PadApertou(BotaoPad b) { ButtonControl c = BotaoDoPad(b); return c != null && c.wasPressedThisFrame; }

    static Vector2 Analogico()
    {
        Gamepad g = Gamepad.current;
        if (g == null) return Vector2.zero;
        return g.leftStick.ReadValue() + g.dpad.ReadValue();
    }

    static float AnalogicoX() { return Analogico().x; }
    static float AnalogicoY() { return Analogico().y; }

    static bool PadDirecao(int x, int y)
    {
        Gamepad g = Gamepad.current;
        if (g == null) return false;
        if (x < 0) return g.dpad.left.wasPressedThisFrame;
        if (x > 0) return g.dpad.right.wasPressedThisFrame;
        if (y > 0) return g.dpad.up.wasPressedThisFrame;
        return g.dpad.down.wasPressedThisFrame;
    }
#else
    // ------------------------- INPUT MANAGER ANTIGO -------------------------
    static bool Suportada(KeyCode k) { return true; }
    static bool Seg(KeyCode k) { return k != KeyCode.None && Input.GetKey(k); }
    static bool Apertou(KeyCode k) { return k != KeyCode.None && Input.GetKeyDown(k); }

    static KeyCode BotaoDoPad(BotaoPad b)
    {
        switch (b)
        {
            case BotaoPad.Sul: return KeyCode.JoystickButton0;
            case BotaoPad.Leste: return KeyCode.JoystickButton1;
            case BotaoPad.Oeste: return KeyCode.JoystickButton2;
            case BotaoPad.Norte: return KeyCode.JoystickButton3;
            case BotaoPad.LB: return KeyCode.JoystickButton4;
            case BotaoPad.RB: return KeyCode.JoystickButton5;
            case BotaoPad.Select: return KeyCode.JoystickButton6;
            case BotaoPad.Start: return KeyCode.JoystickButton7;
            default: return KeyCode.None;      // gatilhos: no Input antigo são eixos (não usados)
        }
    }

    static bool PadSeg(BotaoPad b) { return Seg(BotaoDoPad(b)); }
    static bool PadApertou(BotaoPad b) { return Apertou(BotaoDoPad(b)); }
    static float AnalogicoX() { return 0f; }
    static float AnalogicoY() { return 0f; }
    static bool PadDirecao(int x, int y) { return false; }
#endif
}
