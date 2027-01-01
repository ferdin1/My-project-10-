using UnityEngine;

public class Reflectie : MonoBehaviour
{
    public Material unlit;
    SpriteRenderer bron, kopie;

    void Start()
    {
        bron = GetComponent<SpriteRenderer>();
        var obj = new GameObject("Spiegelbeeld");
        obj.layer = LayerMask.NameToLayer("Reflection");
        obj.transform.SetParent(transform, false);
        kopie = obj.AddComponent<SpriteRenderer>();
        kopie.sharedMaterial = unlit;
    }

    void LateUpdate()
    {
        kopie.sprite = bron.sprite;
        kopie.flipX = bron.flipX;
        kopie.flipY = true;

        float voeten = bron.bounds.min.y;
        Vector3 p = transform.position;
        kopie.transform.position = new Vector3(p.x, 2 * voeten - p.y, p.z);
    }
}