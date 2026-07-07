using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// A simple panel manager: registers a UIElementAnimator and can show one panel
/// and hide the others
/// </summary>
public class PanelManager : MonoBehaviour {
	public static PanelManager Instance { get; private set; }

	private readonly List<UIElementAnimator> panels = new List<UIElementAnimator>();

	void Awake() {
		if (Instance != null && Instance != this) { Destroy(gameObject); return; }
		Instance = this;
	}

	public void Register(UIElementAnimator p) {
		if (p == null) return;
		if (!panels.Contains(p)) panels.Add(p);
	}

	public void Unregister(UIElementAnimator p) {
		if (p == null) return;
		panels.Remove(p);
	}

	public void TogglePanel(UIElementAnimator panel) {
		if (panel == null) return;

		if (panel.isVisible) {
			panel.Toggle();
			return;
		}

		// Hide others excepts this
		HideAllExcept(panel);

		// Toggle requested
		panel.Toggle();
	}

	public void HideAllExcept(UIElementAnimator except) {
		foreach (var p in panels.ToArray()) {
			if (p == null) continue;
			if (p == except) continue;
			if (p.isVisible) p.Toggle();
		}
	}

	// hide all panels
	public void HideAll() {
		foreach (var p in panels.ToArray()) if (p != null && p.isVisible) p.Toggle();
	}
}
