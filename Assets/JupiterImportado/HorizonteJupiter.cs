using UnityEngine;

[ExecuteAlways]
public class HorizonteJupiter : MonoBehaviour
{
    private GameObject horizonte;
    private Mesh relevo;

    void OnEnable()
    {
        horizonte = new GameObject("Serras de Jupiter");
        horizonte.hideFlags = HideFlags.HideAndDontSave;
        horizonte.transform.SetParent(transform, false);
        horizonte.transform.localScale = new Vector3(1f / transform.lossyScale.x, 1, 1f / transform.lossyScale.z);
        const int setores = 180;
        var pontos = new Vector3[setores * 4];
        var uv = new Vector2[pontos.Length];
        var faces = new int[setores * 18];
        for (int i = 0; i < setores; i++)
        {
            float a = i * 2 * Mathf.PI / setores;
            Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            float pico = Mathf.PerlinNoise(8 + dir.x * 6, 8 + dir.z * 6);
            float detalhe = Mathf.PerlinNoise(20 + dir.x * 20, 20 + dir.z * 20);
            for (int j = 0; j < 4; j++)
            {
                float raio = 535 + 63 * j + 40 * pico + 17 * detalhe;
                float altura = j == 0 || j == 3 ? -3 : j == 1 ? 12 + 46 * detalhe : 28 + 140 * pico + 24 * detalhe;
                int k = i * 4 + j;
                pontos[k] = dir * raio + Vector3.up * altura;
                uv[k] = new Vector2(pontos[k].x, pontos[k].z) / 80;
                if (j == 3) continue;
                int n = ((i + 1) % setores) * 4 + j;
                int t = i * 18 + j * 6;
                faces[t] = k; faces[t+1] = n; faces[t+2] = k+1;
                faces[t+3] = n; faces[t+4] = n+1; faces[t+5] = k+1;
            }
        }
        // Vertices independentes deixam cada face com uma normal propria.
        var vertices = new Vector3[faces.Length];
        var textura = new Vector2[faces.Length];
        for (int i = 0; i < faces.Length; i++)
        {
            vertices[i] = pontos[faces[i]];
            textura[i] = uv[faces[i]];
            faces[i] = i;
        }
        relevo = new Mesh { name = "Cordilheira", hideFlags = HideFlags.HideAndDontSave };
        relevo.vertices = vertices;
        relevo.uv = textura;
        relevo.triangles = faces;
        relevo.RecalculateNormals();
        horizonte.AddComponent<MeshFilter>().sharedMesh = relevo;
        horizonte.AddComponent<MeshRenderer>().sharedMaterial = GetComponent<MeshRenderer>().sharedMaterial;
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (!cam || !horizonte) return;
        var p = cam.transform.position;
        if (Application.isPlaying)
            transform.position = new Vector3(Mathf.Round(p.x / 1000) * 1000, transform.position.y, Mathf.Round(p.z / 1000) * 1000);
        horizonte.transform.position = new Vector3(p.x, transform.position.y, p.z);
    }

    void OnDisable()
    {
        if (Application.isPlaying) { Destroy(horizonte); Destroy(relevo); }
        else { DestroyImmediate(horizonte); DestroyImmediate(relevo); }
    }
}
