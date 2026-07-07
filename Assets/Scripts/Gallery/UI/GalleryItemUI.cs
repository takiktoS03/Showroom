using UnityEngine;
using UnityEngine.UI;
using System;

public class GalleryItemUI : MonoBehaviour {
	public Image thumbnailImage;
	public Button button;
	private string url;
	private int index;
	private Action<string, int> onClicked;

	public void Setup(string imageUrl, int idx, Action<string, int> clicked) {
		url = imageUrl;
		index = idx;
		onClicked = clicked;
		if (button != null) {
			button.onClick.RemoveAllListeners();
			button.onClick.AddListener(() => onClicked?.Invoke(url, index));
		}
	}

	public void SetImage(Texture2D tex) {
		if (thumbnailImage == null) return;
		var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
		thumbnailImage.sprite = sprite;
		thumbnailImage.preserveAspect = true;
	}
}
