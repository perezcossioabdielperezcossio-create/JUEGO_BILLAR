using System.Collections;
using NUnit.Framework;
using QuestBilliards.Controles;
using QuestBilliards.Controles.Interfaz;
using QuestBilliards.Fisica;
using QuestBilliards.ReglasJuego;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace QuestBilliards.Tests.PlayMode
{
    public sealed class NivelesTests
    {
        private GameObject root;
        private GestorNiveles niveles;
        private ReglasPartida reglas;
        private BilliardBallBody color, negra, blanca;
        private BilliardsPlayerMode jugador;

        private BilliardBallBody Bola(int numero, bool esBlanca)
        {
            var go = new GameObject("Bola" + numero); go.transform.SetParent(root.transform);
            go.transform.position = new Vector3(0, 2, 0);
            var collider = go.AddComponent<SphereCollider>(); collider.radius = PocketTrigger.BallRadius;
            var bola = go.AddComponent<BilliardBallBody>(); bola.ballNumber = numero; bola.isCueBall = esBlanca;
            bola.Body.useGravity = false; return bola;
        }

        [UnitySetUp]
        public IEnumerator Preparar()
        {
            root = new GameObject("PruebaNiveles");
            jugador = root.AddComponent<BilliardsPlayerMode>();
            color = Bola(1, false); negra = Bola(8, false); blanca = Bola(0, true);
            reglas = root.AddComponent<ReglasPartida>(); reglas.playerMode = jugador;
            niveles = root.AddComponent<GestorNiveles>(); niveles.reglas = reglas; niveles.jugador = jugador; reglas.niveles = niveles;
            var mesa = new GameObject("MesaInicial", typeof(MeshFilter), typeof(MeshCollider)); mesa.transform.SetParent(root.transform);
            niveles.mesaInicial = mesa.AddComponent<PocketDifficultyController>();
            niveles.mesaInicial.playingSurface = mesa.GetComponent<MeshFilter>();
            niveles.mesaInicial.surfaceCollider = mesa.GetComponent<MeshCollider>();
#if UNITY_EDITOR
            for (int i = 0; i < 3; i++)
            {
                var dificultad = (BilliardsDifficulty)i;
                niveles.mesasTriangulares[i] = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/MesasNiveles/MesaTriangular_" + dificultad + ".prefab").GetComponent<MesaNivel>();
                niveles.mesasCirculares[i] = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/MesasNiveles/MesaCircular_" + dificultad + ".prefab").GetComponent<MesaNivel>();
                niveles.mesasEstrella[i] = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/MesasPersonalizadas/Estrella/Prefabs/MesaEstrella_" + dificultad + ".prefab").GetComponent<MesaNivel>();
                niveles.mesasMinigolf[i] = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Nivel5Minigolf/Prefabs/MesaMinigolf_" + dificultad + ".prefab").GetComponent<MesaNivel>();
            }
#endif
            yield return null;
        }

        private void Completar() { color.TryPocket(); negra.TryPocket(); }

        [TestCase(1, BilliardsDifficulty.Easy)]
        [TestCase(1, BilliardsDifficulty.Normal)]
        [TestCase(1, BilliardsDifficulty.Hard)]
        [TestCase(2, BilliardsDifficulty.Easy)]
        [TestCase(2, BilliardsDifficulty.Normal)]
        [TestCase(2, BilliardsDifficulty.Hard)]
        [TestCase(3, BilliardsDifficulty.Easy)]
        [TestCase(3, BilliardsDifficulty.Normal)]
        [TestCase(3, BilliardsDifficulty.Hard)]
        [TestCase(4, BilliardsDifficulty.Easy)]
        [TestCase(4, BilliardsDifficulty.Normal)]
        [TestCase(4, BilliardsDifficulty.Hard)]
        [TestCase(5, BilliardsDifficulty.Easy)]
        [TestCase(5, BilliardsDifficulty.Normal)]
        [TestCase(5, BilliardsDifficulty.Hard)]
        public void SeleccionInicialCargaLaFormaYLaDificultad(int nivel, BilliardsDifficulty dificultad)
        {
            niveles.SeleccionarMesaInicial(nivel, dificultad);
            Assert.That(niveles.NivelActual, Is.EqualTo(nivel));
            Assert.That(niveles.mesaInicial.CurrentDifficulty, Is.EqualTo(dificultad));
            Assert.That(reglas.HaTerminado, Is.False);
            Assert.That(jugador.ControlsLocked, Is.False);
            if (nivel == 1) { Assert.That(niveles.MesaActiva, Is.Null); return; }
            var activa = niveles.MesaActiva;
            Assert.That(activa.troneras.Length, Is.EqualTo(nivel == 2 ? 3 : nivel == 3 ? 4 : nivel == 4 ? 5 : 1));
            foreach (var tronera in activa.troneras)
                Assert.That(tronera.openingRadius, Is.EqualTo(PocketDifficultyController.RadiusFor(dificultad)).Within(0.00001f));
            Assert.That(activa.superficie.Raycast(new Ray(blanca.Body.position + Vector3.up * 0.2f, Vector3.down), out var hit, 0.4f), Is.True);
            Assert.That(blanca.Body.position.y - hit.point.y, Is.EqualTo(PocketTrigger.BallRadius).Within(0.001f));
            Assert.That(negra.IsPocketed, Is.False);
            if (nivel == 5)
            {
                Assert.That(color.gameObject.activeSelf, Is.False);
                Assert.That(negra.Body.mass, Is.EqualTo(blanca.Body.mass * 3).Within(0.0001f));
                Assert.That(niveles.RetoActual.ObjetivoHabilitado, Is.False);
                Assert.That(activa.troneras[0].Bloqueada, Is.True);
            }
        }

        [UnityTest]
        public IEnumerator MenuCircularIniciaDirectamenteYCompletarlaAvanzaAEstrella()
        {
            var head = new GameObject("CabezaMenu"); head.transform.SetParent(root.transform);
            var go = new GameObject("MenuInicio"); go.transform.SetParent(root.transform); go.SetActive(false);
            var menu = go.AddComponent<DifficultyMenu>(); menu.head = head.transform; menu.playerMode = jugador;
            menu.table = niveles.mesaInicial; menu.niveles = niveles; go.SetActive(true);
            yield return null;
            menu.SelectTable(2);
            yield return null;
            Assert.That(menu.IsOpen, Is.True);
            Assert.That(jugador.ControlsLocked, Is.True);
            var button = System.Array.Find(Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None), b => b.name == "Difficulty_2");
            button.onClick.Invoke();
            Assert.That(menu.IsOpen, Is.False);
            Assert.That(jugador.ControlsLocked, Is.False);
            Assert.That(niveles.NivelActual, Is.EqualTo(3));
            Assert.That(niveles.MesaActiva.troneras.Length, Is.EqualTo(4));
            Assert.That(niveles.mesaInicial.CurrentDifficulty, Is.EqualTo(BilliardsDifficulty.Hard));
            Completar();
            yield return new WaitForSeconds(1.1f);
            Assert.That(reglas.HaTerminado, Is.False);
            Assert.That(niveles.NivelActual, Is.EqualTo(4));
            Assert.That(niveles.MesaActiva.troneras.Length, Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator MenuPermiteEmpezarDirectamenteEnMinigolf()
        {
            var head = new GameObject("CabezaMenu"); head.transform.SetParent(root.transform);
            var go = new GameObject("MenuInicio"); go.transform.SetParent(root.transform); go.SetActive(false);
            var menu = go.AddComponent<DifficultyMenu>(); menu.head = head.transform; menu.playerMode = jugador;
            menu.table = niveles.mesaInicial; menu.niveles = niveles; go.SetActive(true);
            yield return null;
            var botonMesa = System.Array.Find(Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None), b => b.name == "Table_4");
            Assert.That(botonMesa, Is.Not.Null); botonMesa.onClick.Invoke();
            yield return null;
            var botonDificultad = System.Array.Find(Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None), b => b.name == "Difficulty_0");
            botonDificultad.onClick.Invoke();
            Assert.That(niveles.NivelActual, Is.EqualTo(5));
            Assert.That(menu.IsOpen, Is.False); Assert.That(jugador.ControlsLocked, Is.False);
            Assert.That(color.gameObject.activeSelf, Is.False);
            Assert.That(niveles.mesaInicial.surfaceCollider.enabled, Is.False);
            Assert.That(niveles.RetoActual.ImpactosValidos, Is.Zero);
        }

        [UnityTest]
        public IEnumerator NegraNoPuedeDarVictoriaAntesDeTresImpactosEnMinigolf()
        {
            niveles.SeleccionarMesaInicial(5, BilliardsDifficulty.Easy);
            negra.TryPocketAt(niveles.RetoActual.objetivo.transform.position);
            Assert.That(reglas.HaTerminado, Is.False);
            Assert.That(negra.IsPocketed, Is.False);
            Assert.That(niveles.RetoActual.objetivo.Bloqueada, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator InicioTriangularConservaAvanceACircular()
        {
            niveles.SeleccionarMesaInicial(2, BilliardsDifficulty.Normal);
            Completar();
            yield return new WaitForSeconds(1.1f);
            Assert.That(niveles.NivelActual, Is.EqualTo(3));
            Assert.That(niveles.MesaActiva.troneras.Length, Is.EqualTo(4));
            Assert.That(reglas.HaTerminado, Is.False);
            Assert.That(niveles.MesaActiva.troneras[0].openingRadius, Is.EqualTo(0.075f).Within(0.00001f));
        }

        [UnityTest]
        public IEnumerator NegraAntesDeColorPierdeSinCambiarMesa()
        {
            negra.TryPocket();
            Assert.That(reglas.HaTerminado, Is.True); Assert.That(reglas.Victoria, Is.False);
            Assert.That(niveles.NivelActual, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator CompletarCincoNivelesCambiaGeometriaYTerminaConVictoria()
        {
            Completar();
            Assert.That(reglas.EnTransicion, Is.True); Assert.That(reglas.playerMode.ControlsLocked, Is.True);
            yield return new WaitForSeconds(1.1f);
            Assert.That(niveles.NivelActual, Is.EqualTo(2));
            Assert.That(niveles.MesaActiva.troneras.Length, Is.EqualTo(3));
            Assert.That(reglas.EnTransicion, Is.False); Assert.That(reglas.playerMode.ControlsLocked, Is.False);
            Assert.That(negra.IsPocketed, Is.False); Assert.That(color.IsPocketed, Is.False);
            Assert.That(blanca.Body.position.y, Is.GreaterThan(0.79f));
            Assert.That(niveles.MesaActiva.superficie.Raycast(new Ray(new Vector3(0, 1, 0), Vector3.down), out _, 0.5f), Is.True);
            Assert.That(niveles.MesaActiva.superficie.Raycast(new Ray(new Vector3(0.8f, 1, 0.8f), Vector3.down), out _, 0.5f), Is.False);
            Completar();
            yield return new WaitForSeconds(1.1f);
            Assert.That(niveles.NivelActual, Is.EqualTo(3));
            Assert.That(niveles.MesaActiva.troneras.Length, Is.EqualTo(4));
            Assert.That(System.Array.FindAll(niveles.MesaActiva.bandasYObstaculos, c => c.name == "ObstaculoFijo").Length, Is.EqualTo(3));
            Assert.That(niveles.MesaActiva.superficie.Raycast(new Ray(new Vector3(0.8f, 1, 0.8f), Vector3.down), out _, 0.5f), Is.False);
            Completar();
            yield return new WaitForSeconds(1.1f);
            Assert.That(niveles.NivelActual, Is.EqualTo(4));
            Assert.That(niveles.MesaActiva.troneras.Length, Is.EqualTo(5));
            Completar();
            yield return new WaitForSeconds(1.1f);
            Assert.That(niveles.NivelActual, Is.EqualTo(5));
            Assert.That(niveles.MesaActiva.troneras.Length, Is.EqualTo(1));
            Assert.That(color.gameObject.activeSelf, Is.False);
            var contador = negra.GetComponent<ContadorImpactosNegra>();
            for (int i = 0; i < 3; i++)
            {
                Assert.That(contador.RegistrarImpacto(blanca, 1f), Is.True);
                yield return new WaitForSeconds(0.36f);
            }
            Assert.That(niveles.RetoActual.ObjetivoHabilitado, Is.True);
            negra.TryPocketAt(niveles.RetoActual.objetivo.transform.position);
            Assert.That(reglas.HaTerminado, Is.True); Assert.That(reglas.Victoria, Is.True);
            Assert.That(reglas.playerMode.ControlsLocked, Is.True);
        }

        [UnityTest]
        public IEnumerator BandasInclinadasYObstaculosRebotanBolasReales()
        {
            foreach (bool circular in new[] { false, true })
            {
                var mesa = Object.Instantiate(circular ? niveles.mesasCirculares[0] : niveles.mesasTriangulares[0]);
                mesa.ConfigurarTroneras();
                color.DefinirInicio(new Vector3(0, 0.808575f, circular ? 0.18f : -0.3f));
                color.RefreshPockets();
                color.Body.linearVelocity = new Vector3(1.5f, 0, 0);
                Physics.SyncTransforms();
                yield return new WaitForSeconds(circular ? 0.34f : 0.7f);
                Assert.That(color.Body.linearVelocity.x, Is.LessThan(-0.05f), circular ? "El obstáculo debe devolver la bola" : "La banda oblicua debe devolver la bola");
                Assert.That(color.Body.position.y, Is.GreaterThan(0.79f), "La bola debe permanecer sobre el paño");
                // Cada tronera debe capturar una bola situada en su boca, incluida la negra.
                foreach (var tronera in mesa.troneras)
                {
                    color.DefinirInicio(tronera.transform.position + Vector3.up * PocketTrigger.BallRadius);
                    Assert.That(tronera.TryCaptureMotion(color, color.Body.position, color.Body.position), Is.True);
                }
                Object.Destroy(mesa.gameObject); yield return null;
            }
        }

        [UnityTest]
        public IEnumerator NuevasMesasTienenPanoPlanoYBocasAbiertasEnTodasLasDificultades()
        {
            foreach (var prefab in new[] { niveles.mesasTriangulares, niveles.mesasCirculares, niveles.mesasEstrella, niveles.mesasMinigolf })
            foreach (var variante in prefab)
            {
                var mesa = Object.Instantiate(variante);
                Physics.SyncTransforms();
                foreach (var vertice in mesa.superficie.sharedMesh.vertices) Assert.That(vertice.y, Is.EqualTo(0.78f).Within(0.00001f));
                foreach (var tronera in mesa.troneras)
                    Assert.That(mesa.superficie.Raycast(new Ray(tronera.transform.position + Vector3.up * 0.3f, Vector3.down), out _, 0.6f), Is.False);
                Object.Destroy(mesa.gameObject);
                yield return null;
            }
        }

        [UnityTearDown]
        public IEnumerator Limpiar()
        {
            if (niveles != null && niveles.MesaActiva != null) Object.Destroy(niveles.MesaActiva.gameObject);
            Object.Destroy(root); yield return null;
            var manager = Object.FindFirstObjectByType<MenuManager>();
            if (manager != null) Object.Destroy(manager.gameObject);
            var events = Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (events != null) Object.Destroy(events.gameObject);
            yield return null;
        }
    }
}
