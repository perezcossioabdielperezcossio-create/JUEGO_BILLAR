using UnityEngine;
using System.Collections;

namespace QuestBilliards.Fisica
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class BilliardBallBody : MonoBehaviour
    {
        public bool isCueBall;
        public int ballNumber;
        public float mass = 0.13f;
        public float rollingDamping = 0.07f;
        public float spinDamping = 0.045f;
        [Header("Rodadura y reposo sobre el paño")]
        [Min(0f)] public float rollingResistance = 0.14f;
        [Min(0f)] public float restSpeed = 0.008f;
        [Min(0f)] public float restAngularSpeed = 0.3f;
        [Min(0f)] public float restDelay = 0.3f;
        private float slowTime;
        private float lastClothContact = float.NegativeInfinity;
        private Collider supportingCloth;
        public bool EnReposo => IsPocketed || (Body != null && Body.IsSleeping());
        public bool IsPocketed { get; private set; }
        public bool NeedsPlacement { get; private set; }
        public Rigidbody Body { get; private set; }
        // La física anuncia la caída; ReglasPartida decide si cambia el resultado.
        public event System.Action<BilliardBallBody> Pocketed;
        private Vector3 initialPosition;
        private Quaternion initialRotation;
        private Vector3 previousPhysicsPosition, pocketSinkCenter;
        private QuestBilliards.Fisica.PocketTrigger[] pockets;
        // Configura masa y movimiento de la bola y guarda su posición inicial.
        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.mass = mass;
            Body.linearDamping = rollingDamping;
            Body.angularDamping = spinDamping;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.maxAngularVelocity = 100f;
            Body.sleepThreshold = 0.0001f;
            Body.solverIterations = 8;
            Body.solverVelocityIterations = 4;
            initialPosition = transform.position;
            initialRotation = transform.rotation;
            previousPhysicsPosition = initialPosition;
        }
        // Busca las troneras que se consultarán durante el movimiento.
        private void Start() { RefreshPockets(); }
        public void RefreshPockets() { pockets = FindObjectsByType<PocketTrigger>(FindObjectsSortMode.None); }
        // Cada nivel tiene su propia formación; también será el punto del reinicio de práctica.
        public void DefinirInicio(Vector3 position)
        {
            initialPosition = position; initialRotation = Quaternion.identity;
            ResetBall();
        }
        // Revisa el paso de la bola por las troneras y detecta si cae fuera de la mesa.
        private void FixedUpdate()
        {
            if (!IsPocketed && pockets != null)
            {
                foreach (var pocket in pockets)
                {
                    if (pocket == null) continue;
                    bool handled = isCueBall
                        ? pocket.TryReboundCueBall(this, previousPhysicsPosition, Body.position)
                        : pocket.TryCaptureMotion(this, previousPhysicsPosition, Body.position);
                    if (handled) break;
                }
            }
            previousPhysicsPosition = Body.position;
            if (!IsPocketed && Body.position.y < -1f)
            {
                if (isCueBall) TryPocket(); else ResetBall();
            }
            UpdateClothMotion();
        }

        // Solo un contacto real con el paño permite frenar o forzar el reposo.
        private void OnCollisionEnter(Collision collision) { RecordClothContact(collision); }
        private void OnCollisionStay(Collision collision) { RecordClothContact(collision); }
        private void RecordClothContact(Collision collision)
        {
            var collider = collision.collider;
            var original = collider.GetComponentInParent<PocketDifficultyController>();
            var level = collider.GetComponentInParent<MesaNivel>();
            if (!(original != null && original.surfaceCollider == collider) &&
                !(level != null && level.superficie == collider) && collider.GetComponent<SuperficieRodadura>() == null) return;
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y < 0.8f) continue;
                supportingCloth = collider;
                lastClothContact = Time.fixedTime;
                return;
            }
        }

        private void UpdateClothMotion()
        {
            if (IsPocketed || Body.isKinematic || Body.IsSleeping()) { slowTime = 0f; return; }
            bool onCloth = supportingCloth != null && supportingCloth.enabled && supportingCloth.gameObject.activeInHierarchy &&
                Time.fixedTime - lastClothContact <= Time.fixedDeltaTime * 1.5f;
            if (!onCloth) { slowTime = 0f; return; }

            // Resistencia de rodadura aproximada, separada del rozamiento de deslizamiento del material.
            // Nunca se aplica a una bola en vuelo ni se escribe sobre un Rigidbody dormido.
            float step = rollingResistance * Time.fixedDeltaTime;
            Vector3 horizontal = Vector3.ProjectOnPlane(Body.linearVelocity, Vector3.up);
            Body.linearVelocity += Vector3.MoveTowards(horizontal, Vector3.zero, step) - horizontal;
            Body.angularVelocity = Vector3.MoveTowards(Body.angularVelocity, Vector3.zero, step / PocketTrigger.BallRadius);
            bool slow = Body.linearVelocity.sqrMagnitude < restSpeed * restSpeed &&
                Body.angularVelocity.sqrMagnitude < restAngularSpeed * restAngularSpeed;
            slowTime = slow ? slowTime + Time.fixedDeltaTime : 0f;
            if (slowTime < restDelay) return;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.Sleep();
            slowTime = 0f;
        }
        // Devuelve la bola a su posición inicial, reactiva sus colisiones y borra su velocidad.
        public void ResetBall()
        {
            StopAllCoroutines();
            gameObject.SetActive(true);
            IsPocketed = false;
            NeedsPlacement = false;
            slowTime = 0f; supportingCloth = null; lastClothContact = float.NegativeInfinity;
            if (Body == null) Body = GetComponent<Rigidbody>();
            Body.isKinematic = false; Body.useGravity = true; Body.detectCollisions = true;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.position = initialPosition;
            Body.rotation = initialRotation;
            previousPhysicsPosition = initialPosition;
            // Permite que gravedad y contactos validen el apoyo, incluso al cambiar de mesa.
            Body.WakeUp();
            var trail = GetComponent<TrailRenderer>(); if (trail != null) trail.Clear();
        }
        // Inicia la recuperación desde la posición actual cuando la bola cae fuera del juego.
        public bool TryPocket()
        {
            return BeginPocket(Body != null ? Body.position : transform.position);
        }
        // Inicia la caída de una bola de color hacia el centro de su tronera.
        public bool TryPocketAt(Vector3 center) { return !isCueBall && BeginPocket(center); }
        // Detiene la física de la bola para iniciar la animación de caída.
        private bool BeginPocket(Vector3 center)
        {
            if (IsPocketed || Body == null) return false;
            IsPocketed = true;
            pocketSinkCenter = center;
            Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            Body.isKinematic = true; Body.detectCollisions = false;
            StartCoroutine(Sink());
            Pocketed?.Invoke(this);
            return true;
        }
        // Anima la caída. Oculta las bolas de color y deja la blanca lista para reponer cuando las demás se detienen.
        private IEnumerator Sink()
        {
            Vector3 from = Body.position;
            Vector3 destination = new Vector3(pocketSinkCenter.x, from.y - 0.28f, pocketSinkCenter.z);
            for (float t = 0; t < 0.3f; t += Time.deltaTime)
            { Body.position = Vector3.Lerp(from, destination, Mathf.Clamp01(t / 0.3f)); yield return null; }
            if (!isCueBall) { gameObject.SetActive(false); yield break; }
            yield return new WaitForSeconds(0.6f);
            bool moving;
            do
            {
                moving = false;
                foreach (var ball in FindObjectsByType<BilliardBallBody>(FindObjectsSortMode.None))
                    if (!ball.EnReposo) moving = true;
                if (moving) yield return new WaitForSeconds(0.2f);
            } while (moving);
            NeedsPlacement = true;
        }
        // Repone la blanca en la posición que validó el controlador de recolocación.
        public bool PlaceCueBall(Vector3 position)
        {
            if (!isCueBall || !NeedsPlacement) return false;
            ResetBall(); Body.position = position; transform.position = position;
            previousPhysicsPosition = position;
            return true;
        }
    }
}
