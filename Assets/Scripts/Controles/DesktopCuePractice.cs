using QuestBilliards.Fisica;
using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace QuestBilliards.Controles
{
    // Control asistido compartido: mueve el taco; CueStrikeController resuelve el impacto.
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(CueGrabController), typeof(CueStrikeController))]
    public sealed class DesktopCuePractice : MonoBehaviour
    {
        public bool IsActive { get; private set; }
        public string Status { get; private set; }
        public bool IsAlignedWithWhite
        {
            get
            {
                if (white == null) return false;
                Vector3 tip = transform.position + transform.forward * 0.725f;
                Vector3 delta = white.transform.position - tip;
                return Vector3.Dot(delta, transform.forward) > 0 && delta.magnitude < 0.4f && Vector3.Cross(delta, transform.forward).magnitude < 0.003f;
            }
        }
        public bool IsStrokeInProgress
        {
            get
            {
                return IsActive && stroking;
            }
        }
        private CueGrabController grab;
        private BilliardBallBody white;
        private BilliardBallBody[] balls;
        private Quaternion dockRotation;
        private Vector3 dockPosition;
        private float yaw, charge, strokeTime, strokeCharge;
        private float elevation = 8f, elevationAxis;
        private bool charging, stroking, pendingRelease;
        private float aimAxis;
        private TextMesh label;
        private QuestBilliards.Controles.BilliardsInputDiagnostics diagnostics;
        private bool diagnosticsWasEnabled;
#if UNITY_EDITOR
        private InputSettings.BackgroundBehavior previousBackground;
        private InputSettings.EditorInputBehaviorInPlayMode previousRouting;
        private bool savedInputSettings;
#endif
        private bool previousPrimary, previousTrigger;
        private QuestBilliards.Controles.BilliardsPlayerMode playerMode;
        private bool previousAimMode, previousSeatedMode;
        private bool needsPreparation;
        private float stableTime;
        private CueTableConstraint tableConstraint;
        private CueStrikeController strike;
        private int lastAimSession = -1;
        public int CompletedStrokes { get; private set; }
        // Busca la blanca, el controlador del taco y las referencias del modo asistido.
        private void Start()
        {
            grab = GetComponent<CueGrabController>();
            tableConstraint = GetComponent<CueTableConstraint>(); strike = GetComponent<CueStrikeController>();
            playerMode = grab.playerMode;
#if UNITY_EDITOR
            previousBackground = InputSystem.settings.backgroundBehavior;
            previousRouting = InputSystem.settings.editorInputBehaviorInPlayMode;
            savedInputSettings = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            if (Keyboard.current != null) InputSystem.EnableDevice(Keyboard.current);
#endif
            diagnostics = FindFirstObjectByType<QuestBilliards.Controles.BilliardsInputDiagnostics>();
            diagnosticsWasEnabled = diagnostics != null && diagnostics.enabled;
            dockPosition = transform.position; dockRotation = transform.rotation;
            balls = FindObjectsByType<BilliardBallBody>(FindObjectsSortMode.None);
            foreach (var ball in balls) if (ball.isCueBall) white = ball;
            if (Camera.main != null)
            {
                var go = new GameObject("DesktopCueHelp");
                go.transform.SetParent(Camera.main.transform, false);
                go.transform.localPosition = new Vector3(0, -0.16f, 0.85f);
                label = go.AddComponent<TextMesh>(); label.anchor = TextAnchor.MiddleCenter;
                label.alignment = TextAlignment.Center; label.fontSize = 40; label.characterSize = 0.007f;
                label.color = Color.cyan;
            }
            SetActive(false);
        }
        // Entrega el control del taco al modo asistido o lo devuelve al agarre físico.
        private void SetActive(bool active)
        {
            IsActive = active && white != null;
            charging = stroking = pendingRelease = false; charge = 0;
            needsPreparation = IsActive; stableTime = 0;
            grab.enabled = !IsActive;
            if (diagnostics != null) diagnostics.enabled = !IsActive && diagnosticsWasEnabled;
            if (grab.statusLabel != null) grab.statusLabel.gameObject.SetActive(!IsActive);
            if (!IsActive) transform.SetPositionAndRotation(dockPosition, dockRotation);
        }
        // Comprueba si la blanca está disponible y las bolas activas están casi quietas.
        private bool BallsStopped()
        {
            if (white == null || white.IsPocketed) return false;
            foreach (var b in balls)
                if (b != null && b.gameObject.activeInHierarchy && !b.EnReposo) return false;
            return true;
        }
        // Lee el apuntado y el gatillo. Soltar el gatillo tras cargar deja listo el avance del taco.
        private void Update()
        {
#if UNITY_EDITOR
            var keys = Keyboard.current;
#endif
            bool xrPrimary = grab.inputs != null && (grab.inputs.Left.PrimaryButton || grab.inputs.Right.PrimaryButton);
            bool xrTrigger = grab.inputs != null && grab.inputs.Right.Connected && grab.inputs.Right.Trigger;
            bool primaryPressed = xrPrimary && !previousPrimary;
            bool triggerPressed = xrTrigger && !previousTrigger;
            previousPrimary = xrPrimary; previousTrigger = xrTrigger;
            if (label != null) label.gameObject.SetActive(playerMode == null || !playerMode.ControlsLocked);
            if (playerMode != null && playerMode.ControlsLocked) { CancelStroke(); return; }
            bool assistedWanted = playerMode != null && playerMode.IsSeated;
            if (playerMode != null)
            {
                if (playerMode.IsAiming != previousAimMode || playerMode.IsSeated != previousSeatedMode) SetActive(playerMode.IsAiming && assistedWanted);
                previousSeatedMode = playerMode.IsSeated;
                previousAimMode = playerMode.IsAiming;
                if (playerMode.IsAiming && lastAimSession != playerMode.AimSessionVersion)
                {
                    Vector3 direction = playerMode.AimEntryDirection;
                    yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                    elevation = 8f; needsPreparation = true; stableTime = 0;
                    lastAimSession = playerMode.AimSessionVersion;
                }
#if UNITY_EDITOR
                if (keys != null && keys.f2Key.wasPressedThisFrame && playerMode.IsAiming) SetActive(!IsActive);
#endif
            }
#if UNITY_EDITOR
            else if ((keys != null && keys.f2Key.wasPressedThisFrame) || primaryPressed) SetActive(!IsActive);
#endif
            // A real/simulated grip always gives the cue back to tracked hands.
            if (IsActive && grab.inputs != null)
            {
                var dominant = grab.leftHandDominant ? grab.inputs.Left : grab.inputs.Right;
                if (dominant.Tracked && dominant.Grip && (playerMode == null || !playerMode.IsSeated)) SetActive(false);
            }
            if (IsActive && grab.inputs != null && !grab.inputs.Right.Connected) { CancelStroke(); aimAxis = elevationAxis = 0; return; }
            if (!IsActive) { if (label != null) label.text = "X izquierdo: movimiento / apuntado\nB derecho: modo sentado / movimiento fisico"; return; }
            float stick = grab.inputs != null ? grab.inputs.Right.Stick.x : 0;
#if UNITY_EDITOR
            float keyboardAim = keys != null ? (keys.lKey.isPressed ? 1 : 0) - (keys.jKey.isPressed ? 1 : 0) : 0;
#else
            float keyboardAim = 0;
#endif
            aimAxis = Mathf.Abs(stick) > 0.18f ? ControlPreciso.Eje(stick) : keyboardAim;
            float vertical = grab.inputs != null ? grab.inputs.Right.Stick.y : 0;
#if UNITY_EDITOR
            float keyboardVertical = keys != null ? (keys.iKey.isPressed ? 1 : 0) - (keys.kKey.isPressed ? 1 : 0) : 0;
#else
            float keyboardVertical = 0;
#endif
            elevationAxis = Mathf.Abs(vertical) > 0.18f ? ControlPreciso.Eje(vertical) : keyboardVertical;
#if UNITY_EDITOR
            if (keys != null && keys.backspaceKey.wasPressedThisFrame)
            {
                var reto = FindFirstObjectByType<QuestBilliards.ReglasJuego.RetoMinigolf>();
                foreach (var b in balls) if (b != null && b.Body != null && (reto == null || b.isCueBall || b.ballNumber == 8)) b.ResetBall();
                if (reto != null) reto.Reiniciar();
                charging = stroking = pendingRelease = false; charge = 0;
                needsPreparation = true; stableTime = 0;
            }
            bool spaceHeld = keys != null && keys.spaceKey.isPressed;
            bool spacePressed = keys != null && keys.spaceKey.wasPressedThisFrame;
#else
            bool spaceHeld = false, spacePressed = false;
#endif
            if (!stroking && !needsPreparation && (spacePressed || triggerPressed) && BallsStopped() && (playerMode == null || !playerMode.IsViewTransitioning) && TryAlignRestPose(false)) { charging = true; charge = 0; }
            if (charging && !spaceHeld && !xrTrigger) { pendingRelease = true; charging = false; }
            Status = stroking ? "GOLPE" : charging ? $"FUERZA {charge / 0.22f:P0}" : !BallsStopped() ? "ESPERA A QUE PAREN LAS BOLAS" : needsPreparation || !IsAlignedWithWhite || playerMode != null && playerMode.IsViewTransitioning ? "ALINEANDO CON LA BLANCA" : "LISTO";
            if (label != null) label.text = "GOLPE ASISTIDO: " + Status + $" | ANGULO {elevation:F0} grados\nJoystick derecho: apuntar | Gatillo derecho: cargar y soltar";
        }
        // Carga o mueve el taco a intervalos de física. El impacto se resuelve en CueStrikeController.
        private void FixedUpdate()
        {
            if (!IsActive || white == null) return;
            if (playerMode != null && playerMode.ControlsLocked) { CancelStroke(); return; }
            if (!needsPreparation && !stroking && !charging && !pendingRelease && BallsStopped() && !IsAlignedWithWhite)
            { needsPreparation = true; stableTime = 0; }
            if (needsPreparation && !stroking && !charging && !pendingRelease)
            {
                stableTime = BallsStopped() ? stableTime + Time.fixedDeltaTime : 0;
                if (stableTime >= 0.25f && TryAlignRestPose(true)) needsPreparation = false;
                return;
            }
            if (!stroking && !charging && !pendingRelease)
            {
                yaw += aimAxis * 20f * Time.fixedDeltaTime;
                elevation = Mathf.Clamp(elevation + elevationAxis * 12f * Time.fixedDeltaTime, 0, 75);
                if ((Mathf.Abs(aimAxis) > 0.01f || Mathf.Abs(elevationAxis) > 0.01f) && BallsStopped())
                { if (!TryAlignRestPose(true)) { needsPreparation = true; stableTime = 0; return; } }
            }
            if (charging) charge = Mathf.Min(0.22f, charge + Time.fixedDeltaTime * 0.18f);
            if (pendingRelease) { pendingRelease = false; stroking = true; strokeTime = 0; strokeCharge = charge; }
            Vector3 direction = Quaternion.Euler(elevation, yaw, 0) * Vector3.forward;
            float behind = 0.085f + charge;
            // Lock the aiming point for the entire stroke so the cue doesn't chase a moving ball.
            if (stroking)
            {
                strokeTime += Time.fixedDeltaTime;
                behind = Mathf.Lerp(0.085f + strokeCharge, -0.045f, Mathf.Clamp01(strokeTime / Mathf.Lerp(0.45f, 0.12f, strokeCharge / 0.22f)));
                if (strokeTime >= Mathf.Lerp(0.45f, 0.12f, strokeCharge / 0.22f)) { stroking = false; charge = 0; CompletedStrokes++; needsPreparation = true; stableTime = 0; }
            }
            if (!stroking && !charging && !pendingRelease && strokeTime == 0 && BallsStopped()) aimPoint = white.transform.position;
            if (charging) aimPoint = white.transform.position;
            transform.SetPositionAndRotation(aimPoint - direction * (0.725f + behind), Quaternion.LookRotation(direction));
            if (!stroking && strokeTime > 0) strokeTime = 0;
        }
        // Busca una posición alineada con la blanca y espacio para retirar el taco.
        private bool TryAlignRestPose(bool refreshView)
        {
            if (white == null || !BallsStopped()) return false;
            aimPoint = white.transform.position;
            for (float angle = elevation; angle <= 75.01f; angle += 2f)
            {
                Quaternion rotation = Quaternion.Euler(angle, yaw, 0);
                Vector3 direction = rotation * Vector3.forward;
                Vector3 position = aimPoint - direction * (0.725f + 0.085f);
                Vector3 withdrawn = aimPoint - direction * (0.725f + 0.085f + 0.22f);
                if (tableConstraint != null && !tableConstraint.IsPoseFree(withdrawn, rotation)) continue;
                if (tableConstraint != null && !tableConstraint.TryPlaceAtRest(position, rotation)) continue;
                if (tableConstraint == null) transform.SetPositionAndRotation(position, rotation);
                elevation = angle; charge = 0;
                if (strike != null) strike.ResetStrokeHistory();
                if (refreshView && playerMode != null) playerMode.RefreshAimingView(direction);
                return IsAlignedWithWhite;
            }
            return false;
        }
        // Cancela la carga o el golpe en curso y obliga a preparar otro tiro.
        private void CancelStroke()
        {
            charging = stroking = pendingRelease = false; charge = strokeTime = 0;
            needsPreparation = true; stableTime = 0;
            if (strike != null) strike.ResetStrokeHistory();
        }
        private Vector3 aimPoint;
        private void OnDisable()
        {
            IsActive = false;
#if UNITY_EDITOR
            if (savedInputSettings)
            {
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousRouting;
            }
#endif
            if (diagnostics != null) diagnostics.enabled = diagnosticsWasEnabled;
            if (grab != null) { grab.enabled = true; if (grab.statusLabel != null) grab.statusLabel.gameObject.SetActive(true); }
            if (label != null) Destroy(label.gameObject);
        }
    }
}
