using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using FMODUnity;
using FMOD.Studio;

namespace VampireService.UI
{
    public class SettingsView : MonoBehaviour
    {
        [Header("UI Document")]
        [SerializeField] private UIDocument _uiDocument;

        [Header("Scene Context")]
        [SerializeField] private bool _isGameplayScene = true;
        [SerializeField] private string _mainMenuSceneName = "MainMenu";

        [Header("FMOD Mixer Paths")]
        [SerializeField] private string _mainBusPath = "bus:/";
        [SerializeField] private string _musicBusPath = "bus:/Music";
        [SerializeField] private string _sfxBusPath = "bus:/SFX";

        [Header("FMOD UI Sounds")]
        [SerializeField] private EventReference _hoverSound;
        [SerializeField] private EventReference _clickSound;
                [SerializeField] private EventReference _backSound;

        public event Action<bool> OnSettingsToggled;

         private VisualElement _modalRoot;
        private Slider _mainSlider;
        private Slider _musicSlider;
        private Slider _sfxSlider;
        private Toggle _fullscreenToggle;
        private DropdownField _qualityDropdown;
        private Button _quitToMenuButton;
        private Button _closeButton;

        private Bus _mainBus;
        private Bus _musicBus;
        private Bus _sfxBus;
        private bool _hasMainBus, _hasMusicBus, _hasSfxBus;

        private void Awake() {
            if(_uiDocument == null)
                _uiDocument = GetComponent<UIDocument>();
        
            _hasMainBus = TryGetBus(_mainBusPath, out _mainBus);
            _hasMusicBus = TryGetBus(_musicBusPath, out _musicBus);
            _hasSfxBus = TryGetBus(_sfxBusPath, out _sfxBus);
        }

        private bool TryGetBus(string path, out Bus bus)
        {
            bus = default;
            if(string.IsNullOrEmpty(path)) return false;

            return RuntimeManager.StudioSystem.getBus(path, out bus) == FMOD.RESULT.OK;
        }

        private void OnEnable() {
            var root = _uiDocument.rootVisualElement;
            if (root == null) return;

            _modalRoot = root.Q<VisualElement>("SettingsBackdrop");
            _mainSlider = root.Q<Slider>("Sld_MainVol");
            _musicSlider = root.Q<Slider>("Sld_MusicVol");
            _sfxSlider = root.Q<Slider>("Sld_SfxVol");
            _fullscreenToggle = root.Q<Toggle>("Tgl_FullScreen");
            _qualityDropdown = root.Q<DropdownField>("Drp_Quality");
            _quitToMenuButton = root.Q<Button>("Btn_QuitToMenu");
            _closeButton = root.Q<Button>("Btn_CloseSettings");

            LoadSavedSettings();
            RegisterCallbacks();
            Hide();
        }

        private void OnDisable() {
            UnregisterCallbacks();
        }

