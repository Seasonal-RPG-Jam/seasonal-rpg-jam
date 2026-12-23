using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

namespace VampireService
{
    public class SceneLoader : MonoBehaviour
    {
        public static SceneLoader Instance { get; private set; }

        [Header("Boot Settings")]
        [SerializeField] private bool _loadSceneOnStart = true;
        [SerializeField] private string _initialSceneName = "MainMenu";

        [Header("Loading Settings")]
        [SerializeField] private float _minLoadTime = 1.5f;
        [SerializeField] private float _fadeDuration = 0.4f; // Match LoadingScreenStyle.uss

        [Header("UI Reference")]
        [SerializeField] private UIDocument _loadingDocument;

        private VisualElement _root;
        private VisualElement _loadingContainer;
        private ProgressBar _loadingBar;
        private bool _isLoading;

        [Header("Loading Tips")]
        [TextArea(2,4)]
        [SerializeField] private string[] _loadingTips;

        private Label _tipLabel;

        private bool _webGlAudioUnlocked;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (_loadingDocument == null)
            {
                _loadingDocument = GetComponentInChildren<UIDocument>(true);
            }
        }

        private void OnEnable()
        {
            EnsureUIInitialized();
            
            if (_root != null)
            {
                _root.style.display = DisplayStyle.None;
                _root.RegisterCallback<PointerDownEvent>(OnFirstPointerDown, TrickleDown.TrickleDown);
            }

        }

        private void EnsureUIInitialized()
        {
            if (_root != null) return;

            if (_loadingDocument == null)
            {
                _loadingDocument = GetComponentInChildren<UIDocument>(true);
            }

            if (_loadingDocument != null)
            {
                _root = _loadingDocument.rootVisualElement;
                if (_root != null)
                {
                    // Query the actual element that uses .loading-root in your USS
                    _loadingContainer = _root.Q<VisualElement>("LoadingRoot");
                    _loadingBar = _root.Q<ProgressBar>("LoadingBar");
                    _tipLabel = _root.Q<Label>("TipLabel");
                }
            }
        }

        private void Start()
        {
            if (_loadSceneOnStart && !string.IsNullOrEmpty(_initialSceneName))
            {
                // Show immediately on game launch without a fade-in delay
                LoadScene(_initialSceneName, instantFadeIn: true);
            }
        }

        public void LoadScene(string sceneName, bool instantFadeIn = false)
        {
            if (_isLoading) return;
            StartCoroutine(LoadSceneRoutine(sceneName, instantFadeIn));
        }

        private void OnFirstPointerDown(PointerDownEvent evt)
        {
            if (_webGlAudioUnlocked) return;
            _webGlAudioUnlocked = true;

            FMODUnity.RuntimeManager.CoreSystem.mixerSuspend();
            FMODUnity.RuntimeManager.CoreSystem.mixerResume();

            var emitter = GetComponentInChildren<FMODUnity.StudioEventEmitter>(true);
            if (emitter != null && !emitter.IsPlaying())
                emitter.Play();
        }

        private IEnumerator LoadSceneRoutine(string sceneName, bool instantFadeIn)
        {
            EnsureUIInitialized();

            if (_root == null)
            {
                Debug.LogError("SceneLoader: UIDocument or Source Asset (UXML) is missing!");
                yield break;
            }

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            if (operation == null)
            {
                Debug.LogError($"SceneLoader: Could not load scene '{sceneName}'. Check Build Settings.");
                yield break;
            }

            _isLoading = true;
            operation.allowSceneActivation = false;

            if (_loadingBar != null) _loadingBar.value = 0f;
            SetRandomTip();

            // Make sure the outer root stretches full-screen
            _root.style.flexGrow = 1;
            _root.style.display = DisplayStyle.Flex;

            if (instantFadeIn)
            {
                _loadingContainer?.AddToClassList("visible");
                yield return null;
            }
            else
            {
                // Wait 1 frame so UI Toolkit registers opacity: 0 before transitioning to 1
                yield return null;
                _loadingContainer?.AddToClassList("visible");
                yield return new WaitForSecondsRealtime(_fadeDuration);
            }

            float elapsedTime = 0f;

            while (!operation.isDone)
            {
                elapsedTime += Time.unscaledDeltaTime;

                float loadProgress = Mathf.Clamp01(operation.progress / 0.9f);
                float timerProgress = Mathf.Clamp01(elapsedTime / _minLoadTime);
                float displayProgress = Mathf.Min(loadProgress, timerProgress);

                if (_loadingBar != null)
                {
                    _loadingBar.value = displayProgress * 100f;
                }

                if (loadProgress >= 1f && timerProgress >= 1f)
                {
                    operation.allowSceneActivation = true;
                }

                yield return null;
            }

            // Fade out cleanly once the new scene is ready
            _loadingContainer?.RemoveFromClassList("visible");
            yield return new WaitForSecondsRealtime(_fadeDuration);

            _root.style.display = DisplayStyle.None;
            _isLoading = false;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            bool allowAudioInBg = PlayerPrefs.GetInt("Audio_RunInBackground", 0) == 1;
            //Debug.Log($"[SceneLoader] Focus: {hasFocus} | AllowBgAudio: {allowAudioInBg}");
            FMODUnity.RuntimeManager.MuteAllEvents(!hasFocus && !allowAudioInBg);
        }

        private void SetRandomTip()
        {
            if (_tipLabel == null) return;

            if (_loadingTips == null || _loadingTips.Length == 0)
            {
                _tipLabel.text = string.Empty;
                return;
            }

            int randomIndex = Random.Range(0, _loadingTips.Length);
            _tipLabel.text = _loadingTips[randomIndex];
        }
    }
}
