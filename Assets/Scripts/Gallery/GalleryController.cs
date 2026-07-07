using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.IO;

public class GalleryController : MonoBehaviour {
	[Header("Manifest")]
	[Tooltip("URL to manifest.txt (each line = full image)")]
	public string manifestUrl;
	public string baseUrl;

	[Header("UI Prefabs & refs")]
	public GameObject itemPrefab; // prefab with GalleryItemUI (Button + Image)
	public Transform content;     // GridLayoutGroup content
	public FullscreenViewer fullViewer;

	[Header("Loader & lists")]
	public LoaderController loader;
	public GameObject listLoaderObj;
	public GameObject listContentObj;

	[Header("Thumbnail")]
	public int thumbnailWidth = 385;
	public int thumbnailHeight = 250;

	private List<string> imageUrls = new List<string>();
	private List<GameObject> instantiatedItems = new List<GameObject>();

	public void OpenGallery() {
		StartCoroutine(LoadManifestAndPopulate());
	}

	public void CloseGallery() {
		StopAllCoroutines();
		ClearItems();
		if (loader != null) loader.SetLoader(listLoaderObj, listContentObj, false);
	}

	IEnumerator LoadManifestAndPopulate() {
		if (loader != null) loader.SetLoader(listLoaderObj, listContentObj, true);
		// basic validation
		if (string.IsNullOrWhiteSpace(manifestUrl)) {
			Debug.LogWarning("GalleryController: manifestUrl is empty.");
			if (loader != null) loader.SetLoader(listLoaderObj, listContentObj, false);
			yield break;
		}

		// fetch manifest
		string manifestText = null;
		using (UnityWebRequest uwr = UnityWebRequest.Get(manifestUrl)) {
			uwr.timeout = 15;
			yield return uwr.SendWebRequest();

#if UNITY_2020_1_OR_NEWER
			if (uwr.result == UnityWebRequest.Result.ConnectionError || uwr.result == UnityWebRequest.Result.ProtocolError) {
#else
            if (uwr.isNetworkError || uwr.isHttpError) {
#endif
				Debug.LogError($"GalleryController: manifest download failed: {uwr.error} ({manifestUrl})");
				if (loader != null) loader.SetLoader(listLoaderObj, listContentObj, false);
				//yield break;
			}
			manifestText = uwr.downloadHandler.text;
		}

		ParseManifest(manifestText);


		// instantiate UI entries
		ClearItems();
		for (int i = 0; i < imageUrls.Count; i++) {
			var url = imageUrls[i];
			var go = Instantiate(itemPrefab, content);
			instantiatedItems.Add(go);
			var ui = go.GetComponent<GalleryItemUI>();
			if (ui != null) ui.Setup(url, i, OnItemClicked);

			StartCoroutine(LoadThumbToItem(url, ui));
			yield return null;
		}
	}

	void ParseManifest(string txt) {
		imageUrls.Clear();
		var lines = txt.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
		foreach (var l in lines) {
			var trimmed = l.Trim();
			if (string.IsNullOrEmpty(trimmed)) continue;
			imageUrls.Add(baseUrl + trimmed);
		}
	}

	IEnumerator LoadThumbToItem(string url, GalleryItemUI ui) {
		if (ui == null) yield break;
		// ask cache to get thumbnail (may load original then create thumb)
		var req = GalleryImageCache.Instance.GetThumbnailCoroutine(url, thumbnailWidth, thumbnailHeight);
		yield return StartCoroutine(req);
		var tex = GalleryImageCache.Instance.GetThumbnail(url);
		if (tex != null) ui.SetImage(tex);
		if (loader != null) loader.SetLoader(listLoaderObj, listContentObj, false);
	}

	void ClearItems() {
		foreach (var g in instantiatedItems) if (g != null) Destroy(g);
		instantiatedItems.Clear();
	}

	void OnItemClicked(string url, int index) {
		// open fullscreen viewer and pass index/list
		if (fullViewer != null) {
			fullViewer.Open(imageUrls, index);
		}
	}
}
