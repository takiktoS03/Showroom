using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;

public class UIManager : MonoBehaviour {
	public static UIManager instance { get; private set; }

	[Header("Root CanvasGroup")]
	public CanvasGroup rootGroup;

	[Header("Screens")]
	public List<ScreenBase> screens;

	void Awake() {
		if (instance != null && instance != this) {
			Destroy(gameObject);
			return;
		}
		instance = this;

		foreach (var s in screens) {
			s.HideImmediate();
		}
	}

	public void ShowScreen(string name) {
		foreach(var s in screens) {
			if (s.screenName == name) s.Show();
			else s.Hide();
		}
	}

	public void ToggleUI(bool visible, float fadeDuration = 0.3f) {
		rootGroup.DOKill();
		rootGroup.interactable = visible;
		rootGroup.blocksRaycasts = visible;
		rootGroup.DOFade(visible ? 1f : 0f, fadeDuration);
	}
}
