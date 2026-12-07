using System.Collections;
using QuestBilliards.Controles;
using QuestBilliards.Fisica;
using UnityEngine;

namespace QuestBilliards.ReglasJuego
{
    public sealed class GestorNiveles : MonoBehaviour
    {
        public PocketDifficultyController mesaInicial;
        public MesaNivel[] mesasTriangulares = new MesaNivel[3];
        public MesaNivel[] mesasCirculares = new MesaNivel[3];
        public MesaNivel[] mesasEstrella = new MesaNivel[3];
        public MesaNivel[] mesasMinigolf = new MesaNivel[3];
        public const int TotalNiveles = 5;
        public ReglasPartida reglas;
        public BilliardsPlayerMode jugador;
        public int NivelActual { get; private set; } = 1;
        public string NombreNivel => NivelActual == 1 ? "RECTANGULAR" : NivelActual == 2 ? "TRIANGULAR" :
            NivelActual == 3 ? "CIRCULAR CON OBSTACULOS" : NivelActual == 4 ? "ESTRELLA" : "MINIGOLF";
        public event System.Action NivelCambiado;
        public MesaNivel MesaActiva { get; private set; }
        public RetoMinigolf RetoActual { get; private set; }
        private BilliardBallBody[] bolas;

        private void Start()
        {
            bolas = FindObjectsByType<BilliardBallBody>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        // El menú elige el nivel de inicio; la progresión posterior conserva sus reglas.
        public void SeleccionarMesaInicial(int nivel, BilliardsDifficulty dificultad)
        {
            if (nivel < 1 || nivel > TotalNiveles) throw new System.ArgumentOutOfRangeException(nameof(nivel));
            if ((int)dificultad < 0 || (int)dificultad > 2) throw new System.ArgumentOutOfRangeException(nameof(dificultad));
            if (NivelActual != 1 || MesaActiva != null || reglas != null && (reglas.HaTerminado || reglas.EnTransicion))
                throw new System.InvalidOperationException("La mesa inicial solo se selecciona antes de jugar.");
            if (nivel > 1) ObtenerPrefab(nivel, (int)dificultad);
            mesaInicial.Apply(dificultad);
            if (nivel > 1) ActivarMesa(nivel);
        }

        private MesaNivel ObtenerPrefab(int nivel, int dificultad)
        {
            var variantes = nivel == 2 ? mesasTriangulares : nivel == 3 ? mesasCirculares : nivel == 4 ? mesasEstrella : mesasMinigolf;
            if (variantes == null || dificultad >= variantes.Length || variantes[dificultad] == null)
                throw new System.InvalidOperationException("Falta el prefab de la mesa seleccionada.");
            return variantes[dificultad];
        }

        public void AvanzarNivel()
        {
            if (!reglas.EnTransicion || NivelActual >= TotalNiveles) return;
            StartCoroutine(CambiarMesa());
        }

        // Espera la caída de la negra antes de cambiar geometría, recolocar y habilitar controles.
        private IEnumerator CambiarMesa()
        {
            yield return new WaitForSeconds(1f);
            ActivarMesa(NivelActual + 1);
            // Deja que el control asistido descarte cualquier carga del nivel anterior.
            yield return new WaitForFixedUpdate();
            reglas.ContinuarNivel();
        }

        // Inicio directo y avance de nivel comparten geometría, formación y referencias físicas.
        private void ActivarMesa(int nivel)
        {
            var prefab = ObtenerPrefab(nivel, (int)mesaInicial.CurrentDifficulty);
            if (bolas == null) bolas = FindObjectsByType<BilliardBallBody>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (RetoActual != null) RetoActual.ProgresoCambiado -= NotificarCambio;
            if (MesaActiva != null) { MesaActiva.gameObject.SetActive(false); Destroy(MesaActiva.gameObject); }
            foreach (Transform pieza in mesaInicial.transform) pieza.gameObject.SetActive(false);
            // También cubre escenas donde el collider del paño está en la raíz de la mesa.
            if (mesaInicial.surfaceCollider != null) mesaInicial.surfaceCollider.enabled = false;
            var renderOriginal = mesaInicial.playingSurface != null ? mesaInicial.playingSurface.GetComponent<Renderer>() : null;
            if (renderOriginal != null) renderOriginal.enabled = false;
            MesaActiva = Instantiate(prefab, mesaInicial.transform.position, mesaInicial.transform.rotation);
            NivelActual = nivel;
            RetoActual = MesaActiva.GetComponent<RetoMinigolf>();
            Physics.SyncTransforms();
            MesaActiva.ConfigurarTroneras();

            // Se conservan las mismas bolas y suscripciones; solo cambia la mesa y el punto inicial.
            int indice = 0;
            BilliardBallBody blanca = null, negra = null;
            foreach (var bola in bolas)
            {
                Vector3 local;
                if (bola.isCueBall) { blanca = bola; local = new Vector3(0, 0.808575f, nivel == 5 ? -0.98f : -0.42f); }
                else if (nivel == 5)
                {
                    if (bola.ballNumber != 8) { bola.gameObject.SetActive(false); continue; }
                    negra = bola; local = new Vector3(0, 0.808575f, -0.72f);
                }
                else
                {
                    int fila = 0, inicio = 0;
                    while (indice >= inicio + fila + 1) { inicio += fila + 1; fila++; }
                    local = new Vector3((indice - inicio - fila * 0.5f) * 0.060f, 0.808575f, 0.32f - fila * 0.052f);
                    indice++;
                }
                bola.DefinirInicio(MesaActiva.transform.TransformPoint(local));
                bola.RefreshPockets();
            }
            if (nivel == 5)
            {
                if (RetoActual == null) throw new System.InvalidOperationException("Falta RetoMinigolf en la mesa 5.");
                RetoActual.Configurar(negra, blanca);
                RetoActual.ProgresoCambiado += NotificarCambio;
            }
            foreach (var guia in FindObjectsByType<BallVisualGuide>(FindObjectsSortMode.None))
            { guia.surface = MesaActiva.superficie; guia.RefreshGeometry(); }
            foreach (var colocacion in FindObjectsByType<CueBallPlacement>(FindObjectsSortMode.None))
            { colocacion.tableSurface = MesaActiva.superficie; colocacion.RefreshPockets(); }
            foreach (var limite in FindObjectsByType<CueTableConstraint>(FindObjectsSortMode.None)) limite.RefreshSolidObstacles();
            foreach (var aislamiento in FindObjectsByType<BallContactIsolation>(FindObjectsSortMode.None)) aislamiento.RefreshContacts();
            if (jugador != null) jugador.SalirDelApuntado();
            Physics.SyncTransforms();
            NotificarCambio();
        }

        private void NotificarCambio() { NivelCambiado?.Invoke(); }
        private void OnDestroy() { if (RetoActual != null) RetoActual.ProgresoCambiado -= NotificarCambio; }
    }
}
