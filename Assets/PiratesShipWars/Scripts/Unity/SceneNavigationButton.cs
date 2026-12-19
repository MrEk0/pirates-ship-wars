using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PSW.Unity
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class SceneNavigationButton : MonoBehaviour
    {
        [SerializeField] private string _destination;

        [SerializeField] private GameObject _loading;
        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(OnClicked);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(OnClicked);
        }

        internal static void ShowBattleErrorOnReturn()
        {
            SceneManager.sceneLoaded += DisplayError;
        }

        private static void DisplayError(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= DisplayError;
            SceneNavigationButton control = FindFirstObjectByType<SceneNavigationButton>();
            if (control != null)
            {
                control.GetComponentInChildren<TMPro.TMP_Text>().text = "Ошибка боя. Повторить";
            }
        }

        private void OnClicked()
        {
            if (!_button.interactable)
            {
                return;
            }

            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(_destination))
            {
                Debug.LogError($"Scene '{_destination}' is missing from the build.", this);
                return;
            }

            _button.interactable = false;
            SceneManager.LoadSceneAsync(_destination, LoadSceneMode.Single);
        }
    }
}
