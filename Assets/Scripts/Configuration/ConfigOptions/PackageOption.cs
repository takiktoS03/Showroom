using UnityEngine;
using UnityEngine.Localization;

[CreateAssetMenu(menuName = "CarOptions/PackageOption")]
public class PackageOption : ScriptableObject {
	public string id;
	public LocalizedString displayName;
	public bool option;
}
