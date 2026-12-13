using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class LuanchCoconut : MonoBehaviour
{

    private TextMeshProUGUI weaponCDUItext;
    private bool coldDown = false;

    public float coolDownTime = 1.0f;
    private float cdTimer = 0;
    public Transform coconutPrefab;
    public Transform rocketBulletPrefab;
    public float fireForce;
    public Collider player;

    public int switchWeapon = 0;

    private InputAction attackAction;

    private void Start()
    {
        weaponCDUItext = GameObject.Find("WeaponCDTextUI").GetComponent<TextMeshProUGUI>();
    }

    private void OnAttack(InputAction.CallbackContext callback)
    {
        if (!coldDown)
        {
            Transform newCoconut;
            if (switchWeapon == 0)
            {
                newCoconut = Instantiate(coconutPrefab, transform.position, transform.rotation);
            }
            else
            {
                newCoconut = Instantiate(rocketBulletPrefab, transform.position, transform.rotation);
            }
            newCoconut.gameObject.GetComponent<Rigidbody>().linearVelocity = (transform.forward * fireForce);
            Physics.IgnoreCollision(player, newCoconut.gameObject.GetComponent<Collider>());
            coldDown = true;
            cdTimer = coolDownTime;
            weaponCDUItext.enabled = true;

        }        
    }

    private void OnEnable()
    {
        attackAction = InputSystem.actions.FindAction("Attack");
        attackAction.performed += OnAttack;
        attackAction.Enable();
    }
    private void OnDisable()
    {
        attackAction.performed -= OnAttack;
        attackAction.Disable();
    }

    void Update()
    {
        if (coldDown)
        {
            cdTimer -= Time.deltaTime;
            if(cdTimer < 0)
            {
                cdTimer = 0;
                coldDown = false;
                weaponCDUItext.enabled = false;
            }
            else
            {
                weaponCDUItext.text = ((int)(cdTimer*100))/100.0f + "/" + coolDownTime;
                weaponCDUItext.enabled = true;
            }
        }
    }

}
