using System.Collections;
using NUnit.Framework;
using QuestBilliards.Controles;
using QuestBilliards.Fisica;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace QuestBilliards.Tests.PlayMode
{
    public sealed class ReposoBolasTests
    {
        private GameObject root;
        private Mesh mesh;
        private PhysicsMaterial material;

        [SetUp]
        public void Preparar()
        {
            root = new GameObject("PruebaReposo");
            var mesa = root.AddComponent<MesaNivel>();
            mesh = new Mesh();
            mesh.vertices = new[] { new Vector3(-3,0,-3),new Vector3(-3,0,3),new Vector3(3,0,-3),new Vector3(3,0,3) };
            mesh.triangles = new[] {0,1,2,2,1,3}; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            mesa.superficie = root.AddComponent<MeshCollider>(); mesa.superficie.sharedMesh = mesh;
            material = new PhysicsMaterial { dynamicFriction = 0.1f, staticFriction = 0.15f, bounciness = 0,
                bounceCombine = PhysicsMaterialCombine.Minimum };
            mesa.superficie.sharedMaterial = material;
        }

        private BilliardBallBody Bola(Vector3 position)
        {
            var go = new GameObject("Bola"); go.transform.SetParent(root.transform); go.transform.position = position;
            var esfera = go.AddComponent<SphereCollider>(); esfera.radius = PocketTrigger.BallRadius; esfera.sharedMaterial = material;
            return go.AddComponent<BilliardBallBody>();
        }

        [TestCase(0f, 0f)]
        [TestCase(0.18f, 0f)]
        [TestCase(0.59f, 0.25f)]
        [TestCase(-0.59f, -0.25f)]
        [TestCase(1f, 1f)]
        public void JoystickPermiteAjusteFino(float entrada, float esperado)
        { Assert.That(ControlPreciso.Eje(entrada), Is.EqualTo(esperado).Within(0.0001f)); }

        [UnityTest]
        public IEnumerator RodaduraTerminaYPermaneceEstable()
        {
            var bola = Bola(Vector3.up * PocketTrigger.BallRadius);
            bola.Body.linearVelocity = Vector3.right * 0.4f;
            bola.Body.angularVelocity = Vector3.back * (0.4f / PocketTrigger.BallRadius);
            yield return new WaitForSeconds(5f);
            Assert.That(bola.EnReposo, Is.True);
            Vector3 posicion = bola.Body.position;
            yield return new WaitForSeconds(1f);
            Assert.That(Vector3.Distance(bola.Body.position, posicion), Is.LessThan(0.00001f));
            bola.Body.WakeUp(); bola.Body.AddForce(Vector3.right * 0.4f, ForceMode.VelocityChange);
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            Assert.That(bola.EnReposo, Is.False, "Un nuevo tiro debe despertar la bola");
            Assert.That(bola.Body.linearVelocity.x, Is.GreaterThan(0.1f));
        }

        [UnityTest]
        public IEnumerator GiroResidualTambienSeDetiene()
        {
            var bola = Bola(Vector3.up * PocketTrigger.BallRadius);
            bola.Body.angularVelocity = Vector3.up * 2f;
            yield return new WaitForSeconds(2f);
            Assert.That(bola.EnReposo, Is.True);
        }

        [UnityTest]
        public IEnumerator BolaEnAireNoRecibeResistenciaDelPano()
        {
            var bola = Bola(Vector3.up * 2f);
            bola.Body.useGravity = false; bola.Body.sleepThreshold = 0f;
            bola.Body.linearDamping = 0; bola.Body.angularDamping = 0;
            bola.Body.linearVelocity = Vector3.right * 0.004f;
            bola.Body.angularVelocity = Vector3.up * 0.1f;
            yield return new WaitForSeconds(0.5f);
            Assert.That(bola.Body.linearVelocity.x, Is.EqualTo(0.004f).Within(0.0001f));
            Assert.That(bola.Body.angularVelocity.y, Is.EqualTo(0.1f).Within(0.0001f));
            Assert.That(bola.EnReposo, Is.False);
        }

        [UnityTest]
        public IEnumerator ChoqueDespiertaBolaDormida()
        {
            var objetivo = Bola(Vector3.up * PocketTrigger.BallRadius);
            yield return new WaitForSeconds(1f);
            Assert.That(objetivo.EnReposo, Is.True);
            var entrada = Bola(new Vector3(-0.3f, PocketTrigger.BallRadius, 0));
            entrada.Body.linearVelocity = Vector3.right;
            yield return new WaitForSeconds(0.5f);
            Assert.That(objetivo.Body.position.x, Is.GreaterThan(0.01f));
        }

        [UnityTest]
        public IEnumerator ReposoFuncionaEnMesasTriangularYCircular()
        {
#if UNITY_EDITOR
            foreach (string nombre in new[] {"MesaTriangular_Easy", "MesaCircular_Easy"})
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/MesasNiveles/" + nombre + ".prefab");
                var mesa = Object.Instantiate(prefab, new Vector3(8,0,0), Quaternion.identity);
                mesa.transform.SetParent(root.transform);
                var bola = Bola(new Vector3(8,0.808575f,-0.25f));
                bola.Body.linearVelocity = Vector3.forward * 0.25f;
                yield return new WaitForSeconds(4f);
                Assert.That(bola.EnReposo, Is.True, nombre);
                Assert.That(bola.Body.position.y, Is.EqualTo(0.808575f).Within(0.002f));
                Object.Destroy(bola.gameObject); Object.Destroy(mesa); yield return null;
            }
#else
            yield return null;
#endif
        }

        [UnityTearDown]
        public IEnumerator Limpiar()
        {
            Object.Destroy(root); Object.Destroy(mesh); Object.Destroy(material); yield return null;
        }
    }
}
