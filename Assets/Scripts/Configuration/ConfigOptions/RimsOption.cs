using UnityEngine;
using UnityEngine.Localization;

[CreateAssetMenu(menuName = "CarOptions/RimsOption")]
public class RimsOption : ScriptableObject {
	public string id;
	public LocalizedString displayName;
	public Material colorMaterial;
}