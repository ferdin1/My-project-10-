
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class SpriteWaterwaves : MonoBehaviour
{
    [Header("Wave Settings")]
    public float amplitude = 0.18f;
    public float frequency = 2.5f;
    public float speed = 1.5f;

    [Header("Mesh Quality")]
    [Range(10, 100)]
    public int resolution = 40;

    private Mesh mesh;
    private Vector3[] baseVertices;
    private Vector3[] vertices;

    private void Start()
    {
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();

        if (sprite.sprite == null)
        {
            Debug.LogError("Geen sprite toegewezen!");
            enabled = false;
            return;
        }

        // Maak een mesh over de volledige sprite.
        mesh = new Mesh();
        mesh.name = "Animated Water Mesh";

        GetComponent<MeshFilter>().mesh = mesh;

        GetComponent<MeshRenderer>().material =
            sprite.sharedMaterial;

        GetComponent<MeshRenderer>().sortingLayerID =
            sprite.sortingLayerID;

        GetComponent<MeshRenderer>().sortingOrder =
            sprite.sortingOrder;

        BuildMesh(sprite.sprite);
    }

    private void BuildMesh(Sprite sprite)
    {
        int count = resolution;
        int vertexCount = (count + 1) * (count + 1);

        baseVertices = new Vector3[vertexCount];
        vertices = new Vector3[vertexCount];

        Vector2[] uvs = new Vector2[vertexCount];
        int[] triangles = new int[count * count * 6];

        Vector2 size = sprite.bounds.size;

        for (int y = 0; y <= count; y++)
        {
            for (int x = 0; x <= count; x++)
            {
                int i = y * (count + 1) + x;

                float u = (float)x / count;
                float v = (float)y / count;

                baseVertices[i] = new Vector3(
                    (u - 0.5f) * size.x,
                    (v - 0.5f) * size.y,
                    0
                );

                vertices[i] = baseVertices[i];
                uvs[i] = new Vector2(
                    Mathf.Lerp(sprite.uv[0].x, sprite.uv[2].x, u),
                    Mathf.Lerp(sprite.uv[0].y, sprite.uv[2].y, v)
                );
            }
        }

        int t = 0;

        for (int y = 0; y < count; y++)
        {
            for (int x = 0; x < count; x++)
            {
                int i = y * (count + 1) + x;

                triangles[t++] = i;
                triangles[t++] = i + count + 1;
                triangles[t++] = i + 1;

                triangles[t++] = i + 1;
                triangles[t++] = i + count + 1;
                triangles[t++] = i + count + 2;
            }
        }

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();
    }

    private void Update()
    {
        if (mesh == null) return;

        float time = Time.time * speed;

        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 p = baseVertices[i];

            float wave1 = Mathf.Sin(
                p.x * frequency + time
            );

            float wave2 = Mathf.Sin(
                p.y * frequency * 0.8f - time * 0.8f
            );

            float wave3 = Mathf.Sin(
                (p.x + p.y) * frequency * 0.6f
                + time * 0.6f
            );

            float height = (wave1 + wave2 + wave3) / 3f;

            vertices[i] = new Vector3(
                p.x,
                p.y,
                height * amplitude
            );
        }

        mesh.vertices = vertices;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }
    
}
