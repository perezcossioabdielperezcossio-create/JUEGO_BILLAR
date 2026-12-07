using UnityEngine;

namespace QuestBilliards.Controles
{
    public static class ControlPreciso
    {
        // Zona muerta continua y curva cuadrática para ajustes pequeños desde una silla.
        public static float Eje(float valor)
        {
            float magnitud = Mathf.InverseLerp(0.18f, 1f, Mathf.Abs(valor));
            return Mathf.Sign(valor) * magnitud * magnitud;
        }
    }
}
