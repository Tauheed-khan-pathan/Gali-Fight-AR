using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.InputSystem.XR;

/// <summary>
/// ArGyroCamera — camera phone ke saath ghume, ye pakka karta hai.
///
/// Problem (Tauheed 29-30 Dec 2026): drone mobile ke saath move
/// karte the, aisa nahi lagta tha ki drone asal jagah par hai.
/// Matlab camera ki rotation phone ke saath update nahi ho rahi
/// thi. Pehle wala check sirf ek baar (3 second par) hota tha:
/// ARSession "tracking" bol de to ye band ho jaata tha, chahe
/// camera asal me ghum hi na raha ho.
///
/// Ab lagataar jaanch hoti hai: gyro bata raha hai phone kitna
/// ghuma, camera kitna ghuma — dono ka farq dekho. Phone ghume
/// aur camera na ghume to gyro sambhal lega (TrackedPoseDriver
/// band karke). AR sach me kaam kare to ye kuch nahi karta.
/// Gyro mode me bhi drone duniya ki fixed jagah par rahenge:
/// phone ghumega to drone screen se hat sakta hai, wapas ghumao
/// to wahi milega — bilkul asal AR jaisa (sirf position tracking
/// nahi hogi, rotation hogi).
/// </summary>
public class ArGyroCamera : MonoBehaviour
{
    private Transform camTransform;
    private bool gyroMode;
    private Quaternion yawOffset = Quaternion.identity;
    private bool yawCalibrated;

    // Jaanch ki haalat: ek window me phone kitna ghuma, camera kitna
    private float windowStart;
    private Quaternion gyroAtWindowStart;
    private Quaternion camAtWindowStart;
    private bool windowOpen;
    private float gyroEnableAt;
    private bool gyroDueToNoTracking; // AR aate hi wapas AR par jao
    private static ArGyroCamera instance;

    // StartupGuard AR chalu kare tab 12s ki ghadi nayi shuru karo —
    // menu par AR band rehta hai, wahan gyro on ho jana galat hai
    // (30 Dec 2026 review P0).
    public static void ResetArWait()
    {
        EnsureCreated();
        if (instance == null) return;
        // Gyro match shuru hone par hi on (startup par nahi)
        try
        {
            if (SystemInfo.supportsGyroscope)
                Input.gyro.enabled = true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[ArGyroCamera] Gyro on fail: " + e.Message);
        }
        instance.gyroEnableAt = Time.time + 12f;
        instance.windowOpen = false;
        if (instance.gyroMode)
        {
            instance.gyroMode = false;
            instance.gyroDueToNoTracking = false;
        }
    }

    // Startup par NAHI banta (30 Dec 2026 v1.28+ startup crash
    // jaanch: home screen pehle, match systems match par).
    // StartupGuard match/practice shuru hote hi bulata hai.
    public static void EnsureCreated()
    {
        if (instance != null) return;
        var go = new GameObject("ArGyroCamera");
        instance = go.AddComponent<ArGyroCamera>();
        DontDestroyOnLoad(go);
    }

    private void Start()
    {
        instance = this;
        // Gyro yahan on NAHI hota — ResetArWait (match shuru) par
        // hota hai, taaki startup/home par koi sensor native code
        // na chale (30 Dec 2026 crash jaanch).
        gyroEnableAt = Time.time + 12f; // AR/permission ko poora time
    }

    private void Update()
    {
        if (camTransform == null)
        {
            if (Camera.main == null) return;
            camTransform = Camera.main.transform;
        }

        if (gyroMode)
        {
            // AR tracking der se aaya ho to asal AR par wapas jao —
            // gyro sirf tab tak tha jab tak AR nahi tha (review P0).
            // (Camera-frozen wale case me wapas nahi jayenge, warna
            // dono ke beech jhoolte rahenge.)
            if (gyroDueToNoTracking &&
                ARSession.state == ARSessionState.SessionTracking)
            {
                var driver = camTransform.GetComponent<TrackedPoseDriver>();
                if (driver != null) driver.enabled = true;
                gyroMode = false;
                gyroDueToNoTracking = false;
                windowOpen = false;
                Debug.Log("[ArGyroCamera] AR tracking aa gaya, AR mode wapas");
                return;
            }
            ApplyGyroRotation();
            return;
        }

        if (Time.time < gyroEnableAt) return;
        if (!SystemInfo.supportsGyroscope) { enabled = false; return; }

        // AR session hi tracking nahi kar raha — gyro, par AR
        // aate hi wapas (upar recovery hai)
        if (ARSession.state != ARSessionState.SessionTracking)
        {
            gyroDueToNoTracking = true;
            EnableGyroMode("AR tracking nahi mili");
            return;
        }

        // AR "tracking" bol raha hai, par camera asal me ghum raha
        // hai ya nahi, ye gyro se milakar dekho (2 second window).
        if (!windowOpen)
        {
            windowOpen = true;
            windowStart = Time.time;
            gyroAtWindowStart = Input.gyro.attitude;
            camAtWindowStart = camTransform.rotation;
            return;
        }
        float phoneTurned = Quaternion.Angle(
            gyroAtWindowStart, Input.gyro.attitude);
        float cameraTurned = Quaternion.Angle(
            camAtWindowStart, camTransform.rotation);
        // Jaldi faisla jab phone zyada ghume; dheere ghumane par
        // bhi 6 second me faisla ho (review P0)
        if (phoneTurned < 18f && Time.time - windowStart < 6f) return;
        windowOpen = false;

        // Phone ghuma par camera lagbhag wahi raha — AR pose
        // camera tak pahunch hi nahi raha, gyro sambhale.
        if (phoneTurned > 8f && cameraTurned < phoneTurned * 0.35f)
            EnableGyroMode("camera phone ke saath nahi ghum raha tha");
        // Camera sahi ghum raha hai to jaanch chalti rahegi (match
        // ke beech tracking ruk jaye to bhi pakad me aayega).
    }

    private void EnableGyroMode(string reason)
    {
        var driver = camTransform.GetComponent<TrackedPoseDriver>();
        if (driver != null) driver.enabled = false;
        Input.gyro.enabled = true;
        gyroMode = true;
        yawCalibrated = false;
        Debug.Log("[ArGyroCamera] Gyro mode ON: " + reason);
    }

    private void ApplyGyroRotation()
    {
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
