using System.Collections.Generic;
using AstralDeep.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AstralDeep.UI
{
    /// <summary>Hands [UI] to every <see cref="IUIConsumer"/> of a content scene as it opens.</summary>
    public sealed class UISceneBinder : MonoBehaviour
    {
        #region Inspector
        [SerializeField] private GameModeManager _manager;
        [SerializeField] private UIRoot _ui;
        #endregion

        #region Unity Lifecycle
        private void OnEnable()
        {
            if (_manager != null)
                _manager.SceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            if (_manager != null)
                _manager.SceneLoaded -= OnSceneLoaded;
        }

        private void Start()
        {
            if (_manager == null || _manager.Settings == null)
                return;

            // Both live in Boot for the whole game, so there is nothing to unsubscribe.
            _manager.Settings.Changed += ApplySize;
            ApplySize();
        }
        #endregion

        #region Public API
        /// <summary>Binds every consumer below the roots, inactive objects included.</summary>
        public static void Bind(IEnumerable<GameObject> roots, UIRoot ui)
        {
            foreach (GameObject root in roots)
            {
                foreach (IUIConsumer consumer in root.GetComponentsInChildren<IUIConsumer>(true))
                    consumer.Bind(ui);
            }
        }
        #endregion

        #region Private Methods
        private void OnSceneLoaded(Scene scene) => Bind(scene.GetRootGameObjects(), _ui);

        private void ApplySize() => CanvasScaleBase.Apply(_ui.transform, _manager.Settings.Value.UiScale);
        #endregion
    }
}
