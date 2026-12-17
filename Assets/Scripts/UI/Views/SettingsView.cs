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
        [SerializeField] private string _ambienceBusPath = "bus:/Ambience";

        [Header("FMOD UI Sounds")]
        [SerializeField] private EventReference _hoverSound;
        [SerializeField] private EventReference _clickSound;
        [SerializeField] private EventReference _backSound;

        public event Action<bool> OnSettingsToggled;

        private VisualElement _modalRoot;
        private Slider _mainSlider;
        private Slider _musicSlider;
        private Slider _sfxSlider;
        private Slider _ambienceSlider;
        private Toggle _fullscreenToggle;
        private DropdownField _qualityDropdown;
        private Button _quitToMenuButton;
        private Button _closeButton;

        private Bus _mainBus;
        private Bus _musicBus;
        private Bus _sfxBus;
        private Bus _ambienceBus;
        private bool _hasMainBus, _hasMusicBus, _hasSfxBus, _hasAmbienceBus;

        private void Awake()
        {
            if (_uiDocument == null)
                _uiDocument = GetComponent<UIDocument>();

            _hasMainBus = TryGetBus(_mainBusPath, out _mainBus);
            _hasMusicBus = TryGetBus(_musicBusPath, out _musicBus);
            _hasSfxBus = TryGetBus(_sfxBusPath, out _sfxBus);
            _hasAmbienceBus = TryGetBus(_ambienceBusPath, out _ambienceBus);

            //Debug.Log($"[SettingsView] FMOD Buses Initialized -> Main: {_hasMainBus}, Music: {_hasMusicBus}, SFX: {_hasSfxBus}, Ambience: {_hasAmbienceBus}");
        }

        private bool TryGetBus(string path, out Bus bus)
        {
            bus = default;
            if (string.IsNullOrEmpty(path)) return false;

            FMOD.RESULT result = RuntimeManager.StudioSystem.getBus(path, out bus);
            if (result != FMOD.RESULT.OK)
            {
                Debug.LogWarning($"[SettingsView] Failed to get FMOD bus at '{path}'. Result: {result}");
                return false;
            }
            return true;
        }

        private void OnEnable()
        {
            var root = _uiDocument.rootVisualElement;
            if (root == null)
            {
                Debug.LogError("[SettingsView] rootVisualElement is null on Enable!");
                return;
            }

            _modalRoot = root.Q<VisualElement>("SettingsBackdrop");
            _mainSlider = root.Q<Slider>("Sld_MainVol");
            _musicSlider = root.Q<Slider>("Sld_MusicVol");
            _sfxSlider = root.Q<Slider>("Sld_SfxVol");
            _ambienceSlider = root.Q<Slider>("Sld_AmbienceVol");

            if (_mainSlider == null) Debug.LogWarning("[SettingsView] Could not find Slider 'Sld_MainVol' in UXML.");
            if (_musicSlider == null) Debug.LogWarning("[SettingsView] Could not find Slider 'Sld_MusicVol' in UXML.");
            if (_sfxSlider == null) Debug.LogWarning("[SettingsView] Could not find Slider 'Sld_SfxVol' in UXML.");
            if (_ambienceSlider == null) Debug.LogWarning("[SettingsView] Could not find Slider 'Sld_AmbienceVol' in UXML.");

            _fullscreenToggle = root.Q<Toggle>("Tgl_FullScreen");
            _qualityDropdown = root.Q<DropdownField>("Drp_Quality");
            _quitToMenuButton = root.Q<Button>("Btn_QuitToMenu");
            _closeButton = root.Q<Button>("Btn_CloseSettings");

            LoadSavedSettings();
            RegisterCallbacks();
            Hide();
        }

        private void OnDisable()
        {
            UnregisterCallbacks();
        }

        private void LoadSavedSettings()
        {
            float main = PlayerPrefs.GetFloat("Vol_Main", 1f);
            float music = PlayerPrefs.GetFloat("Vol_Music", 1f);
            float sfx = PlayerPrefs.GetFloat("Vol_Sfx", 1f);
            float ambience = PlayerPrefs.GetFloat("Vol_Ambience", 1f);

            //Debug.Log($"[SettingsView] Loaded PlayerPrefs -> Main: {main:F2}, Music: {music:F2}, SFX: {sfx:F2}, Ambience: {ambience:F2}");

            bool isFullScreen = PlayerPrefs.GetInt("Display_Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            int qualityIndex = PlayerPrefs.GetInt("Display_Quality", QualitySettings.GetQualityLevel());

            if (_mainSlider != null) _mainSlider.SetValueWithoutNotify(main);
            if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(music);
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(sfx);
            if (_ambienceSlider != null) _ambienceSlider.SetValueWithoutNotify(ambience);

            if (_fullscreenToggle != null) _fullscreenToggle.SetValueWithoutNotify(isFullScreen);

            if (_qualityDropdown != null)
            {
                _qualityDropdown.choices = new List<string>(QualitySettings.names);
                _qualityDropdown.index = Mathf.Clamp(qualityIndex, 0, QualitySettings.names.Length - 1);
            }

            ApplyAudioVolumes(main, music, sfx, ambience);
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
            _ambienceSlider?.RegisterValueChangedCallback(OnAmbienceChanged);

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
            _ambienceSlider?.UnregisterValueChangedCallback(OnAmbienceChanged);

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

        private void SetBusVolumeWithLog(string label, bool hasBus, Bus bus, float newValue, float prevValue)
        {
            if (!hasBus)
            {
                Debug.LogWarning($"[SettingsView] {label} Slider changed ({prevValue:F2} -> {newValue:F2}), but FMOD Bus handle is invalid.");
                return;
            }

            FMOD.RESULT setRes = bus.setVolume(newValue);
            FMOD.RESULT getRes = bus.getVolume(out float actualVolume, out float finalVolume);
            //Debug.Log($"[SettingsView] {label} Slider: {prevValue:F2} -> {newValue:F2} | SetResult: {setRes} | GetResult: {getRes} (Volume: {actualVolume:F2}, Final: {finalVolume:F2})");
        }

        private void OnMainChanged(ChangeEvent<float> evt)
        {
            SetBusVolumeWithLog("Main", _hasMainBus, _mainBus, evt.newValue, evt.previousValue);
            PlayerPrefs.SetFloat("Vol_Main", evt.newValue);
        }

        private void OnMusicChanged(ChangeEvent<float> evt)
        {
            SetBusVolumeWithLog("Music", _hasMusicBus, _musicBus, evt.newValue, evt.previousValue);
            PlayerPrefs.SetFloat("Vol_Music", evt.newValue);
        }

        private void OnSfxChanged(ChangeEvent<float> evt)
        {
            SetBusVolumeWithLog("SFX", _hasSfxBus, _sfxBus, evt.newValue, evt.previousValue);
            PlayerPrefs.SetFloat("Vol_Sfx", evt.newValue);
        }

        private void OnAmbienceChanged(ChangeEvent<float> evt)
        {
            SetBusVolumeWithLog("Ambience", _hasAmbienceBus, _ambienceBus, evt.newValue, evt.previousValue);
            PlayerPrefs.SetFloat("Vol_Ambience", evt.newValue);
        }

        private void OnFullscreenChanged(ChangeEvent<bool> evt)
        {
            Screen.fullScreen = evt.newValue;
            PlayerPrefs.SetInt("Display_Fullscreen", evt.newValue ? 1 : 0);
        }

        private void OnQualityChanged(ChangeEvent<string> evt)
        {
            int index = _qualityDropdown.index;
            if (index >= 0)
            {
                QualitySettings.SetQualityLevel(index);
                PlayerPrefs.SetInt("Display_Quality", index);
            }
        }

        private void ApplyAudioVolumes(float main, float music, float sfx, float ambience)
        {
            if (_hasMainBus) _mainBus.setVolume(main);
            if (_hasMusicBus) _musicBus.setVolume(music);
            if (_hasSfxBus) _sfxBus.setVolume(sfx);
            if (_hasAmbienceBus) _ambienceBus.setVolume(ambience);
            //Debug.Log($"[SettingsView] Applied initial audio volumes -> Main: {main:F2}, Music: {music:F2}, SFX: {sfx:F2}, Ambience: {ambience:F2}");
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
