using System.Collections;
using UnityEngine;

// =====================================================================
//  A ARENA DO ESPECTRO — A FALSA VITÓRIA E A VERDADEIRA FORMA
//  (continuação do ArenaEspectro.cs: "partial class")
//  Quando a fase 2 acaba ele se despedaça... e parece que acabou:
//   1. silêncio: a música para e a nevasca acalma;
//   2. a câmera vai devagar até a PORTA gigante (o arco de onde ele saiu):
//      a luz gelada acende lá dentro e a tela escurece em volta;
//   3. duas opções: ENTRAR (vermelha, com sangue) e AINDA NÃO (branca).
//      A escolha fica guardada (DadosJogo.EscolhaDaPorta, e no save) para
//      a história usar depois — mas a cena continua igual nas duas;
//   4. a câmera volta: cristais sobem do chão (4 devagar, depois cada vez
//      mais rápido, até uma estrutura enorme)... e tudo para (EstruturaCristais);
//   5. a EXPLOSÃO de ar congelante joga a heroína para trás (sem dano);
//   6. névoa, dois olhos azuis na escuridão, a silhueta, os cristais acendem
//      e a câmera revela a coroa, os ombros, as correntes e o manto;
//   7. ele fica olhando para ela... e se apresenta (abre o manto, ergue a garra);
//   8. a fase 3 começa: barra de vida nova, música nova, ataques novos.
//  Do começo ao fim da cena a heroína NÃO se mexe: Jogador.EntrarEmCena faz
//  o próprio Jogador ignorar os botões (andar, pular, atacar, magia, dash,
//  parry). A cena só acontece UMA vez por batalha: se ela morrer na fase 3,
//  a luta volta direto para a verdadeira forma (EntradaFase3).
// =====================================================================
public partial class ArenaEspectro
{
    static readonly Color CorVerdadeira = new Color(0.82f, 0.78f, 1f);

    [Header("A verdadeira forma (fase 3)")]
    [Tooltip("O meio do vão da porta (o arco de onde ele saiu), no chão")]
    public Vector2 portaCentro = new Vector2(287f, 15f);
    [Tooltip("A altura da porta (a câmera enquadra a porta inteira)")]
    public float portaAltura = 9.5f;
    [TextArea(1, 3)] public string falaAcabou = "...acabou?";
    [TextArea(1, 3)] public string falaEntrar = "O que será que tem... lá dentro?";
    [TextArea(1, 3)] public string falaAindaNao = "Ainda não... ainda não.";
    [TextArea(1, 3)] public string falaVerdadeira = "Você achou mesmo... que aquilo era eu?";
    [TextArea(1, 3)] public string falaDerrota3 = "Impossível... a nevasca... nunca termina...";
    [Tooltip("O aviso grande quando a luta da fase 3 começa")]
    public string tituloFaseFinal = "FASE 3";

    bool transformacaoVista;          // a cena já passou nesta batalha (morrendo na fase 3, volta direto para ela)
    EstruturaCristais estrutura;
    AnimadorSprite portal;

    float TamanhoLuta3 { get { CameraSeguir c = CameraSeguir.Instancia; return c != null ? c.TamanhoNormal * 1.12f : 7.3f; } }

    // ------------------------------------------------------------------ chamado pelo Espectro quando a fase 2 acaba
    public void ChefeCaiuNaFase2(Vector2 restos)
    {
        if (estado != Estado.Luta) return;
        estado = Estado.Transformacao;
        transformacaoVista = true;
        StartCoroutine(Transformacao(restos));
    }

