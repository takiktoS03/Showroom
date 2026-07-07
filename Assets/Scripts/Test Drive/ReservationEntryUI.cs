using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ReservationEntryUI : MonoBehaviour {
	[SerializeField] private TextMeshProUGUI labelText;   // eg. "14-08-2025 10:30"
	[SerializeField] private Button deleteButton;

	private Action<string> onDeleteRequested;

	public void Setup(Reservation r, Action<string> deleteCallback) {
		string who = string.IsNullOrEmpty(r.name) ? "(anon)" : r.name;

		labelText.text = $"{r.date} {r.time} {who}";

		onDeleteRequested = deleteCallback;

		deleteButton.onClick.RemoveAllListeners();
		deleteButton.onClick.AddListener(() => onDeleteRequested?.Invoke(r.id));
	}
}
