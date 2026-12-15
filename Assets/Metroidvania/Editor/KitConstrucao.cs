using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// =====================================================================
//  KIT DE CONSTRUÇÃO (roda só no editor)
//  Peças prontas usadas pelos construtores das fases 2 em diante:
//  blocos, personagens, inimigos, itens, espinhos, placas, fogueiras,
//  porta, fundo com parallax, gerenciadores e câmera.
//  Coordenadas: 1 unidade = 1 bloco. "x, y" de personagens = posição dos PÉS.
// =====================================================================
public static class KitConstrucao
{
    const string CAMINHO_SPRITE = "Assets/Metroidvania/Arte/Quadrado.png";
    const string CAMINHO_SPRITE_LISO = "Assets/Metroidvania/Arte/QuadradoLiso.png";
    const string CAMINHO_MATERIAL = "Assets/Metroidvania/Arte/SpriteSemLuz.mat";
    const string CAMINHO_FISICA = "Assets/Metroidvania/Arte/SemAtrito.physicsMaterial2D";

    public static Sprite Quadrado, QuadradoLiso;
    public static Material Material;
    public static PhysicsMaterial2D SemAtrito;
    public static int CamadaChao, CamadaJogador, CamadaInimigo;

    // Cores comuns a todas as fases
    public static readonly Color CorJogador = new Color(0.55f, 0.85f, 1f);
    public static readonly Color CorTitulo = new Color(1f, 0.93f, 0.55f);
    public static readonly Color CorRastejante = new Color(0.88f, 0.3f, 0.35f);
    public static readonly Color CorGuarda = new Color(0.78f, 0.2f, 0.48f);
    public static readonly Color CorMorcego = new Color(0.62f, 0.4f, 0.88f);
    public static readonly Color CorAtirador = new Color(0.95f, 0.55f, 0.2f);
    public static readonly Color CorSentinela = new Color(0.75f, 0.45f, 0.3f);
    public static readonly Color CorGema = new Color(0.45f, 0.95f, 1f);
    public static readonly Color CorReliquia = new Color(1f, 0.82f, 0.25f);
    public static readonly Color CorCoracao = new Color(1f, 0.3f, 0.4f);
    public static readonly Color CorHabilidade = new Color(0.6f, 1f, 0.9f);
    public static readonly Color CorEspinho = new Color(0.93f, 0.9f, 0.96f);

    // ===================================================================
    //  PREPARAÇÃO: pergunta, salva a cena atual e garante pastas, camadas e arquivos
    // ===================================================================
    // Ligado pelo "Construir TUDO": monta as cenas sem as janelas de confirmar e de "Pronto!"
    public static bool Silencioso;

    public static bool Preparar(string tituloJanela, string caminhoCena)
    {
        if (!Silencioso)
        {
            if (!EditorUtility.DisplayDialog(tituloJanela,
                    "Isso vai criar (ou recriar) a cena " + caminhoCena + ".\n\n" +
                    "Se você já mexeu nessa cena, as mudanças nela serão substituídas.",
                    "Construir", "Cancelar"))
                return false;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        }

        GarantirPasta("Assets", "Metroidvania");
        GarantirPasta("Assets/Metroidvania", "Arte");
        GarantirPasta("Assets", "Scenes");

        CamadaChao = GarantirCamada("Chao");
        CamadaJogador = GarantirCamada("Jogador");
        CamadaInimigo = GarantirCamada("Inimigo");
        if (CamadaJogador > 0 && CamadaInimigo > 0) Physics2D.IgnoreLayerCollision(CamadaJogador, CamadaInimigo, true);
        if (CamadaInimigo > 0) Physics2D.IgnoreLayerCollision(CamadaInimigo, CamadaInimigo, true);

        Quadrado = GarantirSprite(CAMINHO_SPRITE, true);
        QuadradoLiso = GarantirSprite(CAMINHO_SPRITE_LISO, false);
        if (QuadradoLiso == null) QuadradoLiso = Quadrado;
        Material = GarantirMaterial();
        SemAtrito = GarantirMaterialFisica();
        AssetDatabase.SaveAssets();
        ConstrutorAnimacoes.Gerar(false);       // Animator Controller + Animation Clips dos personagens (se faltar)

        if (Quadrado == null)
        {
            EditorUtility.DisplayDialog("Ops", "Não consegui criar o sprite do quadrado em " + CAMINHO_SPRITE + ".", "OK");
            return false;
        }
        return true;
    }

    // Salva a cena, coloca na lista do Build na posição certa e seleciona o jogador.
    public static bool Salvar(Scene cena, string caminho, int posicaoNoBuild, GameObject selecionar, string mensagemFinal)
    {
        EditorSceneManager.MarkSceneDirty(cena);
        if (!EditorSceneManager.SaveScene(cena, caminho))
        {
            EditorUtility.DisplayDialog("Ops", "Não consegui salvar a cena em " + caminho + ".", "OK");
            return false;
        }
        List<EditorBuildSettingsScene> cenas = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        cenas.RemoveAll(s => s.path == caminho);
        cenas.Insert(Mathf.Clamp(posicaoNoBuild, 0, cenas.Count), new EditorBuildSettingsScene(caminho, true));
        EditorBuildSettings.scenes = cenas.ToArray();
        OrdenarBuild();

        Selection.activeGameObject = selecionar;
        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
        if (!Silencioso) EditorUtility.DisplayDialog("Pronto!", mensagemFinal, "Bora!");
        return true;
    }

    // Deixa a lista do Build sempre assim: Menu, Fase1, Fase2, Fase3, Fase4, Capitulo2, Capitulo2_Montanha (e o resto depois).
    // O jogo começa pela primeira cena da lista (o menu, se ele existir).
    public static void OrdenarBuild()
    {
        List<EditorBuildSettingsScene> cenas = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        cenas.RemoveAll(c => string.IsNullOrEmpty(c.path) || !File.Exists(c.path));
        List<EditorBuildSettingsScene> ordenadas = new List<EditorBuildSettingsScene>();
        string[] ordem = { "Assets/Scenes/Menu.unity", "Assets/Scenes/Fase1.unity", "Assets/Scenes/Fase2.unity", "Assets/Scenes/Fase3.unity", "Assets/Scenes/Fase4.unity",
                           "Assets/Scenes/Capitulo2.unity", "Assets/Scenes/Capitulo2_Montanha.unity" };
        foreach (string o in ordem)
        {
            int i = cenas.FindIndex(c => c.path == o);
            if (i < 0) continue;
            ordenadas.Add(cenas[i]);
            cenas.RemoveAt(i);
        }
        ordenadas.AddRange(cenas);
        EditorBuildSettings.scenes = ordenadas.ToArray();
    }

