using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraOrbit : MonoBehaviour {
	[Header("References")]
	public Transform target;
	public Transform cameraTransform;
	public CanvasGroup fadeCanvas;

	[Header("Rotation")]
	public float rotationSpeed = 0.5f;
	public float minY = 15f;
	public float maxY = 70f;
	public float rotationDamp = 10f;

	[Header("Zoom")]
	public float zoomSpeed = 0.5f;
	public float minZoom = 3.5f;
	public float maxZoom = 5.5f;
	public float zoomDamp = 4f;

	[Header("Collision")]
	public string collisionLayer = "Studio";
	public float collisionRadius = 0.3f;
	public float collisionOffset = 0.2f;

	[Header("Presets")]
	public List<CameraPreset> cameraPresets;
	private int currentPresetIndex = 0;

	[Header("Screensaver")]
	public float idleTimeToStart = 30f;
	public float autoOrbitSpeedX = 10f;         // degrees/s
	public float autoNoiseAmplitude = 5f;       // max degrees of deviation in the Y axis
	public float autoNoiseFrequency = 0.2f;     // Perlin frequency
	private bool autoMode = false;
	private float idleTimer = 0f;
	private float noiseSeed;

	private Vector2 targetRotation = new Vector2(-90f, 30f);
	private Vector2 currentRotation;

	private float targetZoom;
	private float currentZoom;

	private bool isInOverrideView = false;


	void Start() {
		targetZoom = maxZoom;
		currentZoom = targetZoom;
		currentRotation = targetRotation;
		noiseSeed = Random.Range(0f, 100f);
	}

	void Update() {
		if (Input.anyKey || Input.touchCount > 0 || Input.mouseScrollDelta.y != 0) {
			if (autoMode) StartCoroutine(ExitAutoMode());
			idleTimer = 0f;
		}
		else {
			idleTimer += Time.deltaTime;
			if (!autoMode && idleTimer >= idleTimeToStart) {
				StartCoroutine(EnterAutoMode());
			}
		}

		if (!autoMode) {
			if (Input.GetKeyDown(KeyCode.V)) {
				FadeTransition(() => SwitchCameraView());
			}
			HandleRotation();
			HandleZoom();
		}
		ApplyCameraPosition();
	}

	IEnumerator EnterAutoMode() {
		autoMode = true;
		yield return fadeCanvas.DOFade(1f, 0.5f).WaitForCompletion();

		UIManager.instance.ToggleUI(false);

		// set normal pivot
		isInOverrideView = false;
		transform.position = target.position;
		// light fade
		yield return fadeCanvas.DOFade(0f, 0.5f).WaitForCompletion();
	}

	IEnumerator ExitAutoMode() {
		autoMode = false;
		yield return fadeCanvas.DOFade(1f, 0.5f).WaitForCompletion();

		UIManager.instance.ToggleUI(true);

		// after fade out go back into normal camera
		currentRotation = targetRotation;
		transform.position = target.position;
		cameraTransform.localPosition = new Vector3(0, 0, -currentZoom);
		yield return fadeCanvas.DOFade(0f, 0.5f).WaitForCompletion();
	}

	void HandleRotation() {
#if UNITY_EDITOR
		if (Input.GetMouseButton(0)) {
			Vector2 delta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * rotationSpeed * 10f;
			targetRotation.x += delta.x;
			targetRotation.y -= delta.y;
			targetRotation.y = Mathf.Clamp(targetRotation.y, minY, maxY);
		}
#else
        if (Input.touchCount == 1) {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Moved) {
				float dpi = Screen.dpi > 0 ? Screen.dpi : 160f;
				Vector2 inches = touch.deltaPosition / dpi;
				float screenFactor = Mathf.Min(Screen.width, Screen.height) / dpi;

				Vector2 delta = inches * rotationSpeed * screenFactor * 100f;

                targetRotation.x += delta.x;
                targetRotation.y -= delta.y;
                targetRotation.y = Mathf.Clamp(targetRotation.y, minY, maxY);
            }
        }
#endif

		// Damping
		currentRotation = Vector2.Lerp(currentRotation, targetRotation, Time.deltaTime * rotationDamp);
	}

	void HandleZoom() {
		float zoomDelta = 0f;

#if UNITY_EDITOR
		zoomDelta = -Input.GetAxis("Mouse ScrollWheel") * zoomSpeed * 10f;
#else
        if (Input.touchCount == 2) {
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);
            float prevDist = (t0.position - t0.deltaPosition - (t1.position - t1.deltaPosition)).magnitude;
            float currDist = (t0.position - t1.position).magnitude;
            zoomDelta = (prevDist - currDist) * zoomSpeed * 0.01f;
        }