    IEnumerator Transformacao(Vector2 restos)
    {
        Jogador j = Jogador.Instancia;
        CameraSeguir cam = CameraSeguir.Instancia;
        // ===== 0) a "vitória": ele se despedaçou. A heroína para (sem controle até a luta da fase 3) =====
        if (j != null)
        {
            j.EntrarEmCena("parado");
            j.OlharEmCena(restos.x >= j.transform.position.x ? 1 : -1);
        }
        HUD.ChefeAlvo = null;
        if (HUD.Instancia != null) HUD.Instancia.mostrarControles = false;
        GerenciadorAudio.PararMusica(1.4f);
        if (chefe != null) chefe.LimparPerigos();
        for (int i = 0; i < itensCriados.Count; i++)
            if (itensCriados[i] != null) Destroy(itensCriados[i]);
        itensCriados.Clear();
        yield return Esperar(0.9f);
        // silêncio... a nevasca acalma, a câmera fica parada mostrando os restos
        HUD.CenaAtiva = true;
        HUD.CenaPular = -1f;
        if (nevasca != null)
        {
            float de = nevasca.ventoBase;
            StartCoroutine(Animar(k => nevasca.ventoBase = Mathf.Lerp(de, -1.5f, k), 2.5f));
        }
        if (cam != null && j != null)
        {
            float meio = (j.transform.position.x + restos.x) * 0.5f;
            cam.IrPara(new Vector2(meio, arenaMinimo.y + cam.TamanhoNormal - 1.6f), cam.TamanhoNormal, 2.4f);
        }
        yield return Esperar(2.6f);
        yield return StartCoroutine(FalarSozinho(nomeHeroina, falaAcabou, 2.2f, CorNomeHeroina));

        // ===== 1) a PORTA: a câmera vai devagar até ela; a luz gelada acende lá dentro =====
        StartCoroutine(Animar(k => HUD.CenaFaixas = k, 1.4f));
        CriarPortal();
        GerenciadorAudio.MusicaDeCena(TrilhaCena.Porta, 3f);
        GerenciadorAudio.Tocar(Som.Portal, 0.7f, 0f);
        if (j != null)
        {
            j.OlharEmCena(portaCentro.x >= j.transform.position.x ? 1 : -1);
            j.AnimacaoDeCena(j.TemAnimacao("olharCima") ? "olharCima" : "parado");
        }
        if (cam != null) cam.IrPara(new Vector2(portaCentro.x, portaCentro.y + portaAltura * 0.5f), portaAltura * 0.62f, 4.2f);
        StartCoroutine(Animar(k =>
        {
            HUD.CenaEscuro = k * 0.55f;
            PortalAlfa(k);
        }, 4.2f));
        CameraSeguir.Tremer(0.06f, 4f);
        yield return Esperar(4.4f);
        // a porta "chama": um pulso de luz e um sussurro
        GerenciadorAudio.Tocar(Som.VozSombria, 0.35f, 0f);
        HUD.Flash(new Color(0.45f, 0.7f, 1f, 0.18f), 0.5f);
        yield return Esperar(0.9f);

        // ===== 2) as duas opções (a escolha fica registrada; a cena continua igual) =====
        // (enquanto ela decide, a câmera chega bem devagar mais perto da porta)
        if (cam != null) cam.IrPara(new Vector2(portaCentro.x, portaCentro.y + portaAltura * 0.53f), portaAltura * 0.55f, 9f);
        int escolha = 1;
        yield return StartCoroutine(Escolher(r => escolha = r));
        Salvamento.GuardarEscolhaDaPorta(escolha == 0 ? DadosJogo.PORTA_ENTRAR : DadosJogo.PORTA_AINDA_NAO);
        if (j != null)
        {
            float paraPorta = Mathf.Sign(portaCentro.x - j.transform.position.x);
            if (escolha == 0)
            {
                // ENTRAR: ela dá uns passos até a porta...
                StartCoroutine(FalarSozinho(nomeHeroina, falaEntrar, 1.8f, CorNomeHeroina));
                if (Mathf.Abs(portaCentro.x - j.transform.position.x) > 1.6f) yield return StartCoroutine(AndarEmCena(j, paraPorta * 1.1f, 1.1f));
                else yield return Esperar(1.1f);
            }
            else
            {
                // AINDA NÃO: ela recua
                StartCoroutine(FalarSozinho(nomeHeroina, falaAindaNao, 1.8f, CorNomeHeroina));
                yield return StartCoroutine(AndarEmCena(j, -paraPorta * 0.7f, 0.9f));
                j.OlharEmCena(paraPorta > 0f ? 1 : -1);
                yield return Esperar(0.3f);
            }
        }
        // ...e o chão treme (nas duas escolhas)
        GerenciadorAudio.Tocar(Som.Rachar, 1f, 0f);
        GerenciadorAudio.Tocar(Som.CristalSobe, 0.5f, 0f);
        CameraSeguir.Tremer(0.4f, 0.7f);
        if (j != null)
        {
            j.AnimacaoDeCena("parado");
            j.OlharEmCena(restos.x >= j.transform.position.x ? 1 : -1);
        }

        // ===== 3) a câmera volta: os cristais sobem do chão =====
        float xEstrutura = Mathf.Clamp(restos.x, arenaMinimo.x + 4.5f, arenaMaximo.x - 4.5f);
        if (j != null && Mathf.Abs(xEstrutura - j.transform.position.x) < 4f)
        {
            // não nasce em cima dela
            float lado = Mathf.Sign(xEstrutura - j.transform.position.x);
            if (lado == 0f) lado = 1f;
            float x2 = j.transform.position.x + lado * 4f;
            if (x2 < arenaMinimo.x + 4.5f || x2 > arenaMaximo.x - 4.5f) x2 = j.transform.position.x - lado * 4f;
            xEstrutura = Mathf.Clamp(x2, arenaMinimo.x + 4.5f, arenaMaximo.x - 4.5f);
        }
        StartCoroutine(Animar(k =>
        {
            HUD.CenaEscuro = Mathf.Lerp(0.55f, 0.25f, k);
            PortalAlfa(1f - 0.5f * k);
        }, 1.6f));
        float xCamera = xEstrutura;
        if (j != null) xCamera += Mathf.Clamp((j.transform.position.x - xEstrutura) * 0.35f, -3.5f, 3.5f);
        if (cam != null) cam.IrPara(new Vector2(xCamera, arenaMinimo.y + 3.9f), 5.0f, 2.2f);
        yield return Esperar(2.0f);
        if (chefe != null) chefe.ApagarRestos(2.5f);
        estrutura = EstruturaCristais.Criar(new Vector2(xEstrutura, arenaMinimo.y), arenaMinimo.x, arenaMaximo.x);
        Coroutine crescendo = StartCoroutine(estrutura.Crescer());
        // na formação gigantesca a câmera se afasta um pouco (a estrutura ocupa boa parte da tela)
        while (estrutura != null && estrutura.Etapa < 3) yield return null;
        if (cam != null) cam.IrPara(new Vector2(xCamera, arenaMinimo.y + 4.6f), 5.7f, 2.5f);
        yield return crescendo;

        // ===== 4) a EXPLOSÃO de ar congelante (a heroína voa para trás, SEM dano) =====
        Vector2 centro = estrutura != null ? estrutura.Centro : new Vector2(xEstrutura, arenaMinimo.y + 3f);
        if (estrutura != null) estrutura.Explodir();
        GerenciadorAudio.Tocar(Som.ExplosaoGelo, 1f, 0f);
        GerenciadorAudio.Tocar(Som.Estilhacar, 0.8f, 0f);
        HUD.Flash(new Color(1f, 1f, 1f, 1f), 0.25f);
        StartCoroutine(FlashAzulDepois());
        CameraSeguir.Tremer(1f, 1.2f);
        GerenciadorEfeitos.Hitstop(0.12f);
        if (nevasca != null) StartCoroutine(Animar(k => nevasca.ventoBase = Mathf.Lerp(-16f, -9f, k), 3f));
        float pouso = xEstrutura;
        if (j != null)
        {
            float lado = Mathf.Sign(j.transform.position.x - centro.x);
            if (lado == 0f) lado = -1f;
            j.EmpurraoDeCena(new Vector2(lado * 13f, 7.5f), "dano");
            GerenciadorEfeitos.Particulas(j.Centro, new Color(0.62f, 0.86f, 1f), 14, 6f, 0.12f, 6f, 0.5f);
            pouso = Mathf.Clamp(j.transform.position.x + lado * 10f, arenaMinimo.x + 1f, arenaMaximo.x - 1f);
        }
        if (cam != null)
        {
            float tamExplosao = Mathf.Max(6.2f, (Mathf.Abs(pouso - xEstrutura) * 0.5f + 2.8f) * 9f / 16f);
            cam.IrPara(new Vector2((pouso + xEstrutura) * 0.5f, arenaMinimo.y + tamExplosao - 1.8f), tamExplosao, 0.9f);
        }
        float t = 0f;
        while (j != null && j.EmpurradoNaCena && t < 2.5f)
        {
            t += Time.deltaTime;
            yield return null;
        }
        if (j != null) j.AnimacaoDeCena(j.TemAnimacao("ajoelhada") ? "ajoelhada" : "parado");

        // ===== 5) a revelação: névoa, os olhos, a silhueta, a luz, a coroa, os ombros, o manto =====
        if (neblina != null) neblina.Apagar();
        neblina = NeblinaArena.Criar(new Vector2(xEstrutura - 7f, arenaMinimo.y), new Vector2(xEstrutura + 7f, arenaMinimo.y + 8f), 16, 36);
        neblina.Subir(0.5f);
        StartCoroutine(Animar(k => HUD.CenaEscuro = Mathf.Lerp(0.25f, 0.82f, k), 0.8f));
        if (chefe != null) chefe.PrepararFase3(xEstrutura);
        yield return Esperar(1.3f);
        // dois olhos azuis na escuridão
        Vector2 olhosPos = chefe != null ? chefe.PosicaoOlhos : centro;
        if (cam != null) cam.IrPara(olhosPos, 2.3f, 1.3f);
        yield return Esperar(1.1f);
        CriarOlhos(olhosPos, 1.7f);
        GerenciadorAudio.Tocar(Som.VozSombria, 0.85f, 0f);
        CameraSeguir.Tremer(0.12f, 1f);
        yield return Esperar(1.7f);
        // a silhueta começa a surgir
        if (chefe != null)
        {
            Vector2 corpo = chefe.CentroCorpo;
            if (cam != null) cam.IrPara(corpo + new Vector2(0f, 0.4f), 3.4f, 1.8f);
            StartCoroutine(Animar(k => chefe.CorDaRevelacao(new Color(0f, 0f, 0f, k)), 1.6f));
        }
        neblina.Dissipar(3f);
        yield return Esperar(1.9f);
        // os cristais em volta acendem e iluminam ele
        if (estrutura != null) estrutura.Acender(0.85f);
        GerenciadorAudio.Tocar(Som.CristalChoque, 0.6f, 0f);
        GerenciadorAudio.Tocar(Som.Carregar, 0.6f, 0f);
        HUD.Flash(new Color(0.55f, 0.8f, 1f, 0.3f), 0.5f);
        if (chefe != null) StartCoroutine(Animar(k => chefe.CorDaRevelacao(Color.Lerp(new Color(0f, 0f, 0f, 1f), Color.white, k)), 2.4f));
        StartCoroutine(Animar(k => HUD.CenaEscuro = Mathf.Lerp(0.82f, 0.35f, k), 2.4f));
        yield return Esperar(0.6f);
        ApagarOlhos();
        // a câmera revela: a coroa... os ombros e as correntes... o manto
        if (chefe != null && cam != null)
        {
            cam.IrPara(chefe.PosicaoOlhos + new Vector2(0f, 0.55f), 1.9f, 1.2f);
            yield return Esperar(1.8f);
            cam.IrPara(chefe.CentroCorpo + new Vector2(0f, 0.75f), 2.7f, 1.9f);
            yield return Esperar(2.1f);
            cam.IrPara(chefe.CentroCorpo + new Vector2(0f, -0.35f), 3.3f, 1.8f);
            yield return Esperar(2.0f);
        }
        // ele aparece por inteiro
        if (chefe != null)
        {
            chefe.MostrarBaseFase3(true);
            chefe.MostrarAura(true);
        }
        GerenciadorAudio.Tocar(Som.Surgir, 0.7f, 0f);
        if (cam != null && j != null && chefe != null)
        {
            float meio = (j.transform.position.x + chefe.transform.position.x) * 0.5f;
            cam.IrPara(new Vector2(meio, arenaMinimo.y + TamanhoLuta3 - 1.6f), TamanhoLuta3, 2.2f);
        }
        StartCoroutine(Animar(k => HUD.CenaEscuro = Mathf.Lerp(0.35f, 0.12f, k), 2f));
        if (j != null)
        {
            j.AnimacaoDeCena("parado");
            if (chefe != null) j.OlharEmCena(chefe.transform.position.x >= j.transform.position.x ? 1 : -1);
        }
        if (chefe != null) HUD.MostrarMensagem(chefe.nome, chefe.tituloFase3, 3.2f, CorVerdadeira);
        // ele fica OLHANDO para ela... sem atacar
        yield return Esperar(3.2f);
        if (chefe != null) yield return StartCoroutine(FalarSozinho(chefe.nome, falaVerdadeira, 2.6f, CorVerdadeira));

        // ===== 6) a apresentação: abre o manto e ergue a garra =====
        if (chefe != null)
        {
            chefe.Apresentar("apresentacao");
            GerenciadorAudio.Tocar(Som.Carregar, 0.7f, 0f);
            t = 0f;
            while (!chefe.PoseTerminou && t < 2f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            chefe.Apresentar("apresentacaoFim");
            GerenciadorAudio.Tocar(Som.Rugido, 1f, 0f);
            GerenciadorAudio.Tocar(Som.VozSombria, 0.8f, 0f);
            CameraSeguir.Tremer(0.55f, 1.3f);
            HUD.Flash(new Color(0.6f, 0.85f, 1f, 0.45f), 0.4f);
            GerenciadorAudio.MusicaDeCena(TrilhaCena.EspectroVerdadeiro, 0.35f);
            if (estrutura != null) estrutura.Quebrar();
            estrutura = null;
            // a barra de vida nova enche
            HUD.ChefeAlvo = chefe;
            chefe.EncherBarra(0f);
            yield return StartCoroutine(Animar(k => chefe.EncherBarra(k), 1.5f));
            chefe.Apresentar("apresentacaoVolta");
            yield return Esperar(0.45f);
        }

        // ===== 7) a luta da fase 3 =====
        HUD.MostrarMensagem(tituloFaseFinal, "AMARELO = " + Controles.Nome(Acao.Parry) + " (parry)  |  VERMELHO = pule ou " + Controles.Nome(Acao.Dash) + " (dash)", 3.2f, CorVerdadeira);
        // dois corações caem para ajudar (como na fase 2)
        float meioArena = (arenaMinimo.x + arenaMaximo.x) * 0.5f;
        itensCriados.Add(Coletavel.Criar(Coletavel.Tipo.Coracao, new Vector2(meioArena - 9f, arenaMinimo.y + 0.8f)).gameObject);
        itensCriados.Add(Coletavel.Criar(Coletavel.Tipo.Coracao, new Vector2(meioArena + 9f, arenaMinimo.y + 0.8f)).gameObject);
        StartCoroutine(Animar(k =>
        {
            HUD.CenaFaixas = 1f - k;
            HUD.CenaEscuro = 0.12f * (1f - k);
            PortalAlfa(0.5f - 0.3f * k);
        }, 0.6f));
        yield return StartCoroutine(SoltarCameraNaLuta(0.8f));
        HUD.CenaAtiva = false;
        HUD.CenaEscuro = 0f;
        if (j != null) j.SairDaCena();
        if (chefe != null) chefe.ComecarFase3();
        estado = Estado.Luta;
    }

    IEnumerator FlashAzulDepois()
    {
        yield return Esperar(0.25f);
        HUD.Flash(new Color(0.35f, 0.65f, 1f, 0.8f), 0.6f);
    }

    // ------------------------------------------------------------------ as duas opções
    IEnumerator Escolher(System.Action<int> resposta)
    {
        HUD.ZerarEscolha();
        HUD.EscolhaSelecionada = 0;
        HUD.EscolhaAtiva = true;
        GerenciadorAudio.Tocar(Som.Coracao, 0.8f, 0f);
        yield return StartCoroutine(Animar(k => HUD.EscolhaAlfa = k, 0.7f));
        int escolhida = -1;
        while (escolhida < 0)
        {
            if (!GerenciadorJogo.Pausado)
            {
                if (Controles.MenuCima || Controles.MenuBaixo || Controles.MenuEsquerda || Controles.MenuDireita)
                {
                    HUD.EscolhaSelecionada = 1 - HUD.EscolhaSelecionada;
                    GerenciadorAudio.Tocar(Som.Aviso, 0.4f, 0f);
                }
                if (HUD.EscolhaCliqueMouse >= 0)
                {
                    escolhida = HUD.EscolhaCliqueMouse;
                    HUD.EscolhaCliqueMouse = -1;
                }
                else if (Controles.MenuConfirmar || Controles.AtaquePressionado)
                    escolhida = HUD.EscolhaSelecionada;
            }
            yield return null;
        }
        HUD.EscolhaSelecionada = escolhida;
        HUD.EscolhaConfirmada = escolhida;
        if (escolhida == 0)
        {
            GerenciadorAudio.Tocar(Som.VozSombria, 0.6f, 0f);
            GerenciadorAudio.Tocar(Som.Coracao, 1f, 0f);
            HUD.Flash(new Color(0.6f, 0f, 0f, 0.25f), 0.4f);
        }
        else GerenciadorAudio.Tocar(Som.Defesa, 0.6f, 0f);
        yield return Esperar(0.8f);
        yield return StartCoroutine(Animar(k => HUD.EscolhaAlfa = 1f - k, 0.5f));
        HUD.EscolhaAtiva = false;
        resposta(escolhida);
    }

    // a heroína anda sozinha (cena)
    IEnumerator AndarEmCena(Jogador j, float dx, float duracao)
    {
        if (j == null) yield break;
        j.AnimacaoDeCena(j.TemAnimacao("andar") ? "andar" : "parado");
        j.OlharEmCena(dx >= 0f ? 1 : -1);
        Vector2 de = j.transform.position;
        float x1 = Mathf.Clamp(de.x + dx, arenaMinimo.x + 0.6f, arenaMaximo.x - 0.6f);
        float t = 0f;
        while (t < duracao)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duracao);
            j.PosicionarEmCena(new Vector2(Mathf.Lerp(de.x, x1, k), j.transform.position.y));
            yield return null;
        }
        j.AnimacaoDeCena("parado");
    }

    // ------------------------------------------------------------------ a luz gelada dentro da porta
    void CriarPortal()
    {
        if (portal != null) return;
        GameObject g = new GameObject("Luz Gelada da Porta");
        g.transform.position = new Vector3(portaCentro.x, portaCentro.y, 0f);
        portal = AnimadorSprite.Criar(g.transform, "espectro3_fx", -7, GerenciadorEfeitos.MaterialPadrao);
        if (portal != null)
        {
            portal.Tocar("portalGlacial", true);
            portal.Cor = new Color(1f, 1f, 1f, 0f);
        }
    }

    void PortalAlfa(float a)
    {
        if (portal != null) portal.Cor = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
    }

    void ApagarPortal()
    {
        if (portal != null) Destroy(portal.transform.parent.gameObject);
        portal = null;
    }

    // ------------------------------------------------------------------ a câmera de volta para a luta (sem pulo)
    IEnumerator SoltarCameraNaLuta(float duracao)
    {
        CameraSeguir c = CameraSeguir.Instancia;
        if (c == null) yield break;
        Rect r = QuadroDaArena();
        float tam = transformacaoVista ? TamanhoLuta3 : c.TamanhoNormal;
        c.IrPara(c.PosicaoSeguindo(r.min, r.max, tam), tam, duracao);
        yield return Esperar(duracao);
        c.LimitarArea(r.min, r.max, tam);
        c.SoltarCena();
    }

    // ------------------------------------------------------------------ morreu na fase 3: a volta é direto para a verdadeira forma
    IEnumerator EntradaFase3()
    {
        estado = Estado.Intro;
        Jogador j = Jogador.Instancia;
        j.EntrarEmCena("parado");
        j.OlharEmCena(1);
        HUD.CenaAtiva = true;
        HUD.CenaPular = -1f;
        if (HUD.Instancia != null) HUD.Instancia.mostrarControles = false;
        StartCoroutine(Animar(k => HUD.CenaFaixas = k, 0.5f));
        Enquadrar(QuadroDaEntrada());
        GerenciadorAudio.MusicaDeCena(TrilhaCena.Porta, 0.8f);
        StartCoroutine(SubirParede());
        if (chao == null) chao = ChaoCongelando.Criar(arenaMinimo.x, arenaMaximo.x, arenaMinimo.y, 5);
        chao.Congelar(1f);
        GerenciadorAudio.Tocar(Som.Congelar, 0.9f, 0f);
        if (nevasca != null) StartCoroutine(Animar(k => nevasca.ventoBase = Mathf.Lerp(ventoAntes, -9f, k), 2f));
        CriarPortal();
        StartCoroutine(Animar(k => PortalAlfa(k * 0.6f), 1f));
        yield return Esperar(0.9f);
        // ele surge do gelo, na frente da porta
        GerenciadorAudio.MusicaDeCena(TrilhaCena.EspectroVerdadeiro, 0.5f);
        HUD.ChefeAlvo = chefe;
        if (chefe != null) yield return chefe.StartCoroutine(chefe.SurgirFase3());
        if (chefe != null) HUD.MostrarMensagem(chefe.nome, chefe.tituloFase3, 1.8f, CorVerdadeira);
        StartCoroutine(Animar(k => HUD.CenaFaixas = 1f - k, 0.4f));
        HUD.CenaAtiva = false;
        j.SairDaCena();
        CameraDaLuta();
        if (chefe != null) chefe.ComecarFase3();
        estado = Estado.Luta;
    }
}
