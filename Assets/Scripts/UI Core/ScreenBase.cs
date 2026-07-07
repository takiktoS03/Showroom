using UnityEngine;
using DG.Tweening;

public class ScreenBase : MonoBehaviour {
	public string screenName;
	public CanvasGroup group;
	public float fadeDuration = 0.3f;

	public virtual void Show() {
		group.DOKill();
		group.blocksRaycasts = true;
		group.interactable = true;
		group.DOFade(1f, fadeDuration);
	}

	public virtual void Hide() {
		group.DOKill();
		group.blocksRaycasts = false;
		group.interactable = false;
		group.DOFade(0f, fadeDuration);
	}

	public void HideImmediate() {
		group.alpha = 0f;
		group.blocksRaycasts = false;
		group.interactable = false;
	}
}
