using UnityEngine;

// =====================================================================
//  TIPOS BÁSICOS DO COMBATE
//  Tudo que os golpes precisam "carregar" de um objeto para o outro.
// =====================================================================

// Informações de um golpe que acabou de acontecer.
public struct InfoDano
{
    public int dano;              // quanto de vida o golpe tira
    public Vector2 origem;        // de onde veio o golpe (usado para calcular o empurrão)
    public float empurrao;        // força do empurrão (knockback)
    public bool podeAparar;       // true = esse golpe pode levar PARRY
    public bool naoLetal;         // true = nunca deixa a vida abaixo de 1 (boneco de treino)
    public bool golpeParaBaixo;   // golpe do jogador vindo de cima (ataque para baixo / pogo)
    public bool vermelho;         // golpe VERMELHO do chefe: não dá parry, só o dash salva
    public bool magia;            // CORTE MÁGICO da heroína (quebra o gelo mágico)
    public IAparavel atacante;    // quem atacou (é avisado quando leva parry)
}

// Qualquer coisa que pode levar dano: jogador, inimigos, boneco de treino...
public interface IDanificavel
{
    void ReceberDano(InfoDano info);
}

// Inimigos cujo ataque pode ser aparado (parry).
public interface IAparavel
{
    void SerAparado(Vector2 posicaoDeQuemAparou);
}

// Chefes com a barra de vida lá em cima (HUD): o Fulgor e o Espectro Glacial
public interface IChefeHUD
{
    string NomeHUD { get; }
    string TituloHUD { get; }
    float FracaoVida { get; }      // 0..1
    bool Fase2 { get; }
    float MarcaFase2 { get; }      // onde fica o risquinho da fase 2 na barra (0..1)
    string RotuloFase2 { get; }    // aparece na direita da barra na fase 2 (ex.: "FÚRIA")
    Color CorBarra { get; }
    Color CorBarraFase2 { get; }
    Color CorNome { get; }
}
