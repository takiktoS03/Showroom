using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

public class LanguageSwitcher : MonoBehaviour {
	[Header("Buttons")]
	[SerializeField] private Button flagEN;
	[SerializeField] private Button flagPL;

	[Header("Locale Codes (prefix or full)")]
	[SerializeField] private string enCode = "en";
	[SerializeField] private string plCode = "pl";

	private const string PrefKey = "selected_locale_code";

	private IEnumerator Start() {
		yield return LocalizationSettings.InitializationOperation;

		// get previous choice 
		var saved = PlayerPrefs.GetString(PrefKey, enCode);
		ApplyLocale(saved);

		if (flagEN) flagEN.onClick.AddListener(() => ApplyLocale(enCode));
		if (flagPL) flagPL.onClick.AddListener(() => ApplyLocale(plCode));
	}

	/// <summary>
	/// Set locale and change flag
	/// </summary>
	public void ApplyLocale(string code) {
		var locale = FindLocaleByCode(code);
		if (locale == null) {
			Debug.LogWarning($"Locale '{code}' not found in Available Locales.");
			return;
		}

		LocalizationSettings.SelectedLocale = locale;
		PlayerPrefs.SetString(PrefKey, locale.Identifier.Code);

		// Show opposite flag on UI
		bool isPLActive = IsLocaleMatch(locale, plCode);

		if (flagEN) flagEN.gameObject.SetActive(isPLActive);

		if (flagPL) flagPL.gameObject.SetActive(!isPLActive);
	}

	/// <summary>
	/// Find locale by full code or prefixs (eg. "en" matches "en-GB").
	/// </summary>
	private Locale FindLocaleByCode(string code) {
		var locales = LocalizationSettings.AvailableLocales.Locales;

		// try full match
		var exact = locales.FirstOrDefault(l =>
			string.Equals(l.Identifier.Code, code, System.StringComparison.OrdinalIgnoreCase));
		if (exact != null) return exact;

		// try prefix match (np. "en" -> "en-GB")
		var byPrefix = locales.FirstOrDefault(l =>
			l.Identifier.Code.StartsWith(code, System.StringComparison.OrdinalIgnoreCase));
		return byPrefix;
	}

	/// <summary>
	/// Check with local match the code
	/// </summary>
	private bool IsLocaleMatch(Locale locale, string code) {
		var loc = locale.Identifier.Code;
		return loc.Equals(code, System.StringComparison.OrdinalIgnoreCase)
			|| loc.StartsWith(code + "-", System.StringComparison.OrdinalIgnoreCase);
	}
}
