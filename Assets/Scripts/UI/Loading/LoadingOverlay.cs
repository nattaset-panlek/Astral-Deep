using AstralDeep.Core;
using TMPro;
using UnityEngine;

namespace AstralDeep.UI
{
    /// <summary>
    /// Draws what <see cref="LoadingService"/> says. It covers in Awake, so the first frame of the game never
    /// shows an empty scene while the prefab stays see-through in Edit mode.
    /// </summary>
    public sealed class LoadingOverlay : MonoBehaviour
    {
        #region Inspector
        [SerializeField] private GameModeManager _manager;
        [SerializeField] private CanvasGroup _group;
        [SerializeField, Tooltip("Wordmark and small icon.")]
        private GameObject _boot;
        [SerializeField, Tooltip("Large icon and names.")]
        private GameObject _travel;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _subtitle;
        [SerializeField] private GameObject _bar;
        [SerializeField] private RectTransform _fill;
        #endregion

        #region Unity Lifecycle
        private void Awake() => CoverNow();

        // LateUpdate, so the boot request made in the manager's Start is already visible on the first frame.
        private void LateUpdate()
        {
            LoadingService loading = _manager != null ? _manager.Loading : null;
            if (loading != null)
                Show(loading);
        }
        #endregion

        #region Public API
        /// <summary>Hides the game at once, before the manager has started its first load.</summary>
        public void CoverNow()
        {
            _group.alpha = 1f;
            _group.blocksRaycasts = true;
        }

        /// <summary>Copies the state of the service to the screen.</summary>
        public void Show(LoadingService loading)
        {
            _group.alpha = loading.Cover;
            // Off when idle, or the invisible screen would take every click.
            _group.blocksRaycasts = loading.IsLoading;

            LoadRequest request = loading.Current;
            if (request == null)
            {
                _boot.SetActive(false);
                _travel.SetActive(false);
                return;
            }

            bool isBoot = request.Kind == LoadScreenKind.Boot;
            _boot.SetActive(isBoot);
            _travel.SetActive(!isBoot);
            _title.text = request.Title;
            _subtitle.text = string.IsNullOrEmpty(request.Subtitle) ? loading.Step : request.Subtitle;
            _bar.SetActive(request.Kind == LoadScreenKind.Progress);
            _fill.anchorMax = new Vector2(loading.Progress, 1f);
        }
        #endregion
    }
}
