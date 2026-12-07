using QuestBilliards.ReglasJuego;
using UnityEngine;

namespace QuestBilliards.Controles.Interfaz
{
    public sealed class IndicadorNivel : MonoBehaviour
    {
        public GestorNiveles niveles;
        public Transform head;
        private TextMesh texto;

        private void Start()
        {
            if (head == null || niveles == null) return;
            var go = new GameObject("IndicadorNivel"); go.transform.SetParent(head, false);
            go.transform.localPosition = new Vector3(0, 0.25f, 0.85f);
            texto = go.AddComponent<TextMesh>(); texto.anchor = TextAnchor.MiddleCenter;
            texto.alignment = TextAlignment.Center; texto.fontSize = 40; texto.characterSize = 0.006f;
            texto.color = new Color(1f, 0.85f, 0.4f);
            niveles.NivelCambiado += Actualizar;
            niveles.reglas.NivelCompletado += AvisarCambio;
            Actualizar();
        }

        // Las instrucciones del nivel no deben tapar el selector de mesa y dificultad.
        private void LateUpdate()
        {
            if (texto != null && niveles != null && niveles.jugador != null)
                texto.gameObject.SetActive(!niveles.jugador.ControlsLocked || niveles.reglas.EnTransicion);
        }

        private void Actualizar()
        {
            var reto = niveles.RetoActual;
            string objetivo = reto == null ? "Primero los colores; la negra al final" :
                "Negra pesada | Impactos: " + reto.ImpactosValidos + "/" + reto.impactosNecesarios +
                (reto.ObjetivoHabilitado ? " | HUECO ABIERTO" : " | HUECO CERRADO");
            texto.text = "NIVEL " + niveles.NivelActual + " / " + GestorNiveles.TotalNiveles + " - " + niveles.NombreNivel + "\n" + objetivo;
        }
        private void AvisarCambio() { texto.text = "NIVEL COMPLETADO\nPreparando la siguiente mesa..."; }
        private void OnDestroy()
        {
            if (niveles != null)
            {
                niveles.NivelCambiado -= Actualizar;
                if (niveles.reglas != null) niveles.reglas.NivelCompletado -= AvisarCambio;
            }
            if (texto != null) Destroy(texto.gameObject);
        }
    }
}
