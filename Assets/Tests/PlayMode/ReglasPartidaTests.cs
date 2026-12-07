using System.Collections;
using NUnit.Framework;
using QuestBilliards.Controles;
using QuestBilliards.Fisica;
using QuestBilliards.ReglasJuego;
using UnityEngine;
using UnityEngine.TestTools;

namespace QuestBilliards.Tests.PlayMode
{
    public sealed class ReglasPartidaTests
    {
        private GameObject objetos;
        private ReglasPartida reglas;
        private BilliardsPlayerMode jugador;
        private BilliardBallBody negra;
        private BilliardBallBody color;
        private BilliardBallBody blanca;

        [SetUp]
        public void Preparar()
        {
            objetos = new GameObject("PruebaReglas");
            jugador = objetos.AddComponent<BilliardsPlayerMode>();
            negra = CrearBola(8, false);
            color = CrearBola(1, false);
            blanca = CrearBola(0, true);
            reglas = objetos.AddComponent<ReglasPartida>();
            reglas.playerMode = jugador;
        }

        private BilliardBallBody CrearBola(int numero, bool esBlanca)
        {
            var objeto = new GameObject("Bola" + numero);
            objeto.transform.SetParent(objetos.transform);
            objeto.transform.position = Vector3.up * 2f;
            var bola = objeto.AddComponent<BilliardBallBody>();
            bola.ballNumber = numero;
            bola.isCueBall = esBlanca;
            bola.Body.useGravity = false;
            return bola;
        }

        [UnityTest]
        public IEnumerator EmbocarNegraTerminaYBloqueaUnaSolaVez()
        {
            int avisos = 0;
            reglas.PartidaTerminada += () => avisos++;
            Assert.That(negra.TryPocketAt(negra.Body.position), Is.True);
            Assert.That(reglas.HaTerminado, Is.True);
            Assert.That(jugador.ControlsLocked, Is.True);
            Assert.That(negra.TryPocketAt(negra.Body.position), Is.False);
            Assert.That(avisos, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator EmbocarColorMantieneLaPartida()
        {
            Assert.That(color.TryPocketAt(color.Body.position), Is.True);
            Assert.That(reglas.HaTerminado, Is.False);
            Assert.That(jugador.ControlsLocked, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RecuperarBlancaNoEsDerrota()
        {
            Assert.That(blanca.TryPocketAt(blanca.Body.position), Is.False);
            Assert.That(blanca.TryPocket(), Is.True);
            Assert.That(reglas.HaTerminado, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReactivarReglasConservaUnaSuscripcion()
        {
            reglas.enabled = false;
            reglas.enabled = true;
            int avisos = 0;
            reglas.PartidaTerminada += () => avisos++;
            negra.TryPocketAt(negra.Body.position);
            Assert.That(avisos, Is.EqualTo(1));
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Limpiar()
        {
            Object.Destroy(objetos);
            yield return null;
        }
    }
}
