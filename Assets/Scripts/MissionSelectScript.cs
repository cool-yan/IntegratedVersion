using UnityEngine;
using System.Collections;

public class MissionSelectScript : MonoBehaviour
{
    public float duration = 1.0f;
    public float enlargeScale = 1.0f;
    public MissionPaperScript[] missionPaper;
    [SerializeField] GameObject closeHintUI;
    public void SelectMission(int missionId) 
    {
        StartCoroutine(AnimateMission(missionId));
    }

    IEnumerator AnimateMission(int missionId) 
    {
        closeHintUI.SetActive(false);
        //close not selected mission
        for (int i = 0; i < missionPaper.Length; i++) 
        {
            if (i != missionId) 
            {
                missionPaper[i].gameObject.SetActive(false);
            }
        }

        MissionPaperScript selectedPaper = missionPaper[missionId];
        RectTransform mission = selectedPaper.GetComponent<RectTransform>();
        Vector2 initialPosition = mission.anchoredPosition;
        Vector3 initialScale = mission.localScale;

        Vector2 targetPosition = Vector2.zero;
        Vector3 targetScale = Vector3.one * enlargeScale;

        float elapsed = 0f;

        //animation
        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            float time = Mathf.SmoothStep(0, 1, elapsed / duration);
            mission.anchoredPosition = Vector2.Lerp(initialPosition, targetPosition, time);

            mission.localScale = Vector3.Lerp(initialScale, targetScale, time);

            yield return null;
        }

        //Recover everything to normal
        mission.anchoredPosition = initialPosition;
        mission.localScale = initialScale;
        for (int i = 0; i < missionPaper.Length; i++)
        {
            missionPaper[i].gameObject.SetActive(true);
        }
        //call the enlarge function
        selectedPaper.PassData();
    }
}
