using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.InputSystem.XR;

/// <summary>
/// ArGyroCamera — AR tracking na mile to gyroscope se camera ghumao.
///
/// Problem (29 Dec 2026, Tauheed ka phone): drone screen ke saath
/// chipke hue lag rahe the — phone ghumane par drone apni jagah
/// nahi rehte the. Matlab camera ki rotation phone ke saath update
/// hi nahi ho rahi thi (ARCore pose nahi de raha tha), isliye duniya
/// screen ke saath ghumti lagi.
///
/// Fix: app shuru hone ke kuch seconds baad dekho AR session sach me
/// tracking kar raha hai ya nahi. Nahi kar raha aur phone me gyro
/// hai to TrackedPoseDriver band karke gyro attitude se camera
/// ghumao — drone duniya me ek jagah fixed rahenge, phone ghumega
/// to drone screen par apni asal jagah se dikhenge, bilkul asal AR
/// jaisa (sirf position tracking nahi hogi, rotation hogi).
/// AR tracking chal raha ho to ye kuch nahi karta.
/// </summary>
public class ArGyroCamera : MonoBehaviour
{
    private Transform camTransform;
    private bool gyroMode;
    private float checkAt;
    private Quaternion yawOffset = Quaternion.identity;
    private bool yawCalibrated;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        var go = new GameObject("ArGyroCamera");
        go.AddComponent<ArGyroCamera>();
        DontDestroyOnLoad(go);
    }

    private void Start()
    {
        checkAt = Time.time + 3f; // AR ko tracking shuru karne ka time do
    }

    private void Update()
    {
        if (camTransform == null)
        {
            if (Camera.main == null) return;
            camTransform = Camera.main.transform;
        }

        if (!gyroMode)
        {
            if (Time.time < checkAt) return;
            bool arTracking = ARSession.state == ARSessionState.SessionTracking;
            if (arTracking) { enabled = false; return; } // AR theek hai
            if (!SystemInfo.supportsGyroscope) { enabled = false; return; }

            // AR pose nahi de raha — gyro sambhalega. Pose driver band
            // karo warna dono ek hi transform par ladenge.
            var driver = camTransform.GetComponent<TrackedPoseDriver>();
            if (driver != null) driver.enabled = false;
            Input.gyro.enabled = true;
            gyroMode = true;
            yawCalibrated = false;
            Debug.Log("[ArGyroCamera] AR tracking nahi mili, gyro mode ON");
            return;
        }

        // Gyro attitude (device space) -> Unity camera rotation.
        // Landscape game hai: pehle portrait conversion, phir screen
        // ke hisaab se roll.
        Quaternion attitude = Input.gyro.attitude;
        Quaternion device = new Quaternion(
            attitude.x, attitude.y, -attitude.z, -attitude.w);
        Quaternion rotation = Quaternion.Euler(90f, 0f, 0f) * device;
        if (Screen.orientation == ScreenOrientation.LandscapeLeft)
            rotation *= Quaternion.Euler(0f, 0f, 90f);
        else if (Screen.orientation == ScreenOrientation.LandscapeRight)
            rotation *= Quaternion.Euler(0f, 0f, -90f);

        if (!yawCalibrated)
        {
            // Shuru me jidhar phone hai wahi "saamne" (yaw zero) —
            // drone camera ke saamne spawn hote hain, isliye pehla
            // frame seedha hona chahiye.
            Vector3 forward = rotation * Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.001f)
            {
                float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
                yawOffset = Quaternion.Euler(0f, -yaw, 0f);
            }
            yawCalibrated = true;
        }
        camTransform.rotation = yawOffset * rotation;
    }
}
