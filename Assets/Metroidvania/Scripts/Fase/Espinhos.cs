using UnityEngine;

// ESPINHOS: encostou, perde vida e volta para o último chão seguro.
// Dica: dá para quicar neles com o ataque para baixo (pogo)!
[RequireComponent(typeof(BoxCollider2D))]
public class Espinhos : MonoBehaviour
{
    public int dano = 1;
    Collider2D col;

    void Awake()
    {
        col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    void FixedUpdate()
    {
        Jogador j = Jogador.Instancia;
        if (j == null || !j.Vivo || col == null) return;
        if (Util2D.Sobrepoe(col.bounds, j.Limites, -0.1f)) j.TocarPerigo(dano);
    }
}
