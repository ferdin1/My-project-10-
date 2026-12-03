
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class EnterBuilding : MonoBehaviour
{
    [Header("Camera Settings")]
    [SerializeField] private Transform cameraPosition;
    [SerializeField] private float targetZoom = 8f;
    [SerializeField] private float transitionDuration = 1f;

    [Header("Spawn Effect")]
    [SerializeField] private GameObject effectPrefab;
    [SerializeField] private Transform effectPosition;
    [SerializeField] private float effectFadeDuration = 0.2f;

    // Iedere speler krijgt zijn eigen camera-instellingen.
    private Dictionary<GameObject, CameraData> players = new();

    private class CameraData
    {
        public Camera camera;
        public Transform originalParent;
        public Vector3 originalLocalPosition;
        public float originalZoom;
        public Coroutine transition;
        public bool insideBuilding;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (players.ContainsKey(other.gameObject)) return;

        // Spawn het effect op de ingestelde positie.
        if (effectPrefab != null && effectPosition != null)
        {
            GameObject effect = Instantiate(
                effectPrefab,
                effectPosition.position,
                effectPosition.rotation
            );

            StartCoroutine(FadeEffect(effect));
        }

        Camera cam = other.GetComponentInChildren<Camera>();
        if (cam == null) return;

        CameraData data = new CameraData
        {
            camera = cam,
            originalParent = cam.transform.parent,
            originalLocalPosition = cam.transform.localPosition,
            originalZoom = cam.orthographicSize,
            insideBuilding = true
        };

        players.Add(other.gameObject, data);

        // Camera loskoppelen van de speler.
        cam.transform.SetParent(null);

        StartTransition(data, cameraPosition.position, targetZoom);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!players.TryGetValue(other.gameObject, out CameraData data))
            return;

        data.insideBuilding = false;

        Vector3 returnPosition =
            data.originalParent.TransformPoint(data.originalLocalPosition);

        StartTransition(data, returnPosition, data.originalZoom, true);
    }

    // Laat het effect transparant worden en verwijder het daarna.
    private IEnumerator FadeEffect(GameObject effect)
    {
        SpriteRenderer[] sprites =
            effect.GetComponentsInChildren<SpriteRenderer>();

        Color[] originalColors = new Color[sprites.Length];

        for (int i = 0; i < sprites.Length; i++)
            originalColors[i] = sprites[i].color;

        // Wacht eerst 3 seconden.
        yield return new WaitForSeconds(1f);

        // Fade daarna uit.
        float elapsed = 0f;

        while (elapsed < effectFadeDuration)
        {
            elapsed += Time.deltaTime;
            float alpha = 1f - Mathf.Clamp01(elapsed / effectFadeDuration);

            for (int i = 0; i < sprites.Length; i++)
            {
                Color color = originalColors[i];
                color.a = originalColors[i].a * alpha;
                sprites[i].color = color;
            }

            yield return null;
        }

        Destroy(effect);
    }

    private void StartTransition(
        CameraData data,
        Vector3 position,
        float zoom,
        bool reattach = false)
    {
        if (data.transition != null)
            StopCoroutine(data.transition);

        data.transition = StartCoroutine(
            MoveCamera(data, position, zoom, reattach)
        );
    }

    private IEnumerator MoveCamera(
        CameraData data,
        Vector3 position,
        float zoom,
        bool reattach)
    {
        Vector3 startPosition = data.camera.transform.position;
        float startZoom = data.camera.orthographicSize;
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / transitionDuration);

            data.camera.transform.position =
                Vector3.Lerp(startPosition, position, t);

            data.camera.orthographicSize =
                Mathf.Lerp(startZoom, zoom, t);

            yield return null;
        }

        data.camera.transform.position = position;
        data.camera.orthographicSize = zoom;

        if (reattach)
        {
            data.camera.transform.SetParent(data.originalParent);
            data.camera.transform.localPosition = data.originalLocalPosition;

            players.Remove(data.originalParent.root.gameObject == data.originalParent.gameObject
                ? data.originalParent.gameObject
                : data.camera.transform.root.gameObject);
        }

        data.transition = null;
    }
}
