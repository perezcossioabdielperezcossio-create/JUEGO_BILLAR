using System.Collections;
using NUnit.Framework;
using QuestBilliards.Fisica;
using QuestBilliards.ReglasJuego;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace QuestBilliards.Tests.PlayMode
{
    public sealed class MinigolfTests
    {
        private GameObject root;
        private RetoMinigolf reto;
        private BilliardBallBody negra, blanca, color;
        private ContadorImpactosNegra contador;

        private BilliardBallBody CrearBola(int numero, bool esBlanca, Vector3 pos)
        {
            var go = new GameObject("Bola_" + numero);go.transform.SetParent(root.transform);go.transform.position=pos;
            go.AddComponent<SphereCollider>().radius=PocketTrigger.BallRadius;
            var b=go.AddComponent<BilliardBallBody>();b.ballNumber=numero;b.isCueBall=esBlanca;
            return b;
        }

        [UnitySetUp]
        public IEnumerator Preparar()
        {
            root = new GameObject("PruebaMinigolf");
#if UNITY_EDITOR
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Nivel5Minigolf/Prefabs/MesaMinigolf_Easy.prefab");
            var mesa=Object.Instantiate(prefab);mesa.transform.SetParent(root.transform);reto=mesa.GetComponent<RetoMinigolf>();
#endif
            negra=CrearBola(8,false,new Vector3(0,0.808575f,-0.72f));
            blanca=CrearBola(0,true,new Vector3(0,0.808575f,-0.98f));
            color=CrearBola(1,false,new Vector3(-0.5f,0.808575f,0.7f));
            reto.Configurar(negra,blanca);contador=negra.GetComponent<ContadorImpactosNegra>();
            Physics.SyncTransforms();yield return null;
        }

        [UnityTest]
        public IEnumerator ObjetivoSoloAbreConTresImpactosSeparadosDeLaBlanca()
        {
            Assert.That(reto.objetivo.Bloqueada,Is.True);
            Assert.That(reto.tapaObjetivo.activeSelf,Is.True);
            Assert.That(contador.RegistrarImpacto(color,1),Is.False);
            Assert.That(contador.RegistrarImpacto(blanca,0.01f),Is.False);
            for(int i=0;i<3;i++)
            {
                Assert.That(contador.RegistrarImpacto(blanca,1),Is.True);
                Assert.That(contador.RegistrarImpacto(blanca,1),Is.False,"No debe duplicarse el mismo roce");
                Assert.That(reto.ObjetivoHabilitado,Is.EqualTo(i==2));
                if(i<2)Assert.That(reto.objetivo.TryCaptureMotion(negra,new Vector3(0,0.808575f,0),new Vector3(0,0.808575f,0)),Is.False);
                yield return new WaitForSeconds(0.36f);
            }
            Assert.That(reto.objetivo.Bloqueada,Is.False);
            Assert.That(reto.tapaObjetivo.activeSelf,Is.False);
            Assert.That(reto.objetivo.TryCaptureMotion(negra,new Vector3(0,0.808575f,0),new Vector3(0,0.808575f,0)),Is.True);
        }

        [UnityTest]
        public IEnumerator ChoquesFisicosRegistranTresImpactosYLaMasaPesadaSeRestaura()
        {
            Assert.That(negra.Body.mass,Is.EqualTo(blanca.Body.mass*3).Within(0.0001f));
            for(int i=1;i<=3;i++)
            {
                negra.ResetBall();blanca.ResetBall();
                Physics.SyncTransforms();
                // Deja terminar el contacto anterior antes de lanzar otra bola; espera al choque, no a un tiempo fijo.
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                blanca.Body.WakeUp();blanca.Body.linearVelocity=Vector3.forward*1.4f;
                float limite = Time.time + 2f;
                while(contador.Impactos < i && Time.time < limite) yield return new WaitForFixedUpdate();
                Assert.That(contador.Impactos,Is.EqualTo(i), "Blanca="+blanca.Body.position+" v="+blanca.Body.linearVelocity+
                    "; negra="+negra.Body.position+" v="+negra.Body.linearVelocity+" contador="+contador.enabled);
                yield return new WaitForSeconds(0.36f);
            }
            Assert.That(reto.ObjetivoHabilitado,Is.True);
            reto.gameObject.SetActive(false);
            Assert.That(negra.Body.mass,Is.EqualTo(0.13f).Within(0.0001f));
        }

        [UnityTest]
        public IEnumerator ReiniciarPracticaVuelveACerrarElObjetivo()
        {
            contador.RegistrarImpacto(blanca,1);
            reto.Reiniciar();
            Assert.That(contador.Impactos,Is.Zero);
            Assert.That(reto.objetivo.Bloqueada,Is.True);
            Assert.That(reto.tapaObjetivo.activeSelf,Is.True);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Limpiar(){Object.Destroy(root);yield return null;}
    }
}
