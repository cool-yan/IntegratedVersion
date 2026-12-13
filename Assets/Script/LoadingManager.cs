using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoadingManager : MonoBehaviour
{
    public static LoadingManager Instance;

    private string currentScene;
    private int currentIndex;

    [SerializeField] GameObject loadingCanvas;
    [SerializeField] float fillSpeed = 0.4f; 
    [SerializeField] ProgressBarMover bar;
    [SerializeField] float minShowTime = 3f;

    bool loading = true;
    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        DontDestroyOnLoad(loadingCanvas);
        loadingCanvas.SetActive(false);
        currentScene = "MainMenu";
        currentIndex = 0;
    }

    public void Load(string sceneName, int bg = 0)
    {
        bar.SetBackground(bg);
        StartCoroutine(LoadRoutine(sceneName));
    }

    public void Load(int sceneName, int bg = 0)
    {
        bar.SetIcon(currentIndex, sceneName);
        StartCoroutine(LoadRoutine(sceneName));
    }


    IEnumerator LoadRoutine(int sceneName)
    {
        loading = true;

        loadingCanvas.SetActive(true);
        bar.SetImmediate(0);

        bar.MoveTo(0.1f + Random.Range(0.1f, 0.4f), 0.5f);
        yield return new WaitForSecondsRealtime(0.5f);


        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        op.allowSceneActivation = false;

        bar.MoveTo(0.5f + Random.Range(0.1f, 0.3f), 1.0f);
        yield return null;

        bar.MoveTo(0.8f + Random.Range(0.0f, 0.1f), 1.5f);

        while (bar.IsMoving || op.progress < 0.9f)
        {
            yield return null;
        }
        yield return new WaitForSecondsRealtime(0.5f);

        bar.MoveTo(1.0f, 0.5f);
        yield return new WaitForSecondsRealtime(1.0f);

        op.allowSceneActivation = true;
        yield return op;
        currentIndex = sceneName;
        loadingCanvas.SetActive(false);
        loading = false;
    }

    IEnumerator LoadRoutine(string sceneName)
    {
        loading = true;

        loadingCanvas.SetActive(true);
        bar.SetImmediate(0);

        bar.MoveTo(0.1f+Random.Range(0.1f, 0.4f), 0.5f);
        yield return new WaitForSecondsRealtime(0.5f);


        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        op.allowSceneActivation = false;

        bar.MoveTo(0.5f + Random.Range(0.1f, 0.3f), 1.0f);
        yield return null;

        bar.MoveTo(0.8f+Random.Range(0.0f,0.1f), 1.5f);        
        
        while (bar.IsMoving || op.progress < 0.9f)
        {
            yield return null;
        }
        yield return new WaitForSecondsRealtime(0.5f);

        bar.MoveTo(1.0f, 0.5f);
        yield return new WaitForSecondsRealtime(1.0f);

        op.allowSceneActivation = true;
        yield return op;
        currentScene = sceneName;
        loadingCanvas.SetActive(false);
        loading = false;
    }
}