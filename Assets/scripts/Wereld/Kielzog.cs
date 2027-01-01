using System.Collections;
using UnityEngine;

public class Kielzog : MonoBehaviour
{
    public Material unlit;
    public int sortingOrder = 2;
    public float afstand = 0.12f;   // hoe vaak er schuim komt
    public float spreiding = 0.6f;  // hoe breed de V wordt
    public float duur = 1f;

    Sprite pixel;
    Vector3 vorige;

    void Start()
    {
        var tex = Texture2D.whiteTexture;
        pixel = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
            new Vector2(0.5f, 0.5f), tex.width);
        vorige = transform.position;
    }

    void Update()
    {
        Vector3 stap = transform.position - vorige;
        if (stap.magnitude < afstand) return;

        Vector3 richting = stap.normalized;
        Vector3 zij = new Vector3(-richting.y, richting.x, 0);
        StartCoroutine(Schuim(zij));
        StartCoroutine(Schuim(-zij));
        vorige = transform.position;
    }

    IEnumerator Schuim(Vector3 zij)
    {
        var sr = new GameObject("Schuim").AddComponent<SpriteRenderer>();
        sr.sprite = pixel;
        sr.sharedMaterial = unlit;
        sr.sortingOrder = sortingOrder;

        Vector3 begin = transform.position + zij * 0.15f
                                           + (Vector3)Random.insideUnitCircle * 0.05f;
        float grootte = Random.Range(0.06f, 0.14f);

        for (float t = 0; t < duur; t += Time.deltaTime)
        {
            float deel = t / duur;
            sr.transform.position = begin + zij * spreiding * deel;
            sr.transform.localScale = new Vector3(grootte * (1 + deel), grootte * 0.5f, 1);
            sr.color = new Color(0.85f, 0.95f, 1f, 0.8f * (1 - deel));
            yield return null;
        }
        Destroy(sr.gameObject);
    }
}