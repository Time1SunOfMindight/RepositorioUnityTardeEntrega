using UnityEngine;

public class InvisivelComColisao : MonoBehaviour
{
    void Start()
    {
        // some visual mas mantém colisão
        GetComponent<MeshRenderer>().enabled = false;
    }
}