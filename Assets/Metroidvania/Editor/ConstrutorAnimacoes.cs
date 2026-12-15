using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// =====================================================================
//  ANIMAÇÕES DA UNITY (Animator Controller + Animation Clips)
//  Para cada personagem (heroína, inimigos, chefes, NPCs...), cria:
//    - um ANIMATION CLIP por animação, com os quadros da tira de sprites
//      (Assets/Metroidvania/Animacoes/<personagem>/<animação>.anim)
//    - um ANIMATOR CONTROLLER com um estado por animação
//      (Assets/Metroidvania/Resources/Animacoes/<personagem>.controller)
//  No jogo, o AnimadorSprite coloca um Animator no desenho de cada
//  personagem com esse controlador e troca de estado com Animator.Play.
//
//  Roda SOZINHO quando o editor abre/recompila (só refaz o que faltar ou o
//  que mudou nas imagens) e também pelo menu:
//    Metroidvania > Animações da Unity (Animator) > Gerar tudo de novo
//  Os quadros são os sprites que o importador da Unity cortou de cada tira
//  (Sprite Mode: Multiple). Se uma tira não estiver cortada, os quadros são
//  criados aqui e guardados dentro do próprio clip.
//
//  Dica para ver: dê Play, selecione o objeto "Desenho" de um personagem
//  (ex.: Jogador > ... > Arte (heroina) > Desenho) e abra
//  Window > Animation > Animator.
// =====================================================================
[InitializeOnLoad]
public static class ConstrutorAnimacoes
{
    const string PASTA_SPRITES = "Assets/Metroidvania/Resources/Sprites";
    const string PASTA_CLIPES = "Assets/Metroidvania/Animacoes";
    const string PASTA_CONTROLADORES = "Assets/Metroidvania/Resources/Animacoes";
    const string VERSAO = "1";
    // faíscas, poeira e outros efeitos soltos continuam animados pelo script
    static readonly HashSet<string> SEM_ANIMATOR = new HashSet<string> { "efeitos" };

    static ConstrutorAnimacoes()
    {
        EditorApplication.delayCall += GerarQuandoDer;
    }

    // Espera o editor ficar livre (sem compilar, importar ou jogar) e gera o que faltar
    static void GerarQuandoDer()
    {
        if (BuildPipeline.isBuildingPlayer || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += GerarQuandoDer;
            return;
        }
        Gerar(false);
    }

    [MenuItem("Metroidvania/Animações da Unity (Animator)/Gerar tudo de novo", false, 60)]
    static void GerarPeloMenu()
    {
        int n = Gerar(true);
        EditorUtility.DisplayDialog("Animações da Unity",
            n + " personagens com Animator Controller e Animation Clips.\n\n" +
            "Clips:  " + PASTA_CLIPES + "\nControladores:  " + PASTA_CONTROLADORES + "\n\n" +
            "Para ver: dê Play, selecione o objeto \"Desenho\" de um personagem e abra Window > Animation > Animator.",
            "OK");
    }

