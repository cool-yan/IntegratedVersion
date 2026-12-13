using System.Collections;

using UnityEngine;

public class BasketGASScript : MonoBehaviour
{
    public Transform snapPoint;
    public AudioSource playerSound;
    public AudioClip collectSound;
    public ParticleSystem hintEffect;
    public Transform hint;


    public void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Snail"))
        {
            Debug.Log("Snail entered basket");

            SnailScript snail = other.GetComponent<SnailScript>();
            if(snail != null)
            {
                Debug.Log("SnailScript found");
                if (!snail.isHeld || snail.aboveBasket) return;

                Debug.Log("Snail is held and not above basket, collecting it");
                snail.aboveBasket = true;
                snail.SnapTo(snapPoint);

                if (playerSound != null && collectSound != null)
                {
                    playerSound.PlayOneShot(collectSound);
                }

            }
        }
    }

    public void TurnOnHint(bool active= true) {
        hint.gameObject.SetActive(active);
    }

    public void PlayScoreEffect()
    {
        hintEffect.Play();
        StartCoroutine(StopEffect());
    }

    IEnumerator StopEffect() {
        yield return new WaitForSeconds(0.5f);
        hintEffect.Stop();
    } 

}
