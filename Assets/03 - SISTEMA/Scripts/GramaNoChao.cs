using UnityEngine;

public class GramaNoChao : MonoBehaviour
{
    public GameObject gramaPrefab;
    public int quantidade = 400;

    void Start()
    {
        var b = GetComponent<Renderer>().bounds;

        for (int i = 0; i < quantidade; i++)
        {
            Vector3 p = new Vector3(
                Random.Range(b.min.x, b.max.x),
                b.max.y + 0.1f,
                Random.Range(b.min.z, b.max.z)
            );

            var g = Instantiate(
                gramaPrefab,
                p,
                Quaternion.Euler(0, Random.Range(0, 360), 0),
                transform
            );

            g.transform.localScale *= Random.Range(0.9f, 1.1f);
        }
    }
}
