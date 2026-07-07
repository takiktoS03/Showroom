using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;

public class PopulateVersionToggles : MonoBehaviour {

	[Header("UI")]
	public Transform container;
	public GameObject versionPrefab;
	public TextMeshProUGUI descriptionText;

	[Header("References")]
	public GenericPopulateToggles generic;
	public ConfigLibrary library;
	public Func<CarConfiguration> currentEditingProvider;

	public event Action<AllowedSets> OnAllowedSetsChanged;

	private LocalizeStringEvent descriptionLSE;

	private void Awake() {
		if (descriptionText != null) {
			descriptionLSE = descriptionText.GetComponent<LocalizeStringEvent>();
			if (descriptionLSE == null) {
				descriptionLSE = descriptionText.gameObject.AddComponent<LocalizeStringEvent>();
				// make sure that LSE updates TMP_Text
				descriptionLSE.OnUpdateString.AddListener(s => descriptionText.text = s);
			}
		}
	}

	public void Populate(string selectedId) {
		if (generic == null || library == null) return;
		generic.currentEditingProvider = currentEditingProvider;
		// call generic populate with typed selectors and onSelected callback
		generic.Populate<VersionOption>(
			library.versions,
			new string[] { selectedId },
			v => v.id,
			v => v.displayName,
			(v, isOn) => {
				// onSelected: update currentEditing.versionId and descriptionText
				var cfg = currentEditingProvider?.Invoke();
				if (cfg != null && isOn) cfg.versionId = v.id;
				//if (descriptionText != null) descriptionText.text = v.description ?? "";
				if (descriptionLSE != null) {
					descriptionLSE.StringReference = v.description;
					descriptionLSE.RefreshString();
				}
				// apply constraints:
				var sets = GetAllowedSets(v.id);
				OnAllowedSetsChanged?.Invoke(sets);
			},
			containerOverride: container,
			prefabOverride: versionPrefab
		);
	}

	// public API: returns AllowedSets for given versionId (if null returns AllowedSets.All() => no constraints)
	public AllowedSets GetAllowedSets(string versionId) {
		if (string.IsNullOrEmpty(versionId)) return AllowedSets.All();
		var v = Array.Find(library.versions, x => x != null && x.id == versionId) as VersionOption;
		if (v == null) return AllowedSets.All();

		return new AllowedSets {
			driveIds = (v.allowedDriveIds == null || v.allowedDriveIds.Length == 0) ? null : new HashSet<string>(v.allowedDriveIds, StringComparer.Ordinal),
			colorIds = (v.allowedColorIds == null || v.allowedColorIds.Length == 0) ? null : new HashSet<string>(v.allowedColorIds, StringComparer.Ordinal),
			rimsIds = (v.allowedRimsIds == null || v.allowedRimsIds.Length == 0) ? null : new HashSet<string>(v.allowedRimsIds, StringComparer.Ordinal),
			packageIds = (v.allowedPackageIds == null || v.allowedPackageIds.Length == 0) ? null : new HashSet<string>(v.allowedPackageIds, StringComparer.Ordinal)
		};
	}

}