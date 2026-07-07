using UnityEngine;
using UnityEngine.Localization;

[CreateAssetMenu(menuName = "CarOptions/DriveOption")]
public class DriveOption : ScriptableObject {
	public string id;
	public LocalizedString displayName;
}