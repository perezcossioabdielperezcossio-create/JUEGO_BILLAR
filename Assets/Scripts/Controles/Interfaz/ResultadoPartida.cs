using QuestBilliards.ReglasJuego;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuestBilliards.Controles.Interfaz
{
    public sealed class ResultadoPartida : MonoBehaviour
    {
        public ReglasPartida reglas;
        public BilliardsInputReader inputs;
        public Transform head;
        private TextMesh mensaje;
        private bool gatilloAnterior;

        // Muestra el resultado frente al visor cuando las reglas anuncian el fin.
        private void Start()
        {
            if (reglas == null || head == null) return;
            var panel = new GameObject("ResultadoPartida");
            panel.transform.SetParent(head, false);
            panel.transform.localPosition = new Vector3(0f, 0f, 0.85f);
            mensaje = panel.AddComponent<TextMesh>();
            mensaje.anchor = TextAnchor.MiddleCenter;
            mensaje.alignment = TextAlignment.Center;
            mensaje.characterSize = 0.009f;
            mensaje.fontSize = 48;
            mensaje.color = Color.yellow;
            mensaje.text = "";
            panel.SetActive(false);
            reglas.PartidaTerminada += MostrarResultado;
            if (reglas.HaTerminado) MostrarResultado();
        }

        private void MostrarResultado()
        {
            if (mensaje != null)
            {
                mensaje.text = reglas.Victoria ? "GANASTE\nMesa final completada\nGatillo derecho: nueva partida" : "PERDISTE\nLa negra debe entrar al final\nGatillo derecho: nueva partida";
                mensaje.gameObject.SetActive(true);
            }
            // Hay que soltar el gatillo antes de solicitar una partida nueva.
            gatilloAnterior = true;
        }

        private void Update()
        {
            if (reglas == null || !reglas.HaTerminado || mensaje == null) return;
            bool gatillo = inputs != null && inputs.Right.Trigger;
            bool reiniciar = gatillo && !gatilloAnterior;
            gatilloAnterior = gatillo;
#if UNITY_EDITOR
            reiniciar |= UnityEngine.InputSystem.Keyboard.current != null &&
                         UnityEngine.InputSystem.Keyboard.current.enterKey.wasPressedThisFrame;
#endif
            if (reiniciar) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void OnDestroy()
        {
            if (reglas != null) reglas.PartidaTerminada -= MostrarResultado;
            if (mensaje != null) Destroy(mensaje.gameObject);
        }
    }
}
