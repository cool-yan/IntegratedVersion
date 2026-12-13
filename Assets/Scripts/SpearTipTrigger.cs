using UnityEngine;

public class SpearTipTrigger : MonoBehaviour

{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public bool canHit = false;
    public GameObject impaledFish = null;

    public void SetHitBoxActive(bool active)
    {
        canHit = active; 
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("LionFish"))
        {
            impaledFish = other.gameObject;
            canHit = false;

            ParticleSystem bloodeffect = impaledFish.GetComponentInChildren<ParticleSystem>();
            if (bloodeffect != null) {
                bloodeffect.transform.SetParent(null);
                bloodeffect.Play();
                Destroy(bloodeffect.gameObject, 2.5f);
            }

            foreach (MonoBehaviour script in impaledFish.GetComponents<MonoBehaviour>()) 
            { 
               script.enabled = false;
            }
        }
    }

    public bool ConsumeImpaledFish()
    {
        if (impaledFish != null)
        {
            return false;
        }
        Destroy(impaledFish);
        impaledFish=null;
        return true;
    }
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
