using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

public class ConfirmationPopup : MonoBehaviour {
	[SerializeField] private UIElementAnimator animator;
	[SerializeField] private TextMeshProUGUI titleText;
	[SerializeField] private TextMeshProUGUI messageText;
	[SerializeField] private Button confirmButton;
	[SerializeField] private TextMeshProUGUI confirmText;
	[SerializeField] private Button cancelButton;
	[SerializeField] private TextMeshProUGUI cancelText;
	[SerializeField] private string tableCollectionName = "StringTable";

	private Action onConfirm;
	private Action onCancel;

	public void Show(string title, string message, string confirmButtonText, string cancelButtonText, Action confirmAction, Action cancelAction = null) {
		gameObject.SetActive(true);

		titleText.text = title;
		messageText.text = message;

		onConfirm = confirmAction;
		onCancel = cancelAction;

		confirmButton.onClick.RemoveAllListeners();
		confirmButton.onClick.AddListener(() => {
			onConfirm?.Invoke();
			Hide();
		});

		cancelButton.onClick.RemoveAllListeners();
		cancelButton.onClick.AddListener(() => {
			onCancel?.Invoke();
			Hide();
		});

		confirmText.text = confirmButtonText;
		cancelText.text = cancelButtonText;

		animator?.Toggle(true);
	}

	public IEnumerator Hide() {
		animator?.Toggle(false);
		yield return new WaitForSeconds(animator.duration);
		gameObject.SetActive(false);
	}

	public void ShowLocalized(string titleKey, string messageKey, string confirmKey, string cancelKey, Action confirmAction, Action cancelAction = null) {
		// asynchronous lookup is possible, but simplest:
		var title = LocalizationSettings.StringDatabase.GetLocalizedString(tableCollectionName, titleKey);
		var message = LocalizationSettings.StringDatabase.GetLocalizedString(tableCollectionName, messageKey);
		var confirm = LocalizationSettings.StringDatabase.GetLocalizedString(tableCollectionName, confirmKey);
		var cancel = LocalizationSettings.StringDatabase.GetLocalizedString(tableCollectionName, cancelKey);
		Show(title, message, confirm, cancel, confirmAction, cancelAction);
	}
}
