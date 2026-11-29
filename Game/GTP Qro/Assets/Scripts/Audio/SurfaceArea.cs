using System.Collections.Generic;
using UnityEngine;

namespace GTP
{
    /// <summary>
    /// Zona rectangular (en X/Z) con un tipo de suelo para los pasos: concreto, pasto, madera...
    /// La última zona registrada que contiene el punto gana; fuera de todas se usa el suelo por defecto del personaje.
    /// </summary>
    public sealed class SurfaceArea : MonoBehaviour
    {
        private static readonly List<SurfaceArea> areas = new List<SurfaceArea>();

        [SerializeField] private string surface = "concreto";
        [SerializeField] private Vector2 size = new Vector2(10f, 10f);

        public void Configure(string surfaceName, Vector2 areaSize)
        {
            surface = surfaceName;
            size = areaSize;
        }

        private void OnEnable() => areas.Add(this);
        private void OnDisable() => areas.Remove(this);

        public static string SurfaceAt(Vector3 position, string fallback)
        {
            for (int i = areas.Count - 1; i >= 0; i--)
            {
                SurfaceArea a = areas[i];
                Vector3 c = a.transform.position;
                if (Mathf.Abs(position.x - c.x) <= a.size.x * 0.5f && Mathf.Abs(position.z - c.z) <= a.size.y * 0.5f)
                    return a.surface;
            }
            return fallback;
        }
    }
}
