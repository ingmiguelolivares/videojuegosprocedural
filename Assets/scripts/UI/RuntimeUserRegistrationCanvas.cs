using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VideojuegosProcedural.API;
using VideojuegosProcedural.Experiment;

namespace VideojuegosProcedural.UI
{
	// Runtime-generated Canvas so you don't need to edit scenes/prefabs.
	// Attach this MonoBehaviour to any GameObject (or create one at runtime).
	public sealed class RuntimeUserRegistrationCanvas : MonoBehaviour
	{
		[Header("API")]
		public UsersApiSettings settings;

		[Header("UI")]
		public bool dontDestroyOnLoad = true;
		public KeyCode toggleKey = KeyCode.F8;

		private UsersApiClient api;

		private GameObject root;
		private InputField userIdInput;
		private InputField firstNameInput;
		private InputField lastNameInput;
		private Toggle enabledToggle;
		private InputField sessionNumberInput;
		private InputField experimentDateInput;
		private InputField scoreInput;
		private InputField payloadJsonInput;
		private Text statusText;
		private Text sessionText;
		private Text responseText;

		private bool visible = true;

		private void Awake()
		{
			if (dontDestroyOnLoad)
			{
				DontDestroyOnLoad(gameObject);
			}
		}

		private void Start()
		{
			if (settings == null)
			{
				Debug.LogWarning("RuntimeUserRegistrationCanvas: settings is null. Create a UsersApiSettings asset and assign it.");
				settings = ScriptableObject.CreateInstance<UsersApiSettings>();
			}

			api = new UsersApiClient(settings.baseUrl);
			EnsureEventSystem();
			BuildUI();
			ApplySnapshot(SessionContext.GetSnapshot());
			SessionContext.OnChanged += ApplySnapshot;
		}

		private void OnDestroy()
		{
			SessionContext.OnChanged -= ApplySnapshot;
		}

		private void Update()
		{
			if (Input.GetKeyDown(toggleKey))
			{
				visible = !visible;
				if (root != null)
				{
					root.SetActive(visible);
				}
			}
		}

		private void ApplySnapshot(SessionContext.StateSnapshot snapshot)
		{
			if (snapshot == null)
			{
				return;
			}

			if (sessionText != null)
			{
				var payloadPreview = snapshot.Payload != null ? MiniJson.Serialize(snapshot.Payload) : "null";
				sessionText.text =
					$"Sesión actual\n" +
					$"- userId: {snapshot.UserId}\n" +
					$"- sessionNumber: {snapshot.SessionNumber}\n" +
					$"- experimentDate: {snapshot.ExperimentDate}\n" +
					$"- score: {(snapshot.Score.HasValue ? snapshot.Score.Value.ToString() : \"(null)\")}\n" +
					$"- payload: {payloadPreview}\n" +
					$"- lastApiStatus: {snapshot.LastApiStatus}";
			}
		}

		private void EnsureEventSystem()
		{
			if (FindAnyObjectByType<EventSystem>() != null)
			{
				return;
			}

			var es = new GameObject("EventSystem");
			es.AddComponent<EventSystem>();
			es.AddComponent<StandaloneInputModule>();
			if (dontDestroyOnLoad)
			{
				DontDestroyOnLoad(es);
			}
		}

		private void BuildUI()
		{
			root = new GameObject("UserRegistrationCanvas");
			if (dontDestroyOnLoad)
			{
				DontDestroyOnLoad(root);
			}

			var canvas = root.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			root.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			root.AddComponent<GraphicRaycaster>();

			var panel = CreatePanel(root.transform, new Vector2(540, 820), new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -10));
			panel.name = "Panel";

			var y = -12f;
			CreateLabel(panel.transform, "API Usuarios", 16, ref y);

			userIdInput = CreateInput(panel.transform, "userId", ref y, "u100");
			firstNameInput = CreateInput(panel.transform, "firstName", ref y, "Ana");
			lastNameInput = CreateInput(panel.transform, "lastName", ref y, "Gomez");
			enabledToggle = CreateToggle(panel.transform, "enabled", ref y, true);

			var btnRow = CreateRow(panel.transform, ref y);
			CreateButton(btnRow.transform, "POST /usuarios", () => StartCoroutine(RegisterUser()));
			CreateButton(btnRow.transform, "GET /usuarios", () => StartCoroutine(GetUsuarios(all: false, full: false)));

			var btnRow2 = CreateRow(panel.transform, ref y);
			CreateButton(btnRow2.transform, "GET all", () => StartCoroutine(GetUsuarios(all: true, full: false)));
			CreateButton(btnRow2.transform, "GET full", () => StartCoroutine(GetUsuarios(all: false, full: true)));

			y -= 10f;
			CreateLabel(panel.transform, "Resultados", 16, ref y);

