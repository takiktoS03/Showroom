using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

public class GenericPopulateToggles : MonoBehaviour {
	[Header("UI")]
	public Transform container;
	public GameObject optionPrefab;

	public Func<CarConfiguration> currentEditingProvider;

	// populating toggles from any table options
	public void Populate<T>(
		T[] options,
		string[] selectedIds,
		Func<T, string> idSelector,
		Func<T, LocalizedString> labelSelector,
		Action<T, bool> onSelected = null,
		Transform containerOverride = null,
		GameObject prefabOverride = null,
		Action<T, GameObject> perItemSetup = null,
		bool multiSelect = false) {

		var targetContainer = containerOverride ?? container;
		var prefab = prefabOverride ?? optionPrefab;
		
		if (targetContainer == null) {
			Debug.LogWarning("GenericPopulateToggles: container is null");
			return;
		}
		// cleanup
		foreach (Transform t in targetContainer) Destroy(t.gameObject);

		if (options == null || options.Length == 0) return;
		if (prefab == null) { Debug.LogWarning("GenericPopulateToggles: optionPrefab is null"); return; }

		// ensure toggle group only for single-select
		ToggleGroup tg = null;
		if (!multiSelect) {
			tg = targetContainer.GetComponent<ToggleGroup>();
			if (tg == null) tg = targetContainer.gameObject.AddComponent<ToggleGroup>();
			// ensure predictable state
			tg.SetAllTogglesOff();
		}
		// map for initial selection
		var selectedSet = new HashSet<string>(selectedIds ?? Array.Empty<string>(), StringComparer.Ordinal);
		var createdList = new List<(OptionToggle ot, T opt)>();

		foreach (var opt in options) {
			var go = Instantiate(prefab, targetContainer);
			var ot = go.GetComponentInChildren<OptionToggle>(true);
			if (ot == null) { Debug.LogWarning("optionPrefab missing OptionToggle"); continue; }

			string id = idSelector(opt);
			ot.optionId = id;

			// Ensure that label have LocalizeStringEvent
			LocalizeStringEvent lse = null;
			if (ot.label != null) {
				lse = ot.label.GetComponent<LocalizeStringEvent>();
				if (lse == null) lse = ot.label.gameObject.AddComponent<LocalizeStringEvent>();
				lse.OnUpdateString.RemoveAllListeners();
				lse.OnUpdateString.AddListener(s => ot.label.text = s);
				lse.StringReference = labelSelector(opt);
				lse.RefreshString();
			}

			if (ot.toggle != null) ot.toggle.group = multiSelect ? null : tg;
			ot.toggle.onValueChanged.RemoveAllListeners();

			ot.toggle.SetIsOnWithoutNotify(false);

			// capture local for closure
			var capturedOpt = opt;
			ot.toggle.onValueChanged.AddListener(isOn => {
				onSelected?.Invoke(capturedOpt, isOn);
			});
			perItemSetup?.Invoke(opt, go);

			createdList.Add((ot, opt));
		}

		// Apply initial selection(s) and notify callbacks so model is synced
		foreach (var (ot, opt) in createdList) {
			bool shouldBeOn = selectedSet.Contains(ot.optionId);
			if (shouldBeOn) {
				ot.toggle.SetIsOnWithoutNotify(true);
				// notify handler so it updates currentEditing etc.
				ot.toggle.onValueChanged.Invoke(true);
			}
		}

		// For single-select: if we had a selectedId, ensure group activation behavior
		if (!multiSelect && selectedIds != null && selectedIds.Length > 0) {
			var firstId = selectedIds[0];
			var chosen = targetContainer.GetComponentsInChildren<OptionToggle>(true).FirstOrDefault(x => x.optionId == firstId);
			if (chosen != null && chosen.toggle != null) {
				// Force Notify so other toggles get turned off properly
				chosen.toggle.SetIsOnWithoutNotify(true);
				chosen.toggle.onValueChanged.Invoke(true);
			}
		}
	}

	/// <summary>
	/// Enable/disable options in target container according to allowed set.
	/// If hide = true -> GameObject.SetActive(false) for disallowed (but that changes layout).
	/// If forceDeselect = true -> if a disallowed toggle is currently on, it will be turned off and callback invoked accordingly.
	/// </summary>
	public void ApplyAllowedSet(Transform targetContainer, HashSet<string> allowed, string preferredId = null, bool hide = false, bool forceDeselect = true) {
		if (targetContainer == null) return;
		var optionToggles = targetContainer.GetComponentsInChildren<OptionToggle>(true);
		if (optionToggles == null || optionToggles.Length == 0) return;

		var tg = targetContainer.GetComponent<ToggleGroup>();

		// if allowed == null treat it like there is no constraints
		if (allowed == null) {
			foreach (var ot in optionToggles) {
				if (ot == null) continue;
				if (hide) {
					ot.gameObject.SetActive(true);
				}
				if (ot.toggle != null) {
					ot.toggle.interactable = true;
				}
			}
			return;
		}

		foreach (var ot in optionToggles) {
			if (ot == null) continue;

			bool isAllowed = !string.IsNullOrEmpty(ot.optionId) && allowed.Contains(ot.optionId);

			if (hide) {
				ot.gameObject.SetActive(isAllowed);
			}
			else if (ot.toggle != null) {
				// no deleting from hierarchy, but manage interactability
				ot.toggle.interactable = isAllowed;
			}
			// if not allowed and we want to force unchecking - uncheck and notify listeners
			if (!isAllowed && forceDeselect && ot.toggle != null && ot.toggle.isOn) {
				ot.toggle.SetIsOnWithoutNotify(false);
				ot.toggle.onValueChanged.Invoke(false);
			}
		}

		// If preferredId provided and exists & allowed -> set it
		if (!string.IsNullOrEmpty(preferredId)) {
			var pref = optionToggles.FirstOrDefault(o => o != null && o.optionId == preferredId);
			if (pref != null && pref.toggle != null) {
				bool prefAllowed = allowed.Contains(pref.optionId) && (!hide || pref.gameObject.activeSelf);
				if (prefAllowed) {
					// turn it on and notify so model syncs
					pref.toggle.SetIsOnWithoutNotify(true);
					pref.toggle.onValueChanged.Invoke(true);
					return;
				}
			}
		}

		// For single-select groups: if no toggle is currently on, select first allowed automatically
		if (tg != null) {
			var chosen = optionToggles.FirstOrDefault(o => o != null && !string.IsNullOrEmpty(o.optionId)
														  && allowed.Contains(o.optionId)
														  && (hide ? o.gameObject.activeSelf : true)
														  && o.toggle != null);
			if (chosen != null && chosen.toggle != null) {
				chosen.toggle.SetIsOnWithoutNotify(true);
				chosen.toggle.onValueChanged.Invoke(true);
			}
		}
	}
}
