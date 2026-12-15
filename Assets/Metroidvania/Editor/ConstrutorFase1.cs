using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// =====================================================================
//  CONSTRUTOR DA FASE 1  (roda só dentro do editor da Unity)
//
//  Menu  Metroidvania > Construir Fase 1
//  Monta a cena inteira com quadrados (protótipo), salva em
//  Assets/Scenes/Fase1.unity e coloca na lista de cenas do Build.
//  Depois é só apertar Play.
//
//  MAPA (cada unidade = 1 bloco; o chão fica na altura 0):
//   x 0-22   Início: Mestre do Salto, degraus e um buraco com espinhos
//   x 22-47  Treino de combate: Mestra da Espada, Mestre do Parry e o
//            Boneco de Treino (renasce até o treino acabar)
//   x 47     Fim do treino (seguir em frente = pular o tutorial)
//   x 49     Fogueira (checkpoint)
//   x 53-125 Primeiros inimigos: rastejantes, guardas, espinhos,
//            plataformas, gemas, 2 relíquias e a porta de SAÍDA
// =====================================================================
public static class ConstrutorFase1
{
    const string CAMINHO_CENA = "Assets/Scenes/Fase1.unity";
    const string CAMINHO_SPRITE = "Assets/Metroidvania/Arte/Quadrado.png";
    const string CAMINHO_SPRITE_LISO = "Assets/Metroidvania/Arte/QuadradoLiso.png";
    const string CAMINHO_MATERIAL = "Assets/Metroidvania/Arte/SpriteSemLuz.mat";
    const string CAMINHO_FISICA = "Assets/Metroidvania/Arte/SemAtrito.physicsMaterial2D";

    static Sprite quadrado, quadradoLiso;
    static Material material;
    static PhysicsMaterial2D semAtrito;
    static int camadaChao, camadaJogador, camadaInimigo;

    // ------------------------- PALETA DE CORES -------------------------
    static readonly Color CorCeu = new Color(0.07f, 0.08f, 0.14f);
    static readonly Color CorLua = new Color(0.95f, 0.92f, 0.75f);
    static readonly Color CorMontanhaLonge = new Color(0.11f, 0.12f, 0.21f);
    static readonly Color CorMontanhaPerto = new Color(0.14f, 0.14f, 0.24f);
    static readonly Color CorColuna = new Color(0.17f, 0.16f, 0.27f);
    static readonly Color CorChao = new Color(0.33f, 0.29f, 0.40f);
    static readonly Color CorParede = new Color(0.25f, 0.22f, 0.31f);
    static readonly Color CorPlataforma = new Color(0.44f, 0.38f, 0.50f);
    static readonly Color CorGrama = new Color(0.36f, 0.62f, 0.42f);
    static readonly Color CorEspinho = new Color(0.93f, 0.9f, 0.96f);
    static readonly Color CorJogador = new Color(0.55f, 0.85f, 1f);
    static readonly Color CorNpcSalto = new Color(0.45f, 0.85f, 0.5f);
    static readonly Color CorNpcEspada = new Color(0.95f, 0.6f, 0.3f);
    static readonly Color CorNpcParry = new Color(0.72f, 0.56f, 0.96f);
    static readonly Color CorBoneco = new Color(0.8f, 0.64f, 0.4f);
    static readonly Color CorEstaca = new Color(0.45f, 0.32f, 0.2f);
    static readonly Color CorRastejante = new Color(0.88f, 0.3f, 0.35f);
    static readonly Color CorGuarda = new Color(0.78f, 0.2f, 0.48f);
    static readonly Color CorGema = new Color(0.45f, 0.95f, 1f);
    static readonly Color CorReliquia = new Color(1f, 0.82f, 0.25f);
    static readonly Color CorCoracao = new Color(1f, 0.3f, 0.4f);
    static readonly Color CorLenha = new Color(0.45f, 0.3f, 0.2f);
    static readonly Color CorChama = new Color(1f, 0.6f, 0.2f);
    static readonly Color CorMadeira = new Color(0.55f, 0.42f, 0.3f);
    static readonly Color CorPoste = new Color(0.42f, 0.32f, 0.23f);
    static readonly Color CorPortaMoldura = new Color(0.55f, 0.45f, 0.8f);
    static readonly Color CorPortaDentro = new Color(0.12f, 0.08f, 0.22f);
    static readonly Color CorTitulo = new Color(1f, 0.93f, 0.55f);