			sessionNumberInput = CreateInput(panel.transform, "sessionNumber", ref y, "1");
			experimentDateInput = CreateInput(panel.transform, "experimentDate (yyyy-MM-dd)", ref y, DateTime.UtcNow.ToString("yyyy-MM-dd"));
			scoreInput = CreateInput(panel.transform, "score (opcional)", ref y, "95");
			payloadJsonInput = CreateInput(panel.transform, "payload JSON (opcional)", ref y, "{\"fase\":\"test-manual\",\"observacion\":\"ok\"}", height: 90);

			var btnRow3 = CreateRow(panel.transform, ref y);
			CreateButton(btnRow3.transform, "PUT /resultados", () => StartCoroutine(PutResultados()));
			CreateButton(btnRow3.transform, "Sync → Sesión", SyncFieldsToSessionContext);

			y -= 8f;
			statusText = CreateTextBlock(panel.transform, ref y, 60);
			sessionText = CreateTextBlock(panel.transform, ref y, 170);
			responseText = CreateTextBlock(panel.transform, ref y, 190);

			SetStatus("Listo. F8 para mostrar/ocultar.");
		}

		private IEnumerator RegisterUser()
		{
			SetStatus("POST /usuarios ...");
			var req = new CreateUserRequest
			{
				userId = userIdInput.text,
				firstName = firstNameInput.text,
				lastName = lastNameInput.text,
				enabled = enabledToggle.isOn
			};

			ApiResult result = null;
			yield return api.PostUsuario(req, r => result = r);
			HandleResult(result);

			if (result != null && result.Ok)
			{
				SessionContext.SetUser(req.userId);
			}
		}

		private IEnumerator GetUsuarios(bool all, bool full)
		{
			SetStatus("GET /usuarios ...");
			ApiResult result = null;
			yield return api.GetUsuarios(all, full, r => result = r);
			HandleResult(result);
		}

		private IEnumerator PutResultados()
		{
			SetStatus("PUT /resultados ...");

			var sessionNumber = 0;
			int.TryParse(sessionNumberInput.text, out sessionNumber);

			double scoreParsed;
			double? score = null;
			if (double.TryParse(scoreInput.text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out scoreParsed))
			{
				score = scoreParsed;
			}

			object payload = null;
			if (!string.IsNullOrWhiteSpace(payloadJsonInput.text))
			{
				payload = MiniJson.Deserialize(payloadJsonInput.text);
				if (payload == null)
				{
					SetStatus("Payload JSON inválido (no se pudo parsear).");
					yield break;
				}
			}

			var req = new PutResultadosRequest
			{
				appName = settings != null ? settings.appName : "experimento-vr",
				userId = userIdInput.text,
				sessionNumber = sessionNumber,
				experimentDate = experimentDateInput.text,
				score = score,
				payload = payload
			};

			ApiResult result = null;
			yield return api.PutResultados(req, r => result = r);
			HandleResult(result);

			SessionContext.SetLastApiStatus(result != null ? $"{(result.Ok ? "OK" : "FAIL")} HTTP {result.StatusCode}" : "FAIL");
		}

		private void SyncFieldsToSessionContext()
		{
			SessionContext.SetUser(userIdInput.text);

			if (int.TryParse(sessionNumberInput.text, out var sessionNumber))
			{
				SessionContext.SetSessionNumber(sessionNumber);
			}

			SessionContext.SetExperimentDate(experimentDateInput.text);

			if (double.TryParse(scoreInput.text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var score))
			{
				SessionContext.SetScore(score);
			}
			else
			{
				SessionContext.SetScore(null);
			}

			if (!string.IsNullOrWhiteSpace(payloadJsonInput.text))
			{
				var parsed = MiniJson.Deserialize(payloadJsonInput.text);
				if (parsed is Dictionary<string, object> dict)
				{
					SessionContext.ReplacePayload(dict);
				}
			}
		}

		private void HandleResult(ApiResult result)
		{
			if (result == null)
			{
				SetStatus("Sin respuesta (result null).");
				return;
			}

			var summary = result.Ok ? $"OK HTTP {result.StatusCode}" : $"FAIL HTTP {result.StatusCode} ({result.Error})";
			SetStatus(summary);
			if (responseText != null)
			{
				responseText.text = $"Respuesta (raw):\n{(string.IsNullOrWhiteSpace(result.RawBody) ? "(vacío)" : result.RawBody)}";
			}

			SessionContext.SetLastApiStatus(summary);
		}

		private void SetStatus(string message)
		{
			if (statusText != null)
			{
				statusText.text = $"Estado:\n{message}";
			}
		}

		// ----------- UI helpers (UGUI) -----------

