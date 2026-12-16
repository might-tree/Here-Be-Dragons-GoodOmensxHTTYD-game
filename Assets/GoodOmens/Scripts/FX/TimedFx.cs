using UnityEngine;

namespace GoodOmens
{
    /// <summary>Animates a short-lived effect (expanding ring or fading light) and then destroys it.</summary>
    public class TimedFx : MonoBehaviour
    {
        LineRenderer line;
        Light lightSrc;
        Color colour;
        float life, maxLife, radius, intensity;

        public void InitRing(LineRenderer lr, Color c, float r, float time)
        {
            line = lr; colour = c; radius = r; life = maxLife = time;
            Update();
        }

        public void InitLight(Light l, float time)
        {
            lightSrc = l; intensity = l.intensity; life = maxLife = time;
        }

        void Update()
        {
            life -= Time.deltaTime;
            float k = Mathf.Clamp01(1f - life / maxLife);
            if (line)
            {
                float r = Mathf.Lerp(0.3f, radius, 1f - Mathf.Pow(1f - k, 3f));
                int n = line.positionCount;
                for (int i = 0; i < n; i++)
                {
                    float a = i / (float)n * Mathf.PI * 2f;
                    line.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0.15f, Mathf.Sin(a) * r));
                }
                line.widthMultiplier = Mathf.Lerp(0.6f, 0.08f, k);
                var c = colour;
                c.a = 1f - k;
                line.startColor = line.endColor = c;
            }
            if (lightSrc) lightSrc.intensity = intensity * (1f - k) * (1f - k);
            if (life <= 0f) Destroy(gameObject);
        }
    }
}