    // forcar = false: só refaz os personagens sem controlador ou cujas animações mudaram
    // Devolve quantos personagens ficaram com Animator.
    public static int Gerar(bool forcar)
    {
        Dictionary<string, List<CatalogoSprites.Animacao>> porPersonagem = new Dictionary<string, List<CatalogoSprites.Animacao>>();
        List<string> ordem = new List<string>();
        foreach (CatalogoSprites.Animacao e in CatalogoSprites.Todas)
        {
            if (SEM_ANIMATOR.Contains(e.personagem) || e.nome.EndsWith("_lamina")) continue;   // a lâmina do chefe é uma camada à parte
            List<CatalogoSprites.Animacao> lista;
            if (!porPersonagem.TryGetValue(e.personagem, out lista))
            {
                lista = new List<CatalogoSprites.Animacao>();
                porPersonagem[e.personagem] = lista;
                ordem.Add(e.personagem);
            }
            lista.Add(e);
        }

        int prontos = 0;
        bool mexeu = false;
        try
        {
            for (int i = 0; i < ordem.Count; i++)
            {
                string per = ordem[i];
                List<CatalogoSprites.Animacao> anims = porPersonagem[per];
                if (!Directory.Exists(PASTA_SPRITES + "/" + per)) continue;     // ainda sem as imagens
                string assinatura = Assinatura(anims);
                string arquivoAssinatura = PASTA_CLIPES + "/" + per + "/assinatura.txt";
                string controlador = PASTA_CONTROLADORES + "/" + per + ".controller";
                if (!forcar && File.Exists(controlador) && File.Exists(arquivoAssinatura) && File.ReadAllText(arquivoAssinatura) == assinatura)
                {
                    prontos++;
                    continue;
                }
                if (forcar || !mexeu) EditorUtility.DisplayProgressBar("Animações da Unity", "Criando os Animation Clips de " + per + "...", i / (float)ordem.Count);
                mexeu = true;
                if (GerarPersonagem(per, anims))
                {
                    File.WriteAllText(arquivoAssinatura, assinatura);
                    prontos++;
                }
            }
        }
        finally
        {
            if (mexeu)
            {
                EditorUtility.ClearProgressBar();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
        }
        if (mexeu) Debug.Log("Animações da Unity: " + prontos + " personagens com Animator Controller (" + PASTA_CONTROLADORES + ").");
        return prontos;
    }

    // Tudo o que, se mudar, pede para refazer os clips (vem do catálogo gerado pelo script de arte)
    static string Assinatura(List<CatalogoSprites.Animacao> anims)
    {
        StringBuilder sb = new StringBuilder("v" + VERSAO);
        foreach (CatalogoSprites.Animacao e in anims)
            sb.Append('|').Append(e.nome).Append(',').Append(e.quadros).Append(',').Append(e.largura).Append(',').Append(e.altura)
              .Append(',').Append(e.pivoX).Append(',').Append(e.pivoY).Append(',').Append(e.fps).Append(',').Append(e.loop)
              .Append(',').Append(CatalogoSprites.Escala(e.personagem));
        return sb.ToString();
    }

    static bool GerarPersonagem(string per, List<CatalogoSprites.Animacao> anims)
    {
        string pasta = PASTA_CLIPES + "/" + per;
        GarantirPasta(pasta);
        GarantirPasta(PASTA_CONTROLADORES);

        List<string> nomes = new List<string>();
        List<AnimationClip> clipes = new List<AnimationClip>();
        foreach (CatalogoSprites.Animacao e in anims)
        {
            string tira = PASTA_SPRITES + "/" + per + "/" + e.nome + ".png";
            if (!File.Exists(tira)) continue;
            AnimationClip c = CriarClipe(pasta + "/" + e.nome + ".anim", tira, e);
            if (c == null) continue;
            nomes.Add(e.nome);
            clipes.Add(c);
        }
        if (clipes.Count == 0) return false;

        // o Animator Controller: um estado por animação (o jogo escolhe o estado pelo nome)
        string caminho = PASTA_CONTROLADORES + "/" + per + ".controller";
        AssetDatabase.DeleteAsset(caminho);
        AnimatorController controlador = AnimatorController.CreateAnimatorControllerAtPath(caminho);
        if (controlador == null) return false;
        AnimatorStateMachine maquina = controlador.layers[0].stateMachine;
        for (int i = 0; i < clipes.Count; i++)
        {
            AnimatorState s = maquina.AddState(nomes[i], new Vector3(300f + (i % 4) * 230f, 40f + (i / 4) * 70f, 0f));
            s.motion = clipes[i];
            s.writeDefaultValues = false;
            if (nomes[i] == "parado") maquina.defaultState = s;
        }
        EditorUtility.SetDirty(controlador);
        return true;
    }

    // Um Animation Clip com os quadros da tira (uma chave por quadro, no ritmo da animação)
    static AnimationClip CriarClipe(string caminho, string tira, CatalogoSprites.Animacao e)
    {
        int n = Mathf.Max(1, e.quadros);
        float fps = Mathf.Max(0.5f, e.fps);
        Sprite[] quadros = QuadrosCortados(tira, e, n);
        Texture2D textura = null;
        if (quadros == null)
        {
            textura = AssetDatabase.LoadAssetAtPath<Texture2D>(tira);
            if (textura == null) return null;
            n = Mathf.Min(n, Mathf.Max(1, textura.width / Mathf.Max(1, e.largura)));
        }

        AssetDatabase.DeleteAsset(caminho);
        AnimationClip clip = new AnimationClip();
        clip.name = e.nome;
        clip.frameRate = fps;
        AssetDatabase.CreateAsset(clip, caminho);

        if (quadros == null)
        {
            // a tira não está cortada: corta aqui (como o Sprite Editor) e guarda os quadros dentro do clip
            quadros = new Sprite[n];
            Vector2 pivo = new Vector2(e.pivoX / (float)e.largura, e.pivoY / (float)e.altura);
            float ppu = BibliotecaSprites.PIXELS_POR_UNIDADE * Mathf.Max(1f, CatalogoSprites.Escala(e.personagem));
            for (int k = 0; k < n; k++)
            {
                quadros[k] = Sprite.Create(textura, new Rect(k * e.largura, 0f, e.largura, Mathf.Min(e.altura, textura.height)), pivo, ppu, 0, SpriteMeshType.FullRect);
                quadros[k].name = e.nome + "_" + k;
                AssetDatabase.AddObjectToAsset(quadros[k], clip);
            }
        }

        // uma chave por quadro + uma no fim (segura o último quadro até o fim do clip)
        ObjectReferenceKeyframe[] chaves = new ObjectReferenceKeyframe[n + 1];
        for (int k = 0; k <= n; k++)
        {
            chaves[k].time = k / fps;
            chaves[k].value = quadros[Mathf.Min(k, n - 1)];
        }
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), chaves);
        AnimationClipSettings ajustes = AnimationUtility.GetAnimationClipSettings(clip);
        if (ajustes != null)
        {
            ajustes.loopTime = e.loop;
            AnimationUtility.SetAnimationClipSettings(clip, ajustes);
        }
        EditorUtility.SetDirty(clip);
        return clip;
    }

    // Os quadros que o importador da Unity já cortou da tira (Sprite Mode: Multiple), em ordem.
    // null = a tira não está cortada do jeito certo.
    static Sprite[] QuadrosCortados(string tira, CatalogoSprites.Animacao e, int n)
    {
        Object[] tudo = AssetDatabase.LoadAllAssetRepresentationsAtPath(tira);
        if (tudo == null) return null;
        float ppu = BibliotecaSprites.PIXELS_POR_UNIDADE * Mathf.Max(1f, CatalogoSprites.Escala(e.personagem));
        Sprite[] q = new Sprite[n];
        int achados = 0;
        foreach (Object o in tudo)
        {
            Sprite s = o as Sprite;
            if (s == null) continue;
            Rect r = s.rect;
            if (Mathf.RoundToInt(r.width) != e.largura || Mathf.RoundToInt(r.y) != 0) continue;
            int k = Mathf.RoundToInt(r.x / e.largura);
            if (k < 0 || k >= n || q[k] != null) continue;
            // mesmo tamanho no jogo e mesmo pivô (pés) que o jogo usa
            if (Mathf.Abs(s.pixelsPerUnit - ppu) > 0.01f) return null;
            if (Mathf.Abs(s.pivot.x - e.pivoX) > 0.51f || Mathf.Abs(s.pivot.y - e.pivoY) > 0.51f) return null;
            q[k] = s;
            achados++;
        }
        return achados == n ? q : null;
    }

    static void GarantirPasta(string caminho)
    {
        if (AssetDatabase.IsValidFolder(caminho)) return;
        int i = caminho.LastIndexOf('/');
        string pai = caminho.Substring(0, i);
        GarantirPasta(pai);
        AssetDatabase.CreateFolder(pai, caminho.Substring(i + 1));
    }
}
