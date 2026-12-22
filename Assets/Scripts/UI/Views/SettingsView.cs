using System;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.UIElements;

namespace VampireService.UI
{
    public class SettingsView : MonoBehaviour
    {
        private const string PREF_VOL_MAIN = "Vol_Main";
        private const string PREF_VOL_MUSIC = "Vol_Music";
        private const string PREF_VOL_SFX = "Vol_Sfx";
        private const string PREF_VOL_AMBIENCE = "Vol_Ambience";
        private const string PREF_AUDIO_IN_BG = "Audio_RunInBackground";
        private const string PREF_FULLSCREEN = "Display_Fullscreen";
        private const string PREF_RES_INDEX = "Display_ResIndex";
        private const string PREF_VSYNC = "Display_VSync";
        private const string PREF_FPS_INDEX = "Display_FpsIndex";

        [Header("UI Document")]
        [SerializeField]
        private UIDocument _uiDocument;

        [Header("Scene Context")]
        [SerializeField]
        private bool _isGameplayScene = true;

        [SerializeField]
        private string _mainMenuSceneName = "MainMenu";

        [Header("FMOD Mixer Paths")]
        [SerializeField]
        private string _mainBusPath = "bus:/";

        [SerializeField]
        private string _musicBusPath = "bus:/Music";

        [SerializeField]
        private string _sfxBusPath = "bus:/SFX";

        [SerializeField]
        private string _ambienceBusPath = "bus:/Ambience";

        [Header("FMOD UI Sounds")]
        [SerializeField]
        private EventReference _hoverSound;

        [SerializeField]
        private EventReference _clickSound;

        [SerializeField]
        private EventReference _backSound;

        [SerializeField]
        private EventReference _sliderTickSound;

        [SerializeField]
        private float _sliderTickInterval = 0.08f;

        private float _lastSliderTickTime;

        public event Action<bool> OnSettingsToggled;

        private VisualElement _modalRoot;
        private Slider _mainSlider;
        private Slider _musicSlider;
        private Slider _sfxSlider;
        private Slider _ambienceSlider;
        private Toggle _bgAudioToggle;
        private Toggle _fullscreenToggle;
        private DropdownField _resolutionDropdown;
        private Toggle _vsyncToggle;
        private DropdownField _fpsCapDropdown;
        private Button _quitToMenuButton;
        private Button _closeButton;
        private Button _resetDefaultsButton;

        private List<Resolution> _filteredResolutions = new List<Resolution>();
        private readonly int[] _fpsOptions = { 30, 60, 120, 144, -1 }; // -1 = Unlimited
        private readonly List<string> _fpsLabels = new List<string>
        {
            "30 FPS",
            "60 FPS",
            "120 FPS",
            "144 FPS",
            "Unlimited",
        };

        private Bus _mainBus;
        private Bus _musicBus;
        private Bus _sfxBus;
        private Bus _ambienceBus;
        private bool _hasMainBus,
            _hasMusicBus,
            _hasSfxBus,
            _hasAmbienceBus;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplySavedSettingsOnLaunch()
        {
            SetBusVolumeStatic("bus:/", Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_VOL_MAIN, 0.8f)));
            SetBusVolumeStatic(
                "bus:/Music",
                Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_VOL_MUSIC, 0.8f))
            );
            SetBusVolumeStatic("bus:/SFX", Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_VOL_SFX, 0.8f)));
            SetBusVolumeStatic(
                "bus:/Ambience",
                Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_VOL_AMBIENCE, 0.8f))
            );

            Application.runInBackground = true;
            bool allowAudioInBg = PlayerPrefs.GetInt(PREF_AUDIO_IN_BG, 0) == 1;
            RuntimeManager.MuteAllEvents(!Application.isFocused && !allowAudioInBg);

