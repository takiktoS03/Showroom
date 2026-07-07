using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ConfigEntryUI : MonoBehaviour {
	[SerializeField] private TextMeshProUGUI labelText;   // eg. "14-08-2025 10:30"
	[SerializeField] private Button selectButton;
	[SerializeField] private Button deleteButton;

	private string configId;
	private Action<string> onSelectRequested;
	private Action<string> onDeleteRequested;

	public void Setup(CarConfiguration r, Action<string> selectCallback, Action<string> deleteCallback) {
		configId = r.id;
		labelText.text = $"{r.name}  ({r.createdAt})";

		onDeleteRequested = deleteCallback;
		onSelectRequested = selectCallback;

		deleteButton.onClick.RemoveAllListeners();
		deleteButton.onClick.AddListener(() => onDeleteRequested?.Invoke(configId));

		selectButton.onClick.RemoveAllListeners();
		selectButton.onClick.AddListener(() => onSelectRequested?.Invoke(configId));
	}
}
