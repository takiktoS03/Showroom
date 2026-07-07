using DG.Tweening;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SplashController : MonoBehaviour {

	[SerializeField] private CanvasGroup blackFade;
	private bool interacted = false;
	private AsyncOperation preloadOp;

	void Start() {
		preloadOp = SceneManager.LoadSceneAsync("MainScene", LoadSceneMode.Additive);
		preloadOp.allowSceneActivation = false;
		blackFade.alpha = 0f;
	}

	void Update() {
		// On any input, continue
		if (!interacted && Input.anyKeyDown) {
			interacted = true;
			StartCoroutine(FadeAndLoadScene());
		}
	}

	IEnumerator FadeAndLoadScene() {
		yield return blackFade.DOFade(1f, 1f).WaitForCompletion();

		// launch MainScene
		preloadOp.allowSceneActivation = true;
		yield return preloadOp;

		Scene mainScene = SceneManager.GetSceneByName("MainScene");
		SceneManager.SetActiveScene(mainScene);

		UIManager.instance.ToggleUI(true, 1f);

		// Disable previous scene
		SceneManager.UnloadSceneAsync("SplashScene");
	}

}
