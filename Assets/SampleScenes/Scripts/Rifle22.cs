using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// .22 LR rifle: 10-round magazine, semi-auto, left click = fire, R = reload,
// hold right mouse = scope zoom. Recoil, muzzle flash and a generated shot sound.
public class Rifle22 : MonoBehaviour
{
    public Camera cam;
    public RabbitLevelManager manager;
    public ParticleSystem muzzleFx, impactFx;
    public ParticleSystem tracerFx;         // the streak the bullet leaves
    public Light muzzleLight;
    public ScopeOverlay scope;              // the view through the glass
    public FirstPersonPlayer player;        // its look speed drops while scoped
    public GameObject weaponModel;          // hidden once the eye is at the scope
    public int magSize = 10, ammo = 10, reserve = 60;
    public float fireDelay = 0.35f, reloadTime = 1.8f, range = 120f, zoomFov = 18f;
    public float swayAmount = 1f;

    public bool IsReloading { get; private set; }
    // 0 = hip, 1 = eye at the glass; smoothed
    public float AimAmount { get { float a = Mathf.Clamp01(aimT); return a * a * (3f - 2f * a); } }

    AudioSource audioSrc;
    AudioClip shotClip, clickClip;
    float nextFire, reloadT, recoil, aimT, baseFov, flashT;
    Vector3 basePos;
    Quaternion baseRot;
    float swaySeed;

    void Awake()
    {
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.spatialBlend = 0f;
        shotClip = MakeShot();
        clickClip = MakeClick();
        basePos = transform.localPosition;
        baseRot = transform.localRotation;
        ammo = magSize;
    }

    void Start()
    {
        if (cam != null) baseFov = cam.fieldOfView;
        if (muzzleLight != null) muzzleLight.enabled = false;
    }

    static bool FirePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }
    static bool ReloadPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }
    static bool AimHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.rightButton.isPressed;
#else
        return Input.GetMouseButton(1);
