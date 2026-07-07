using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class CarPreview : MonoBehaviour {
	[Header("Renderers")]
	public MeshRenderer[] bodyRenderers;    // 2 renderers
	public Renderer[] rimRenderers;         // 4 (FL, FR, RL, RR)

	[Header("Rims material template")]
	public Material rimsMaterialTemplate;
	public string rimsColorProperty = "_Color";

	[Header("Library")]
	public ConfigLibrary library;

	// runtime instances
	private Material bodyMatInstance = null;
	private Material seamsMatInstance = null;
	private Material rimsMatInstance = null;

	void OnDestroy() {
		DestroyInstances();
	}

	void DestroyInstances() {
		if (bodyMatInstance != null) { Destroy(bodyMatInstance); bodyMatInstance = null; }
		if (seamsMatInstance != null) { Destroy(seamsMatInstance); seamsMatInstance = null; }
		if (rimsMatInstance != null) { Destroy(rimsMatInstance); rimsMatInstance = null; }
	}

	// --- public API: apply config
	public void ApplyConfig(CarConfiguration cfg) {
		// apply car body color (by ColorOption id)
		if (!string.IsNullOrEmpty(cfg.colorId)) {
			var opt = FindColorOptionById(cfg.colorId);
			if (opt != null && opt.bodyMaterial != null) {
				ApplyBodyMaterials(opt.bodyMaterial, opt.seamsMaterial);
			}
		}

		// apply rims color (if saved in cfg)
		if (!string.IsNullOrEmpty(cfg.rimsColorHex)) {
			if (TryParseHexColor(cfg.rimsColorHex, out Color rimColor)) {
				ApplyRimsColor(rimColor);
			}
		}
	}

	// apply a color material to both body renderers
	public void ApplyBodyMaterials(Material bodyBase, Material seamsBase) {
		if (bodyBase == null) {
			Debug.LogWarning("ApplyBodyMaterials: bodyBase null");
			return;
		}

		// recreating instances
		if (bodyMatInstance == null) bodyMatInstance = new Material(bodyBase);
		else bodyMatInstance.CopyPropertiesFromMaterial(bodyBase);

		if (seamsBase != null) {
			if (seamsMatInstance == null) seamsMatInstance = new Material(seamsBase);
			else seamsMatInstance.CopyPropertiesFromMaterial(seamsBase);
		}

		foreach (var r in bodyRenderers) {
			if (r == null) continue;

			var mats = r.sharedMaterials;
			// apply body & seams
			if (mats != null && mats.Length >= 2 && seamsMatInstance != null) {
				Material[] newMats = new Material[mats.Length];
				newMats[0] = bodyMatInstance;
				newMats[1] = seamsMatInstance;
				for (int i = 2; i < newMats.Length; i++) newMats[i] = mats[i] != null ? new Material(mats[i]) : bodyMatInstance;
				r.materials = newMats;
			}
			else {
				// if no seams, apply only to body (to first)
				r.material = bodyMatInstance;
			}
		}
	}

	// apply color to rims: create new instance from template and set color property
	public void ApplyRimsColor(Color color) {
		if (rimsMaterialTemplate == null) {
			Debug.LogWarning("ApplyRimsColor: rimsMaterialTemplate not assigned");
			return;
		}
		if (rimsMatInstance != null) Destroy(rimsMatInstance);
		rimsMatInstance = new Material(rimsMaterialTemplate);

		// set property color
		if (rimsMatInstance.HasProperty(rimsColorProperty)) {
			rimsMatInstance.SetColor(rimsColorProperty, color);
		}
		else {
			Debug.LogWarning("Rims material doesn't have property " + rimsColorProperty + " or _Color");
		}

		// apply to all rimRenderers
		foreach (var rr in rimRenderers) {
			if (rr == null) continue;
			rr.material = rimsMatInstance;
		}
	}

	// helper: find ColorOption
	ColorOption FindColorOptionById(string id) {
		if (string.IsNullOrEmpty(id) || library == null || library.colors == null) return null;
		for (int i = 0; i < library.colors.Length; ++i) {
			if (library.colors[i] != null && library.colors[i].id == id) return library.colors[i];
		}
		return null;
	}

	// helper: parse hex string into Color; accepts with or without leading '#'
	public static bool TryParseHexColor(string hex, out Color color) {
		color = Color.black;
		if (string.IsNullOrEmpty(hex)) return false;
		if (!hex.StartsWith("#")) hex = "#" + hex;
		return ColorUtility.TryParseHtmlString(hex, out color);
	}

	// helper: serialize Color to hex (RRGGBBAA)
	public static string ColorToHex(Color c) {
		return ColorUtility.ToHtmlStringRGBA(c);
	}

}
