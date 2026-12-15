using UnityEngine;

// Faz o fundo andar mais devagar que a câmera, dando sensação de profundidade.
// fator 0 = anda junto com o mundo (perto) | fator 1 = parado no céu (bem longe)
[DefaultExecutionOrder(1000)]
public class Parallax : MonoBehaviour
{
    [Range(0f, 1f)] public float fator = 0.5f;

    Transform cam;
    Vector3 inicio;
    Vector3 camInicio;

    void Start()
    {
        if (Camera.main != null) cam = Camera.main.transform;
        inicio = transform.position;
        if (cam != null) camInicio = cam.position;
    }

    void LateUpdate()
    {
        if (cam == null) return;
        Vector3 d = cam.position - camInicio;
        transform.position = new Vector3(inicio.x + d.x * fator, inicio.y + d.y * fator, inicio.z);
    }
}
