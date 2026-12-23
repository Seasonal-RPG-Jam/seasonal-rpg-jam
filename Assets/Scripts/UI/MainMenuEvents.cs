using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using FMODUnity;
using VampireService.UI;
using System.Collections;

namespace VampireService
{
    public class MainMenuEvents : MonoBehaviour
    {
        [Header("Scene & UI References")]
        [SerializeField] private string _gameplaySceneName = "Game";
        [SerializeField] private SettingsView _settingsView;

        [Header("FMOD Audio Events")]
        [SerializeField] private EventReference _hoverSound;
        [SerializeField] private EventReference _genericClickSound;
        [SerializeField] private EventReference _startClickSound;
        [SerializeField] private EventReference _backClickSound;


        [Header("FMOD Music Settings")]
        [SerializeField] private StudioEventEmitter _musicEmitter;
        [SerializeField] private string musicParamName = "MusicTransitions";
        [SerializeField] private string musicTransitionFromMenuToGameplayLabel = "Gameplay";


        private UIDocument _document;
        private VisualElement _menuButtonsContainer;
        private Button _startButton;
        private Button _settingsButton;
        private Button _backButton;
        private Button _quitButton;
        private List<Button> _menuButtons = new List<Button>();
        private bool _wasSettingsOpen;
        private bool _audioUnlocked;


        private void Awake()
        {
            _document = GetComponent<UIDocument>();
            if (_settingsView == null)
                _settingsView = GetComponent<SettingsView>();
        }