#if !UNITY_WEBGL || UNITY_EDITOR
            bool isFullScreen = PlayerPrefs.GetInt(PREF_FULLSCREEN, 1) == 1;
            List<Resolution> filteredResolutions = GetFilteredResolutions(out int currentResIndex);

            if (filteredResolutions.Count > 0)
            {
                int savedResIndex = Mathf.Clamp(
                    PlayerPrefs.GetInt(PREF_RES_INDEX, currentResIndex),
                    0,
                    filteredResolutions.Count - 1
                );
                Resolution res = filteredResolutions[savedResIndex];
                Screen.SetResolution(res.width, res.height, isFullScreen);
            }
            else
            {
                Screen.fullScreen = isFullScreen;
            }
#endif

            bool isVSync = PlayerPrefs.GetInt(PREF_VSYNC, 1) == 1;
            QualitySettings.vSyncCount = isVSync ? 1 : 0;

            int[] fpsOptions = { 30, 60, 120, 144, -1 };
            int fpsIndex = Mathf.Clamp(
                PlayerPrefs.GetInt(PREF_FPS_INDEX, 1),
                0,
                fpsOptions.Length - 1
            );
            Application.targetFrameRate = fpsOptions[fpsIndex];
        }

        private static List<Resolution> GetFilteredResolutions(out int currentResIndex)
        {
            List<Resolution> filtered = new List<Resolution>();
            HashSet<string> seenLabels = new HashSet<string>();
            currentResIndex = 0;

            foreach (Resolution res in Screen.resolutions)
            {
                string label = $"{res.width} x {res.height}";
                if (seenLabels.Add(label))
                {
                    filtered.Add(res);
                    if (
                        res.width == Screen.currentResolution.width
                        && res.height == Screen.currentResolution.height
                    )
                    {
                        currentResIndex = filtered.Count - 1;
                    }
                }
            }

            return filtered;
        }

        private static void SetBusVolumeStatic(string path, float volume)
        {
            if (RuntimeManager.StudioSystem.getBus(path, out Bus bus) == FMOD.RESULT.OK)
            {
                bus.setVolume(volume);
            }
        }

        private void Awake()
        {
            if (_uiDocument == null)
                _uiDocument = GetComponent<UIDocument>();

            _hasMainBus = TryGetBus(_mainBusPath, out _mainBus);
            _hasMusicBus = TryGetBus(_musicBusPath, out _musicBus);
            _hasSfxBus = TryGetBus(_sfxBusPath, out _sfxBus);
            _hasAmbienceBus = TryGetBus(_ambienceBusPath, out _ambienceBus);
        }

        private bool TryGetBus(string path, out Bus bus)
        {
            bus = default;
            if (string.IsNullOrEmpty(path))
                return false;

            FMOD.RESULT result = RuntimeManager.StudioSystem.getBus(path, out bus);
            if (result != FMOD.RESULT.OK)
            {
                Debug.LogWarning(
                    $"[SettingsView] Failed to get FMOD bus at '{path}'. Result: {result}"
                );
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
            if (_modalRoot != null)
            {
                _modalRoot.focusable = true;
            }

            _mainSlider = root.Q<Slider>("Sld_MainVol");
            _musicSlider = root.Q<Slider>("Sld_MusicVol");
            _sfxSlider = root.Q<Slider>("Sld_SfxVol");
            _ambienceSlider = root.Q<Slider>("Sld_AmbienceVol");
            _bgAudioToggle = root.Q<Toggle>("Tgl_BgAudio");

            _fullscreenToggle = root.Q<Toggle>("Tgl_FullScreen");
            _resolutionDropdown = root.Q<DropdownField>("Drp_Resolution");
            _vsyncToggle = root.Q<Toggle>("Tgl_VSync");
            _fpsCapDropdown = root.Q<DropdownField>("Drp_FpsCap");

            _resetDefaultsButton = root.Q<Button>("Btn_ResetDefaults");
            _quitToMenuButton = root.Q<Button>("Btn_QuitToMenu");
            _closeButton = root.Q<Button>("Btn_CloseSettings");

            ConfigureSliderRange(_mainSlider);
            ConfigureSliderRange(_musicSlider);
            ConfigureSliderRange(_sfxSlider);
            ConfigureSliderRange(_ambienceSlider);

            LoadSavedSettings();
#if UNITY_WEBGL && !UNITY_EDITOR
            if (_fullscreenToggle != null)
                _fullscreenToggle.style.display = DisplayStyle.None;
            if (_resolutionDropdown != null)
                _resolutionDropdown.style.display = DisplayStyle.None;
#endif
            RegisterCallbacks();
            Hide();
        }

        private void OnDisable()
        {
            UnregisterCallbacks();
        }

        private void ConfigureSliderRange(Slider slider)
        {
            if (slider == null)
                return;
            slider.lowValue = 0f;
            slider.highValue = 1f;
        }

        private void LoadSavedSettings()
        {
            float main = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_VOL_MAIN, 0.8f));
            float music = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_VOL_MUSIC, 0.8f));
            float sfx = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_VOL_SFX, 0.8f));
            float ambience = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_VOL_AMBIENCE, 0.8f));
            bool allowAudioInBg = PlayerPrefs.GetInt(PREF_AUDIO_IN_BG, 0) == 1;

            bool isFullScreen = PlayerPrefs.GetInt(PREF_FULLSCREEN, Screen.fullScreen ? 1 : 0) == 1;

            _mainSlider?.SetValueWithoutNotify(main);
            _musicSlider?.SetValueWithoutNotify(music);
            _sfxSlider?.SetValueWithoutNotify(sfx);
            _ambienceSlider?.SetValueWithoutNotify(ambience);
            _bgAudioToggle?.SetValueWithoutNotify(allowAudioInBg);

            _fullscreenToggle?.SetValueWithoutNotify(isFullScreen);

            ApplyAudioVolumes(main, music, sfx, ambience);
            Application.runInBackground = true;
            RuntimeManager.MuteAllEvents(!Application.isFocused && !allowAudioInBg);
