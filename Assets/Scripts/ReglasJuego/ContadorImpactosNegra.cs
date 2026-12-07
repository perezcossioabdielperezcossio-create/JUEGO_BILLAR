using System;
using QuestBilliards.Fisica;
using UnityEngine;

namespace QuestBilliards.ReglasJuego
{
    // Solo cuenta choques separados con la blanca, nunca paredes, manos ni obstáculos.
    public sealed class ContadorImpactosNegra : MonoBehaviour
    {
        public BilliardBallBody blanca;
        public int Impactos { get; private set; }
        public int ImpactosNecesarios { get; private set; } = 3;
        public event Action ImpactoRegistrado;
        private float ultimoImpacto = float.NegativeInfinity;

        public void Preparar(BilliardBallBody bolaBlanca, int necesarios)
        {
            blanca = bolaBlanca; Impactos = 0; ImpactosNecesarios = Mathf.Max(1, necesarios);
            ultimoImpacto = float.NegativeInfinity; enabled = true;
        }

        private void OnCollisionEnter(Collision collision)
        {
            RegistrarImpacto(collision.collider.GetComponentInParent<BilliardBallBody>(), collision.relativeVelocity.magnitude);
        }

        public bool RegistrarImpacto(BilliardBallBody origen, float velocidad)
        {
            if (!enabled || blanca == null || origen != blanca || !origen.isCueBall || origen.IsPocketed ||
                velocidad < 0.08f || Impactos >= ImpactosNecesarios || Time.time - ultimoImpacto < 0.35f) return false;
            ultimoImpacto = Time.time; Impactos++;
            ImpactoRegistrado?.Invoke();
            return true;
        }
    }
}
