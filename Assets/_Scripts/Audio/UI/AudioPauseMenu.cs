using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AudioSystem
{
    /// <summary>
    /// Controlador del menú de pausa y ajustes de audio (Esc abre/cierra).
    /// Conecta los 4 sliders (General, Música, Ambiente, FX) con AudioManager y PlayerPrefs.
    /// </summary>
    public class AudioPauseMenu : MonoBehaviour
    {
        [Header("UI Panel")]
        [SerializeField] private GameObject pausePanel;

        [Header("Volume Sliders (0 - 1)")]
        [SerializeField] private Slider generalSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider environmentSlider;
        [SerializeField] private Slider fxSlider;

        [Header("Optional Buttons")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button resetButton;

        [Header("UI Feedback Sounds (Opcional)")]
        [SerializeField] private SoundConfig openMenuSound = new SoundConfig { bus = AudioBus.FX, ignoreListenerPause = true };
        [SerializeField] private SoundConfig closeMenuSound = new SoundConfig { bus = AudioBus.FX, ignoreListenerPause = true };

        private bool _isPaused;

        private void Awake()
        {
            ConfigureSliderRange(generalSlider);
            ConfigureSliderRange(musicSlider);
            ConfigureSliderRange(environmentSlider);
            ConfigureSliderRange(fxSlider);

            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }
            _isPaused = false;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            SyncSlidersFromManager();
            RegisterListeners();
        }

        private void Update()
        {
            if (WasEscapePressed())
            {
                TogglePause();
            }
        }

        private void OnDestroy()
        {
            UnregisterListeners();
            if (_isPaused)
            {
                Time.timeScale = 1f;
            }
        }

        private bool WasEscapePressed()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                return true;

            return false;
        }

        public void TogglePause()
        {
            SetPaused(!_isPaused);
        }

        public void SetPaused(bool paused)
        {
            _isPaused = paused;
            Time.timeScale = _isPaused ? 0f : 1f;

            if (pausePanel != null)
            {
                pausePanel.SetActive(_isPaused);
            }

            if (_isPaused)
            {
                SyncSlidersFromManager();
                AudioEventBus.RaisePlaySound(openMenuSound);
            }
            else
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.SaveAllVolumes();
                }
                AudioEventBus.RaisePlaySound(closeMenuSound);
            }
        }

        public void ResetToDefaults()
        {
            if (AudioManager.Instance == null) return;
            AudioManager.Instance.ResetVolumesToDefault();
            SyncSlidersFromManager();
        }

        private void SyncSlidersFromManager()
        {
            if (AudioManager.Instance == null) return;

            if (generalSlider != null)
                generalSlider.SetValueWithoutNotify(AudioManager.Instance.GetBusVolume(AudioBus.Master));
            if (musicSlider != null)
                musicSlider.SetValueWithoutNotify(AudioManager.Instance.GetBusVolume(AudioBus.Music));
            if (environmentSlider != null)
                environmentSlider.SetValueWithoutNotify(AudioManager.Instance.GetBusVolume(AudioBus.Environment));
            if (fxSlider != null)
                fxSlider.SetValueWithoutNotify(AudioManager.Instance.GetBusVolume(AudioBus.FX));
        }

        private void RegisterListeners()
        {
            if (generalSlider != null) generalSlider.onValueChanged.AddListener(OnGeneralChanged);
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(OnMusicChanged);
            if (environmentSlider != null) environmentSlider.onValueChanged.AddListener(OnEnvironmentChanged);
            if (fxSlider != null) fxSlider.onValueChanged.AddListener(OnFXChanged);

            if (resumeButton != null) resumeButton.onClick.AddListener(HandleResumeClicked);
            if (resetButton != null) resetButton.onClick.AddListener(ResetToDefaults);
        }

        private void UnregisterListeners()
        {
            if (generalSlider != null) generalSlider.onValueChanged.RemoveListener(OnGeneralChanged);
            if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
            if (environmentSlider != null) environmentSlider.onValueChanged.RemoveListener(OnEnvironmentChanged);
            if (fxSlider != null) fxSlider.onValueChanged.RemoveListener(OnFXChanged);

            if (resumeButton != null) resumeButton.onClick.RemoveListener(HandleResumeClicked);
            if (resetButton != null) resetButton.onClick.RemoveListener(ResetToDefaults);
        }

        private void HandleResumeClicked() => SetPaused(false);
        private void OnGeneralChanged(float val) => AudioManager.Instance?.SetBusVolume(AudioBus.Master, val, true);
        private void OnMusicChanged(float val) => AudioManager.Instance?.SetBusVolume(AudioBus.Music, val, true);
        private void OnEnvironmentChanged(float val) => AudioManager.Instance?.SetBusVolume(AudioBus.Environment, val, true);
        private void OnFXChanged(float val) => AudioManager.Instance?.SetBusVolume(AudioBus.FX, val, true);

        private static void ConfigureSliderRange(Slider slider)
        {
            if (slider == null) return;
            slider.minValue = 0f;
            slider.maxValue = 1f;
        }
    }
}
