using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Op een Canvas-object (Screen Space - Overlay) dat altijd actief is.
public class InteractPrompt : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text keyText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Vector3 worldOffset = new Vector3(0, 1f, 0);

    [Header("Laadbalk")]
    [SerializeField] private GameObject barRoot; // achtergrond van de balk (aan/uit)
    [SerializeField] private Image barFill;      // Image Type = Filled

    private Transform target;
    private Camera cam;

    void Awake()
    {
        cam = Camera.main;
        Hide();
    }

    public void Show(KeyCode key, string text, Transform followTarget, bool showBar)
    {
        keyText.text = key.ToString();
        descriptionText.text = text;
        target = followTarget;

        if (barRoot) barRoot.SetActive(showBar);
        SetProgress(0f);

        root.SetActive(true);
    }

    public void SetProgress(float value)
    {
        if (barFill) barFill.fillAmount = Mathf.Clamp01(value);
    }

    public void Hide()
    {
        target = null;
        root.SetActive(false);
    }

    void LateUpdate()
    {
        if (target == null) return;
        if (cam == null) cam = Camera.main;
        root.transform.position = cam.WorldToScreenPoint(target.position + worldOffset);
    }
}