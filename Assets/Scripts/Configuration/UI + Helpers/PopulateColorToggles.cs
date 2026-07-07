using System;
using System.Collections.Generic;
using System.Net.Sockets;
using TMPro;
using UnityEngine;

public class PopulateColorToggles : MonoBehaviour {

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
				if (cfg != null && isOn) cfg.colorId = c.id;
				preview.ApplyConfig(cfg);
			},
			container,
			colorPrefab,
			(c, go) => {
				var image = go.transform.Find("Background").GetComponentInChildren<UnityEngine.UI.Image>();
				if (image != null) {
					Color col = MaterialUtils.GetMainColorFromMaterial(c.bodyMaterial, Color.white);
					image.color = col;
				}
				var option = go.transform.Find("Option")?.gameObject;
				option.SetActive(c.option);
			}
		);
	}

	public void ApplyAllowedSet(HashSet<string> allowed, string preferredId, bool hide = false, bool forceDeselect = true) {
		if (generic == null) return;
		generic.ApplyAllowedSet(container, allowed, preferredId, hide, forceDeselect);
	}
}

public static class MaterialUtils {
	public static Color GetMainColorFromMaterial(Material mat, Color fallback) {
		if (mat == null) return fallback;

		// Standard shader uses "_Color"
		if (mat.HasProperty("_Color")) {
			return mat.GetColor("_Color");
		}
		// URP / HDRP Lit often uses "_BaseColor"
		if (mat.HasProperty("_BaseColor")) {
			return mat.GetColor("_BaseColor");
		}
		return fallback;
	}
}
