using System;
using System.Collections.Generic;
using UnityEngine;

public class PopulateRimsToggles : MonoBehaviour {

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
		// call generic populate with typed selectors and onSelected callback, also set callback for setup item after populating
		generic.Populate<RimsOption>(
			library.rims,
			new string[] { selectedId },
			r => r.id,
			r => r.displayName,
			(r, isOn) => {
				var cfg = currentEditingProvider?.Invoke();
				if (cfg != null && isOn) {
					cfg.rimsId = r.id;
					Color rimColor = MaterialUtils.GetMainColorFromMaterial(r.colorMaterial, Color.white);
					cfg.rimsColorHex = CarPreview.ColorToHex(rimColor);
					preview.ApplyConfig(cfg);
				}
			},
			container,
			colorPrefab,
			(c, go) => {
				var image = go.transform.Find("Background").GetComponentInChildren<UnityEngine.UI.Image>();
				if (image != null) {
					Color col = MaterialUtils.GetMainColorFromMaterial(c.colorMaterial, Color.white);
					image.color = col;
				}
			}
		);
	}

	public void ApplyAllowedSet(HashSet<string> allowed, string preferredId, bool hide = false, bool forceDeselect = true) {
		if (generic == null) return;
		generic.ApplyAllowedSet(container, allowed, preferredId, hide, forceDeselect);
	}
}