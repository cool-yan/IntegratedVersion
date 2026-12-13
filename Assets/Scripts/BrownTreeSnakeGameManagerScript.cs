using UnityEngine;

public class BrownTreeSnakeGameManagerScript : MonoBehaviour
{
    public static int captureAmount;
    public static float timer;
    [SerializeField] ParticleSystem loseParticle;
    [SerializeField] ParticleSystem loseParticle2;
    [SerializeField] ParticleSystem winParticle;
    void Start()
    {
        captureAmount = 0;
        timer = GameManagerScript.timeLimit;
    }
    void Update()
    {
        timer -= Time.deltaTime;
        if (captureAmount >= GameManagerScript.targetNeeded)
        {
            //show win ui
            //winParticle.Play();
        }
        else if (timer == 0.0f)
        {
            //show lose ui
            loseParticle.Play();
            loseParticle2.Play();
        }
    }
}
