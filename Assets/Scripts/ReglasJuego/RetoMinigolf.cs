using System;
using QuestBilliards.Fisica;
using UnityEngine;

namespace QuestBilliards.ReglasJuego
{
    public sealed class RetoMinigolf : MonoBehaviour
    {
        public PocketTrigger objetivo;
        public GameObject tapaObjetivo;
        [Min(1)] public int impactosNecesarios = 3;
        [Min(1f)] public float multiplicadorMasa = 3f;
        public int ImpactosValidos => contador != null ? contador.Impactos : 0;
        public bool ObjetivoHabilitado => contador != null && ImpactosValidos >= impactosNecesarios;
        public event Action ProgresoCambiado;
        private ContadorImpactosNegra contador;
        private BilliardBallBody negra;
        private float masaOriginal;

        // La física conserva la masa pesada; el objetivo permanece cerrado hasta el tercer impacto.
        public void Configurar(BilliardBallBody bolaNegra, BilliardBallBody blanca)
        {
            if (bolaNegra == null || blanca == null || objetivo == null || tapaObjetivo == null)
                throw new InvalidOperationException("Faltan referencias del reto de minigolf.");
            negra = bolaNegra; masaOriginal = negra.mass;
            negra.mass = blanca.Body.mass * multiplicadorMasa;
            negra.Body.mass = negra.mass;
            contador = negra.GetComponent<ContadorImpactosNegra>() ?? negra.gameObject.AddComponent<ContadorImpactosNegra>();
            contador.ImpactoRegistrado -= ActualizarObjetivo;
            contador.Preparar(blanca, impactosNecesarios);
            contador.ImpactoRegistrado += ActualizarObjetivo;
            ActualizarObjetivo();
        }

        private void Awake()
        {
            if (objetivo != null) objetivo.Bloqueada = true;
            if (tapaObjetivo != null) tapaObjetivo.SetActive(true);
        }

        private void ActualizarObjetivo()
        {
            objetivo.Bloqueada = !ObjetivoHabilitado;
            tapaObjetivo.SetActive(!ObjetivoHabilitado);
            Physics.SyncTransforms();
            ProgresoCambiado?.Invoke();
        }

        public void Reiniciar()
        {
            if (contador == null) return;
            contador.Preparar(contador.blanca, impactosNecesarios);
            ActualizarObjetivo();
        }

        private void OnDisable()
        {
            if (contador != null) { contador.ImpactoRegistrado -= ActualizarObjetivo; contador.enabled = false; }
            if (negra != null && negra.Body != null)
            { negra.mass = masaOriginal; negra.Body.mass = masaOriginal; }
        }
    }
}
