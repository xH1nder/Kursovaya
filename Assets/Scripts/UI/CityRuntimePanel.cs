using System;
using CityGeneration.Core;
using CityGeneration.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CityGeneration.UI
{
    /// <summary>
    /// Runtime control panel. It edits a clone of the selected preset in Play Mode,
    /// so source CityParameters assets are never overwritten by UI experiments.
    /// </summary>
    public sealed class CityRuntimePanel : MonoBehaviour
    {
        private static readonly Color PanelColor = new Color(0.035f, 0.05f, 0.075f, 0.94f);
        private static readonly Color AccentColor = new Color(0.20f, 0.72f, 0.53f, 1f);
        private static readonly Color TextColor = new Color(0.91f, 0.95f, 0.98f, 1f);

        [SerializeField] private CityGenerator generator;
        [SerializeField] private CityParameters[] presets = Array.Empty<CityParameters>();
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Canvas canvas;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Dropdown presetDropdown;
        [SerializeField] private InputField seedInput;
        [SerializeField] private Slider widthSlider;
        [SerializeField] private Slider heightSlider;
        [SerializeField] private Slider blockSizeSlider;
        [SerializeField] private Slider roadSkipSlider;
        [SerializeField] private Slider buildingDensitySlider;
        [SerializeField] private Slider treeDensitySlider;
        [SerializeField] private Slider lampSpacingSlider;
        [SerializeField] private InputField widthInput;
        [SerializeField] private InputField heightInput;
        [SerializeField] private Text blockSizeValue;
        [SerializeField] private Text roadSkipValue;
        [SerializeField] private Text buildingDensityValue;
        [SerializeField] private Text treeDensityValue;
        [SerializeField] private Text lampSpacingValue;
        [SerializeField] private Text statusText;
        [SerializeField] private int selectedPresetIndex = 1;

        private CityParameters editableParameters;
        private bool ownsParameters;

        public bool IsReady => generator != null && canvas != null && seedInput != null &&
                               widthSlider != null && widthInput != null && heightInput != null &&
                               presetDropdown != null && statusText != null;
        public int PresetCount => presets.Length;
        public CityParameters EditableParameters => editableParameters;
        public Canvas Canvas => canvas;
        public InputField WidthInput => widthInput;
        public InputField HeightInput => heightInput;
        public bool IsInterfaceVisible => canvas != null ? canvas.gameObject.activeSelf :
            panelRoot != null && panelRoot.activeSelf;

        private void Awake()
        {
            if (generator == null)
                generator = UnityEngine.Object.FindFirstObjectByType<CityGenerator>();
            if (generator == null || generator.Parameters == null)
                return;
            if (worldCamera == null)
                worldCamera = Camera.main;

            SetParameters(generator.Parameters, true);
            if (canvas == null || widthInput == null || heightInput == null)
                RebuildInterface();
            else
            {
                SetupCanvasCamera();
                RefreshControls();
            }
            BindEvents();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
                SetInterfaceVisible(!IsInterfaceVisible);
        }

        private void OnDestroy()
        {
            if (!ownsParameters || editableParameters == null)
                return;
            if (Application.isPlaying)
                Destroy(editableParameters);
            else
                DestroyImmediate(editableParameters);
        }

        public void Configure(CityGenerator targetGenerator, CityParameters[] availablePresets, Camera camera)
        {
            generator = targetGenerator ?? throw new ArgumentNullException(nameof(targetGenerator));
            presets = availablePresets ?? Array.Empty<CityParameters>();
            worldCamera = camera;
            SetParameters(generator.Parameters, false);
            selectedPresetIndex = presets.Length > 1 ? 1 : 0;
        }

        public void BuildInterface()
        {
            if (generator == null)
                throw new InvalidOperationException("Assign CityGenerator before building the runtime panel.");
            if (generator.Parameters == null)
                throw new InvalidOperationException("Assign CityParameters before building the runtime panel.");
            if (editableParameters == null)
                editableParameters = generator.Parameters;
            if (canvas != null)
            {
                RefreshControls();
                BindEvents();
                return;
            }

            CreateCanvas();
            panelRoot = CreateImage("Control Panel", canvas.transform, new Vector2(18f, -18f),
                new Vector2(350f, 650f), PanelColor);
            CreateText("Title", panelRoot.transform, "ГЕНЕРАТОР ГОРОДА", 24,
                new Vector2(18f, -14f), new Vector2(315f, 34f), TextAnchor.MiddleLeft, FontStyle.Bold);
            CreateText("Subtitle", panelRoot.transform, "Настройки применяются при Generate", 13,
                new Vector2(18f, -48f), new Vector2(315f, 24f), TextAnchor.MiddleLeft);

            CreateText("Preset Label", panelRoot.transform, "Пресет", 15,
                new Vector2(18f, -80f), new Vector2(315f, 22f), TextAnchor.MiddleLeft);
            presetDropdown = CreateDropdown("Preset", panelRoot.transform, new Vector2(18f, -104f),
                new Vector2(314f, 32f));

            CreateText("Seed Label", panelRoot.transform, "Seed", 15,
                new Vector2(18f, -148f), new Vector2(100f, 28f), TextAnchor.MiddleLeft);
            seedInput = CreateInput("Seed", panelRoot.transform, new Vector2(142f, -146f),
                new Vector2(190f, 32f));

            widthSlider = CreateDimensionSlider("Width", "Ширина", panelRoot.transform, 188f,
                8f, 96f, out widthInput);
            heightSlider = CreateDimensionSlider("Height", "Длина", panelRoot.transform, 240f,
                8f, 96f, out heightInput);
            blockSizeSlider = CreateSlider("Block Size", "Размер квартала", panelRoot.transform, 292f,
                2f, 12f, true, out blockSizeValue);
            roadSkipSlider = CreateSlider("Road Skip", "Пропуск дорог", panelRoot.transform, 344f,
                0f, 0.5f, false, out roadSkipValue);
            buildingDensitySlider = CreateSlider("Building Density", "Плотность застройки",
                panelRoot.transform, 396f, 0f, 1f, false, out buildingDensityValue);
            treeDensitySlider = CreateSlider("Tree Density", "Плотность деревьев", panelRoot.transform,
                448f, 0f, 1f, false, out treeDensityValue);
            lampSpacingSlider = CreateSlider("Lamp Spacing", "Шаг фонарей", panelRoot.transform,
                500f, 1f, 10f, true, out lampSpacingValue);

            var generateButton = CreateButton("Generate", "Generate", panelRoot.transform,
                new Vector2(18f, -550f), new Vector2(100f, 34f), AccentColor);
            var randomButton = CreateButton("Random Seed", "Random Seed", panelRoot.transform,
                new Vector2(125f, -550f), new Vector2(120f, 34f), new Color(0.15f, 0.36f, 0.52f, 1f));
            var clearButton = CreateButton("Clear", "Clear", panelRoot.transform,
                new Vector2(252f, -550f), new Vector2(80f, 34f), new Color(0.48f, 0.20f, 0.20f, 1f));

            statusText = CreateText("Status", panelRoot.transform, string.Empty, 13,
                new Vector2(18f, -596f), new Vector2(314f, 42f), TextAnchor.UpperLeft);
            statusText.horizontalOverflow = HorizontalWrapMode.Wrap;
            statusText.verticalOverflow = VerticalWrapMode.Overflow;

            generateButton.name = "Generate Button";
            randomButton.name = "Random Seed Button";
            clearButton.name = "Clear Button";
            CreateCameraHint();
            EnsureEventSystem();
            RefreshControls();
            BindEvents();
        }

        public void RegenerateCity()
        {
            ApplyControlsToParameters();
            var data = generator.Generate();
            if (worldCamera == null)
                worldCamera = Camera.main;
            if (worldCamera != null)
            {
                var orbitCamera = worldCamera.GetComponent<CityOrbitCamera>();
                if (orbitCamera != null)
                    orbitCamera.FrameCity(data);
            }
            SetStatus($"Готово: {data.Width} × {data.Height}  |  Seed {data.Seed}\n" +
                      $"Дорог: {CountCells(data, CellType.Road)}  |  Зданий: {CountCells(data, CellType.Building)}");
        }

        public void RandomizeSeed()
        {
            if (editableParameters == null)
                return;
            editableParameters.Seed = new System.Random().Next(0, 1000000);
            RefreshControls();
        }

        public void SelectPreset(int index)
        {
            if (index < 0 || index >= presets.Length || presets[index] == null)
                return;
            selectedPresetIndex = index;
            SetParameters(presets[index], true);
            RefreshControls();
            SetStatus($"Выбран пресет: {GetPresetLabel(presets[index])}\nНажмите Generate для применения.");
        }

        public void ClearCity()
        {
            generator.Clear();
            SetStatus("Город очищен. Нажмите Generate для восстановления.");
        }

        public void SetStatus(string message)
        {
            if (statusText != null)
                statusText.text = message;
        }

        public void RebuildInterface()
        {
            if (canvas != null)
            {
                var oldCanvas = canvas.gameObject;
                canvas = null;
                if (Application.isPlaying)
                    Destroy(oldCanvas);
                else
                    DestroyImmediate(oldCanvas);
            }
            BuildInterface();
        }

        public void SetInterfaceVisible(bool visible)
        {
            if (canvas != null)
                canvas.gameObject.SetActive(visible);
            else if (panelRoot != null)
                panelRoot.SetActive(visible);
        }

        public void ApplyControlsToParameters()
        {
            if (editableParameters == null)
                throw new InvalidOperationException("Runtime parameters are not initialized.");

            if (int.TryParse(seedInput.text, out var seed))
                editableParameters.Seed = seed;
            var width = CommitDimensionInputs();
            editableParameters.Width = Mathf.Max(1, width.x);
            editableParameters.Height = Mathf.Max(1, width.y);
            editableParameters.BlockSize = Mathf.RoundToInt(blockSizeSlider.value);
            editableParameters.RoadSkipChance = roadSkipSlider.value;
            editableParameters.BuildingDensity = buildingDensitySlider.value;
            editableParameters.TreeDensity = treeDensitySlider.value;
            editableParameters.LampSpacing = Mathf.RoundToInt(lampSpacingSlider.value);
            editableParameters.Validate();
            generator.Parameters = editableParameters;
            RefreshControls();
        }

        private Vector2Int CommitDimensionInputs()
        {
            var width = ReadDimension(widthInput, editableParameters.Width);
            var height = ReadDimension(heightInput, editableParameters.Height);
            widthInput.SetTextWithoutNotify(width.ToString());
            heightInput.SetTextWithoutNotify(height.ToString());
            widthSlider.SetValueWithoutNotify(width);
            heightSlider.SetValueWithoutNotify(height);
            return new Vector2Int(width, height);
        }

        private static int ReadDimension(InputField input, int fallback)
        {
            return int.TryParse(input.text, out var value) ? Mathf.Max(0, value) : Mathf.Max(0, fallback);
        }

        private void SetParameters(CityParameters source, bool clone)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (ownsParameters && editableParameters != null)
            {
                if (Application.isPlaying)
                    Destroy(editableParameters);
                else
                    DestroyImmediate(editableParameters);
            }

            editableParameters = clone ? Instantiate(source) : source;
            ownsParameters = clone;
            if (clone)
                editableParameters.name = source.name + " (Runtime)";
            generator.Parameters = editableParameters;
        }

        private void RefreshControls()
        {
            if (editableParameters == null || seedInput == null)
                return;

            seedInput.SetTextWithoutNotify(editableParameters.Seed.ToString());
            widthInput.SetTextWithoutNotify(editableParameters.Width.ToString());
            heightInput.SetTextWithoutNotify(editableParameters.Height.ToString());
            widthSlider.SetValueWithoutNotify(editableParameters.Width);
            heightSlider.SetValueWithoutNotify(editableParameters.Height);
            blockSizeSlider.SetValueWithoutNotify(editableParameters.BlockSize);
            roadSkipSlider.SetValueWithoutNotify(editableParameters.RoadSkipChance);
            buildingDensitySlider.SetValueWithoutNotify(editableParameters.BuildingDensity);
            treeDensitySlider.SetValueWithoutNotify(editableParameters.TreeDensity);
            lampSpacingSlider.SetValueWithoutNotify(editableParameters.LampSpacing);
            presetDropdown.options.Clear();
            foreach (var preset in presets)
                presetDropdown.options.Add(new Dropdown.OptionData(GetPresetLabel(preset)));
            var presetIndex = presets.Length > 0
                ? Mathf.Clamp(selectedPresetIndex, 0, presets.Length - 1)
                : -1;
            presetDropdown.SetValueWithoutNotify(presetIndex);
            presetDropdown.RefreshShownValue();
            if (presetIndex >= 0 && presetDropdown.captionText != null)
                presetDropdown.captionText.text = GetPresetLabel(presets[presetIndex]);
            UpdateValueLabels();
        }

        private void BindEvents()
        {
            if (!IsReady)
                return;

            widthSlider.onValueChanged.RemoveAllListeners();
            heightSlider.onValueChanged.RemoveAllListeners();
            blockSizeSlider.onValueChanged.RemoveAllListeners();
            roadSkipSlider.onValueChanged.RemoveAllListeners();
            buildingDensitySlider.onValueChanged.RemoveAllListeners();
            treeDensitySlider.onValueChanged.RemoveAllListeners();
            lampSpacingSlider.onValueChanged.RemoveAllListeners();
            widthSlider.onValueChanged.AddListener(value =>
                widthInput.SetTextWithoutNotify(Mathf.RoundToInt(value).ToString()));
            heightSlider.onValueChanged.AddListener(value =>
                heightInput.SetTextWithoutNotify(Mathf.RoundToInt(value).ToString()));
            blockSizeSlider.onValueChanged.AddListener(_ => UpdateValueLabels());
            roadSkipSlider.onValueChanged.AddListener(_ => UpdateValueLabels());
            buildingDensitySlider.onValueChanged.AddListener(_ => UpdateValueLabels());
            treeDensitySlider.onValueChanged.AddListener(_ => UpdateValueLabels());
            lampSpacingSlider.onValueChanged.AddListener(_ => UpdateValueLabels());
            widthInput.onEndEdit.RemoveAllListeners();
            heightInput.onEndEdit.RemoveAllListeners();
            widthInput.onEndEdit.AddListener(_ => CommitDimensionInputs());
            heightInput.onEndEdit.AddListener(_ => CommitDimensionInputs());

            presetDropdown.onValueChanged.RemoveAllListeners();
            presetDropdown.onValueChanged.AddListener(SelectPreset);
            var buttons = GetComponentsInChildren<Button>(true);
            foreach (var button in buttons)
            {
                button.onClick.RemoveAllListeners();
                switch (button.name)
                {
                    case "Generate Button":
                        button.onClick.AddListener(RegenerateCity);
                        break;
                    case "Random Seed Button":
                        button.onClick.AddListener(RandomizeSeed);
                        button.onClick.AddListener(RegenerateCity);
                        break;
                    case "Clear Button":
                        button.onClick.AddListener(ClearCity);
                        break;
                }
            }
        }

        private void UpdateValueLabels()
        {
            if (blockSizeValue == null)
                return;
            blockSizeValue.text = Mathf.RoundToInt(blockSizeSlider.value).ToString();
            roadSkipValue.text = roadSkipSlider.value.ToString("0.00");
            buildingDensityValue.text = buildingDensitySlider.value.ToString("0.00");
            treeDensityValue.text = treeDensitySlider.value.ToString("0.00");
            lampSpacingValue.text = Mathf.RoundToInt(lampSpacingSlider.value).ToString();
        }

        private void CreateCanvas()
        {
            var canvasObject = new GameObject("Runtime Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.planeDistance = 1f;
            SetupCanvasCamera();

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 1000f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var rect = canvasObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void SetupCanvasCamera()
        {
            if (canvas == null)
                return;
            if (worldCamera == null)
                worldCamera = Camera.main;
            canvas.worldCamera = worldCamera;
        }

        private static GameObject CreateImage(string name, Transform parent, Vector2 position,
            Vector2 size, Color color)
        {
            var image = DefaultControls.CreateImage(new DefaultControls.Resources());
            image.name = name;
            SetRect(image, parent, position, size);
            var graphic = image.GetComponent<Image>();
            graphic.color = color;
            return image;
        }

        private static Text CreateText(string name, Transform parent, string value, int fontSize,
            Vector2 position, Vector2 size, TextAnchor alignment, FontStyle style = FontStyle.Normal)
        {
            var textObject = DefaultControls.CreateText(new DefaultControls.Resources());
            textObject.name = name;
            SetRect(textObject, parent, position, size);
            var text = textObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = TextColor;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static Slider CreateSlider(string name, string label, Transform parent, float y,
            float minimum, float maximum, bool wholeNumbers, out Text valueText)
        {
            valueText = CreateText(name + " Value", parent, string.Empty, 14,
                new Vector2(266f, -y), new Vector2(66f, 22f), TextAnchor.MiddleRight, FontStyle.Bold);
            return CreateSliderBase(name, label, parent, y, minimum, maximum, wholeNumbers);
        }

        private static Slider CreateDimensionSlider(string name, string label, Transform parent, float y,
            float minimum, float maximum, out InputField valueInput)
        {
            valueInput = CreateInput(name + " Value", parent, new Vector2(266f, -y), new Vector2(66f, 26f));
            valueInput.textComponent.alignment = TextAnchor.MiddleRight;
            valueInput.textComponent.fontStyle = FontStyle.Bold;
            valueInput.textComponent.verticalOverflow = VerticalWrapMode.Overflow;
            valueInput.textComponent.rectTransform.offsetMin = new Vector2(4f, 2f);
            valueInput.textComponent.rectTransform.offsetMax = new Vector2(-4f, -2f);
            return CreateSliderBase(name, label, parent, y, minimum, maximum, true);
        }

        private static Slider CreateSliderBase(string name, string label, Transform parent, float y,
            float minimum, float maximum, bool wholeNumbers)
        {
            CreateText(name + " Label", parent, label, 14, new Vector2(18f, -y),
                new Vector2(245f, 22f), TextAnchor.MiddleLeft);
            var sliderObject = DefaultControls.CreateSlider(new DefaultControls.Resources());
            sliderObject.name = name;
            SetRect(sliderObject, parent, new Vector2(18f, -(y + 23f)), new Vector2(314f, 20f));
            var slider = sliderObject.GetComponent<Slider>();
            slider.minValue = minimum;
            slider.maxValue = maximum;
            slider.wholeNumbers = wholeNumbers;
            SetControlColor(sliderObject.transform.Find("Background"), new Color(0.12f, 0.17f, 0.22f, 1f));
            SetControlColor(sliderObject.transform.Find("Fill Area/Fill"), AccentColor);
            SetControlColor(sliderObject.transform.Find("Handle Slide Area/Handle"), TextColor);
            return slider;
        }

        private static InputField CreateInput(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var inputObject = DefaultControls.CreateInputField(new DefaultControls.Resources());
            inputObject.name = name;
            SetRect(inputObject, parent, position, size);
            var input = inputObject.GetComponent<InputField>();
            input.contentType = InputField.ContentType.IntegerNumber;
            foreach (var text in inputObject.GetComponentsInChildren<Text>(true))
            {
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize = 15;
                text.color = TextColor;
            }
            SetControlColor(inputObject.transform, new Color(0.12f, 0.17f, 0.22f, 1f));
            return input;
        }

        private static Dropdown CreateDropdown(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var dropdownObject = DefaultControls.CreateDropdown(new DefaultControls.Resources());
            dropdownObject.name = name;
            SetRect(dropdownObject, parent, position, size);
            foreach (var text in dropdownObject.GetComponentsInChildren<Text>(true))
            {
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize = 14;
            }
            return dropdownObject.GetComponent<Dropdown>();
        }

        private static Button CreateButton(string name, string label, Transform parent,
            Vector2 position, Vector2 size, Color color)
        {
            var buttonObject = DefaultControls.CreateButton(new DefaultControls.Resources());
            buttonObject.name = name;
            SetRect(buttonObject, parent, position, size);
            var button = buttonObject.GetComponent<Button>();
            var image = buttonObject.GetComponent<Image>();
            image.color = color;
            var text = buttonObject.GetComponentInChildren<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = label;
            text.fontSize = 14;
            text.fontStyle = FontStyle.Bold;
            text.color = TextColor;
            return button;
        }

        private void CreateCameraHint()
        {
            var hint = CreateImage("Camera Hint", canvas.transform, Vector2.zero, new Vector2(350f, 150f),
                PanelColor);
            var hintRect = hint.GetComponent<RectTransform>();
            hintRect.anchorMin = new Vector2(1f, 1f);
            hintRect.anchorMax = new Vector2(1f, 1f);
            hintRect.pivot = new Vector2(1f, 1f);
            hintRect.anchoredPosition = new Vector2(-18f, -18f);
            CreateText("Camera Controls", hint.transform,
                "ПКМ — вращение / обзор\nСКМ — сдвиг  |  Колесо — масштаб\n" +
                "Пробел — свободная камера\nWASD / стрелки — полёт\n" +
                "Shift / Ctrl — вверх / вниз\nF1 — скрыть или показать интерфейс",
                14, new Vector2(14f, -10f), new Vector2(322f, 130f), TextAnchor.MiddleLeft);
        }

        private void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null)
                return;
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(transform, false);
        }

        private static void SetRect(GameObject target, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = target.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void SetControlColor(Transform target, Color color)
        {
            if (target == null)
                return;
            var image = target.GetComponent<Image>();
            if (image != null)
                image.color = color;
        }

        private static string GetPresetLabel(CityParameters preset)
        {
            return preset == null ? "Не назначен" : $"{preset.name.Replace("CityParameters_", string.Empty)}  ·  {preset.Width} × {preset.Height}";
        }

        private static int CountCells(CityData data, CellType type)
        {
            var count = 0;
            for (var x = 0; x < data.Width; x++)
            for (var y = 0; y < data.Height; y++)
                if (data.Cells[x, y].Type == type)
                    count++;
            return count;
        }
    }
}
