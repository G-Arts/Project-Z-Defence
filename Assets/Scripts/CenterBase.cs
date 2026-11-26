using UnityEngine;

public class CenterBase : MonoBehaviour
{
    [Header("Etki Alanı Ayarları")]
    [Tooltip("Zombilerin merkeze ulaştı sayılacağı mesafe (Yarıçap)")]
    [SerializeField] private float radius = 3.0f;
    [SerializeField] private Color gizmoColor = Color.yellow;

    [Header("Oyun İçi Görsel Alan")]
    [SerializeField] private Transform coverageVisual;

    // Dışarıdan yarıçap değerini almak için property
    public float Radius => radius;

    private void Awake()
    {
        UpdateCoverageVisual();
    }

    private void OnValidate()
    {
        UpdateCoverageVisual();
    }

    public void UpdateCoverageVisual()
    {
        if (coverageVisual != null)
        {
            float diameter = radius * 2f;
            coverageVisual.localScale = new Vector3(diameter, diameter, diameter);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = gizmoColor;
        Gizmos.DrawWireSphere(transform.position, radius);

        // Şeffaf iç dolgu
        Color fillColor = gizmoColor;
        fillColor.a = 0.15f;
        Gizmos.color = fillColor;
        Gizmos.DrawSphere(transform.position, radius);
    }
}