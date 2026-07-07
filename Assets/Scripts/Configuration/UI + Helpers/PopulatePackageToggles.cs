using System;
using System.Collections.Generic;
using System.Net.Sockets;
using TMPro;
using UnityEngine;

public class PopulatePackageToggles : MonoBehaviour {

	[Header("UI")]
	public Transform container;
	public GameObject colorPrefab;

	[Header("References")]
	public GenericPopulateToggles generic;
	public ConfigLibrary library;
	public CarPreview preview;
	public Func<CarConfiguration> currentEditingProvider;

	public void Populate(string selectedId) {
		if (generic == null || library == null) return;
		generic.currentEditingProvider = currentEditingProvider;
		// call generic populate with typed selectors and onSelected callback
		generic.Populate<ColorOption>(
			library.colors,
			new string[] { selectedId },
			c => c.id,
			c => c.displayName,
			(c, isOn) => {
				var cfg = currentEditingProvider?.Invoke();
				//if (cfg != null && isOn) cfg.packageId = c.id;
				preview.ApplyConfig(cfg);
			},
			container,
			colorPrefab,
			(c, go) => {
				if (c.option && go.transform.Find("Option").GetComponentInChildren<UnityEngine.UI.Image>()) {
					go.SetActive(true);
				}
			}
		);
	}

	public void ApplyAllowedSet(HashSet<string> allowed, string preferredId, bool hide = false, bool forceDeselect = true) {
		if (generic == null) return;
		generic.ApplyAllowedSet(container, allowed, preferredId, hide, forceDeselect);
	}
}