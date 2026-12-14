using UnityEngine;
public class SoTextura : MonoBehaviour
{
    public Vector2 velocidade = new Vector2(0.2f, 0.1f);
    Material mat;

    void Start()
    {
        mat = GetComponent<Renderer>().material;
    }

    void Update()
    {
        mat.SetTextureOffset("_BaseMap", mat.GetTextureOffset("_BaseMap") + velocidade * Time.deltaTime);
    }
}