		private static RectTransform CreatePanel(Transform parent, Vector2 size, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos)
		{
			var go = new GameObject("Panel", typeof(Image));
			go.transform.SetParent(parent, false);
			var rect = go.GetComponent<RectTransform>();
			rect.anchorMin = anchorMin;
			rect.anchorMax = anchorMax;
			rect.pivot = new Vector2(0, 1);
			rect.sizeDelta = size;
			rect.anchoredPosition = anchoredPos;
			var image = go.GetComponent<Image>();
			image.color = new Color(0, 0, 0, 0.7f);
			return rect;
		}

		private static void CreateLabel(Transform parent, string text, int fontSize, ref float y)
		{
			var go = new GameObject("Label", typeof(Text));
			go.transform.SetParent(parent, false);
			var rect = go.GetComponent<RectTransform>();
			rect.anchorMin = new Vector2(0, 1);
			rect.anchorMax = new Vector2(1, 1);
			rect.pivot = new Vector2(0.5f, 1);
			rect.sizeDelta = new Vector2(0, 28);
			rect.anchoredPosition = new Vector2(0, y);

			var t = go.GetComponent<Text>();
			t.text = text;
			t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
			t.fontSize = fontSize;
			t.color = Color.white;
			t.alignment = TextAnchor.MiddleLeft;

			y -= 32;
		}

		private static InputField CreateInput(Transform parent, string label, ref float y, string defaultValue, float height = 34)
		{
			// label
			var labelGo = new GameObject($"{label}-Label", typeof(Text));
			labelGo.transform.SetParent(parent, false);
			var labelRect = labelGo.GetComponent<RectTransform>();
			labelRect.anchorMin = new Vector2(0, 1);
			labelRect.anchorMax = new Vector2(1, 1);
			labelRect.pivot = new Vector2(0.5f, 1);
			labelRect.sizeDelta = new Vector2(0, 20);
			labelRect.anchoredPosition = new Vector2(0, y);
			var labelText = labelGo.GetComponent<Text>();
			labelText.text = label;
			labelText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
			labelText.fontSize = 12;
			labelText.color = new Color(1, 1, 1, 0.9f);
			labelText.alignment = TextAnchor.MiddleLeft;

			y -= 22;

			// input background
			var inputGo = new GameObject($"{label}-Input", typeof(Image), typeof(InputField));
			inputGo.transform.SetParent(parent, false);
			var rect = inputGo.GetComponent<RectTransform>();
			rect.anchorMin = new Vector2(0, 1);
			rect.anchorMax = new Vector2(1, 1);
			rect.pivot = new Vector2(0.5f, 1);
			rect.sizeDelta = new Vector2(-20, height);
			rect.anchoredPosition = new Vector2(0, y);
			var image = inputGo.GetComponent<Image>();
			image.color = new Color(1, 1, 1, 0.1f);

			// placeholder
			var placeholderGo = new GameObject("Placeholder", typeof(Text));
			placeholderGo.transform.SetParent(inputGo.transform, false);
			var placeholderText = placeholderGo.GetComponent<Text>();
			placeholderText.text = defaultValue;
			placeholderText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
			placeholderText.fontSize = 12;
			placeholderText.color = new Color(1, 1, 1, 0.4f);
			placeholderText.alignment = TextAnchor.MiddleLeft;
			var placeholderRect = placeholderGo.GetComponent<RectTransform>();
			placeholderRect.anchorMin = Vector2.zero;
			placeholderRect.anchorMax = Vector2.one;
			placeholderRect.offsetMin = new Vector2(10, 6);
			placeholderRect.offsetMax = new Vector2(-10, -6);

			// text
			var textGo = new GameObject("Text", typeof(Text));
			textGo.transform.SetParent(inputGo.transform, false);
			var text = textGo.GetComponent<Text>();
			text.text = defaultValue;
			text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
			text.fontSize = 12;
			text.color = Color.white;
			text.alignment = TextAnchor.MiddleLeft;
			var textRect = textGo.GetComponent<RectTransform>();
			textRect.anchorMin = Vector2.zero;
			textRect.anchorMax = Vector2.one;
			textRect.offsetMin = new Vector2(10, 6);
			textRect.offsetMax = new Vector2(-10, -6);

			var input = inputGo.GetComponent<InputField>();
			input.textComponent = text;
			input.placeholder = placeholderText;
			input.lineType = height > 60 ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;

			y -= (height + 10);
			return input;
		}

