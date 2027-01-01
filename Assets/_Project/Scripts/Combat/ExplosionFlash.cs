// ExplosionFlash.cs — وميض الانفجار. بيكبر لكرة شفافة وبعدها بيمسح نفسه.
using UnityEngine;

public sealed class ExplosionFlash : MonoBehaviour
{
    public float Seconds = 0.35f;
    public float Radius = 6f;

    float _t;
    Renderer _r;

    void Start()
    {
        _r = GetComponent<Renderer>();
        transform.localScale = Vector3.one * 0.3f;
    }

    void Update()
    {
        _t += Time.deltaTime;
        float k = Mathf.Clamp01(_t / Mathf.Max(0.01f, Seconds));
        transform.localScale = Vector3.one * Mathf.Lerp(0.3f, Radius, k);
        if (_r != null)
        {
            var m = _r.material;
            var c = new Color(1f, 0.62f, 0.18f, 1f - k);
            if (m.HasProperty("_Color")) m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        }
        if (_t >= Seconds) Destroy(gameObject);
    }
}
