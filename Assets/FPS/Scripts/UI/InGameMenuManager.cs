using System;
using Unity.FPS.Game;
using Unity.FPS.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Unity.FPS.UI
{
    public class InGameMenuManager : MonoBehaviour
    {
        const string k_PrefLookSensitivity = "FPS_LookSensitivity";
        const string k_PrefShadows = "FPS_Shadows";
        const string k_PrefFramerate = "FPS_Framerate";

        [Tooltip("Root GameObject of the menu used to toggle its activation")]
        public GameObject MenuRoot;

        [Tooltip("Master volume when menu is open")] [Range(0.001f, 1f)]
        public float VolumeWhenMenuOpen = 0.5f;

        [Tooltip("Slider component for look sensitivity")]
        public Slider LookSensitivitySlider;

        [Tooltip("Toggle component for shadows")]
        public Toggle ShadowsToggle;

        [Tooltip("Toggle component for invincibility")]
        public Toggle InvincibilityToggle;

        [Tooltip("Toggle component for framerate display")]
        public Toggle FramerateToggle;

        [Tooltip("GameObject for the controls")]
        public GameObject ControlImage;

        /// <summary>
        /// When true, PauseMenu or MainMenu owns opening/closing, cursor locking, and Time.timeScale.
        /// </summary>
        [NonSerialized] public bool ExternallyManaged;

        public event Action OnExternalCloseRequested;

        public bool IsOptionsOpen => MenuRoot != null && MenuRoot.activeSelf;

        PlayerInputHandler m_PlayerInputsHandler;
        Health m_PlayerHealth;
        FramerateCounter m_FramerateCounter;

        private InputAction m_SubmitAction;
        private InputAction m_CancelAction;
        private InputAction m_NavigateAction;
        private InputAction m_MenuAction;

        bool m_Initialized;

        void Awake()
        {
            EnsureInitialized();
        }

        void Start()
        {
            EnsureInitialized();
            ApplySavedSettingsToScene();
        }

        public void EnsureInitialized()
        {
            if (m_Initialized)
                return;

            m_Initialized = true;

            RefreshSceneTargets();

            if (MenuRoot != null)
                MenuRoot.SetActive(false);

            if (ControlImage != null)
                ControlImage.SetActive(false);

            ApplySavedSettingsToScene();
            SyncUIFromSettings();

            if (LookSensitivitySlider != null)
                LookSensitivitySlider.onValueChanged.AddListener(OnMouseSensitivityChanged);

            if (ShadowsToggle != null)
                ShadowsToggle.onValueChanged.AddListener(OnShadowsChanged);

            if (InvincibilityToggle != null)
                InvincibilityToggle.onValueChanged.AddListener(OnInvincibilityChanged);

            if (FramerateToggle != null)
                FramerateToggle.onValueChanged.AddListener(OnFramerateCounterChanged);

            if (InputSystem.actions != null)
            {
                m_SubmitAction = InputSystem.actions.FindAction("UI/Submit");
                m_CancelAction = InputSystem.actions.FindAction("UI/Cancel");
                m_NavigateAction = InputSystem.actions.FindAction("UI/Navigate");
                m_MenuAction = InputSystem.actions.FindAction("UI/Menu");

                m_SubmitAction?.Enable();
                m_CancelAction?.Enable();
                m_NavigateAction?.Enable();
                m_MenuAction?.Enable();
            }
        }

        void RefreshSceneTargets()
        {
            if (m_PlayerInputsHandler == null)
                m_PlayerInputsHandler = FindAnyObjectByType<PlayerInputHandler>();

            if (m_PlayerHealth == null && m_PlayerInputsHandler != null)
                m_PlayerHealth = m_PlayerInputsHandler.GetComponent<Health>();

            if (m_FramerateCounter == null)
                m_FramerateCounter = FindAnyObjectByType<FramerateCounter>();
        }

        void ApplySavedSettingsToScene()
        {
            RefreshSceneTargets();

            if (PlayerPrefs.HasKey(k_PrefLookSensitivity))
            {
                float sensitivity = PlayerPrefs.GetFloat(k_PrefLookSensitivity, 1f);
                if (m_PlayerInputsHandler != null)
                    m_PlayerInputsHandler.LookSensitivity = sensitivity;
            }

            if (PlayerPrefs.HasKey(k_PrefShadows))
            {
                bool shadows = PlayerPrefs.GetInt(k_PrefShadows, 1) != 0;
                QualitySettings.shadows = shadows ? ShadowQuality.All : ShadowQuality.Disable;
            }

            if (PlayerPrefs.HasKey(k_PrefFramerate))
            {
                bool showFps = PlayerPrefs.GetInt(k_PrefFramerate, 0) != 0;
                if (m_FramerateCounter != null && m_FramerateCounter.UIText != null)
                    m_FramerateCounter.UIText.gameObject.SetActive(showFps);
            }
        }

        void SyncUIFromSettings()
        {
            RefreshSceneTargets();

            float sensitivity = PlayerPrefs.HasKey(k_PrefLookSensitivity)
                ? PlayerPrefs.GetFloat(k_PrefLookSensitivity, 1f)
                : (m_PlayerInputsHandler != null ? m_PlayerInputsHandler.LookSensitivity : 1f);

            bool shadows = PlayerPrefs.HasKey(k_PrefShadows)
                ? PlayerPrefs.GetInt(k_PrefShadows, 1) != 0
                : QualitySettings.shadows != ShadowQuality.Disable;

            bool invincible = m_PlayerHealth != null && m_PlayerHealth.Invincible;

            bool showFps = PlayerPrefs.HasKey(k_PrefFramerate)
                ? PlayerPrefs.GetInt(k_PrefFramerate, 0) != 0
                : (m_FramerateCounter != null && m_FramerateCounter.UIText != null && m_FramerateCounter.UIText.gameObject.activeSelf);

            if (LookSensitivitySlider != null)
                LookSensitivitySlider.SetValueWithoutNotify(sensitivity);

            if (ShadowsToggle != null)
                ShadowsToggle.SetIsOnWithoutNotify(shadows);

            if (InvincibilityToggle != null)
                InvincibilityToggle.SetIsOnWithoutNotify(invincible);

            if (FramerateToggle != null)
                FramerateToggle.SetIsOnWithoutNotify(showFps);
        }

        public void OpenAsOptionsPanel()
        {
            ExternallyManaged = true;
            EnsureInitialized();
            SyncUIFromSettings();

            if (ControlImage != null)
                ControlImage.SetActive(false);

            if (MenuRoot != null)
                MenuRoot.SetActive(true);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        public bool HandleExternalEscape()
        {
            if (!IsOptionsOpen)
                return false;

            if (ControlImage != null && ControlImage.activeSelf)
            {
                ControlImage.SetActive(false);
                return true;
            }

            ClosePauseMenu();
            return true;
        }

        void Update()
        {
            if (ExternallyManaged)
                return;

            // Lock cursor when clicking outside of menu
            if (MenuRoot != null && !MenuRoot.activeSelf && Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if ((m_MenuAction != null && m_MenuAction.WasPressedThisFrame())
                || (MenuRoot != null && MenuRoot.activeSelf && m_CancelAction != null && m_CancelAction.WasPressedThisFrame()))
            {
                if (ControlImage != null && ControlImage.activeSelf)
                {
                    ControlImage.SetActive(false);
                    return;
                }

                SetPauseMenuActivation(MenuRoot == null || !MenuRoot.activeSelf);
            }

            if (m_NavigateAction != null && m_NavigateAction.ReadValue<Vector2>().y != 0)
            {
                if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null && LookSensitivitySlider != null)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                    LookSensitivitySlider.Select();
                }
            }
        }

        public void ClosePauseMenu()
        {
            if (ExternallyManaged)
            {
                if (ControlImage != null)
                    ControlImage.SetActive(false);

                if (MenuRoot != null)
                    MenuRoot.SetActive(false);

                OnExternalCloseRequested?.Invoke();
                return;
            }

            SetPauseMenuActivation(false);
        }

        void SetPauseMenuActivation(bool active)
        {
            if (MenuRoot == null)
                return;

            MenuRoot.SetActive(active);

            if (MenuRoot.activeSelf)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                Time.timeScale = 0f;
                AudioUtility.SetMasterVolume(VolumeWhenMenuOpen);

                if (EventSystem.current != null)
                    EventSystem.current.SetSelectedGameObject(null);
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                Time.timeScale = 1f;
                AudioUtility.SetMasterVolume(1);
            }
        }

        void OnMouseSensitivityChanged(float newValue)
        {
            PlayerPrefs.SetFloat(k_PrefLookSensitivity, newValue);
            PlayerPrefs.Save();

            RefreshSceneTargets();
            if (m_PlayerInputsHandler != null)
                m_PlayerInputsHandler.LookSensitivity = newValue;
        }

        void OnShadowsChanged(bool newValue)
        {
            PlayerPrefs.SetInt(k_PrefShadows, newValue ? 1 : 0);
            PlayerPrefs.Save();

            QualitySettings.shadows = newValue ? ShadowQuality.All : ShadowQuality.Disable;
        }

        void OnInvincibilityChanged(bool newValue)
        {
            RefreshSceneTargets();
            if (m_PlayerHealth != null)
                m_PlayerHealth.Invincible = newValue;
        }

        void OnFramerateCounterChanged(bool newValue)
        {
            PlayerPrefs.SetInt(k_PrefFramerate, newValue ? 1 : 0);
            PlayerPrefs.Save();

            RefreshSceneTargets();
            if (m_FramerateCounter != null && m_FramerateCounter.UIText != null)
                m_FramerateCounter.UIText.gameObject.SetActive(newValue);
        }

        public void OnShowControlButtonClicked(bool show)
        {
            if (ControlImage != null)
                ControlImage.SetActive(show);
        }
    }
}