        private void LoadSavedSettings()
        {
            float main = PlayerPrefs.GetFloat("Vol_Main", 1f);
            float music = PlayerPrefs.GetFloat("Vol_Music", 1f);
            float sfx = PlayerPrefs.GetFloat("Vol_Sfx", 1f);
            bool isFullScreen = PlayerPrefs.GetInt("DisplayFullScreen", Screen.fullScreen ? 1: 0) == 1;
            int qualityIndex = PlayerPrefs.GetInt("Display_Quality", QualitySettings.GetQualityLevel());

            if (_mainSlider != null) _mainSlider.SetValueWithoutNotify(main);
            if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(music);
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(sfx);
            if (_fullscreenToggle != null) _fullscreenToggle.SetValueWithoutNotify(isFullScreen);

            if (_qualityDropdown != null)
            {
                _qualityDropdown.choices = new List<string>(QualitySettings.names);
                _qualityDropdown.index = Mathf.Clamp(qualityIndex, 0, QualitySettings.names.Length - 1);
            }

            ApplyAudioVolumes(main, music, sfx);
            Screen.fullScreen = isFullScreen;
            QualitySettings.SetQualityLevel(qualityIndex);

            if (_quitToMenuButton != null)
            {
                _quitToMenuButton.style.display = _isGameplayScene ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (_closeButton != null)
            {
                _closeButton.text = _isGameplayScene ? "RESUME" : "BACK";
            }
        }

        private void RegisterCallbacks()
        {
            _mainSlider?.RegisterValueChangedCallback(OnMainChanged);
            _musicSlider?.RegisterValueChangedCallback(OnMusicChanged);
            _sfxSlider?.RegisterValueChangedCallback(OnSfxChanged);
            _fullscreenToggle?.RegisterValueChangedCallback(OnFullscreenChanged);
            _qualityDropdown?.RegisterValueChangedCallback(OnQualityChanged);

            if (_closeButton != null)
            {
                _closeButton.RegisterCallback<ClickEvent>(HandleCloseClicked);
                _closeButton.RegisterCallback<PointerEnterEvent>(HandleHover);
            }

            if (_quitToMenuButton != null)
            {
                _quitToMenuButton.RegisterCallback<ClickEvent>(HandleQuitToMenuClicked);
                _quitToMenuButton.RegisterCallback<PointerEnterEvent>(HandleHover);
            }
        }

        private void UnregisterCallbacks()
        {
            _mainSlider?.UnregisterValueChangedCallback(OnMainChanged);
            _musicSlider?.UnregisterValueChangedCallback(OnMusicChanged);
            _sfxSlider?.UnregisterValueChangedCallback(OnSfxChanged);
            _fullscreenToggle?.UnregisterValueChangedCallback(OnFullscreenChanged);
            _qualityDropdown?.UnregisterValueChangedCallback(OnQualityChanged);

            if (_closeButton != null)
            {
                _closeButton.UnregisterCallback<ClickEvent>(HandleCloseClicked);
                _closeButton.UnregisterCallback<PointerEnterEvent>(HandleHover);
            }

            if (_quitToMenuButton != null)
            {
                _quitToMenuButton.UnregisterCallback<ClickEvent>(HandleQuitToMenuClicked);
                _quitToMenuButton.UnregisterCallback<PointerEnterEvent>(HandleHover);
            }
        }
        private void OnMainChanged(ChangeEvent<float> evt)
        {
            if (_hasMainBus) _mainBus.setVolume(evt.newValue);
            PlayerPrefs.SetFloat("Vol_Master", evt.newValue);
        }

        private void OnMusicChanged(ChangeEvent<float> evt)
        {
            if (_hasMusicBus) _musicBus.setVolume(evt.newValue);
            PlayerPrefs.SetFloat("Vol_Music", evt.newValue);
        }

        private void OnSfxChanged(ChangeEvent<float> evt)
        {
            if (_hasSfxBus) _sfxBus.setVolume(evt.newValue);
            PlayerPrefs.SetFloat("Vol_SFX", evt.newValue);
        }

        private void OnFullscreenChanged(ChangeEvent<bool> evt)
        {
            Screen.fullScreen = evt.newValue;
            PlayerPrefs.SetInt("Display_Fullscreen", evt.newValue ? 1 : 0);
        }

        private void OnQualityChanged(ChangeEvent<string> evt)
        {
            int index = _qualityDropdown.index;
            if (index >= 0 )
            {
                QualitySettings.SetQualityLevel(index);
                PlayerPrefs.SetInt("Display_Quality", index);
            }
        }

        private void ApplyAudioVolumes(float main, float music, float sfx)
        {
            if (_hasMainBus) _mainBus.setVolume(main);
            if (_hasMusicBus) _musicBus.setVolume(music);
            if (_hasSfxBus) _sfxBus.setVolume(sfx);
        }

        private void HandleHover(PointerEnterEvent evt) => RuntimeManager.PlayOneShot(_hoverSound);

        private void HandleCloseClicked(ClickEvent evt)
        {
            RuntimeManager.PlayOneShot(_isGameplayScene ? _clickSound : _backSound);
            PlayerPrefs.Save();
            Hide();
        }

        private void HandleQuitToMenuClicked(ClickEvent evt)
        {
            RuntimeManager.PlayOneShot(_clickSound);
            PlayerPrefs.Save();
            Hide();

            if (SceneLoader.Instance != null)
            {
                Time.timeScale = 1f;
                SceneLoader.Instance.LoadScene(_mainMenuSceneName);
            }
            else
            {
                Time.timeScale = 1f;
                UnityEngine.SceneManagement.SceneManager.LoadScene(_mainMenuSceneName);
            }

        }

        public void Show()
        {
            if (_modalRoot == null) return;

            if (_modalRoot.parent != null && _modalRoot.parent.style.display == DisplayStyle.None)
            {
                _modalRoot.parent.style.display = DisplayStyle.Flex;
            }

            _modalRoot.style.display = DisplayStyle.Flex;
            OnSettingsToggled?.Invoke(true);
        }

        public void Hide()
        {
            if (_modalRoot == null) return;

            _modalRoot.style.display = DisplayStyle.None;
            OnSettingsToggled?.Invoke(false);
        }

        [ContextMenu("Test Show Settings")]
        private void TestShow() => Show();
        
        [ContextMenu("Test Hide Settings")]
        private void TestHide() => Hide();

    }
}