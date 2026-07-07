using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FullscreenViewer : MonoBehaviour {
	public Image displayImage; // large image (Image or RawImage)
	public Image whiteBackground; // background opened with fullscreen
	public Button prevButton;
	public Button nextButton;

	private List<string> urls;
	private int currentIndex = 0;

	void Start() {
		if (prevButton != null) prevButton.onClick.AddListener(Prev);
		if (nextButton != null) nextButton.onClick.AddListener(Next);
		gameObject.SetActive(false);
	}

	public void Open(List<string> urlsList, int startIndex) {
		urls = urlsList;
		currentIndex = Mathf.Clamp(startIndex, 0, urls.Count - 1);
		whiteBackground.gameObject.SetActive(true);
		gameObject.SetActive(true);
		StartCoroutine(ShowCurrent());
	}

	IEnumerator ShowCurrent() {
		string url = urls[currentIndex];
		// first try original in cache
		var orig = GalleryImageCache.Instance.GetOriginal(url);
		if (orig != null) {
			SetDisplayTexture(orig);
			yield break;
		}
		// else start coroutine that downloads and waits
		yield return StartCoroutine(GalleryImageCache.Instance.GetOriginalCoroutine(url));
		var tex = GalleryImageCache.Instance.GetOriginal(url);
		if (tex != null) SetDisplayTexture(tex);
	}

	void SetDisplayTexture(Texture2D tex) {
		if (displayImage == null) return;
		var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
		displayImage.sprite = sprite;
		displayImage.preserveAspect = true;
	}

	public void Close() {
		displayImage.sprite = null;
		whiteBackground.gameObject.SetActive(false);
		gameObject.SetActive(false);
	}

	public void Prev() {
		if (urls == null || urls.Count == 0) return;
		currentIndex = (currentIndex - 1 + urls.Count) % urls.Count;
		StartCoroutine(ShowCurrent());
	}

	public void Next() {
		if (urls == null || urls.Count == 0) return;
		currentIndex = (currentIndex + 1) % urls.Count;
		StartCoroutine(ShowCurrent());
	}
}
