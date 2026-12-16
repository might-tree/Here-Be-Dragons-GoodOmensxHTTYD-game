using UnityEngine;

namespace GoodOmens
{
    /// <summary>Makes a light flicker like fire.</summary>
    public class Flicker : MonoBehaviour
    {
        public float baseIntensity = 6f, amount = 0.35f, speed = 9f;
        Light lightSrc;
        float seed;

        void Awake()
        {
            lightSrc = GetComponent<Light>();
            seed = Random.value * 100f;
        }

        void Update()
        {
            if (!lightSrc) return;
            float n = Mathf.PerlinNoise(seed, Time.time * speed);
            lightSrc.intensity = baseIntensity * (1f - amount + n * amount * 2f);
        }
    }
}
