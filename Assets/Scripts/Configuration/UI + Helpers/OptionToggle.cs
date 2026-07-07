using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Toggle))]
public class OptionToggle : MonoBehaviour {
	[HideInInspector] public string optionId;
	public Toggle toggle;
	public TextMeshProUGUI label;

	[HideInInspector] public string description; // optional text stored on prefab

	void Reset() {
		toggle = GetComponent<Toggle>();
		label = GetComponentInChildren<TextMeshProUGUI>();
		//label = GetComponentInParent<GameObject>().GetComponentInChildren<TextMeshProUGUI>();
	}

	void Awake() {
		// linking in runtime to be sure
		if (toggle == null) toggle = GetComponent<Toggle>();
		if (label == null) label = GetComponentInChildren<TextMeshProUGUI>(true);
	}
}
