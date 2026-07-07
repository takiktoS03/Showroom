using UnityEngine;
using UnityEngine.Localization;

[CreateAssetMenu(menuName = "CarOptions/ColorOption")]
public class ColorOption : ScriptableObject {
	public string id;
	public LocalizedString displayName;
	public Material bodyMaterial;
	public Material seamsMaterial;
	public bool option;
}