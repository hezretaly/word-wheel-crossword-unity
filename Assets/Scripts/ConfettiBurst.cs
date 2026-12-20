using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Burst of UI confetti from this rect's centre: pieces fly up, fall with gravity,
/// spin and fade. Built from UI Images because ParticleSystems don't render on a
/// Screen Space - Overlay canvas.
/// </summary>
public class ConfettiBurst : MonoBehaviour
{
    [SerializeField] private int count = 70;
    [SerializeField] private Vector2 speedRange = new Vector2(1000f, 1900f); // canvas units per second
    [SerializeField] private float spreadAngle = 70f; // degrees either side of straight up
    [SerializeField] private float gravity = 2600f;
    [SerializeField] private float drag = 1.2f; // slows pieces so they flutter down
    [SerializeField] private float lifetime = 1.8f;
    [SerializeField] private Vector2 sizeRange = new Vector2(18f, 32f);
    [SerializeField] private Color[] colors =
    {
        new Color(0.2f, 0.6f, 1f),
        new Color(1f, 0.8f, 0.2f),
        new Color(1f, 0.4f, 0.5f),
        new Color(0.4f, 0.85f, 0.5f),
        new Color(0.7f, 0.5f, 1f),
    };

    public void Burst()
    {
        for (int i = 0; i < count; i++) StartCoroutine(Piece());
    }

    private IEnumerator Piece()
    {
        var rt = new GameObject("Piece", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        rt.SetParent(transform, false);
        var img = rt.GetComponent<Image>();
        img.raycastTarget = false;

        float size = Random.Range(sizeRange.x, sizeRange.y);
        rt.sizeDelta = new Vector2(size, size * 0.6f);
        Color color = colors[Random.Range(0, colors.Length)];

        float angle = Random.Range(-spreadAngle, spreadAngle) * Mathf.Deg2Rad;
        Vector2 velocity = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * Random.Range(speedRange.x, speedRange.y);
        float spin = Random.Range(-720f, 720f);
        Vector2 pos = Vector2.zero;

        for (float t = 0f; t < lifetime; t += Time.deltaTime)
        {
            float dt = Time.deltaTime;
            velocity.y -= gravity * dt;
            velocity *= 1f - drag * dt;
            pos += velocity * dt;

            rt.anchoredPosition = pos;
            rt.Rotate(0f, 0f, spin * dt);
            color.a = 1f - Mathf.InverseLerp(lifetime * 0.6f, lifetime, t); // fade over the last 40%
            img.color = color;
            yield return null;
        }

        Destroy(rt.gameObject);
    }

    // Hiding the panel mid-burst stops the pieces' coroutines (they only run on active objects),
    // which would leave them frozen in place for the next time it opens. Clear them away instead.
    private void OnDisable()
    {
        StopAllCoroutines();
        foreach (Transform piece in transform) Destroy(piece.gameObject);
    }
}