#endif

		targetZoom = Mathf.Clamp(targetZoom + zoomDelta, minZoom, maxZoom);
	}

	void ApplyCameraPosition() {
		if (isInOverrideView) {
			return;
		}

		if (autoMode) {
			// auto orbit:
			// yaw rises steadily
			targetRotation.x += autoOrbitSpeedX * Time.deltaTime;
			// pitch = base + Perlin noise
			float noise = Mathf.PerlinNoise(Time.time * autoNoiseFrequency, noiseSeed);
			targetRotation.y = Mathf.Lerp(minY, maxY, 0.5f)
							 + (noise - 0.5f) * 2f * autoNoiseAmplitude;
			// clamp pitch
			targetRotation.y = Mathf.Clamp(targetRotation.y, minY, maxY);
		}

		currentRotation = Vector2.Lerp(currentRotation, targetRotation, Time.deltaTime * rotationDamp);

		transform.position = target.position;
		transform.rotation = Quaternion.Euler(currentRotation.y, currentRotation.x, 0);

		Vector3 desiredPos = cameraTransform.parent.TransformPoint(new Vector3(0, 0, -targetZoom));
		Vector3 dir = (desiredPos - target.position).normalized;

		Ray ray = new Ray(target.position, dir);
		int mask = LayerMask.GetMask(collisionLayer);

		float correctedZoom = targetZoom;
		if (Physics.SphereCast(ray, collisionRadius, out RaycastHit hit, targetZoom, mask)) {
			correctedZoom = hit.distance - collisionOffset;
		}
		else {
			correctedZoom = Mathf.MoveTowards(currentZoom, targetZoom, Time.deltaTime * zoomDamp);
		}

		currentZoom = Mathf.Clamp(correctedZoom, minZoom, maxZoom);
		cameraTransform.localPosition = new Vector3(0, 0, -currentZoom);
	}

	public void FadeTransition(System.Action onComplete) {
		fadeCanvas.DOFade(1, 0.3f).OnComplete(() => {
			onComplete?.Invoke();
			fadeCanvas.DOFade(0, 0.3f);
		});
	}

	public void SwitchCameraView() {
		int nextIndex = (currentPresetIndex + 1) % cameraPresets.Count;
		currentPresetIndex = nextIndex;
		CameraPreset preset = cameraPresets[currentPresetIndex];

		// Apply an internal point (e.g. driver seat) if exists
		if (preset.optionalOverrideTarget != null) {
			isInOverrideView = true;

			transform.position = preset.optionalOverrideTarget.position;
			transform.rotation = Quaternion.Euler(preset.rotation.y, preset.rotation.x, 0);

			// The camera as a child of the pivot in its center
			cameraTransform.localPosition = Vector3.zero;
			cameraTransform.localRotation = Quaternion.identity;
		}
		else {
			// Back to orbiting
			isInOverrideView = false;

			transform.position = target.position;
			currentRotation = preset.rotation;
			targetRotation = preset.rotation;
			targetZoom = Mathf.Clamp(preset.zoom, minZoom, maxZoom);
			currentZoom = targetZoom;

			// Camera offset
			cameraTransform.localPosition = new Vector3(0, 0, -currentZoom);
			cameraTransform.localRotation = Quaternion.identity;
		}
	}

	public void GoToPreset(string presetName) {
		int presetIndex = cameraPresets.FindIndex(p => p.name == presetName);
		if (presetIndex == -1) {
			Debug.LogWarning("Preset not found: " + presetName);
			return;
		}

		FadeTransition(() =>
		{
			currentPresetIndex = presetIndex;
			CameraPreset preset = cameraPresets[currentPresetIndex];

			if (preset.optionalOverrideTarget != null) {
				isInOverrideView = true;

				transform.position = preset.optionalOverrideTarget.position;
				transform.rotation = Quaternion.Euler(preset.rotation.y, preset.rotation.x, 0);

				cameraTransform.localPosition = Vector3.zero;
				cameraTransform.localRotation = Quaternion.identity;
			}
			else {
				isInOverrideView = false;

				transform.position = target.position;
				currentRotation = preset.rotation;
				targetRotation = preset.rotation;
				targetZoom = Mathf.Clamp(preset.zoom, minZoom, maxZoom);
				currentZoom = targetZoom;

				cameraTransform.localPosition = new Vector3(0, 0, -currentZoom);
				cameraTransform.localRotation = Quaternion.identity;
			}
		});
	}



	[System.Serializable]
	public class CameraPreset {
		public string name;
		public Vector2 rotation; // X = yaw, Y = pitch
		public float zoom;
		public Transform optionalOverrideTarget;
	}
}