#endif
    }

    void Update()
    {
        if (Cursor.lockState != CursorLockMode.Locked) return;   // menus open: no shooting

        if (ReloadPressed()) StartReload();
        if (FirePressed() && Time.time >= nextFire) Fire();

        if (IsReloading)
        {
            reloadT += Time.deltaTime;
            if (reloadT >= reloadTime) FinishReload();
        }

        recoil = Mathf.Lerp(recoil, 0f, Time.deltaTime * 10f);
        // up to the eye quickly, down a little slower
        aimT = Mathf.MoveTowards(aimT, (AimHeld() && !IsReloading) ? 1f : 0f,
                                 Time.deltaTime * ((AimHeld() && !IsReloading) ? 7f : 5f));
        float aim = AimAmount;
        swaySeed += Time.deltaTime;

        // breathing: the rifle never sits perfectly still while it is up
        float sway = aim * swayAmount;
        float bx = (Mathf.PerlinNoise(swaySeed * 0.55f, 3.1f) - 0.5f) * 0.012f * sway;
        float by = (Mathf.PerlinNoise(7.7f, swaySeed * 0.42f) - 0.5f) * 0.010f * sway;

        Vector3 offs = new Vector3(0, 0, -recoil * 0.07f);
        Quaternion kick = Quaternion.Euler(-recoil * 4f, 0, 0);
        if (IsReloading)
        {
            float k = Mathf.Sin(reloadT / reloadTime * Mathf.PI);
            offs += Vector3.down * 0.12f * k;
            kick *= Quaternion.Euler(35f * k, 0, -15f * k);
        }
        Vector3 aimPos = new Vector3(0.030f, -0.062f, 0.230f);
        transform.localPosition = Vector3.Lerp(basePos, aimPos, aim) + offs + new Vector3(bx, by, 0f);
        transform.localRotation = baseRot * kick;

        if (cam != null)
        {
            cam.fieldOfView = Mathf.Lerp(baseFov, zoomFov, aim);
        }

        // the same breathing, felt in the view, so the scope is not a tripod
        if (player != null)
        {
            float sdx = (Mathf.PerlinNoise(swaySeed * 0.55f, 3.1f) - 0.5f) * 0.30f * aim;
            float sdy = (Mathf.PerlinNoise(7.7f, swaySeed * 0.42f) - 0.5f) * 0.26f * aim;
            float roll = (Mathf.PerlinNoise(swaySeed * 0.30f, 9.4f) - 0.5f) * 0.9f * aim;
            player.swayDeg = new Vector2(sdx, sdy);
            player.rollDeg = roll;
            player.lookScale = Mathf.Lerp(1f, 0.30f, aim);
        }

        // the eye is at the glass: the model would only block the view
        if (weaponModel != null && weaponModel.activeSelf != (aim < 0.86f))
            weaponModel.SetActive(aim < 0.86f);

        if (scope != null) scope.SetAmount(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, aim)));

        if (flashT > 0f) { flashT -= Time.deltaTime; if (flashT <= 0f && muzzleLight != null) muzzleLight.enabled = false; }
    }

    void Fire()
    {
        if (IsReloading) return;
        nextFire = Time.time + fireDelay;
        if (ammo <= 0)
        {
            audioSrc.PlayOneShot(clickClip, 0.6f);
            StartReload();
            return;
        }
        ammo--;
        recoil = 1f;
        audioSrc.PlayOneShot(shotClip, 0.9f);
        if (muzzleFx != null) muzzleFx.Emit(8);
        if (muzzleLight != null) { muzzleLight.enabled = true; flashT = 0.05f; }

        if (cam == null) return;
        float spread = aimT > 0.5f ? 0.0005f : 0.004f;
        Vector3 dir = cam.transform.forward + cam.transform.right * Random.Range(-spread, spread) + cam.transform.up * Random.Range(-spread, spread);
        Vector3 end = cam.transform.position + dir * range;
        if (Physics.Raycast(cam.transform.position, dir, out RaycastHit hit, range))
        {
            end = hit.point;
            var rabbit = hit.collider.GetComponentInParent<RabbitAI>();
            if (rabbit != null && !rabbit.IsDead && manager != null) manager.RabbitHit(rabbit, hit.point);
            else if (impactFx != null)
            {
                impactFx.transform.position = hit.point;
                impactFx.transform.rotation = Quaternion.LookRotation(hit.normal);
                impactFx.Emit(14);
            }
        }
        Tracer(end);
    }

    // A streak of light from the muzzle to where the bullet went. It is a single particle
    // with the exact speed and life it needs to arrive on the impact frame, so the tracer
    // never floats past what it hit.
    void Tracer(Vector3 end)
    {
        if (tracerFx == null || muzzleFx == null) return;
        Vector3 from = muzzleFx.transform.position;
        Vector3 to = end - from;
        float dist = to.magnitude;
        if (dist < 0.5f) return;
        const float speed = 320f;
        var ep = new ParticleSystem.EmitParams();
        ep.position = from;
        ep.velocity = to / dist * speed;
        ep.startLifetime = Mathf.Clamp(dist / speed, 0.02f, 0.6f);
        ep.startSize = 0.040f;
        ep.startColor = Color.white;
        tracerFx.Emit(ep, 1);
    }

    void StartReload()
    {
        if (IsReloading || ammo >= magSize || reserve <= 0) return;
        IsReloading = true; reloadT = 0f;
        audioSrc.PlayOneShot(clickClip, 0.8f);
    }

    void FinishReload()
    {
        int take = Mathf.Min(magSize - ammo, reserve);
        ammo += take; reserve -= take;
        IsReloading = false;
        audioSrc.PlayOneShot(clickClip, 0.8f);
    }

    // short rifle "crack" made from noise and a low thump
    static AudioClip MakeShot()
    {
        int rate = 44100, n = (int)(rate * 0.4f);
        var d = new float[n];
        var r = new System.Random(1);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            float env = Mathf.Exp(-t * 20f);
            float noise = (float)(r.NextDouble() * 2 - 1);
            float thump = Mathf.Sin(2f * Mathf.PI * 90f * t) * Mathf.Exp(-t * 30f);
            d[i] = Mathf.Clamp((noise * 0.8f + thump * 0.6f) * env, -1f, 1f);
        }
        var c = AudioClip.Create("shot22", n, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }

    static AudioClip MakeClick()
    {
        int rate = 44100, n = (int)(rate * 0.08f);
        var d = new float[n];
        var r = new System.Random(2);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            d[i] = (float)(r.NextDouble() * 2 - 1) * Mathf.Exp(-t * 90f) * 0.5f;
        }
        var c = AudioClip.Create("click", n, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }
}