    // ===================================================================
    [MenuItem("Metroidvania/Construir Fase 1", false, 1)]
    public static void Construir()
    {
        if (!KitConstrucao.Silencioso)          // (o "Construir TUDO" não pergunta cena por cena)
        {
            if (!EditorUtility.DisplayDialog("Construir Fase 1",
                    "Isso vai criar (ou recriar) a cena " + CAMINHO_CENA + " com a Fase 1 montada.\n\n" +
                    "Se você já mexeu nessa cena, as mudanças nela serão substituídas.",
                    "Construir", "Cancelar"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        }

        GarantirPasta("Assets", "Metroidvania");
        GarantirPasta("Assets/Metroidvania", "Arte");
        GarantirPasta("Assets", "Scenes");

        camadaChao = GarantirCamada("Chao");
        camadaJogador = GarantirCamada("Jogador");
        camadaInimigo = GarantirCamada("Inimigo");
        if (camadaJogador > 0 && camadaInimigo > 0) Physics2D.IgnoreLayerCollision(camadaJogador, camadaInimigo, true);
        if (camadaInimigo > 0) Physics2D.IgnoreLayerCollision(camadaInimigo, camadaInimigo, true);

        quadrado = GarantirSprite(CAMINHO_SPRITE, true);
        quadradoLiso = GarantirSprite(CAMINHO_SPRITE_LISO, false);
        if (quadradoLiso == null) quadradoLiso = quadrado;
        material = GarantirMaterial();
        semAtrito = GarantirMaterialFisica();
        AssetDatabase.SaveAssets();

        if (quadrado == null)
        {
            EditorUtility.DisplayDialog("Ops", "Não consegui criar o sprite do quadrado em " + CAMINHO_SPRITE + ".", "OK");
            return;
        }

        Scene cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject jogador = MontarFase();

        EditorSceneManager.MarkSceneDirty(cena);
        if (!EditorSceneManager.SaveScene(cena, CAMINHO_CENA))
        {
            EditorUtility.DisplayDialog("Ops", "Não consegui salvar a cena em " + CAMINHO_CENA + ".", "OK");
            return;
        }
        AdicionarNaBuild(CAMINHO_CENA);

        Selection.activeGameObject = jogador;
        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();

        if (!KitConstrucao.Silencioso)
            EditorUtility.DisplayDialog("Fase 1 pronta!",
                "A cena Fase1 foi criada e já está aberta.\n\n" +
                "Aperte o botão PLAY (triângulo no topo da Unity) para jogar.\n\n" +
                "Controles: A/D andar, SHIFT correr, ESPAÇO pular, J atacar, K parry, E conversar.",
                "Bora!");
    }

    [MenuItem("Metroidvania/Abrir Fase 1", false, 2)]
    public static void Abrir()
    {
        if (!File.Exists(CAMINHO_CENA))
        {
            EditorUtility.DisplayDialog("Fase 1", "A cena ainda não existe. Use Metroidvania > Construir Fase 1.", "OK");
            return;
        }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(CAMINHO_CENA);
    }

    // ===================================================================
    //  A FASE
    // ===================================================================
    static GameObject MontarFase()
    {
        Transform fundo = NovoObjeto("Fundo", null, Vector3.zero).transform;
        Transform cenario = NovoObjeto("Cenario", null, Vector3.zero).transform;
        Transform perigos = NovoObjeto("Perigos", null, Vector3.zero).transform;
        Transform npcs = NovoObjeto("NPCs", null, Vector3.zero).transform;
        Transform inimigos = NovoObjeto("Inimigos", null, Vector3.zero).transform;
        Transform coletaveis = NovoObjeto("Coletaveis", null, Vector3.zero).transform;
        Transform objetos = NovoObjeto("Objetos", null, Vector3.zero).transform;

        CriarFundo(fundo);

        // ---------------- Chão, paredes e plataformas (x0, y0, x1, y1) ----------------
        Bloco("Parede Esquerda", cenario, -3f, -4f, -1f, 16f, CorParede, false);
        Bloco("Chao - Inicio", cenario, -1f, -4f, 18f, 0f, CorChao);
        Bloco("Degrau 1", cenario, 9f, 0f, 11f, 1.5f, CorPlataforma);
        Bloco("Degrau 2", cenario, 11f, 0f, 13.5f, 3f, CorPlataforma);
        Bloco("Fundo do Buraco 1", cenario, 18f, -4f, 21.5f, -2f, CorChao);
        Bloco("Chao - Treino e Inimigos", cenario, 21.5f, -4f, 72f, 0f, CorChao);
        Bloco("Chao - Elevado", cenario, 72f, -4f, 76f, 1.5f, CorChao);
        Bloco("Chao - Meio", cenario, 76f, -4f, 100f, 0f, CorChao);
        Bloco("Fundo do Buraco 2", cenario, 100f, -4f, 104f, -2.5f, CorChao);
        Bloco("Chao - Final", cenario, 104f, -4f, 126f, 0f, CorChao);
        Bloco("Parede Direita", cenario, 126f, -4f, 128f, 16f, CorParede, false);
        Bloco("Plataforma 1", cenario, 63f, 2.2f, 67f, 2.7f, CorPlataforma);
        Bloco("Plataforma 2", cenario, 107f, 2.3f, 110f, 2.8f, CorPlataforma);
        Bloco("Plataforma Alta", cenario, 112f, 5f, 114f, 5.5f, CorPlataforma);

        // ---------------- Espinhos ----------------
        CriarEspinhos(perigos, 18f, 21.5f, -2f);
        CriarEspinhos(perigos, 78.5f, 80.5f, 0f);
        CriarEspinhos(perigos, 100f, 104f, -2.5f);

        // ---------------- Jogador ----------------
        GameObject jogador = CriarJogador(1.5f, 0f);

        // ---------------- NPCs do tutorial ----------------
        CriarNPC(npcs, "Mestre do Salto", 5f, CorNpcSalto, GerenciadorTutorial.Licao.Pular, new string[]
        {
            "Bem-vindo ao acampamento, recruta! Use <b>A / D</b> (ou as setas) para andar e segure <b>SHIFT</b> para correr.",
            "Aperte <b>ESPAÇO</b> para pular. <b>Segure</b> para ir mais alto, ou solte cedo para dar um pulinho.",
            "Pule nos blocos ali na frente e atravesse o buraco. Com pressa? É só seguir para a direita: o treino é <b>opcional</b>!"
        }, "Ótimos pulos! Agora fale com a <b>Mestra da Espada</b>, logo ali na frente.");

        CriarNPC(npcs, "Mestra da Espada", 26f, CorNpcEspada, GerenciadorTutorial.Licao.Atacar, new string[]
        {
            "Aperte <b>J</b> (ou o clique esquerdo) para atacar. Aperte 3 vezes seguidas para um <b>combo</b>: o 3º golpe é mais forte!",
            "Segure <b>W</b> e ataque para golpear para cima. No ar, segure <b>S</b> e ataque para baixo: você <b>quica</b> no inimigo (pogo)!",
            "Treine no <b>Boneco de Treino</b>: acerte ele 5 vezes. Pode bater sem dó: ele sempre volta... até você terminar o treino."
        }, "Que golpes! Agora aprenda a se defender com o <b>Mestre do Parry</b>.");

        CriarNPC(npcs, "Mestre do Parry", 31f, CorNpcParry, GerenciadorTutorial.Licao.Parry, new string[]
        {
            "Quando um inimigo brilhar em <b><color=#FFD84A>AMARELO</color></b>, ele vai atacar!",
            "Aperte <b>K</b> (ou o clique direito) <b>logo antes</b> do golpe acertar para dar um <b>PARRY</b>.",
            "Um parry perfeito te protege e deixa o inimigo <b><color=#8FA6FF>ATORDOADO</color></b>: aí ele leva o <b>dobro de dano</b>! Fique pertinho do boneco e faça 2 parries."
        }, "Perfeito! Com o parry, nenhum inimigo vai te parar. Siga em frente!");

        // ---------------- Treino: boneco que renasce + recompensa ----------------
        CriarBoneco(inimigos, 38f);
        GameObject reliquiaTreino = CriarColetavel(coletaveis, Coletavel.Tipo.Reliquia, 38f, 3.2f);
        reliquiaTreino.name = "Reliquia do Treino (aparece ao terminar o treino)";
        reliquiaTreino.SetActive(false);

        // ---------------- Placas ----------------
        CriarPlaca(objetos, 23f, 0f, "TREINO DE COMBATE");
        CriarPlaca(objetos, 44.5f, 0f, "FIM DO TREINO\nsiga em frente para pular o tutorial →");
        CriarPlaca(objetos, 84f, 0f, "Inimigo brilhou AMARELO?\nAperte K: PARRY!");
        CriarPlaca(objetos, 98.8f, 0f, "Buraco grande!\nSegure SHIFT e pule");

        // ---------------- Checkpoints ----------------
        CriarFogueira(objetos, 49f);
        CriarFogueira(objetos, 95.5f);

        // ---------------- Inimigos ----------------
        GameObject r1 = CriarRastejante(inimigos, 58f, 0f, 4.5f, -1);
        GameObject r2 = CriarRastejante(inimigos, 68f, 0f, 3.5f, 1);
        CriarGuarda(inimigos, 89f, 2.5f);
        CriarRastejante(inimigos, 108.5f, 0f, 3f, -1);
        CriarGuarda(inimigos, 117f, 2.5f);
        CriarRastejante(inimigos, 121.5f, 0f, 2f, 1);

        // Os dois primeiros inimigos APARECEM quando o jogador passa do treino
        GameObject emboscada = NovoObjeto("Emboscada (inimigos aparecem)", inimigos, Vector3.zero);
        AtivarAoPassar gatilho = emboscada.AddComponent<AtivarAoPassar>();
        gatilho.xGatilho = 53f;
        gatilho.objetos = new GameObject[] { r1, r2 };
        r1.SetActive(false);
        r2.SetActive(false);

        // ---------------- Coletáveis ----------------
        float[,] gemas =
        {
            { 12.2f, 3.8f }, { 15.5f, 3.3f }, { 19.75f, 3.6f }, { 28.5f, 0.7f }, { 34f, 0.7f },
            { 60f, 0.7f }, { 64f, 3.4f }, { 65f, 3.4f }, { 66f, 3.4f }, { 74f, 2.2f },
            { 82.5f, 0.7f }, { 86f, 0.7f }, { 93.5f, 0.7f }, { 107.8f, 3.5f }, { 109.2f, 3.5f },
            { 119f, 0.7f }, { 123f, 0.7f }
        };
        for (int i = 0; i < gemas.GetLength(0); i++) CriarColetavel(coletaveis, Coletavel.Tipo.Gema, gemas[i, 0], gemas[i, 1]);
        CriarColetavel(coletaveis, Coletavel.Tipo.Reliquia, 113f, 6.2f);   // em cima da plataforma alta
        CriarColetavel(coletaveis, Coletavel.Tipo.Reliquia, 102f, 3.8f);   // no ar, em cima do buraco 2
        CriarColetavel(coletaveis, Coletavel.Tipo.Coracao, 85f, 0.8f);

        // ---------------- Saída ----------------
        CriarPorta(objetos, 124f);

        // ---------------- Gerenciadores ----------------
        GameObject ger = NovoObjeto("Gerenciadores", null, Vector3.zero);
        GerenciadorEfeitos efeitos = ger.AddComponent<GerenciadorEfeitos>();
        efeitos.sprite = quadradoLiso;
        efeitos.material = material;
        GerenciadorJogo gj = ger.AddComponent<GerenciadorJogo>();
        gj.nomeFase = "FASE 1";
        gj.subtituloFase = "O Treinamento";
        gj.proximaCena = "Fase2";
        gj.reliquiasNaFase = 3;
        gj.limiteQuedaY = -8f;
        ger.AddComponent<GerenciadorAudio>();
        GerenciadorTutorial tutorial = ger.AddComponent<GerenciadorTutorial>();
        tutorial.limiteTreinoX = 46.5f;
        tutorial.recompensa = reliquiaTreino;
        ger.AddComponent<HUD>();

        // ---------------- Câmera ----------------
        GameObject camGo = NovoObjeto("Main Camera", null, new Vector3(1.5f, 2.5f, -10f));
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6.5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = CorCeu;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        camGo.AddComponent<AudioListener>();
        CameraSeguir seguir = camGo.AddComponent<CameraSeguir>();
        seguir.alvo = jogador.transform;
        seguir.limiteMinimo = new Vector2(-3f, -4f);
        seguir.limiteMaximo = new Vector2(128f, 16f);

        return jogador;
    }

    // ===================================================================
    //  PEÇAS
    // ===================================================================
    static GameObject NovoObjeto(string nome, Transform pai, Vector3 posicao)
    {
        GameObject go = new GameObject(nome);
        if (pai != null) go.transform.SetParent(pai, false);
        go.transform.position = posicao;
        return go;
    }

    static SpriteRenderer AdicionarSprite(GameObject go, Vector2 tamanho, Color cor, int ordem, bool liso = false)
    {
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = liso ? quadradoLiso : quadrado;
        if (material != null) sr.sharedMaterial = material;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = tamanho;
        sr.color = cor;
        sr.sortingOrder = ordem;
        return sr;
    }

    static GameObject Bloco(string nome, Transform pai, float x0, float y0, float x1, float y1, Color cor, bool comGrama = true)
    {
        Vector2 tamanho = new Vector2(x1 - x0, y1 - y0);
        GameObject go = NovoObjeto(nome, pai, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f));
        go.layer = camadaChao;
        AdicionarSprite(go, tamanho, cor, 0);
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.size = tamanho;
        if (comGrama)
        {
            GameObject grama = NovoObjeto("Grama", go.transform, new Vector3((x0 + x1) * 0.5f, y1 - 0.12f, 0f));
            AdicionarSprite(grama, new Vector2(tamanho.x, 0.24f), CorGrama, 1);
        }
        return go;
    }

    // Personagem = raiz (física e scripts) > Pivo (nos pés, para esticar/achatar) > Corpo (sprite)
    static GameObject Personagem(string nome, Transform pai, float xPes, float yPes, float largura, float altura, Color cor,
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

    static GameObject CriarJogador(float x, float y)
    {
        SpriteRenderer corpo;
        Transform pivo;
        GameObject go = Personagem("Jogador", null, x, y, 0.8f, 1.2f, CorJogador, 20, camadaJogador, out corpo, out pivo);
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.gravityScale = 5f;
        rb.sharedMaterial = semAtrito;
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.edgeRadius = 0.04f;
        bc.size = new Vector2(0.8f - 0.08f, 1.2f - 0.08f);
        bc.sharedMaterial = semAtrito;
        Jogador j = go.AddComponent<Jogador>();
        j.corpo = corpo;
        j.pivo = pivo;
        j.corBase = CorJogador;
        return go;
    }

    static void CriarNPC(Transform pai, string nome, float x, Color cor, GerenciadorTutorial.Licao licao, string[] falas, string falaConcluida)
    {
        SpriteRenderer corpo;
        Transform pivo;
        GameObject go = Personagem("NPC - " + nome, pai, x, 0f, 0.9f, 1.5f, cor, 8, 0, out corpo, out pivo);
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

    static void CriarBoneco(Transform pai, float x)
    {
        SpriteRenderer corpo;
        Transform pivo;
        GameObject go = Personagem("Boneco de Treino", pai, x, 0f, 0.9f, 1.6f, CorBoneco, 10, camadaInimigo, out corpo, out pivo);
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(0.9f, 1.6f);

        GameObject estaca = NovoObjeto("Estaca", go.transform, new Vector3(x, 0.15f, 0f));
        AdicionarSprite(estaca, new Vector2(0.3f, 0.3f), CorEstaca, 9);

        RotuloMundo r = go.AddComponent<RotuloMundo>();
        r.texto = "Boneco de Treino";
        r.deslocamento = new Vector2(0f, 1.35f);
        r.cor = new Color(0.85f, 0.85f, 0.9f);
        r.tamanho = 0.8f;

        BonecoTreino b = go.AddComponent<BonecoTreino>();
        b.vidaMaxima = 6;
        b.pontosAoMorrer = 0;
        b.gemasAoMorrer = 0;
        b.danoContato = 0;
        b.peso = 99f;
        b.temGolpe = true;
        b.golpePreparo = 0.7f;
        b.golpeDuracao = 0.15f;
        b.golpeRecuperacao = 0.6f;
        b.golpeDeslocamento = new Vector2(1f, 0f);
        b.golpeTamanho = new Vector2(1.4f, 1.3f);
        b.golpeDano = 1;
        b.golpeNaoLetal = true;
        b.tempoAtordoado = 1.6f;
        b.corBase = CorBoneco;
        b.corpo = corpo;
        b.pivo = pivo;
    }

    static void ConfigurarFisica(GameObject go, float largura, float altura)
    {
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.gravityScale = 4f;
        rb.sharedMaterial = semAtrito;
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(largura, altura);
        bc.sharedMaterial = semAtrito;
    }

    static GameObject CriarRastejante(Transform pai, float x, float y, float alcance, int direcao)
    {
        SpriteRenderer corpo;
        Transform pivo;
        // o "rastejante" agora é um SLIME (1.3 x 1.0)
        GameObject go = Personagem("Rastejante", pai, x, y, 1.3f, 1f, CorRastejante, 10, camadaInimigo, out corpo, out pivo);
        ConfigurarFisica(go, 1.3f, 1f);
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

    static GameObject CriarGuarda(Transform pai, float x, float alcance)
    {
        SpriteRenderer corpo;
        Transform pivo;
        GameObject go = Personagem("Guarda", pai, x, 0f, 0.9f, 1.6f, CorGuarda, 10, camadaInimigo, out corpo, out pivo);
        ConfigurarFisica(go, 0.9f, 1.6f);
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

    static GameObject CriarColetavel(Transform pai, Coletavel.Tipo tipo, float x, float y)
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

    static void CriarEspinhos(Transform pai, float x0, float x1, float ySuperficie)
    {
        float largura = x1 - x0;
        GameObject go = NovoObjeto("Espinhos", pai, new Vector3((x0 + x1) * 0.5f, ySuperficie + 0.25f, 0f));
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;
        bc.size = new Vector2(largura, 0.5f);
        go.AddComponent<Espinhos>();

        // pontinhas: quadrados girados 45°, metade escondida atrás do chão
        int n = Mathf.Max(1, Mathf.RoundToInt(largura / 0.5f));
        float passo = largura / n;
        for (int i = 0; i < n; i++)
        {
            GameObject ponta = NovoObjeto("Ponta", go.transform, new Vector3(x0 + passo * (i + 0.5f), ySuperficie, 0f));
            ponta.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            AdicionarSprite(ponta, new Vector2(0.42f, 0.42f), CorEspinho, -1, true);
        }
    }

    static void CriarPlaca(Transform pai, float x, float y, string texto)
    {
        GameObject go = NovoObjeto("Placa", pai, new Vector3(x, y, 0f));
        GameObject poste = NovoObjeto("Poste", go.transform, new Vector3(x, y + 0.5f, 0f));
        AdicionarSprite(poste, new Vector2(0.14f, 1f), CorPoste, 2);
        GameObject tabua = NovoObjeto("Tabua", go.transform, new Vector3(x, y + 1.05f, 0f));
        AdicionarSprite(tabua, new Vector2(1.1f, 0.5f), CorMadeira, 3);
        RotuloMundo r = go.AddComponent<RotuloMundo>();
        r.texto = texto;
        r.deslocamento = new Vector2(0f, 2.05f);
        r.cor = new Color(0.95f, 0.92f, 0.85f);
        r.tamanho = 0.85f;
    }

    static void CriarFogueira(Transform pai, float x)
    {
        GameObject go = NovoObjeto("Fogueira (checkpoint)", pai, new Vector3(x, 0f, 0f));
        GameObject lenha = NovoObjeto("Lenha", go.transform, new Vector3(x, 0.15f, 0f));
        AdicionarSprite(lenha, new Vector2(1f, 0.3f), CorLenha, 6);
        GameObject pivoChama = NovoObjeto("PivoChama", go.transform, new Vector3(x, 0.3f, 0f));
        GameObject chama = NovoObjeto("Chama", pivoChama.transform, new Vector3(x, 0.6f, 0f));
        SpriteRenderer sr = AdicionarSprite(chama, new Vector2(0.5f, 0.6f), CorChama, 7, true);
        Fogueira f = go.AddComponent<Fogueira>();
        f.chama = sr;
        f.pivoChama = pivoChama.transform;
        RotuloMundo r = go.AddComponent<RotuloMundo>();
        r.texto = "Fogueira (checkpoint)";
        r.deslocamento = new Vector2(0f, 1.5f);
        r.cor = new Color(1f, 0.75f, 0.4f);
        r.tamanho = 0.7f;
    }

    static void CriarPorta(Transform pai, float x)
    {
        GameObject go = NovoObjeto("Porta de Saida", pai, new Vector3(x, 0f, 0f));
        GameObject moldura = NovoObjeto("Moldura", go.transform, new Vector3(x, 1.5f, 0f));
        AdicionarSprite(moldura, new Vector2(1.7f, 3f), CorPortaMoldura, 2);
        GameObject dentro = NovoObjeto("Dentro", go.transform, new Vector3(x, 1.35f, 0f));
        AdicionarSprite(dentro, new Vector2(1.2f, 2.7f), CorPortaDentro, 3, true);
        PortaSaida p = go.AddComponent<PortaSaida>();
        p.largura = 1.2f;
        p.altura = 3f;
        RotuloMundo r = go.AddComponent<RotuloMundo>();
        r.texto = "SAÍDA";
        r.deslocamento = new Vector2(0f, 3.5f);
        r.cor = new Color(0.85f, 0.75f, 1f);
        r.tamanho = 1.1f;
    }

    static void CriarFundo(Transform pai)
    {
        GameObject camadaLua = NovoObjeto("Fundo - Lua", pai, Vector3.zero);
        camadaLua.AddComponent<Parallax>().fator = 0.96f;
        GameObject lua = NovoObjeto("Lua", camadaLua.transform, new Vector3(14f, 7f, 0f));
        AdicionarSprite(lua, new Vector2(2.2f, 2.2f), CorLua, -40, true);

        CamadaDeSilhuetas(pai, "Fundo - Montanhas longe", 0.85f, -30, CorMontanhaLonge, 4f, 9f, 8f, 14f, -20f, 60f, 3);
        CamadaDeSilhuetas(pai, "Fundo - Montanhas perto", 0.6f, -20, CorMontanhaPerto, 4f, 9f, 5f, 9f, -20f, 110f, 7);
        CamadaDeSilhuetas(pai, "Fundo - Ruinas", 0.3f, -10, CorColuna, 0.6f, 1.1f, 7f, 13f, -10f, 135f, 11, 6f, 12f);
    }

    // Retângulos escuros no fundo (montanhas, ruínas) que andam mais devagar (parallax)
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
    //  ARQUIVOS E CONFIGURAÇÕES DO PROJETO
    // ===================================================================
    static void GarantirPasta(string pai, string nome)
    {
        if (!AssetDatabase.IsValidFolder(pai + "/" + nome)) AssetDatabase.CreateFolder(pai, nome);
    }

    // Cria uma camada (Layer) com esse nome, se ainda não existir.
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

    // Gera um quadrado branco 16x16 (com ou sem borda) e importa como Sprite.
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

    // Material "sem luz": os sprites aparecem com a cor certa em qualquer projeto 2D (URP ou não).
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

    // Sem atrito: o jogador não "gruda" nas paredes ao pular encostado nelas.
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

    static void AdicionarNaBuild(string caminho)
    {
        List<EditorBuildSettingsScene> cenas = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        cenas.RemoveAll(s => s.path == caminho);
        cenas.Insert(0, new EditorBuildSettingsScene(caminho, true));
        EditorBuildSettings.scenes = cenas.ToArray();
        KitConstrucao.OrdenarBuild();   // o menu (se existir) continua em primeiro
    }
}