#if !UNITY_WEBGL || UNITY_EDITOR
            Screen.fullScreen = isFullScreen;
#endif

            if (_quitToMenuButton != null)
            {
                _quitToMenuButton.style.display = _isGameplayScene
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            }

            if (_closeButton != null)
            {
                _closeButton.text = _isGameplayScene ? "RESUME" : "BACK";
            }

            // 1. Resolution
            _filteredResolutions = GetFilteredResolutions(out int currentResIndex);
            List<string> resLabels = new List<string>(_filteredResolutions.Count);

            foreach (Resolution res in _filteredResolutions)
            {
                resLabels.Add($"{res.width} x {res.height}");
            }

            if (_resolutionDropdown != null && resLabels.Count > 0)
            {
                int savedResIndex = Mathf.Clamp(
                    PlayerPrefs.GetInt(PREF_RES_INDEX, currentResIndex),
                    0,
                    resLabels.Count - 1
                );

                _resolutionDropdown.choices = resLabels;
                _resolutionDropdown.SetValueWithoutNotify(resLabels[savedResIndex]);
                ApplyResolution(savedResIndex, isFullScreen);
            }

            // 2. VSync (1 = On, 0 = Off)
            bool isVSync = PlayerPrefs.GetInt(PREF_VSYNC, 1) == 1;
            _vsyncToggle?.SetValueWithoutNotify(isVSync);
            QualitySettings.vSyncCount = isVSync ? 1 : 0;

            // 3. FPS Cap (Note: Unity ignores targetFrameRate when VSync is On)
            int savedFpsIndex = Mathf.Clamp(
                PlayerPrefs.GetInt(PREF_FPS_INDEX, 1),
                0,
                _fpsOptions.Length - 1
            );
            if (_fpsCapDropdown != null)
            {
                _fpsCapDropdown.choices = _fpsLabels;
                _fpsCapDropdown.SetValueWithoutNotify(_fpsLabels[savedFpsIndex]);
                _fpsCapDropdown.SetEnabled(!isVSync);
            }
            Application.targetFrameRate = _fpsOptions[savedFpsIndex];
        }

        private void RegisterCallbacks()
        {
            _mainSlider?.RegisterValueChangedCallback(OnMainChanged);
            _musicSlider?.RegisterValueChangedCallback(OnMusicChanged);
            _sfxSlider?.RegisterValueChangedCallback(OnSfxChanged);
            _ambienceSlider?.RegisterValueChangedCallback(OnAmbienceChanged);
            _bgAudioToggle?.RegisterValueChangedCallback(OnBgAudioChanged);

            _fullscreenToggle?.RegisterValueChangedCallback(OnFullscreenChanged);
            _resolutionDropdown?.RegisterValueChangedCallback(OnResolutionChanged);
            _vsyncToggle?.RegisterValueChangedCallback(OnVSyncChanged);
            _fpsCapDropdown?.RegisterValueChangedCallback(OnFpsCapChanged);

            // _bgAudioToggle?.RegisterCallback<PointerEnterEvent>(HandleHover);
            // _fullscreenToggle?.RegisterCallback<PointerEnterEvent>(HandleHover);
            // _vsyncToggle?.RegisterCallback<PointerEnterEvent>(HandleHover);
            // _resolutionDropdown?.RegisterCallback<PointerEnterEvent>(HandleHover);
            // _fpsCapDropdown?.RegisterCallback<PointerEnterEvent>(HandleHover);

            // _mainSlider?.RegisterCallback<PointerEnterEvent>(HandleHover);
            // _musicSlider?.RegisterCallback<PointerEnterEvent>(HandleHover);
            // _sfxSlider?.RegisterCallback<PointerEnterEvent>(HandleHover);
            // _ambienceSlider?.RegisterCallback<PointerEnterEvent>(HandleHover);

            _resolutionDropdown?.RegisterCallback<PointerDownEvent>(
                HandleDropdownOpen,
                TrickleDown.TrickleDown
            );
            _fpsCapDropdown?.RegisterCallback<PointerDownEvent>(
                HandleDropdownOpen,
                TrickleDown.TrickleDown
            );

            // Controller / Keyboard focus navigation sounds (_hoverSound)
            _mainSlider?.RegisterCallback<FocusInEvent>(HandleFocusIn);
            _musicSlider?.RegisterCallback<FocusInEvent>(HandleFocusIn);
            _sfxSlider?.RegisterCallback<FocusInEvent>(HandleFocusIn);
            _ambienceSlider?.RegisterCallback<FocusInEvent>(HandleFocusIn);
            _bgAudioToggle?.RegisterCallback<FocusInEvent>(HandleFocusIn);
            _fullscreenToggle?.RegisterCallback<FocusInEvent>(HandleFocusIn);
            _resolutionDropdown?.RegisterCallback<FocusInEvent>(HandleFocusIn);
            _vsyncToggle?.RegisterCallback<FocusInEvent>(HandleFocusIn);
            _fpsCapDropdown?.RegisterCallback<FocusInEvent>(HandleFocusIn);
            _resetDefaultsButton?.RegisterCallback<FocusInEvent>(HandleFocusIn);
            _quitToMenuButton?.RegisterCallback<FocusInEvent>(HandleFocusIn);
            _closeButton?.RegisterCallback<FocusInEvent>(HandleFocusIn);

            // Controller / Keyboard submit sound when opening dropdowns (_clickSound)
            _resolutionDropdown?.RegisterCallback<NavigationSubmitEvent>(HandleNavigationSubmit);
            _fpsCapDropdown?.RegisterCallback<NavigationSubmitEvent>(HandleNavigationSubmit);

            _modalRoot?.RegisterCallback<NavigationCancelEvent>(HandleNavigationCancel);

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

            if (_resetDefaultsButton != null)
            {
                _resetDefaultsButton.RegisterCallback<ClickEvent>(HandleResetClicked);
                _resetDefaultsButton.RegisterCallback<PointerEnterEvent>(HandleHover);
            }
        }

        private void UnregisterCallbacks()
        {
            _mainSlider?.UnregisterValueChangedCallback(OnMainChanged);
            _musicSlider?.UnregisterValueChangedCallback(OnMusicChanged);
            _sfxSlider?.UnregisterValueChangedCallback(OnSfxChanged);
            _ambienceSlider?.UnregisterValueChangedCallback(OnAmbienceChanged);
            _bgAudioToggle?.UnregisterValueChangedCallback(OnBgAudioChanged);

            _fullscreenToggle?.UnregisterValueChangedCallback(OnFullscreenChanged);
            _resolutionDropdown?.UnregisterValueChangedCallback(OnResolutionChanged);
            _vsyncToggle?.UnregisterValueChangedCallback(OnVSyncChanged);
            _fpsCapDropdown?.UnregisterValueChangedCallback(OnFpsCapChanged);

            // _bgAudioToggle?.UnregisterCallback<PointerEnterEvent>(HandleHover);
            // _fullscreenToggle?.UnregisterCallback<PointerEnterEvent>(HandleHover);
            // _vsyncToggle?.UnregisterCallback<PointerEnterEvent>(HandleHover);
            // _resolutionDropdown?.UnregisterCallback<PointerEnterEvent>(HandleHover);
            // _fpsCapDropdown?.UnregisterCallback<PointerEnterEvent>(HandleHover);

            // _mainSlider?.UnregisterCallback<PointerEnterEvent>(HandleHover);
            // _musicSlider?.UnregisterCallback<PointerEnterEvent>(HandleHover);
            // _sfxSlider?.UnregisterCallback<PointerEnterEvent>(HandleHover);
            // _ambienceSlider?.UnregisterCallback<PointerEnterEvent>(HandleHover);

            _resolutionDropdown?.UnregisterCallback<PointerDownEvent>(
                HandleDropdownOpen,
                TrickleDown.TrickleDown
            );
            _fpsCapDropdown?.UnregisterCallback<PointerDownEvent>(
                HandleDropdownOpen,
                TrickleDown.TrickleDown
            );

            _mainSlider?.UnregisterCallback<FocusInEvent>(HandleFocusIn);
            _musicSlider?.UnregisterCallback<FocusInEvent>(HandleFocusIn);
            _sfxSlider?.UnregisterCallback<FocusInEvent>(HandleFocusIn);
            _ambienceSlider?.UnregisterCallback<FocusInEvent>(HandleFocusIn);
            _bgAudioToggle?.UnregisterCallback<FocusInEvent>(HandleFocusIn);
            _fullscreenToggle?.UnregisterCallback<FocusInEvent>(HandleFocusIn);
            _resolutionDropdown?.UnregisterCallback<FocusInEvent>(HandleFocusIn);
            _vsyncToggle?.UnregisterCallback<FocusInEvent>(HandleFocusIn);
            _fpsCapDropdown?.UnregisterCallback<FocusInEvent>(HandleFocusIn);
            _resetDefaultsButton?.UnregisterCallback<FocusInEvent>(HandleFocusIn);
            _quitToMenuButton?.UnregisterCallback<FocusInEvent>(HandleFocusIn);
            _closeButton?.UnregisterCallback<FocusInEvent>(HandleFocusIn);

            _resolutionDropdown?.UnregisterCallback<NavigationSubmitEvent>(HandleNavigationSubmit);
            _fpsCapDropdown?.UnregisterCallback<NavigationSubmitEvent>(HandleNavigationSubmit);

            _modalRoot?.UnregisterCallback<NavigationCancelEvent>(HandleNavigationCancel);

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

            if (_resetDefaultsButton != null)
            {
                _resetDefaultsButton.UnregisterCallback<ClickEvent>(HandleResetClicked);
                _resetDefaultsButton.UnregisterCallback<PointerEnterEvent>(HandleHover);
            }
        }

        private void ApplySingleBusVolume(bool hasBus, Bus bus, string prefKey, float rawValue)
        {
            if (float.IsNaN(rawValue))
                return;

            float clamped = Mathf.Clamp01(rawValue);
            if (hasBus)
            {
                bus.setVolume(clamped);
            }
            PlayerPrefs.SetFloat(prefKey, clamped);

            PlaySliderTick();
        }

        private void PlaySliderTick()
        {
            if (Time.unscaledTime - _lastSliderTickTime < _sliderTickInterval)
                return;

            _lastSliderTickTime = Time.unscaledTime;
            EventReference soundToPlay = !_sliderTickSound.IsNull ? _sliderTickSound : _clickSound;
            RuntimeManager.PlayOneShot(soundToPlay);
        }

        private void OnMainChanged(ChangeEvent<float> evt) =>
            ApplySingleBusVolume(_hasMainBus, _mainBus, PREF_VOL_MAIN, evt.newValue);

        private void OnMusicChanged(ChangeEvent<float> evt) =>
            ApplySingleBusVolume(_hasMusicBus, _musicBus, PREF_VOL_MUSIC, evt.newValue);

        private void OnSfxChanged(ChangeEvent<float> evt) =>
            ApplySingleBusVolume(_hasSfxBus, _sfxBus, PREF_VOL_SFX, evt.newValue);

        private void OnAmbienceChanged(ChangeEvent<float> evt) =>
            ApplySingleBusVolume(_hasAmbienceBus, _ambienceBus, PREF_VOL_AMBIENCE, evt.newValue);

        private void OnBgAudioChanged(ChangeEvent<bool> evt)
        {
            RuntimeManager.PlayOneShot(_clickSound);
            bool allowAudioInBg = evt.newValue;
            PlayerPrefs.SetInt(PREF_AUDIO_IN_BG, allowAudioInBg ? 1 : 0);
            RuntimeManager.MuteAllEvents(!Application.isFocused && !allowAudioInBg);
        }

        private void ApplyAudioVolumes(float main, float music, float sfx, float ambience)
        {
            if (_hasMainBus)
                _mainBus.setVolume(main);
            if (_hasMusicBus)
                _musicBus.setVolume(music);
            if (_hasSfxBus)
                _sfxBus.setVolume(sfx);
            if (_hasAmbienceBus)
                _ambienceBus.setVolume(ambience);
        }

        private void HandleHover(PointerEnterEvent evt)
        {
            if (evt.currentTarget is VisualElement ve && !ve.enabledInHierarchy)
                return;
            RuntimeManager.PlayOneShot(_hoverSound);
        }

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

        private void HandleResetClicked(ClickEvent evt)
        {
            RuntimeManager.PlayOneShot(_clickSound);
            ResetToDefaults();
        }

        public void ResetToDefaults()
        {
            PlayerPrefs.SetFloat(PREF_VOL_MAIN, 0.8f);
            PlayerPrefs.SetFloat(PREF_VOL_MUSIC, 0.8f);
            PlayerPrefs.SetFloat(PREF_VOL_SFX, 0.8f);
            PlayerPrefs.SetFloat(PREF_VOL_AMBIENCE, 0.8f);
            PlayerPrefs.SetInt(PREF_AUDIO_IN_BG, 0);
            PlayerPrefs.SetInt(PREF_FULLSCREEN, 1);
            PlayerPrefs.SetInt(PREF_RES_INDEX, Mathf.Max(0, _filteredResolutions.Count - 1));
            PlayerPrefs.SetInt(PREF_VSYNC, 1);
            PlayerPrefs.SetInt(PREF_FPS_INDEX, 1);

            PlayerPrefs.Save();

            LoadSavedSettings();
        }

        public void Show()
        {
            if (_modalRoot == null)
                return;

            if (_modalRoot.parent != null && _modalRoot.parent.style.display == DisplayStyle.None)
            {
                _modalRoot.parent.style.display = DisplayStyle.Flex;
                _modalRoot.parent.BringToFront();
            }

            _modalRoot.style.display = DisplayStyle.Flex;
            _mainSlider?.Focus();
            OnSettingsToggled?.Invoke(true);
        }

        public void Hide()
        {
            if (_modalRoot == null)
                return;

            _modalRoot.style.display = DisplayStyle.None;
            if (_modalRoot.parent != null && _modalRoot.parent.name == "SettingsModalInstance")
                _modalRoot.parent.style.display = DisplayStyle.None;

            OnSettingsToggled?.Invoke(false);
        }

        [ContextMenu("Reset Audio Settings to Default")]
        public void ResetAudioToDefault()
        {
            PlayerPrefs.SetFloat(PREF_VOL_MAIN, 0.8f);
            PlayerPrefs.SetFloat(PREF_VOL_MUSIC, 0.8f);
            PlayerPrefs.SetFloat(PREF_VOL_SFX, 0.8f);
            PlayerPrefs.SetFloat(PREF_VOL_AMBIENCE, 0.8f);
            PlayerPrefs.SetInt(PREF_AUDIO_IN_BG, 0);
            PlayerPrefs.Save();
            LoadSavedSettings();
        }

        private void ApplyResolution(int index, bool fullScreen)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if (_filteredResolutions.Count == 0)
                return;
            Resolution res = _filteredResolutions[index];
            Screen.SetResolution(res.width, res.height, fullScreen);
