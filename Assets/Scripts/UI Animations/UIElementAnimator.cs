using UnityEngine;
using DG.Tweening;

public enum UIAnimationType { Slide, Scale }

public class UIElementAnimator : MonoBehaviour {
	public RectTransform target;
	public UIAnimationType animType = UIAnimationType.Slide;
	public Vector2 hiddenPos;
	public Vector2 visiblePos;
	public float duration = 0.3f;
	public Ease ease = Ease.OutCubic;

	[HideInInspector] public bool isVisible = false;

	// Start with hidden panel
	void Start() {
		target.anchoredPosition = hiddenPos;
		if (PanelManager.Instance != null) PanelManager.Instance.Register(this);
	}

	void OnDestroy() {
		if (PanelManager.Instance != null) PanelManager.Instance.Unregister(this);
	}

	public void Toggle() {
		isVisible = !isVisible;
		target.DOKill();

		switch (animType) {
			case UIAnimationType.Slide:
				target.DOAnchorPos(isVisible ? visiblePos : hiddenPos, duration).SetEase(ease);
				break;

			case UIAnimationType.Scale:
				target.DOScale(isVisible ? 1f : 0f, duration).SetEase(ease);
				break;
		}
	}

	public void Toggle(bool visible) {
		target.DOKill();

		switch (animType) {
			case UIAnimationType.Slide:
				target.DOAnchorPos(visible ? visiblePos : hiddenPos, duration).SetEase(ease);
				break;

			case UIAnimationType.Scale:
				target.DOScale(visible ? 1f : 0f, duration).SetEase(ease);
				break;
		}
	}
}