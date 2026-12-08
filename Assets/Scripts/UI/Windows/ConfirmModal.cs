using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AstralDeep.UI
{
    /// <summary>Asks before something that cannot be undone. Esc and the first button change nothing.</summary>
    public sealed class ConfirmModal : ModalUI
    {
        #region Inspector
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _message;
        [SerializeField] private Button _cancel;
        [SerializeField] private TMP_Text _cancelLabel;
        [SerializeField] private Button _confirm;
        [SerializeField] private TMP_Text _confirmLabel;
        #endregion

        #region State
        private ConfirmData _question;
        #endregion

        #region Private Methods
        protected override void OnInitialize()
        {
            _cancel.onClick.AddListener(Close);
            _confirm.onClick.AddListener(() =>
            {
                ConfirmData question = _question;
                Close();
                question.OnConfirm?.Invoke();
            });
        }

        protected override void OnOpen(object data)
        {
            _question = (ConfirmData)data;
            _title.text = _question.Title;
            _message.text = _question.Message;
            _cancelLabel.text = _question.Cancel;
            _confirmLabel.text = _question.Confirm;

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(_cancel.gameObject);
        }
        #endregion
    }
}
