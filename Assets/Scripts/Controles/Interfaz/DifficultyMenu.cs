using QuestBilliards.Controles;
using QuestBilliards.Fisica;
using QuestBilliards.ReglasJuego;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace QuestBilliards.Controles.Interfaz
{
    [DefaultExecutionOrder(-300)]
    public sealed class DifficultyMenu : MenuBase
    {
        public BilliardsPlayerMode playerMode;
        public BilliardsInputReader inputs;
        public Transform head;
        public PocketDifficultyController table;
        public GestorNiveles niveles;
        public Material panelMaterial;
        public UITheme theme;
        public bool IsChoosing { get; private set; } = true;
        public int SelectedIndex { get; private set; }
        public int SelectedTableIndex { get; private set; }
        public bool IsSelectingTable { get; private set; } = true;
        private GameObject panel;
        private Transform contentParent;
        private GameObject content;
        private UnityEngine.UI.Button[] buttons;
        private bool previousTrigger;
        private bool navigationHeld;
        private bool previousBack;
        private readonly string[] labels = { "FACIL  -  troneras de 17 cm", "NORMAL  -  troneras de 15 cm", "DIFICIL  -  troneras de 13 cm" };
        private readonly string[] tableLabels = { "1. RECTANGULAR  -  6 troneras", "2. TRIANGULAR  -  3 troneras", "3. CIRCULAR  -  obstaculos",
            "4. ESTRELLA  -  5 troneras", "5. MINIGOLF  -  negra pesada" };

        // Carga el tema del menú y registra su apertura antes de habilitar el juego.
        private void Awake()
        {
            Application.runInBackground = true;
            if (niveles == null) niveles = GetComponent<GestorNiveles>();
            if (theme == null) theme = Resources.Load<UITheme>("UI/UITheme");
            if (theme == null) theme = ScriptableObject.CreateInstance<UITheme>();
            Open(MenuManager.GetOrCreate(playerMode));
        }

        // Construye el menú y marca la dificultad inicial.
        private void Start()
        {
            BuildMenu();
            Highlight();
        }

        // Crea el panel frente al visor con los textos y los tres botones de dificultad.
        private void BuildMenu()
        {
            var canvas = WorldSpaceUIHelper.CreateMenuCanvas("DifficultySelection", head, theme);
            panel = canvas.gameObject;
            contentParent = panel.transform;
            if (theme.menuBackingPrefab == null)
            {
                var frame = WorldSpaceUIHelper.CreateImage(panel.transform, "BrassFrame", theme.frame);
                WorldSpaceUIHelper.Stretch(frame.rectTransform);
                var background = WorldSpaceUIHelper.CreateImage(frame.transform, "WalnutPanel", theme.panel);
                WorldSpaceUIHelper.Stretch(background.rectTransform, 10f);
                contentParent = background.transform;
            }

            BuildPage();
        }

        // Se reutiliza el lienzo y su marco, cambiando únicamente el contenido de cada paso.
        private void BuildPage()
        {
            if (content != null) { content.SetActive(false); Destroy(content); }
            content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup));
            content.transform.SetParent(contentParent, false);
            var contentRect = (RectTransform)content.transform;
            contentRect.anchorMin = Vector2.zero;
            contentRect.anchorMax = Vector2.one;
            contentRect.offsetMin = new Vector2(48f, 38f);
            contentRect.offsetMax = new Vector2(-48f, -38f);
            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.spacing = IsSelectingTable ? 10f : 16f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            AddText(content.transform, "Title", "BILLAR VR", theme.titleSize, theme.title, 78f, true);
            AddText(content.transform, "Subtitle", IsSelectingTable ? "1. Elige tu mesa" : "2. Elige la dificultad", theme.subtitleSize, theme.text, 48f, false);
            AddText(content.transform, "Selection", IsSelectingTable ? "Puedes empezar en cualquiera de las cinco" : tableLabels[SelectedTableIndex], theme.captionSize, theme.text, 40f, false);
            buttons = new UnityEngine.UI.Button[IsSelectingTable ? tableLabels.Length : labels.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttons[i] = WorldSpaceUIHelper.CreateButton(content.transform, (IsSelectingTable ? "Table_" : "Difficulty_") + i,
                    IsSelectingTable ? tableLabels[i] : labels[i], theme,
                    () => { if (IsSelectingTable) SelectTable(index); else Choose((BilliardsDifficulty)index); });
                buttons[i].gameObject.AddComponent<LayoutElement>().preferredHeight = IsSelectingTable ? 66f : 90f;
            }
            if (!IsSelectingTable)
            {
                var volver = WorldSpaceUIHelper.CreateButton(content.transform, "BackToTables", "VOLVER A ELEGIR MESA", theme, BackToTables);
                volver.gameObject.AddComponent<LayoutElement>().preferredHeight = 60f;
            }
            AddText(content.transform, "Help", "Joystick arriba/abajo: elegir | Gatillo: confirmar\nSIM: Y/H y T | UNITY: mesa 1-5; dificultad 1-3\nX izquierdo / Escape: volver a las mesas", theme.captionSize, theme.text, 100f, false);
            Canvas.ForceUpdateCanvases();
            Highlight();
        }

        public void SelectTable(int index)
        {
            if (!IsChoosing || index < 0 || index >= tableLabels.Length) return;
            SelectedTableIndex = index;
            SelectedIndex = 0;
            IsSelectingTable = false;
            // Hay que soltar el gatillo entre los dos pasos para no confirmar por accidente.
            previousTrigger = true; navigationHeld = true; previousBack = true;
            if (panel != null) BuildPage();
        }

        public void BackToTables()
        {
            if (!IsChoosing || IsSelectingTable) return;
            IsSelectingTable = true; SelectedIndex = SelectedTableIndex;
            previousTrigger = true; navigationHeld = true;
            if (panel != null) BuildPage();
        }

        private void AddText(Transform parent, string name, string value, float size, Color color, float height, bool title)
        {
            var text = WorldSpaceUIHelper.CreateText(parent, name, value, size, color, title ? theme.titleFont : theme.bodyFont);
            text.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        }

        // Resalta la opción seleccionada.
        private void Highlight()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons == null || buttons[i] == null) continue;
                var colors = buttons[i].colors;
                colors.normalColor = i == SelectedIndex ? theme.buttonSelected : theme.button;
                buttons[i].colors = colors;
            }
            if (EventSystem.current != null && buttons[SelectedIndex] != null)
                EventSystem.current.SetSelectedGameObject(buttons[SelectedIndex].gameObject);
        }

        // Aplica la dificultad a la mesa y cierra el menú.
        public void Choose(BilliardsDifficulty level)
        {
            if (!IsChoosing) return;
            if (niveles != null) niveles.SeleccionarMesaInicial(SelectedTableIndex + 1, level);
            else if (SelectedTableIndex == 0) table.Apply(level);
            else throw new System.InvalidOperationException("Falta el gestor de niveles del menu.");
            SelectedIndex = (int)level;
            IsChoosing = false;
            Close();
        }

        protected override void OnMenuVisibilityChanged(bool visible)
        {
            if (visible)
            {
                previousTrigger = true;
                navigationHeld = true;
            }
            if (panel != null) panel.SetActive(visible);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (panel != null) Destroy(panel);
        }

        // Lee el joystick y el gatillo para navegar y confirmar la dificultad.
        private void Update()
        {
            if (!IsChoosing || !IsOpen) return;
            bool trigger = inputs != null && (inputs.Right.Trigger || inputs.Left.Trigger);
            bool back = inputs != null && inputs.Left.PrimaryButton;
            if (back && !previousBack && !IsSelectingTable) { previousBack = back; BackToTables(); return; }
            previousBack = back;
            float axis = inputs != null ? inputs.Right.Stick.y + inputs.Left.Stick.y : 0f;
            if (Mathf.Abs(axis) > 0.5f && !navigationHeld)
            {
                SelectedIndex = (SelectedIndex + (axis > 0f ? -1 : 1) + buttons.Length) % buttons.Length;
                Highlight();
            }
            navigationHeld = Mathf.Abs(axis) > 0.25f;
#if UNITY_EDITOR
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.escapeKey.wasPressedThisFrame && !IsSelectingTable) { BackToTables(); return; }
                if (keys.digit1Key.wasPressedThisFrame) { ConfirmIndex(0); return; }
                if (keys.digit2Key.wasPressedThisFrame) { ConfirmIndex(1); return; }
                if (keys.digit3Key.wasPressedThisFrame) { ConfirmIndex(2); return; }
                if (IsSelectingTable && keys.digit4Key.wasPressedThisFrame) { ConfirmIndex(3); return; }
                if (IsSelectingTable && keys.digit5Key.wasPressedThisFrame) { ConfirmIndex(4); return; }
                if (keys.enterKey.wasPressedThisFrame) { ConfirmIndex(SelectedIndex); return; }
            }
#endif
            if (trigger && !previousTrigger) { ConfirmIndex(SelectedIndex); previousTrigger = true; return; }
            previousTrigger = trigger;
        }

        private void ConfirmIndex(int index)
        {
            if (IsSelectingTable) SelectTable(index);
            else Choose((BilliardsDifficulty)index);
        }
    }
}
