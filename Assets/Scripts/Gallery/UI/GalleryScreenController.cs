using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

[RequireComponent(typeof(CanvasGroup))]
public class GalleryScreenController : MonoBehaviour {
	[Header("Refs")]
	public UIElementAnimator animator;        // animator controlling rect position of gallery window
	public GalleryController galleryController;
	private CanvasGroup canvasGroup;

	private bool isOpen = false;

	void Reset() {
		canvasGroup = GetComponent<CanvasGroup>();
	}

	void Awake() {
		if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
		// ensure initial state: hidden offscreen + not interactable
		if (animator != null) animator.isVisible = false;
		if (canvasGroup != null) {
			canvasGroup.alpha = 0f;
			canvasGroup.interactable = false;
			canvasGroup.blocksRaycasts = false;
		}
	}

	#region Public API
	public void OpenGallery() {
		if (isOpen) return;
		isOpen = true;

		// make interactable
		if (canvasGroup != null) {
			canvasGroup.blocksRaycasts = true;
			canvasGroup.interactable = true;
			canvasGroup.alpha = 1f;
		}

		// animate visible
		animator?.Toggle();
		galleryController?.OpenGallery();
	}

	public void CloseGallery() {
		if (!isOpen) return;
		isOpen = false;

		// animate hidden
		animator?.Toggle();
		// clear items and disable interactions
		if (canvasGroup != null) {
			canvasGroup.blocksRaycasts = false;
			canvasGroup.interactable = false;
			// keep alpha at 0 for hidden look
			canvasGroup.alpha = 0f;
		}
		galleryController?.CloseGallery();
	}

	#endregion
}