#endif
        }

        private void OnResolutionChanged(ChangeEvent<string> evt)
        {
            int index = _resolutionDropdown.index;
            if (index >= 0)
            {
                RuntimeManager.PlayOneShot(_clickSound);
                ApplyResolution(index, Screen.fullScreen);
                PlayerPrefs.SetInt(PREF_RES_INDEX, index);
            }
        }

        private void OnVSyncChanged(ChangeEvent<bool> evt)
        {
            RuntimeManager.PlayOneShot(_clickSound);
            bool enabled = evt.newValue;
            QualitySettings.vSyncCount = enabled ? 1 : 0;
            PlayerPrefs.SetInt(PREF_VSYNC, enabled ? 1 : 0);

            _fpsCapDropdown?.SetEnabled(!enabled);
        }

        private void OnFpsCapChanged(ChangeEvent<string> evt)
        {
            int index = _fpsCapDropdown.index;
            if (index >= 0 && index < _fpsOptions.Length)
            {
                RuntimeManager.PlayOneShot(_clickSound);
                Application.targetFrameRate = _fpsOptions[index];
                PlayerPrefs.SetInt(PREF_FPS_INDEX, index);
            }
        }

        private void OnFullscreenChanged(ChangeEvent<bool> evt)
        {
            RuntimeManager.PlayOneShot(_clickSound);
            int resIndex =
                _resolutionDropdown != null && _resolutionDropdown.index >= 0
                    ? _resolutionDropdown.index
                    : 0;
            ApplyResolution(resIndex, evt.newValue);
            PlayerPrefs.SetInt(PREF_FULLSCREEN, evt.newValue ? 1 : 0);
        }

        private void HandleDropdownOpen(PointerDownEvent evt)
        {
            if (evt.button != 0)
                return; // Left-click only
            if (evt.currentTarget is VisualElement ve && !ve.enabledInHierarchy)
                return;

            RuntimeManager.PlayOneShot(_clickSound);
        }

        private void HandleFocusIn(FocusInEvent evt)
        {
            if (evt.currentTarget is VisualElement ve && !ve.enabledInHierarchy)
                return;
            RuntimeManager.PlayOneShot(_hoverSound);
        }

        private void HandleNavigationSubmit(NavigationSubmitEvent evt)
        {
            if (evt.currentTarget is VisualElement ve && !ve.enabledInHierarchy)
                return;
            RuntimeManager.PlayOneShot(_clickSound);
        }

        private void HandleNavigationCancel(NavigationCancelEvent evt)
        {
            // Only close if the modal is currently visible
            if (_modalRoot == null || _modalRoot.style.display == DisplayStyle.None)
                return;

            evt.StopPropagation();
            RuntimeManager.PlayOneShot(_isGameplayScene ? _clickSound : _backSound);
            PlayerPrefs.Save();
            Hide();
        }
    }
}
