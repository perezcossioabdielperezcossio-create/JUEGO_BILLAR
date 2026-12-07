using QuestBilliards.Controles;
using QuestBilliards.Fisica;
using System;
using UnityEngine;

namespace QuestBilliards.ReglasJuego
{
    public sealed class ReglasPartida : MonoBehaviour
    {
        public BilliardsPlayerMode playerMode;
        public GestorNiveles niveles;
        public bool HaTerminado { get; private set; }
        public bool Victoria { get; private set; }
        public bool EnTransicion { get; private set; }
        public event Action PartidaTerminada;
        public event Action NivelCompletado;
        private BilliardBallBody[] bolas;

        private void OnEnable()
        {
            bolas = FindObjectsByType<BilliardBallBody>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var bola in bolas) bola.Pocketed += AlEmbocar;
        }

        // La negra solo se puede embocar después de todas las bolas de color del nivel.
        private void AlEmbocar(BilliardBallBody bola)
        {
            if (HaTerminado || EnTransicion || bola.isCueBall || bola.ballNumber != 8) return;
            bool minigolf = niveles != null && niveles.NivelActual == 5;
            if (minigolf && (niveles.RetoActual == null || !niveles.RetoActual.ObjetivoHabilitado))
            { bola.ResetBall(); return; }
            bool quedanColores = !minigolf && Array.Exists(bolas, b => b != null && !b.isCueBall && b.ballNumber != 8 && !b.IsPocketed);
            if (quedanColores) { Terminar(false); return; }
            if (niveles != null && niveles.NivelActual < GestorNiveles.TotalNiveles)
            {
                EnTransicion = true;
                if (playerMode != null) playerMode.ControlsLocked = true;
                NivelCompletado?.Invoke();
                niveles.AvanzarNivel();
            }
            else Terminar(true);
        }

        private void Terminar(bool victoria)
        {
            Victoria = victoria;
            HaTerminado = true;
            if (playerMode != null) playerMode.ControlsLocked = true;
            PartidaTerminada?.Invoke();
        }

        public void ContinuarNivel()
        {
            EnTransicion = false;
            if (playerMode != null) playerMode.ControlsLocked = false;
        }

        private void OnDisable()
        {
            if (bolas == null) return;
            foreach (var bola in bolas) if (bola != null) bola.Pocketed -= AlEmbocar;
        }
    }
}
