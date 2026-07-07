using UnityEngine;
using DG.Tweening;

public class LoaderAnimation : MonoBehaviour {
	[SerializeField] private float duration;

	private RectTransform rectTransform;
	private Vector3 endRotation;

	private void Awake() {
		rectTransform = GetComponent<RectTransform>();
		endRotation = new Vector3(0f, 0f, -360f);
		rectTransform.DORotate(endRotation, duration, RotateMode.FastBeyond360)
			.SetEase(Ease.InOutSine)
			.SetLoops(-1, LoopType.Restart);
	}
}