		private static Toggle CreateToggle(Transform parent, string label, ref float y, bool defaultValue)
		{
			var go = new GameObject($"{label}-Toggle", typeof(Toggle));
			go.transform.SetParent(parent, false);
			var rect = go.GetComponent<RectTransform>();
			rect.anchorMin = new Vector2(0, 1);
			rect.anchorMax = new Vector2(1, 1);
			rect.pivot = new Vector2(0.5f, 1);
			rect.sizeDelta = new Vector2(-20, 24);
			rect.anchoredPosition = new Vector2(0, y);

			var background = new GameObject("Background", typeof(Image));
			background.transform.SetParent(go.transform, false);
			var bgRect = background.GetComponent<RectTransform>();
			bgRect.anchorMin = new Vector2(0, 0.5f);
			bgRect.anchorMax = new Vector2(0, 0.5f);
			bgRect.pivot = new Vector2(0, 0.5f);
			bgRect.sizeDelta = new Vector2(18, 18);
			bgRect.anchoredPosition = new Vector2(10, 0);
			background.GetComponent<Image>().color = new Color(1, 1, 1, 0.2f);

			var checkmark = new GameObject("Checkmark", typeof(Image));
			checkmark.transform.SetParent(background.transform, false);
			var cmRect = checkmark.GetComponent<RectTransform>();
			cmRect.anchorMin = Vector2.zero;
			cmRect.anchorMax = Vector2.one;
			cmRect.offsetMin = new Vector2(3, 3);
			cmRect.offsetMax = new Vector2(-3, -3);
			checkmark.GetComponent<Image>().color = new Color(0.2f, 1f, 0.2f, 0.9f);

			var labelGo = new GameObject("Label", typeof(Text));
			labelGo.transform.SetParent(go.transform, false);
			var labelRect = labelGo.GetComponent<RectTransform>();
			labelRect.anchorMin = new Vector2(0, 0);
			labelRect.anchorMax = new Vector2(1, 1);
			labelRect.offsetMin = new Vector2(38, 0);
			labelRect.offsetMax = new Vector2(0, 0);
			var labelText = labelGo.GetComponent<Text>();
			labelText.text = label;
			labelText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
			labelText.fontSize = 12;
			labelText.color = Color.white;
			labelText.alignment = TextAnchor.MiddleLeft;

			var toggle = go.GetComponent<Toggle>();
			toggle.targetGraphic = background.GetComponent<Image>();
			toggle.graphic = checkmark.GetComponent<Image>();
			toggle.isOn = defaultValue;

			y -= 30;
			return toggle;
		}

		private static RectTransform CreateRow(Transform parent, ref float y)
		{
			var go = new GameObject("Row");
			go.transform.SetParent(parent, false);
			var rect = go.AddComponent<RectTransform>();
			rect.anchorMin = new Vector2(0, 1);
			rect.anchorMax = new Vector2(1, 1);
			rect.pivot = new Vector2(0.5f, 1);
			rect.sizeDelta = new Vector2(-20, 34);
			rect.anchoredPosition = new Vector2(0, y);

			var layout = go.AddComponent<HorizontalLayoutGroup>();
			layout.childForceExpandWidth = true;
			layout.childControlWidth = true;
			layout.childAlignment = TextAnchor.MiddleLeft;
			layout.spacing = 8;
			layout.padding = new RectOffset(0, 0, 0, 0);

			y -= 44;
			return rect;
		}

		private static void CreateButton(Transform parent, string text, Action onClick)
		{
			var go = new GameObject($"{text}-Button", typeof(Image), typeof(Button));
			go.transform.SetParent(parent, false);
			var image = go.GetComponent<Image>();
			image.color = new Color(0.2f, 0.4f, 0.9f, 0.8f);

			var labelGo = new GameObject("Text", typeof(Text));
			labelGo.transform.SetParent(go.transform, false);
			var t = labelGo.GetComponent<Text>();
			t.text = text;
			t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
			t.fontSize = 12;
			t.color = Color.white;
			t.alignment = TextAnchor.MiddleCenter;
			var rect = labelGo.GetComponent<RectTransform>();
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.offsetMin = Vector2.zero;
			rect.offsetMax = Vector2.zero;

			var btn = go.GetComponent<Button>();
			btn.onClick.AddListener(() => onClick?.Invoke());
		}

		private static Text CreateTextBlock(Transform parent, ref float y, float height)
		{
			var go = new GameObject("TextBlock", typeof(Image), typeof(Text));
			go.transform.SetParent(parent, false);
			var rect = go.GetComponent<RectTransform>();
			rect.anchorMin = new Vector2(0, 1);
			rect.anchorMax = new Vector2(1, 1);
			rect.pivot = new Vector2(0.5f, 1);
			rect.sizeDelta = new Vector2(-20, height);
			rect.anchoredPosition = new Vector2(0, y);

			var bg = go.GetComponent<Image>();
			bg.color = new Color(1, 1, 1, 0.06f);

			var t = go.GetComponent<Text>();
			t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
			t.fontSize = 12;
			t.color = Color.white;
			t.alignment = TextAnchor.UpperLeft;
			t.horizontalOverflow = HorizontalWrapMode.Wrap;
			t.verticalOverflow = VerticalWrapMode.Overflow;
			t.text = "";

			y -= (height + 10);
			return t;
		}
	}
}
