using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MobileRP.Player;
using MobileRP.Core;

namespace MobileRP.Home
{
    /// <summary>
    /// Small apartment interior: bed (sleep restores energy), fridge (eat restores hunger).
    /// Shows simple interaction prompts and updates PlayerStats.
    /// </summary>
    public sealed class Apartment : MonoBehaviour
    {
        [Header("Interaction Points")]
        [SerializeField] private Transform bedTransform;
        [SerializeField] private Transform fridgeTransform;
        [SerializeField] private float interactRadius = 1.5f;

        [Header("UI")]
        [SerializeField] private GameObject promptPrefab;
        [SerializeField] private Canvas uiCanvas;
        [SerializeField] private Camera uiCamera;

        [Header("Restore Amounts")]
        [SerializeField] private float sleepEnergyRestore = 40f;
        [SerializeField] private float eatHungerRestore = 35f;
        [SerializeField] private float actionDuration = 2f;

        private GameObject _bedPrompt;
        private GameObject _fridgePrompt;
        private RectTransform _bedPromptRect;
        private RectTransform _fridgePromptRect;
        private bool _isActing;
        private PlayerStats _stats;
        private Transform _player;
        private Vector2 _bedScreenPos;
        private Vector2 _fridgeScreenPos;
        private bool _bedInRange;
        private bool _fridgeInRange;

        private void Awake()
        {
            _stats = PlayerStats.Instance;
            _player = GameObject.FindWithTag("Player")?.transform;
            if (uiCamera == null) uiCamera = Camera.main;
            CreatePrompts();
            HidePrompts();
        }

        private void Update()
        {
            if (_player == null || _isActing) return;
            if (bedTransform == null || fridgeTransform == null) return;

            float distBed = Vector3.Distance(_player.position, bedTransform.position);
            float distFridge = Vector3.Distance(_player.position, fridgeTransform.position);

            _bedInRange = distBed <= interactRadius && _stats.Energy < 95f;
            _fridgeInRange = distFridge <= interactRadius && _stats.Hunger < 95f;

            _bedPrompt.SetActive(_bedInRange);
            _fridgePrompt.SetActive(_fridgeInRange);

            UpdatePromptPositions();

            // Touch interaction: tap on prompt to activate
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                Vector2 touchPos = Input.GetTouch(0).position;
                if (_bedInRange && RectTransformUtility.RectangleContainsScreenPoint(_bedPromptRect, touchPos, uiCamera))
                {
                    StartCoroutine(SleepRoutine());
                }
                else if (_fridgeInRange && RectTransformUtility.RectangleContainsScreenPoint(_fridgePromptRect, touchPos, uiCamera))
                {
                    StartCoroutine(EatRoutine());
                }
            }
            // Fallback: keyboard for editor testing
            #if UNITY_EDITOR
            if (_bedInRange && Input.GetKeyDown(KeyCode.E)) StartCoroutine(SleepRoutine());
            if (_fridgeInRange && Input.GetKeyDown(KeyCode.F)) StartCoroutine(EatRoutine());
            #endif
        }

        private void CreatePrompts()
        {
            if (promptPrefab != null && uiCanvas != null)
            {
                _bedPrompt = Instantiate(promptPrefab, uiCanvas.transform);
                _fridgePrompt = Instantiate(promptPrefab, uiCanvas.transform);
                var bedText = _bedPrompt.GetComponentInChildren<TMP_Text>();
                var fridgeText = _fridgePrompt.GetComponentInChildren<TMP_Text>();
                if (bedText) bedText.text = "Sleep (Energy +" + sleepEnergyRestore + ")";
                if (fridgeText) fridgeText.text = "Eat (Hunger +" + eatHungerRestore + ")";
            }
            else
            {
                _bedPrompt = CreateSimplePrompt("Sleep");
                _fridgePrompt = CreateSimplePrompt("Eat");
            }
            _bedPromptRect = _bedPrompt.GetComponent<RectTransform>();
            _fridgePromptRect = _fridgePrompt.GetComponent<RectTransform>();
        }

        private GameObject CreateSimplePrompt(string text)
        {
            var go = new GameObject("Prompt_" + text);
            go.transform.SetParent(uiCanvas ? uiCanvas.transform : transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(240, 50);
            var txt = go.AddComponent<TextMeshProUGUI>();
            txt.text = text;
            txt.alignment = TextAlignmentOptions.Center;
            txt.fontSize = 24;
            txt.color = Color.white;
            var bg = go.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.7f);
            return go;
        }

        private void UpdatePromptPositions()
        {
            if (uiCamera == null || uiCanvas == null) return;
            if (_bedPromptRect == null || _fridgePromptRect == null) return;

            // Convert world position to screen point, then to canvas local position
            Vector3 bedWorldPos = bedTransform.position + Vector3.up * 1.5f;
            Vector3 fridgeWorldPos = fridgeTransform.position + Vector3.up * 1.5f;

            Vector2 bedScreenPoint = RectTransformUtility.WorldToScreenPoint(uiCamera, bedWorldPos);
            Vector2 fridgeScreenPoint = RectTransformUtility.WorldToScreenPoint(uiCamera, fridgeWorldPos);

            RectTransform canvasRect = uiCanvas.GetComponent<RectTransform>();
            Vector2 bedLocalPos;
            Vector2 fridgeLocalPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, bedScreenPoint, uiCamera, out bedLocalPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, fridgeScreenPoint, uiCamera, out fridgeLocalPos);

            _bedPromptRect.anchoredPosition = bedLocalPos;
            _fridgePromptRect.anchoredPosition = fridgeLocalPos;
        }

        private void HidePrompts()
        {
            _bedPrompt?.SetActive(false);
            _fridgePrompt?.SetActive(false);
        }

        private System.Collections.IEnumerator SleepRoutine()
        {
            _isActing = true;
            HidePrompts();
            UnityEngine.Debug.Log("[MobileRP] Sleeping...");
            yield return new WaitForSeconds(actionDuration);
            _stats.ModifyEnergy(sleepEnergyRestore);
            UnityEngine.Debug.Log("[MobileRP] Slept. Energy restored.");
            _isActing = false;
        }

        private System.Collections.IEnumerator EatRoutine()
        {
            _isActing = true;
            HidePrompts();
            UnityEngine.Debug.Log("[MobileRP] Eating...");
            yield return new WaitForSeconds(actionDuration);
            _stats.ModifyHunger(eatHungerRestore);
            UnityEngine.Debug.Log("[MobileRP] Ate. Hunger restored.");
            _isActing = false;
        }

        private void OnDrawGizmosSelected()
        {
            if (bedTransform) Gizmos.DrawWireSphere(bedTransform.position, interactRadius);
            if (fridgeTransform) Gizmos.DrawWireSphere(fridgeTransform.position, interactRadius);
        }
    }
}

