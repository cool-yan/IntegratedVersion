using UnityEngine;
using UnityEngine.InputSystem;

public class GoldenAppleSnailWeaponScript : MonoBehaviour
{
    [Header("引用")]
    public AudioSource weaponSound;
    public AudioSource playerSound;
    public AudioClip scoreSound;

    public BasketGASScript[] baskets;
    public GoldenAppleSnailGameManager gameManager;
    public Camera cam;
    public Transform muzzle;                 // 枪口
    public Transform holdPoint;              // 新增：枪口前方的空物体，蜗牛被吸住时停在这
    public ParticleSystem muzzleFlash;       // 粒子系统 1（按住时持续播放）
    public ParticleSystem captureEffectPrefab; // 新增：吸住瞬间的收容特效（可不填）

    [Header("参数")]
    public float maxAimDistance = 100f;      // 没打到东西时的瞄准距离
    public float pickupRange = 15f;          // 新增：能吸起蜗牛的最大距离
    public float holdFollowSpeed = 15f;      // 新增：蜗牛飞向枪口的速度
    public float dropForwardSpeed = 2f;      // 新增：放下时往前的初速度
    public float aimTurnSpeed = 15f;
    public LayerMask aimMask = ~0;           // 把 Player 层去掉

    [Header("防穿模")]
    public LayerMask holdBlockMask = ~0;   // 会挡住蜗牛的层：地面、墙。去掉 Player、Snail 层
    public float holdRadius = 0.3f;        // 蜗牛的体积半径，越大离地面和墙越远

    InputAction attack;
    Vector3 aimPoint;
    SnailScript aimSnail;      // 新增：准星当前指着的蜗牛
    SnailScript heldSnail;     // 新增：正在拿着的蜗牛

    void Start()
    {
        if (cam == null) cam = Camera.main;
        Cursor.lockState = CursorLockMode.Locked;
        attack = InputSystem.actions.FindAction("Attack");   // 缓存，不用每帧查找
    }

    void Update()
    {
        UpdateAimPoint();
        RotateGunToAim();

        if (attack.IsPressed())
        {
            if(weaponSound != null && !weaponSound.isPlaying)
                weaponSound.Play(); 
            // 按住：持续喷能量波
            if (muzzleFlash != null && !muzzleFlash.isPlaying) muzzleFlash.Play();

            // 还没拿着蜗牛，且准星指着一只 → 吸起来
            if (heldSnail == null && aimSnail != null)
                PickUp(aimSnail);
        }
        else
        {
            weaponSound.Stop();
            // 没按住：停特效，有拿着的就放下
            if (muzzleFlash != null && muzzleFlash.isPlaying) muzzleFlash.Stop();
            if (heldSnail != null){ 
                Drop(); 
            }
        }
    }

    void LateUpdate()
    {
        if (heldSnail == null) return;

        if (!heldSnail.aboveBasket)
        {
            Vector3 origin = cam.transform.position;
            Vector3 wanted = holdPoint.position;
            Vector3 toWanted = wanted - origin;
            float dist = toWanted.magnitude;

            Vector3 target = wanted;
            if (dist > 0.01f &&
                Physics.SphereCast(origin, holdRadius, toWanted / dist, out RaycastHit hit, dist,
                                   holdBlockMask, QueryTriggerInteraction.Ignore))
            {
                // 被地面或墙挡住：停在碰撞点前面
                target = origin + (toWanted / dist) * hit.distance;
            }

            heldSnail.transform.position = Vector3.Lerp(
                heldSnail.transform.position, target, holdFollowSpeed * Time.deltaTime);
        }
    }

    void UpdateAimPoint()
    {
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        RaycastHit[] hits = Physics.RaycastAll(ray, maxAimDistance, aimMask,
                                               QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        bool found = false;
        aimSnail = null;   // 每帧重置

        foreach (RaycastHit hit in hits)
        {
            
            // 改成用 Snail 组件判断（Collider 在子物体上也能找到），不再依赖 Tag
            SnailScript s = hit.collider.GetComponentInParent<SnailScript>();

            if (s != null)
            {
                aimPoint = hit.point;
                found = true;
                // 在吸取距离内、没被拿着、没计分过，才算可吸取
                if (hit.distance <= pickupRange && !s.isHeld && !s.isScored)
                    aimSnail = s;
                break;
            }

            if (hit.collider.isTrigger) continue;   // 其他 Trigger 跳过

            aimPoint = hit.point;   // 实体：地面、墙
            found = true;
            break;
        }

        if (!found) aimPoint = ray.GetPoint(maxAimDistance);

        Debug.DrawLine(ray.origin, aimPoint, found ? Color.green : Color.red);
        if (muzzle != null) Debug.DrawLine(muzzle.position, aimPoint, Color.yellow);
    }

    void RotateGunToAim()
    {
        Vector3 dir = aimPoint - transform.position;
        if (dir.sqrMagnitude < 0.01f) return;

        Quaternion target = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, target,
                                              aimTurnSpeed * Time.deltaTime);
    }

    void PickUp(SnailScript snail)
    {
        heldSnail = snail;
        heldSnail.PickUp();
        foreach(BasketGASScript b in baskets)
        {
            b.TurnOnHint(true);
        }

        if (captureEffectPrefab != null)
        {
            ParticleSystem fx = Instantiate(captureEffectPrefab,
                heldSnail.transform.position, Quaternion.identity);
            Destroy(fx.gameObject, 2f);   // 粒子系统 3
        }
    }

    void Drop()
    {
       if(heldSnail.aboveBasket)
        {
            foreach (BasketGASScript b in baskets)
            {
                b.PlayScoreEffect();
            }
            heldSnail.isScored = true;
            playerSound.PlayOneShot(scoreSound);
            gameManager.CatchTarget(1);
        }
        foreach (BasketGASScript b in baskets)
        {
            b.TurnOnHint(false);
        }
        heldSnail.Drop(cam.transform.forward * dropForwardSpeed);
        heldSnail = null;
        
    }

    public bool IsHolding => heldSnail != null;
}