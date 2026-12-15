using System.Collections.Generic;
using UnityEngine;

// Texto que aparece "no mundo" (nome dos NPCs, placas). Quem desenha é o HUD.
public class RotuloMundo : MonoBehaviour
{
    public static readonly List<RotuloMundo> Todos = new List<RotuloMundo>();

    [TextArea] public string texto = "Placa";
    public Vector2 deslocamento = new Vector2(0f, 1.5f);
    public Color cor = Color.white;
    public float tamanho = 1f;

    void OnEnable()
    {
        if (!Todos.Contains(this)) Todos.Add(this);
    }

    void OnDisable()
    {
        Todos.Remove(this);
    }
}
