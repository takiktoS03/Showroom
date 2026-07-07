using UnityEngine;

public class CameraPresetButton : MonoBehaviour {
	public CameraOrbit cameraOrbit;
	public string presetName = ""; // if empty -> works like "V", passing through presets

	public void GoToPreset() {
		if (cameraOrbit == null) {
			Debug.LogWarning("CameraOrbit reference not set on " + gameObject.name);
			return;
		}

		if (!string.IsNullOrEmpty(presetName)) {
			cameraOrbit.GoToPreset(presetName);
		}
		else {
			cameraOrbit.FadeTransition(() => {
				cameraOrbit.SwitchCameraView();
			});
		}
	}
}