    public static void Abrir(string caminho, string nomeMenu)
    {
        if (!File.Exists(caminho))
        {
            EditorUtility.DisplayDialog("Ops", "A cena ainda não existe. Use " + nomeMenu + " primeiro.", "OK");
            return;
        }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(caminho);
    }

    // ===================================================================
    //  PEÇAS BÁSICAS
    // ===================================================================
    public static GameObject NovoObjeto(string nome, Transform pai, Vector3 posicao)
    {
        GameObject go = new GameObject(nome);
        if (pai != null) go.transform.SetParent(pai, false);
        go.transform.position = posicao;
        return go;
    }

    public static Transform Grupo(string nome)
    {
        return NovoObjeto(nome, null, Vector3.zero).transform;
    }

    public static SpriteRenderer AdicionarSprite(GameObject go, Vector2 tamanho, Color cor, int ordem, bool liso = false)
    {
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = liso ? QuadradoLiso : Quadrado;
        if (Material != null) sr.sharedMaterial = Material;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = tamanho;
        sr.color = cor;
        sr.sortingOrder = ordem;
        return sr;
    }

    // Bloco sólido (chão, parede, plataforma). corTopo com alfa 0 = sem a faixa de cima.
    public static GameObject Bloco(string nome, Transform pai, float x0, float y0, float x1, float y1, Color cor, Color corTopo)
    {
        Vector2 tamanho = new Vector2(x1 - x0, y1 - y0);
        GameObject go = NovoObjeto(nome, pai, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f));
        go.layer = CamadaChao;
        AdicionarSprite(go, tamanho, cor, 0);
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.size = tamanho;
        if (corTopo.a > 0f)
        {
            GameObject topo = NovoObjeto("Topo", go.transform, new Vector3((x0 + x1) * 0.5f, y1 - 0.12f, 0f));
            AdicionarSprite(topo, new Vector2(tamanho.x, 0.24f), corTopo, 1);
        }
        return go;
    }

    // Personagem = raiz (física e scripts) > Pivo (nos pés) > Corpo (sprite)
    public static GameObject Personagem(string nome, Transform pai, float xPes, float yPes, float largura, float altura, Color cor,
                                        int ordem, int camada, out SpriteRenderer corpo, out Transform pivo)
    {
        GameObject raiz = NovoObjeto(nome, pai, new Vector3(xPes, yPes + altura * 0.5f, 0f));
        raiz.layer = camada;
        GameObject p = new GameObject("Pivo");
        p.transform.SetParent(raiz.transform, false);
        p.transform.localPosition = new Vector3(0f, -altura * 0.5f, 0f);
        p.layer = camada;
        GameObject c = new GameObject("Corpo");
        c.transform.SetParent(p.transform, false);
        c.transform.localPosition = new Vector3(0f, altura * 0.5f, 0f);
        c.layer = camada;
        corpo = AdicionarSprite(c, new Vector2(largura, altura), cor, ordem);
        pivo = p.transform;
        return raiz;
    }

    static void ConfigurarFisica(GameObject go, float largura, float altura, float gravidade)
    {
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.gravityScale = gravidade;
        rb.sharedMaterial = SemAtrito;
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(largura, altura);
        bc.sharedMaterial = SemAtrito;
    }

    // ===================================================================
    //  PERSONAGENS
    // ===================================================================
    public static GameObject CriarJogador(float x, float y)
    {
        SpriteRenderer corpo;
        Transform pivo;
        GameObject go = Personagem("Jogador", null, x, y, 0.8f, 1.2f, CorJogador, 20, CamadaJogador, out corpo, out pivo);
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.gravityScale = 5f;
        rb.sharedMaterial = SemAtrito;
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.edgeRadius = 0.04f;
        bc.size = new Vector2(0.8f - 0.08f, 1.2f - 0.08f);
        bc.sharedMaterial = SemAtrito;
        Jogador j = go.AddComponent<Jogador>();
        j.corpo = corpo;
        j.pivo = pivo;
        j.corBase = CorJogador;
        return go;
    }

    public static void CriarNPC(Transform pai, string nome, float x, float y, Color cor, GerenciadorTutorial.Licao licao, string[] falas, string falaConcluida)
    {
        SpriteRenderer corpo;
        Transform pivo;
        GameObject go = Personagem("NPC - " + nome, pai, x, y, 0.9f, 1.5f, cor, 8, 0, out corpo, out pivo);
        RotuloMundo r = go.AddComponent<RotuloMundo>();
        r.texto = nome;
        r.deslocamento = new Vector2(0f, 1.3f);
        r.cor = CorTitulo;
        r.tamanho = 0.9f;
        NPCMestre npc = go.AddComponent<NPCMestre>();
        npc.nome = nome;
        npc.falas = falas;
        npc.falaConcluida = falaConcluida;
        npc.licao = licao;
        npc.corpo = corpo;
        npc.pivo = pivo;
    }

    public static GameObject CriarRastejante(Transform pai, float x, float y, float alcance, int direcao)
    {
        SpriteRenderer corpo;
        Transform pivo;
        // o "rastejante" agora é um SLIME (1.3 x 1.0)
        GameObject go = Personagem("Rastejante", pai, x, y, 1.3f, 1f, CorRastejante, 10, CamadaInimigo, out corpo, out pivo);
        ConfigurarFisica(go, 1.3f, 1f, 4f);
        Rastejante r = go.AddComponent<Rastejante>();
        r.vidaMaxima = 3;
        r.pontosAoMorrer = 50;
        r.gemasAoMorrer = 2;
        r.danoContato = 1;
        r.velocidade = 2.2f;
        r.alcancePatrulha = alcance;
        r.direcaoInicial = direcao;
        r.corBase = CorRastejante;
        r.corpo = corpo;
        r.pivo = pivo;
        return go;
    }

    public static GameObject CriarGuarda(Transform pai, float x, float y, float alcance)
    {
        SpriteRenderer corpo;
        Transform pivo;
        GameObject go = Personagem("Guarda", pai, x, y, 0.9f, 1.6f, CorGuarda, 10, CamadaInimigo, out corpo, out pivo);
        ConfigurarFisica(go, 0.9f, 1.6f, 4f);
        Guarda g = go.AddComponent<Guarda>();
        g.vidaMaxima = 5;
        g.pontosAoMorrer = 100;
        g.gemasAoMorrer = 3;
        g.danoContato = 1;
        g.peso = 1.3f;
        g.temGolpe = true;
        g.golpePreparo = 0.55f;
        g.golpeDuracao = 0.15f;
        g.golpeRecuperacao = 0.6f;
        g.golpeDeslocamento = new Vector2(0.95f, 0f);
        g.golpeTamanho = new Vector2(1.5f, 1.3f);
        g.golpeDano = 1;
        g.golpeAvanco = 7f;
        g.distanciaVisao = 6.5f;
        g.alcancePatrulha = alcance;
        g.corBase = CorGuarda;
        g.corpo = corpo;
        g.pivo = pivo;
        return go;
    }

    // Morcego: (x, y) = centro de onde ele fica voando
    public static GameObject CriarMorcego(Transform pai, float x, float y)
    {
        SpriteRenderer corpo;
        Transform pivo;
        GameObject go = Personagem("Morcego", pai, x, y - 0.3f, 0.8f, 0.6f, CorMorcego, 11, CamadaInimigo, out corpo, out pivo);
        ConfigurarFisica(go, 0.8f, 0.6f, 0f);
        Morcego m = go.AddComponent<Morcego>();
        m.vidaMaxima = 2;
        m.pontosAoMorrer = 60;
        m.gemasAoMorrer = 2;
        m.danoContato = 1;
        m.peso = 0.7f;
        m.temGolpe = true;
        m.golpePreparo = 0.45f;
        m.golpeDuracao = 0.35f;
        m.golpeRecuperacao = 0.7f;
        m.golpeDeslocamento = Vector2.zero;
        m.golpeTamanho = new Vector2(1.1f, 0.9f);
        m.golpeDano = 1;
        m.tempoAtordoado = 1.6f;
        m.corBase = CorMorcego;
        m.corpo = corpo;
        m.pivo = pivo;
        return go;
    }

    // Atirador comum: fica no chão, mira em você e atira (o tiro amarelo dá parry)
    public static GameObject CriarAtirador(Transform pai, float x, float y, float intervalo, float atraso)
    {
        SpriteRenderer corpo;
        Transform pivo;
        GameObject go = Personagem("Atirador", pai, x, y, 0.9f, 1.1f, CorAtirador, 10, CamadaInimigo, out corpo, out pivo);
        ConfigurarFisica(go, 0.9f, 1.1f, 4f);
        Atirador a = go.AddComponent<Atirador>();
        a.vidaMaxima = 3;
        a.pontosAoMorrer = 80;
        a.gemasAoMorrer = 2;
        a.danoContato = 1;
        a.peso = 1.5f;
        a.temGolpe = true;
        a.golpePreparo = 0.5f;
        a.golpeDuracao = 0.05f;
        a.golpeRecuperacao = 0.35f;
        a.mirarNoJogador = true;
        a.precisaVer = true;
        a.alcance = 11f;
        a.intervaloTiros = intervalo;
        a.atrasoInicial = atraso;
        a.velocidadeProjetil = 7f;
        a.corBase = CorAtirador;
        a.corpo = corpo;
        a.pivo = pivo;
        return go;
    }

    // Sentinela: torre presa na parede (ou no teto) que atira sempre na mesma direção.
    // (x, y) = ponto da superfície onde ela fica presa | direcaoTiro: (-1,0) esquerda, (1,0) direita, (0,-1) para baixo
    // Encostar nela não machuca: o perigo são os tiros (e o tiro amarelo dá parry!).
    public static GameObject CriarSentinela(Transform pai, float x, float y, Vector2 direcaoTiro, float alcance, float intervalo, float atraso)
    {
        SpriteRenderer corpo;
        Transform pivo;
        Vector2 d = direcaoTiro.normalized;
        Vector2 centro = new Vector2(x, y) + d * 0.35f;
        GameObject go = Personagem("Sentinela (torre)", pai, centro.x, centro.y - 0.35f, 0.7f, 0.7f, CorSentinela, 10, CamadaInimigo, out corpo, out pivo);
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(0.7f, 0.7f);
        Atirador a = go.AddComponent<Atirador>();
        a.vidaMaxima = 3;
        a.pontosAoMorrer = 80;
        a.gemasAoMorrer = 1;
        a.danoContato = 0;
        a.peso = 99f;
        a.temGolpe = true;
        a.golpePreparo = 0.35f;
        a.golpeDuracao = 0.05f;
        a.golpeRecuperacao = 0.2f;
        a.mirarNoJogador = false;
        a.direcaoFixa = d;
        a.direcaoInicial = d.x < 0f ? -1 : 1;
        a.precisaVer = false;
        a.alcance = alcance;
        a.intervaloTiros = intervalo;
        a.atrasoInicial = atraso;
        a.velocidadeProjetil = 8f;
        a.corBase = CorSentinela;
        a.corpo = corpo;
        a.pivo = pivo;
        return go;
    }

    // ===================================================================
    //  ITENS
    // ===================================================================
    public static GameObject CriarColetavel(Transform pai, Coletavel.Tipo tipo, float x, float y)
    {
        string nome = tipo == Coletavel.Tipo.Gema ? "Gema" : (tipo == Coletavel.Tipo.Reliquia ? "Reliquia" : "Coracao");
        GameObject go = NovoObjeto(nome, pai, new Vector3(x, y, 0f));
        GameObject visual = NovoObjeto("Visual", go.transform, new Vector3(x, y, 0f));
        Coletavel c = go.AddComponent<Coletavel>();
        c.tipo = tipo;
        c.visual = visual.transform;
        switch (tipo)
        {
            case Coletavel.Tipo.Gema:
                AdicionarSprite(visual, new Vector2(0.4f, 0.4f), CorGema, 15);
                visual.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                c.pontos = 10;
                c.raioColeta = 0.75f;
                break;
            case Coletavel.Tipo.Reliquia:
                AdicionarSprite(visual, new Vector2(0.62f, 0.62f), CorReliquia, 15);
                GameObject brilho = NovoObjeto("Brilho", visual.transform, new Vector3(x, y, 0f));
                brilho.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                AdicionarSprite(brilho, new Vector2(0.28f, 0.28f), Color.white, 16, true);
                c.pontos = 100;
                c.raioColeta = 0.95f;
                break;
            default:
                AdicionarSprite(visual, new Vector2(0.5f, 0.5f), CorCoracao, 15);
                GameObject miolo = NovoObjeto("Miolo", visual.transform, new Vector3(x, y, 0f));
                AdicionarSprite(miolo, new Vector2(0.22f, 0.22f), new Color(1f, 0.75f, 0.8f), 16, true);
                c.pontos = 20;
                c.raioColeta = 0.75f;
                break;
        }
        return go;
    }

    // Item que libera uma habilidade (ex.: Luvas de Escalada)
    public static GameObject CriarHabilidade(Transform pai, Habilidade habilidade, string nome, float x, float y)
    {
        GameObject go = NovoObjeto(nome, pai, new Vector3(x, y, 0f));
        GameObject visual = NovoObjeto("Visual", go.transform, new Vector3(x, y, 0f));
        AdicionarSprite(visual, new Vector2(0.7f, 0.7f), CorHabilidade, 15);
        GameObject miolo = NovoObjeto("Miolo", visual.transform, new Vector3(x, y, 0f));
        miolo.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        AdicionarSprite(miolo, new Vector2(0.34f, 0.34f), Color.white, 16, true);
        Coletavel c = go.AddComponent<Coletavel>();
        c.tipo = Coletavel.Tipo.Habilidade;
        c.habilidade = habilidade;
        c.visual = visual.transform;
        c.pontos = 50;
        c.raioColeta = 0.9f;
        RotuloMundo r = go.AddComponent<RotuloMundo>();
        r.texto = nome;
        r.deslocamento = new Vector2(0f, 0.9f);
        r.cor = CorHabilidade;
        r.tamanho = 0.8f;
        return go;
    }

    // ===================================================================
    //  PERIGOS E OBJETOS
    // ===================================================================
    // Espinhos no CHÃO: pontas para cima, sobre a superfície ySuperficie
    public static void CriarEspinhosChao(Transform pai, float x0, float x1, float ySuperficie)
    {
        float largura = x1 - x0;
        GameObject go = NovoObjeto("Espinhos", pai, new Vector3((x0 + x1) * 0.5f, ySuperficie + 0.25f, 0f));
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;
        bc.size = new Vector2(largura, 0.5f);
        go.AddComponent<Espinhos>();
        int n = Mathf.Max(1, Mathf.RoundToInt(largura / 0.5f));
        float passo = largura / n;
        for (int i = 0; i < n; i++)
            Ponta(go.transform, new Vector3(x0 + passo * (i + 0.5f), ySuperficie, 0f));
    }

    // Espinhos na PAREDE: a parede tem a face em xFace; pontas apontam para o lado "ladoDasPontas"
    // (-1 = para a esquerda, 1 = para a direita), de y0 até y1.
    public static void CriarEspinhosParede(Transform pai, float xFace, float y0, float y1, int ladoDasPontas)
    {
        float altura = y1 - y0;
        GameObject go = NovoObjeto("Espinhos (parede)", pai, new Vector3(xFace + ladoDasPontas * 0.25f, (y0 + y1) * 0.5f, 0f));
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;
        bc.size = new Vector2(0.5f, altura);
        go.AddComponent<Espinhos>();
        int n = Mathf.Max(1, Mathf.RoundToInt(altura / 0.5f));
        float passo = altura / n;
        for (int i = 0; i < n; i++)
            Ponta(go.transform, new Vector3(xFace, y0 + passo * (i + 0.5f), 0f));
    }

    // Barreira de energia: só passa com a invencibilidade do DASH (dano 0 = só empurra)
    public static GameObject CriarBarreira(Transform pai, float x0, float y0, float x1, float y1, int dano)
    {
        Vector2 tamanho = new Vector2(x1 - x0, y1 - y0);
        GameObject go = NovoObjeto("Barreira de Energia", pai, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f));
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;
        bc.size = tamanho;
        bool deitada = tamanho.x > tamanho.y;
        GameObject brilho = NovoObjeto("Brilho", go.transform, go.transform.position);
        Vector2 tamanhoBrilho = deitada ? tamanho + new Vector2(0f, 0.5f) : tamanho + new Vector2(0.5f, 0f);
        SpriteRenderer srBrilho = AdicionarSprite(brilho, tamanhoBrilho, new Color(0.4f, 0.85f, 1f, 0.25f), 18, true);
        GameObject nucleo = NovoObjeto("Nucleo", go.transform, go.transform.position);
        Vector2 tamanhoNucleo = deitada ? new Vector2(tamanho.x, Mathf.Max(0.25f, tamanho.y * 0.35f))
                                        : new Vector2(Mathf.Max(0.25f, tamanho.x * 0.35f), tamanho.y);
        SpriteRenderer srNucleo = AdicionarSprite(nucleo, tamanhoNucleo, new Color(0.7f, 1f, 1f, 0.85f), 19, true);
        BarreiraEnergia b = go.AddComponent<BarreiraEnergia>();
        b.dano = dano;
        b.nucleo = srNucleo;
        b.brilho = srBrilho;
        return go;
    }

    // Plataforma que treme e cai quando você pisa (e volta depois)
    public static GameObject CriarPlataformaQuebradica(Transform pai, float x0, float y0, float x1, float y1, Color cor)
    {
        Vector2 tamanho = new Vector2(x1 - x0, y1 - y0);
        GameObject go = NovoObjeto("Plataforma que Quebra", pai, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f));
        go.layer = CamadaChao;
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.size = tamanho;
        GameObject visual = NovoObjeto("Visual", go.transform, go.transform.position);
        AdicionarSprite(visual, tamanho, cor, 0);
        GameObject racha1 = NovoObjeto("Rachadura", visual.transform, go.transform.position + new Vector3(-tamanho.x * 0.2f, 0f, 0f));
        racha1.transform.rotation = Quaternion.Euler(0f, 0f, 60f);
        AdicionarSprite(racha1, new Vector2(0.06f, tamanho.y * 0.9f), new Color(0.12f, 0.1f, 0.12f), 1, true);
        GameObject racha2 = NovoObjeto("Rachadura", visual.transform, go.transform.position + new Vector3(tamanho.x * 0.25f, 0f, 0f));
        racha2.transform.rotation = Quaternion.Euler(0f, 0f, -50f);
        AdicionarSprite(racha2, new Vector2(0.06f, tamanho.y * 0.9f), new Color(0.12f, 0.1f, 0.12f), 1, true);
        PlataformaQuebradica p = go.AddComponent<PlataformaQuebradica>();
        p.visual = visual.transform;
        return go;
    }

    // Pontinha = quadrado girado 45°, com metade escondida atrás do bloco
    static void Ponta(Transform pai, Vector3 posicao)
    {
        GameObject ponta = NovoObjeto("Ponta", pai, posicao);
        ponta.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
        AdicionarSprite(ponta, new Vector2(0.42f, 0.42f), CorEspinho, -1, true);
    }

    public static void CriarPlaca(Transform pai, float x, float y, string texto)
    {
        GameObject go = NovoObjeto("Placa", pai, new Vector3(x, y, 0f));
        GameObject poste = NovoObjeto("Poste", go.transform, new Vector3(x, y + 0.5f, 0f));
        AdicionarSprite(poste, new Vector2(0.14f, 1f), new Color(0.42f, 0.32f, 0.23f), 2);
        GameObject tabua = NovoObjeto("Tabua", go.transform, new Vector3(x, y + 1.05f, 0f));
        AdicionarSprite(tabua, new Vector2(1.1f, 0.5f), new Color(0.55f, 0.42f, 0.3f), 3);
        int linhas = 1;
        foreach (char ch in texto) if (ch == '\n') linhas++;
        RotuloMundo r = go.AddComponent<RotuloMundo>();
        r.texto = texto;
        r.deslocamento = new Vector2(0f, 1.8f + 0.25f * linhas);
        r.cor = new Color(0.95f, 0.92f, 0.85f);
        r.tamanho = 0.85f;
    }

    public static void CriarFogueira(Transform pai, float x, float y)
    {
        GameObject go = NovoObjeto("Fogueira (checkpoint)", pai, new Vector3(x, y, 0f));
        GameObject lenha = NovoObjeto("Lenha", go.transform, new Vector3(x, y + 0.15f, 0f));
        AdicionarSprite(lenha, new Vector2(1f, 0.3f), new Color(0.45f, 0.3f, 0.2f), 6);
        GameObject pivoChama = NovoObjeto("PivoChama", go.transform, new Vector3(x, y + 0.3f, 0f));
        GameObject chama = NovoObjeto("Chama", pivoChama.transform, new Vector3(x, y + 0.6f, 0f));
        SpriteRenderer sr = AdicionarSprite(chama, new Vector2(0.5f, 0.6f), new Color(1f, 0.6f, 0.2f), 7, true);
        Fogueira f = go.AddComponent<Fogueira>();
        f.chama = sr;
        f.pivoChama = pivoChama.transform;
        RotuloMundo r = go.AddComponent<RotuloMundo>();
        r.texto = "Fogueira (checkpoint)";
        r.deslocamento = new Vector2(0f, 1.5f);
        r.cor = new Color(1f, 0.75f, 0.4f);
        r.tamanho = 0.7f;
    }

    public static GameObject CriarPorta(Transform pai, float x, float y)
    {
        GameObject go = NovoObjeto("Porta de Saida", pai, new Vector3(x, y, 0f));
        GameObject moldura = NovoObjeto("Moldura", go.transform, new Vector3(x, y + 1.5f, 0f));
        AdicionarSprite(moldura, new Vector2(1.7f, 3f), new Color(0.55f, 0.45f, 0.8f), 2);
        GameObject dentro = NovoObjeto("Dentro", go.transform, new Vector3(x, y + 1.35f, 0f));
        AdicionarSprite(dentro, new Vector2(1.2f, 2.7f), new Color(0.12f, 0.08f, 0.22f), 3, true);
        PortaSaida p = go.AddComponent<PortaSaida>();
        p.largura = 1.2f;
        p.altura = 3f;
        RotuloMundo r = go.AddComponent<RotuloMundo>();
        r.texto = "SAÍDA";
        r.deslocamento = new Vector2(0f, 3.5f);
        r.cor = new Color(0.85f, 0.75f, 1f);
        r.tamanho = 1.1f;
        return go;
    }

    // ===================================================================
    //  MONTANHAS DA NEVASCA (Capítulo 2)
    // ===================================================================
    public static readonly Color CorLobo = new Color(0.62f, 0.68f, 0.8f);
    public static readonly Color CorEspirito = new Color(0.62f, 0.86f, 1f);
    public static readonly Color CorGeloMagico = new Color(0.55f, 0.8f, 1f);

    // Lobo da nevasca: (x, y) = pés. Patrulha "alcance" para cada lado; quando te vê, corre e dá o bote (parry!)
    public static GameObject CriarLobo(Transform pai, float x, float y, float alcance, int direcao = -1)
    {
        SpriteRenderer corpo;
        Transform pivo;
        GameObject go = Personagem("Lobo da Nevasca", pai, x, y, 1.4f, 0.9f, CorLobo, 10, CamadaInimigo, out corpo, out pivo);
        ConfigurarFisica(go, 1.4f, 0.9f, 4f);
        LoboNevasca l = go.AddComponent<LoboNevasca>();
        l.vidaMaxima = 4;
        l.pontosAoMorrer = 90;
        l.gemasAoMorrer = 3;
        l.danoContato = 1;
        l.peso = 1.1f;
        l.temGolpe = true;
        l.golpePreparo = 0.5f;
        l.golpeDuracao = 0.4f;
        l.golpeRecuperacao = 0.55f;
        l.golpeDeslocamento = new Vector2(0.55f, 0f);
        l.golpeTamanho = new Vector2(1.5f, 1.0f);
        l.golpeDano = 1;
        l.alcancePatrulha = alcance;
        l.direcaoInicial = direcao;
        l.corBase = CorLobo;
        l.corpo = corpo;
        l.pivo = pivo;
        return go;
    }

    // Espírito de gelo: (x, y) = centro de onde ele fica flutuando. Atira estilhaços (ponta amarela = parry!)
    public static GameObject CriarEspirito(Transform pai, float x, float y)
    {
        SpriteRenderer corpo;
        Transform pivo;
        GameObject go = Personagem("Espirito de Gelo", pai, x, y - 0.5f, 0.8f, 1.0f, CorEspirito, 11, CamadaInimigo, out corpo, out pivo);
        ConfigurarFisica(go, 0.8f, 1.0f, 0f);
        EspiritoGelo e = go.AddComponent<EspiritoGelo>();
        e.vidaMaxima = 3;
        e.pontosAoMorrer = 80;
        e.gemasAoMorrer = 2;
        e.danoContato = 1;
        e.peso = 0.8f;
        e.temGolpe = true;
        e.golpePreparo = 0.55f;
        e.golpeDuracao = 0.08f;
        e.golpeRecuperacao = 0.4f;
        e.tempoAtordoado = 1.6f;
        e.corBase = CorEspirito;
        e.corpo = corpo;
        e.pivo = pivo;
        return go;
    }

    // GELO MÁGICO: bloco sólido que só a MAGIA quebra (preso = um item escondido dentro, opcional)
    public static BlocoDeGelo CriarGeloMagico(Transform pai, float x0, float y0, float x1, float y1, GameObject preso = null)
    {
        Vector2 tamanho = new Vector2(x1 - x0, y1 - y0);
        GameObject go = NovoObjeto("Gelo Magico", pai, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f));
        go.layer = CamadaChao;
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.size = tamanho;
        GameObject visual = NovoObjeto("Visual", go.transform, go.transform.position);
        SpriteRenderer sr = AdicionarSprite(visual, tamanho, CorGeloMagico, 2);
        BlocoDeGelo g = go.AddComponent<BlocoDeGelo>();
        g.visual = sr;
        g.preso = preso;
        return g;
    }

    // Estalactite de gelo presa no teto em (x, yTeto): cai quando a heroína passa embaixo
    public static GameObject CriarEstalactite(Transform pai, float x, float yTeto)
    {
        GameObject go = NovoObjeto("Estalactite", pai, new Vector3(x, yTeto, 0f));
        GameObject visual = NovoObjeto("Visual", go.transform, new Vector3(x, yTeto - 0.6f, 0f));
        SpriteRenderer sr = AdicionarSprite(visual, new Vector2(0.5f, 1.2f), new Color(0.78f, 0.92f, 1f), 4, true);
        Estalactite e = go.AddComponent<Estalactite>();
        e.visual = sr;
        e.tamanho = new Vector2(0.5f, 1.2f);
        return e.gameObject;
    }

    // Zona de vento (x0, y0, x1, y1): forca < 0 sopra para a esquerda; rajadas a cada "periodo" segundos
    public static ZonaDeVento CriarVento(Transform pai, float x0, float y0, float x1, float y1, float forca, float rajada, float periodo, float atraso)
    {
        GameObject go = NovoObjeto("Zona de Vento", pai, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f));
        ZonaDeVento z = go.AddComponent<ZonaDeVento>();
        z.tamanho = new Vector2(x1 - x0, y1 - y0);
        z.forca = forca;
        z.rajada = rajada;
        z.periodo = periodo;
        z.atraso = atraso;
        return z;
    }

    // ===================================================================
    //  CHEFE (Fase 4)
    // ===================================================================
    public static readonly Color CorChefe = new Color(0.34f, 0.32f, 0.48f);

    // FULGOR, o Cavaleiro do Trovão: um pouco maior que o jogador e com a espada de trovão.
    // (x, y) = posição dos pés
    public static Chefe CriarChefe(Transform pai, float x, float y)
    {
        const float largura = 1f, altura = 1.7f;
        GameObject go = NovoObjeto("Chefe - FULGOR", pai, new Vector3(x, y + altura * 0.5f, 0f));
        go.layer = CamadaInimigo;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.gravityScale = 4.5f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.sharedMaterial = SemAtrito;
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(largura, altura);
        bc.sharedMaterial = SemAtrito;

        // tudo que é visual fica dentro de "Visual" (vira para os lados)
        GameObject visual = NovoObjeto("Visual", go.transform, go.transform.position);
        GameObject pivo = NovoObjeto("Pivo", visual.transform, new Vector3(x, y, 0f)); // nos pés
        GameObject capa = NovoObjeto("Capa", pivo.transform, new Vector3(x - 0.3f, y + 0.95f, 0f));
        AdicionarSprite(capa, new Vector2(0.7f, 1.5f), new Color(0.17f, 0.12f, 0.28f), 9);
        GameObject corpoGo = NovoObjeto("Corpo", pivo.transform, new Vector3(x, y + altura * 0.5f, 0f));
        SpriteRenderer corpo = AdicionarSprite(corpoGo, new Vector2(largura, altura), CorChefe, 10);
        GameObject crista = NovoObjeto("Crista do Elmo", pivo.transform, new Vector3(x - 0.08f, y + altura + 0.17f, 0f));
        AdicionarSprite(crista, new Vector2(0.24f, 0.36f), new Color(0.72f, 0.85f, 1f), 10);
        GameObject ombreira = NovoObjeto("Ombreira", pivo.transform, new Vector3(x - 0.04f, y + 1.15f, 0f));
        AdicionarSprite(ombreira, new Vector2(1.16f, 0.22f), new Color(0.45f, 0.43f, 0.6f), 11);
        GameObject cinto = NovoObjeto("Cinto", pivo.transform, new Vector3(x, y + 0.62f, 0f));
        AdicionarSprite(cinto, new Vector2(1.02f, 0.12f), new Color(0.48f, 0.36f, 0.26f), 11);
        GameObject viseira = NovoObjeto("Viseira", pivo.transform, new Vector3(x + 0.17f, y + 1.42f, 0f));
        AdicionarSprite(viseira, new Vector2(0.62f, 0.22f), new Color(0.1f, 0.08f, 0.16f), 11);
        GameObject olhoGo = NovoObjeto("Olho", pivo.transform, new Vector3(x + 0.28f, y + 1.42f, 0f));
        SpriteRenderer olho = AdicionarSprite(olhoGo, new Vector2(0.32f, 0.09f), new Color(0.75f, 0.97f, 1f), 12, true);

        // espada de trovão: o pivô fica na mão; a lâmina aponta para a frente (eixo X)
        GameObject mao = NovoObjeto("Mao (pivo da espada)", visual.transform, new Vector3(x + 0.38f, y + 0.95f, 0f));
        GameObject brilho = NovoObjeto("Brilho da Lamina", mao.transform, new Vector3(x + 0.38f + 1.15f, y + 0.95f, 0f));
        SpriteRenderer srBrilho = AdicionarSprite(brilho, new Vector2(2f, 0.4f), new Color(0.6f, 0.95f, 1f, 0.35f), 12, true);
        GameObject laminaGo = NovoObjeto("Lamina", mao.transform, new Vector3(x + 0.38f + 1.15f, y + 0.95f, 0f));
        SpriteRenderer lamina = AdicionarSprite(laminaGo, new Vector2(1.9f, 0.15f), new Color(0.88f, 0.97f, 1f), 13, true);
        GameObject guarda = NovoObjeto("Guarda", mao.transform, new Vector3(x + 0.38f + 0.18f, y + 0.95f, 0f));
        AdicionarSprite(guarda, new Vector2(0.12f, 0.5f), new Color(0.3f, 0.27f, 0.42f), 14);
        GameObject cabo = NovoObjeto("Cabo", mao.transform, new Vector3(x + 0.38f - 0.06f, y + 0.95f, 0f));
        AdicionarSprite(cabo, new Vector2(0.34f, 0.1f), new Color(0.25f, 0.2f, 0.3f), 14);

        // aura dos avisos (amarela/vermelha): fica no objeto principal
        GameObject aura = NovoObjeto("Aura", go.transform, go.transform.position);
        SpriteRenderer srAura = AdicionarSprite(aura, new Vector2(1.7f, 2.4f), new Color(1f, 1f, 1f, 0f), 8, true);

        Chefe c = go.AddComponent<Chefe>();
        c.visual = visual.transform;
        c.pivo = pivo.transform;
        c.corpo = corpo;
        c.aura = srAura;
        c.olho = olho;
        c.maoEspada = mao.transform;
        c.lamina = lamina;
        c.brilhoLamina = srBrilho;
        c.corBase = CorChefe;
        c.gravidade = 4.5f;
        return c;
    }

    // Portão da arena: fica escondido e aparece (subindo do chão) quando a luta começa
    public static GameObject CriarPortao(Transform pai, float x0, float y0, float x1, float y1, Color cor)
    {
        Vector2 tamanho = new Vector2(x1 - x0, y1 - y0);
        GameObject go = NovoObjeto("Portao da Arena", pai, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f));
        go.layer = CamadaChao;
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.size = tamanho;
        GameObject visual = NovoObjeto("Visual", go.transform, go.transform.position);
        AdicionarSprite(visual, tamanho, cor, 1);
        for (int i = 0; i < 3; i++)
        {
            GameObject grade = NovoObjeto("Grade", visual.transform, go.transform.position + new Vector3(0f, -tamanho.y * 0.5f + tamanho.y * (i + 1) / 4f, 0f));
            AdicionarSprite(grade, new Vector2(tamanho.x, 0.12f), new Color(0.12f, 0.1f, 0.16f), 2);
        }
        go.SetActive(false);
        return go;
    }

    // Enfeite de fundo, sem colisão (colunas, estandartes...)
    public static GameObject Enfeite(string nome, Transform pai, float x0, float y0, float x1, float y1, Color cor, int ordem)
    {
        GameObject go = NovoObjeto(nome, pai, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f));
        AdicionarSprite(go, new Vector2(x1 - x0, y1 - y0), cor, ordem);
        return go;
    }

    // ===================================================================
    //  FUNDO (parallax)
    // ===================================================================
    // comprimentoFase: fases compridas (mais de 150 blocos) passam o fim do mapa para as silhuetas irem até lá
    public static void CriarFundo(Transform pai, Vector2 posicaoLua, Color corLua, Color corLonge, Color corPerto, Color corRuinas,
                                  float comprimentoFase = 0f)
    {
        GameObject camadaLua = NovoObjeto("Fundo - Lua", pai, Vector3.zero);
        camadaLua.AddComponent<Parallax>().fator = 0.96f;
        GameObject lua = NovoObjeto("Lua", camadaLua.transform, new Vector3(posicaoLua.x, posicaoLua.y, 0f));
        AdicionarSprite(lua, new Vector2(2.2f, 2.2f), corLua, -40, true);

        CamadaDeSilhuetas(pai, "Fundo - Montanhas longe", 0.85f, -30, corLonge, 4f, 9f, 8f, 14f, -20f, Mathf.Max(70f, comprimentoFase * 0.2f + 30f), 3);
        CamadaDeSilhuetas(pai, "Fundo - Montanhas perto", 0.6f, -20, corPerto, 4f, 9f, 5f, 9f, -20f, Mathf.Max(110f, comprimentoFase * 0.45f + 30f), 7);
        CamadaDeSilhuetas(pai, "Fundo - Ruinas", 0.3f, -10, corRuinas, 0.6f, 1.1f, 7f, 13f, -10f, Mathf.Max(135f, comprimentoFase * 0.75f + 30f), 11, 6f, 12f);
    }

    static void CamadaDeSilhuetas(Transform pai, string nome, float fator, int ordem, Color cor,
                                  float larguraMin, float larguraMax, float alturaMin, float alturaMax,
                                  float xInicio, float xFim, int semente, float espacoMin = 0f, float espacoMax = 0f)
    {
        GameObject camada = NovoObjeto(nome, pai, Vector3.zero);
        camada.AddComponent<Parallax>().fator = fator;
        System.Random rng = new System.Random(semente);
        float x = xInicio;
        while (x < xFim)
        {
            float w = larguraMin + (float)rng.NextDouble() * (larguraMax - larguraMin);
            float h = alturaMin + (float)rng.NextDouble() * (alturaMax - alturaMin);
            GameObject s = NovoObjeto("Silhueta", camada.transform, new Vector3(x + w * 0.5f, -6f + h * 0.5f, 0f));
            AdicionarSprite(s, new Vector2(w, h), cor, ordem, true);
            if (espacoMax > 0f) x += w + espacoMin + (float)rng.NextDouble() * (espacoMax - espacoMin);
            else x += w * (0.6f + (float)rng.NextDouble() * 0.5f);
        }
    }

    // ===================================================================
    //  GERENCIADORES E CÂMERA
    // ===================================================================
    public static GameObject CriarGerenciadores(string nomeFase, string subtitulo, string proximaCena, int reliquias,
                                                float limiteQuedaY, bool comecarComEscalada, bool comecarComDash)
    {
        GameObject ger = NovoObjeto("Gerenciadores", null, Vector3.zero);
        GerenciadorEfeitos efeitos = ger.AddComponent<GerenciadorEfeitos>();
        efeitos.sprite = QuadradoLiso;
        efeitos.material = Material;
        GerenciadorJogo gj = ger.AddComponent<GerenciadorJogo>();
        gj.nomeFase = nomeFase;
        gj.subtituloFase = subtitulo;
        gj.proximaCena = proximaCena;
        gj.reliquiasNaFase = reliquias;
        gj.limiteQuedaY = limiteQuedaY;
        gj.comecarComEscalada = comecarComEscalada;
        gj.comecarComDash = comecarComDash;
        ger.AddComponent<GerenciadorAudio>();
        ger.AddComponent<HUD>();
        return ger;
    }

    public static Camera CriarCamera(Transform alvo, Vector2 limiteMinimo, Vector2 limiteMaximo, Color corCeu)
    {
        GameObject camGo = NovoObjeto("Main Camera", null, new Vector3(alvo.position.x, alvo.position.y + 1.6f, -10f));
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6.5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = corCeu;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        camGo.AddComponent<AudioListener>();
        CameraSeguir seguir = camGo.AddComponent<CameraSeguir>();
        seguir.alvo = alvo;
        seguir.limiteMinimo = limiteMinimo;
        seguir.limiteMaximo = limiteMaximo;
        return cam;
    }

    // ===================================================================
    //  ARQUIVOS E CONFIGURAÇÕES DO PROJETO
    // ===================================================================
    static void GarantirPasta(string pai, string nome)
    {
        if (!AssetDatabase.IsValidFolder(pai + "/" + nome)) AssetDatabase.CreateFolder(pai, nome);
    }

    static int GarantirCamada(string nome)
    {
        int existente = LayerMask.NameToLayer(nome);
        if (existente >= 0) return existente;
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0) return 0;
        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty camadas = tagManager.FindProperty("layers");
        if (camadas == null || !camadas.isArray) return 0;
        for (int i = 8; i < camadas.arraySize; i++)
        {
            SerializedProperty p = camadas.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(p.stringValue))
            {
                p.stringValue = nome;
                tagManager.ApplyModifiedProperties();
                return i;
            }
        }
        Debug.LogWarning("Metroidvania: não há camadas livres para criar '" + nome + "'. Usando a camada Default.");
        return 0;
    }

    static Sprite GarantirSprite(string caminho, bool comBorda)
    {
        Sprite existente = AssetDatabase.LoadAssetAtPath<Sprite>(caminho);
        if (existente != null) return existente;

        const int t = 16;
        Texture2D tex = new Texture2D(t, t, TextureFormat.RGBA32, false);
        Color32[] px = new Color32[t * t];
        for (int y = 0; y < t; y++)
        {
            for (int x = 0; x < t; x++)
            {
                bool borda = comBorda && (x == 0 || y == 0 || x == t - 1 || y == t - 1);
                px[y * t + x] = borda ? new Color32(185, 185, 195, 255) : new Color32(255, 255, 255, 255);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(caminho, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(caminho, ImportAssetOptions.ForceSynchronousImport);

        TextureImporter imp = AssetImporter.GetAtPath(caminho) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = t;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.spriteBorder = comBorda ? new Vector4(1f, 1f, 1f, 1f) : Vector4.zero;
            TextureImporterSettings cfg = new TextureImporterSettings();
            imp.ReadTextureSettings(cfg);
            cfg.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(cfg);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(caminho);
    }

    static Material GarantirMaterial()
    {
        Material existente = AssetDatabase.LoadAssetAtPath<Material>(CAMINHO_MATERIAL);
        if (existente != null) return existente;
        Shader sh = null;
        if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null)
            sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh == null) return null;
        Material m = new Material(sh);
        m.name = "SpriteSemLuz";
        AssetDatabase.CreateAsset(m, CAMINHO_MATERIAL);
        return m;
    }

    static PhysicsMaterial2D GarantirMaterialFisica()
    {
        PhysicsMaterial2D existente = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(CAMINHO_FISICA);
        if (existente != null) return existente;
        PhysicsMaterial2D m = new PhysicsMaterial2D("SemAtrito");
        m.friction = 0f;
        m.bounciness = 0f;
        AssetDatabase.CreateAsset(m, CAMINHO_FISICA);
        return m;
    }
}