        private void OnEnable()
        {
            var root = _document.rootVisualElement;
            if (root == null) return;

            _menuButtonsContainer = root.Q<VisualElement>("MenuButtonsContainer");
            _startButton = root.Q<Button>("Btn_Start");
            _settingsButton = root.Q<Button>("Btn_Settings");
            _backButton = root.Q<Button>("Btn_Back");
            _quitButton = root.Q<Button>("Btn_Quit");

#if UNITY_WEBGL && !UNITY_EDITOR
            if (_quitButton != null)
            {
                _quitButton.style.display = DisplayStyle.None;
            }
#endif


            if (_settingsButton == null)
                Debug.LogWarning("MainMenuEvents: Could not find a Button named 'Btn_Settings' in Main Menu UXML!");

            _menuButtons = root.Query<Button>().ToList();

            for (int i = 0; i < _menuButtons.Count; i++)
            {
                _menuButtons[i].RegisterCallback<ClickEvent>(OnButtonClick);
                _menuButtons[i].RegisterCallback<PointerEnterEvent>(OnButtonHover);
                _menuButtons[i].RegisterCallback<FocusInEvent>(OnButtonFocus);
            }


            if (_settingsView != null)
                _settingsView.OnSettingsToggled += HandleSettingsToggled;

            _startButton?.schedule.Execute(() => _startButton.Focus());
            root.RegisterCallback<PointerDownEvent>(UnlockWebGLAudio, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationSubmitEvent>(UnlockWebGLAudioSubmit, TrickleDown.TrickleDown);
        }

        private void OnDisable()
        {
            for (int i = 0; i < _menuButtons.Count; i++)
            {
                _menuButtons[i].UnregisterCallback<ClickEvent>(OnButtonClick);
                _menuButtons[i].UnregisterCallback<PointerEnterEvent>(OnButtonHover);
                _menuButtons[i].UnregisterCallback<FocusInEvent>(OnButtonFocus);
            }


            if (_settingsView != null)
                _settingsView.OnSettingsToggled -= HandleSettingsToggled;

            if (_document != null && _document.rootVisualElement != null)
            {
                _document.rootVisualElement.UnregisterCallback<PointerDownEvent>(UnlockWebGLAudio, TrickleDown.TrickleDown);
                _document.rootVisualElement.UnregisterCallback<NavigationSubmitEvent>(UnlockWebGLAudioSubmit, TrickleDown.TrickleDown);
            }

        }

        private void HandleSettingsToggled(bool isSettingsOpen)
        {
            if (_menuButtonsContainer != null)
            {
                _menuButtonsContainer.style.display = isSettingsOpen ? DisplayStyle.None : DisplayStyle.Flex;
            }

            if (!isSettingsOpen && _wasSettingsOpen)
            {
                _settingsButton?.Focus();
            }

            _wasSettingsOpen = isSettingsOpen;
        }

        private void OnButtonHover(PointerEnterEvent evt)
        {
            RuntimeManager.PlayOneShot(_hoverSound);
        }

        private void OnButtonFocus(FocusInEvent evt)
        {
            if (evt.currentTarget is VisualElement ve && !ve.enabledInHierarchy) return;
            RuntimeManager.PlayOneShot(_hoverSound);
        }


        private void OnButtonClick(ClickEvent evt)
        {
            var clickedButton = evt.currentTarget as Button;

            if (clickedButton == _startButton)
            {
                RuntimeManager.PlayOneShot(_startClickSound);
                OnPlayGame();
            }
            else if (clickedButton == _settingsButton)
            {
                RuntimeManager.PlayOneShot(_genericClickSound);
                if (_settingsView != null)
                    _settingsView.Show();
                else
                    Debug.LogError("MainMenuEvents: _settingsView is not assigned in the Inspector!");
            }
            else if (clickedButton == _backButton)
            {
                RuntimeManager.PlayOneShot(_backClickSound);
                OnBack();
            }
            else if (clickedButton == _quitButton)
            {
                RuntimeManager.PlayOneShot(_backClickSound);
                OnQuitGame();
            }
            else
            {
                RuntimeManager.PlayOneShot(_genericClickSound);
            }
        }

        private void OnPlayGame()
        {
            if (_startButton != null)
                _startButton.SetEnabled(false);

            TryUnlockWebGLAudio();

            FMOD.RESULT result = RuntimeManager.StudioSystem.setParameterByNameWithLabel(
                musicParamName,
                musicTransitionFromMenuToGameplayLabel
            );

            RuntimeManager.StudioSystem.getParameterByName(musicParamName, out float val, out float finalVal);
            //Debug.Log($"[MainMenuEvents] Set '{musicParamName}' to '{musicTransitionFromMenuToGameplayLabel}' | Result: {result} | Value: {val} (Final: {finalVal})");

            if (SceneLoader.Instance != null)
                SceneLoader.Instance.LoadScene(_gameplaySceneName);
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene(_gameplaySceneName);
        }


        private void OnBack()
        {
            Debug.Log("You Pressed the Back Button");
        }

        private void OnQuitGame()
        {
            for (int i = 0; i < _menuButtons.Count; i++)
            {
                _menuButtons[i].SetEnabled(false);
            }

            StartCoroutine(QuitRoutine());
        }
        
        private void UnlockWebGLAudio(PointerDownEvent evt) => TryUnlockWebGLAudio();
        private void UnlockWebGLAudioSubmit(NavigationSubmitEvent evt) => TryUnlockWebGLAudio();

        private void TryUnlockWebGLAudio()
        {
            if (_audioUnlocked) return;
            _audioUnlocked = true;

            RuntimeManager.CoreSystem.mixerSuspend();
            RuntimeManager.CoreSystem.mixerResume();

            if (_musicEmitter == null)
                _musicEmitter = FindFirstObjectByType<StudioEventEmitter>();

            if (_musicEmitter != null && !_musicEmitter.IsPlaying())
            {
                _musicEmitter.Play();
            }
        }



        private IEnumerator QuitRoutine()
        {
            PlayerPrefs.Save();

            float waitTime = 0.1f;
            if (!_backClickSound.IsNull)
            {
                var eventDesc = RuntimeManager.GetEventDescription(_backClickSound);
                if (eventDesc.isValid() && eventDesc.getLength(out int lengthMs) == FMOD.RESULT.OK && lengthMs > 0)
                {
                    waitTime = lengthMs / 1000f;
                }
            }

            yield return new WaitForSecondsRealtime(waitTime);

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

    }
}
