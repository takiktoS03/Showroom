using UnityEngine;
using UnityEngine.Localization;

[CreateAssetMenu(menuName = "CarOptions/VersionOption")]
public class VersionOption : ScriptableObject {
	public string id;
	public LocalizedString displayName;
	public LocalizedString description;

	public string[] allowedDriveIds;
	public string[] allowedColorIds;
	public string[] allowedRimsIds;
	public string[] allowedPackageIds;
}