using UnityEngine;
using UnityEngine.UI;

public class FlagDropdownSwap : MonoBehaviour {
	[SerializeField] private Button flagEN;
	[SerializeField] private Button flagPL;

	private void Awake() {
		flagEN.onClick.AddListener(() => SwitchTo(flagPL, flagEN));
		flagPL.onClick.AddListener(() => SwitchTo(flagEN, flagPL));

		// only EN flag at start
		flagEN.gameObject.SetActive(true);
		flagPL.gameObject.SetActive(false);
	}

	private void SwitchTo(Button show, Button hide) {
		hide.gameObject.SetActive(false);
		show.gameObject.SetActive(true);
	}
}
