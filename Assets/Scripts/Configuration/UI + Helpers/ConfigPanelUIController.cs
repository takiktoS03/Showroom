using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ConfigPanelUIController : MonoBehaviour {
	[Header("Populators")]
	public PopulateVersionToggles versionPopulator;
	public GenericPopulateToggles drivePopulator;
	public PopulateColorToggles colorPopulator;
	public PopulateRimsToggles rimsPopulator;
	public GenericPopulateToggles packagePopulator;

	[Header("Loader & lists")]
	public LoaderController loader;
	public GameObject listLoaderObj;
	public GameObject listContentObj;
	public GameObject editorLoaderObj;
	public GameObject editorContentObj;
	[SerializeField] private ConfirmationPopup confirmationPopup;

	[Header("List")]
	public GameObject pageList;
	public GameObject pageEditor;
	public Transform listContent;
	public GameObject entryPrefab;

	[Header("Links")]
	public CarPreview preview;
	public ConfigLibrary library;

	[HideInInspector] public CarConfiguration currentEditing;
	private string currentOriginalId;

	void Start() {
		versionPopulator.currentEditingProvider = () => currentEditing;
		versionPopulator.OnAllowedSetsChanged += ApplyAllowedSets;
		drivePopulator.currentEditingProvider = () => currentEditing;
		colorPopulator.currentEditingProvider = () => currentEditing;
		rimsPopulator.currentEditingProvider = () => currentEditing;
		packagePopulator.currentEditingProvider = () => currentEditing;
		ShowList();
	}

	void OnDestroy() {
		if (versionPopulator != null) versionPopulator.OnAllowedSetsChanged -= ApplyAllowedSets;
	}

	public void ShowList() {
		pageList.SetActive(true);
		pageEditor.SetActive(false);
		RefreshList();
	}

	void RefreshList() {
		StartCoroutine(RefreshListCoroutine());
	}

	private IEnumerator RefreshListCoroutine() {
		loader.SetLoader(listLoaderObj, listContentObj, true);

		foreach (Transform t in listContentObj.transform) Destroy(t.gameObject);
		yield return null;

		// Sorting configs by its id to ensure same position in UI list
		var configs = ConfigManager.Instance.configs
		.OrderBy(c => c.id, StringComparer.Ordinal)
		.ToList();

		foreach (var cfg in configs) {
			var go = Instantiate(entryPrefab, listContentObj.transform);
			var ui = go.GetComponent<ConfigEntryUI>();
			ui.Setup(cfg, OnEntrySelected, OnEntryDeleteRequested);
		}

		loader.SetLoader(listLoaderObj, listContentObj, false);
	}

	private void OnEntrySelected(string id) {
		var original = ConfigManager.Instance.configs.Find(x => x.id == id);

		// Copy for edition
		currentEditing = JsonUtility.FromJson<CarConfiguration>(
			JsonUtility.ToJson(original)
		);

		currentOriginalId = id;
		OpenEditor(currentEditing);
	}

	private void OnEntryDeleteRequested(string id) {
		confirmationPopup.ShowLocalized(
			"PConfTitle",
			"PConfDesc",
			"PMainBut",
			"PAltBut",
			() => {
				ConfigManager.Instance.DeleteConfig(id);
				RefreshList();
				StartCoroutine(confirmationPopup.Hide());
			},
			() => {
				StartCoroutine(confirmationPopup.Hide());
			}
		);
	}

	private string GetNextConfigNameFromCounter() {
		int counter = PlayerPrefs.GetInt("cfg_counter", 0);
		counter++;
		PlayerPrefs.SetInt("cfg_counter", counter);
		PlayerPrefs.Save();
		return $"Config {counter}";
	}

	public void CreateNew() {
		var cfg = new CarConfiguration {
			id = "cfg-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"),
			name = GetNextConfigNameFromCounter(),
			createdAt = DateTime.Now.ToString("dd-MM-yyyy HH:mm"),
			lastSavedAt = DateTime.Now.ToString("dd-MM-yyyy HH:mm"),
			versionId = library.versions.Length > 0 ? library.versions[0].id : "",
			driveId = library.drives.Length > 0 ? library.drives[0].id : "",
			colorId = library.colors.Length > 0 ? library.colors[0].id : "",
			rimsId = library.rims.Length > 0 ? library.rims[0].id : "",
			rimsColorHex = "",
			packageIds = library.packages.Length > 0 ? new string[] { library.packages[0].id } : new string[0]
		};
		currentEditing = cfg;
		OpenEditor(cfg);
	}

	void OpenEditor(CarConfiguration cfg) {
		pageList.SetActive(false);
		pageEditor.SetActive(true);
		loader.SetLoader(editorLoaderObj, editorContentObj, true);

		currentEditing = cfg;		

		drivePopulator.currentEditingProvider = () => currentEditing;
		drivePopulator.Populate(library.drives, new string[] { cfg.driveId }, d => d.id, d => d.displayName, (d, isOn) => {
			currentEditing.driveId = d.id;
		},
		containerOverride: drivePopulator.container,
		prefabOverride: drivePopulator.optionPrefab);

		colorPopulator.library = library;
		colorPopulator.currentEditingProvider = () => currentEditing;
		colorPopulator.Populate(cfg.colorId);

		rimsPopulator.library = library;
		rimsPopulator.currentEditingProvider = () => currentEditing;
		rimsPopulator.Populate(cfg.rimsId);

		packagePopulator.Populate(library.packages, cfg.packageIds, p => p.id, p => p.displayName, (p, isOn) => {
			var c = currentEditing;
			if (c == null) return;
			var set = new HashSet<string>(c.packageIds ?? Array.Empty<string>(), StringComparer.Ordinal);
			if (isOn) set.Add(p.id);
			else set.Remove(p.id);
			c.packageIds = set.ToArray();
		},
		containerOverride: packagePopulator.container,
		prefabOverride: packagePopulator.optionPrefab,
		perItemSetup: (p, go) => {
			var option = go.transform.Find("Option")?.gameObject;
			option.SetActive(p.option);
		},
		multiSelect: true);

		versionPopulator.library = library;
		versionPopulator.currentEditingProvider = () => currentEditing;
		versionPopulator.Populate(cfg.versionId);

		preview.ApplyConfig(currentEditing);
		loader.SetLoader(editorLoaderObj, editorContentObj, false);
	}

	private void ApplyAllowedSets(AllowedSets sets) {
		// apply to each populator's container
		drivePopulator.ApplyAllowedSet(drivePopulator.container, sets?.driveIds, currentEditing?.driveId, hide: false, forceDeselect: true);
		colorPopulator.ApplyAllowedSet(sets?.colorIds, currentEditing?.colorId, hide: false, forceDeselect: true);
		rimsPopulator.ApplyAllowedSet(sets?.rimsIds, currentEditing?.rimsId, hide: false, forceDeselect: true);
		packagePopulator.ApplyAllowedSet(packagePopulator.container, sets?.packageIds, hide: false, forceDeselect: true);

		if (currentEditing != null) {
			// drive
			if (sets?.driveIds != null && !sets.driveIds.Contains(currentEditing.driveId)) {
				// pick first allowed or clear
				var first = drivePopulator.container.GetComponentsInChildren<OptionToggle>(true).FirstOrDefault(x => sets.driveIds.Contains(x.optionId));
				currentEditing.driveId = first != null ? first.optionId : "";
			}

			// color
			if (sets?.colorIds != null && !sets.colorIds.Contains(currentEditing.colorId)) {
				var first = colorPopulator.container.GetComponentsInChildren<OptionToggle>(true).FirstOrDefault(x => sets.colorIds.Contains(x.optionId));
				currentEditing.colorId = first != null ? first.optionId : "";
			}

			// rims
			if (sets?.rimsIds != null && !sets.rimsIds.Contains(currentEditing.rimsId)) {
				var first = rimsPopulator.container.GetComponentsInChildren<OptionToggle>(true).FirstOrDefault(x => sets.rimsIds.Contains(x.optionId));
				currentEditing.rimsId = first != null ? first.optionId : "";
			}

			// packages: remove invalids from array
			if (sets?.packageIds != null && currentEditing.packageIds != null) {
				var s = new HashSet<string>(currentEditing.packageIds, StringComparer.Ordinal);
				s.IntersectWith(sets.packageIds);
				currentEditing.packageIds = s.ToArray();
			}
		}
	}

	public void SaveCurrentFromUI() {
		currentEditing.lastSavedAt = DateTime.Now.ToString("dd-MM-yyyy HH:mm");
		preview.ApplyConfig(currentEditing);

		// Overwriting the original in memory
		var idx = ConfigManager.Instance.configs.FindIndex(c => c.id == currentOriginalId);
		if (idx >= 0) {
			ConfigManager.Instance.configs[idx] = JsonUtility.FromJson<CarConfiguration>(
				JsonUtility.ToJson(currentEditing)
			);
		}

		ConfigManager.Instance.SaveConfig(currentEditing);

		ShowList();
	}


	public void BackToList() {
		ShowList();
	}
}
