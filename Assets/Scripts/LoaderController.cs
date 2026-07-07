using System.Collections;
using UnityEngine;

public class LoaderController : MonoBehaviour
{
	public static LoaderController Instance { get; private set; }

	private Coroutine loaderRoutine;
	private float loaderStartTime;
	public float minimalLoaderTime = 0.5f;

	void Awake() {
		//if (Instance != null && Instance != this) { Destroy(gameObject); return; }
		Instance = this;
	}

	public void SetLoader(GameObject loaderObj, GameObject contentParent, bool on) {
		if (loaderRoutine != null) StopCoroutine(loaderRoutine);
		loaderRoutine = StartCoroutine(SetLoaderRoutine(loaderObj, contentParent, on));
	}

	private IEnumerator SetLoaderRoutine(GameObject loaderObj, GameObject contentParent, bool on) {
		float min = minimalLoaderTime;
		if (on) {
			if (contentParent != null) contentParent.SetActive(false);
			if (loaderObj != null) loaderObj.SetActive(true);
			loaderStartTime = Time.time;
			yield break;
		}
		else {
			float elapsed = Time.time - loaderStartTime;
			if (elapsed < min) yield return new WaitForSeconds(min - elapsed);
			if (loaderObj != null) loaderObj.SetActive(false);
			if (contentParent != null) contentParent.SetActive(true);
		}
	}

}
