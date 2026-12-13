using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputBindingManager : MonoBehaviour
{
    public static InputBindingManager Instance { get; private set; }

    [SerializeField] private InputActionAsset actions;
    private const string SaveKey = "InputRebinds";

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadBindings();
        actions.Enable();
    }

    // ---------- remapping ----------
    // normal: RemapKey("Jump", Key.K)
    // Composite: RemapKey("Move", Key.UpArrow, "up")
    public bool RemapKey(string actionName, Key newKey, string part = null)
    {

        var action = actions.FindAction(actionName);
        if (action == null) { Debug.LogWarning($"Action Not Found: {actionName}"); return false; }

        int index = FindBindingIndex(action, part);
        if (index < 0) { Debug.LogWarning($"Invalid Keyboard: {actionName} {part}"); return false; }

        string newPath = "<Keyboard>/" + Keyboard.current[newKey].name;
        string oldPath = action.bindings[index].effectivePath;

        SwapIfConflict(action, index, newPath, oldPath);
        action.ApplyBindingOverride(index, newPath);
        SaveBindings();
        return true;
    }

    public bool StartRebind(string actionName, string part = null, Action onFinished = null)
    {
        var action = actions.FindAction(actionName);
        if (action == null) return false;

        int index = FindBindingIndex(action, part);
        if (index < 0) return false;

        string oldPath = action.bindings[index].effectivePath; 
        action.Disable();

        action.PerformInteractiveRebinding(index)
            .WithControlsExcluding("Mouse")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnComplete(op =>
            {
                string newPath = action.bindings[index].effectivePath;
                op.Dispose();
                action.Enable();

                SwapIfConflict(action, index, newPath, oldPath);
                SaveBindings();
                onFinished?.Invoke();
            })
            .OnCancel(op =>
            {
                op.Dispose();
                action.Enable();
                onFinished?.Invoke();
            })
            .Start();

        return true;
    }

    private void SwapIfConflict(InputAction changed, int changedIndex, string newPath, string oldPath)
    {
        foreach (var other in actions)
        {
            for (int i = 0; i < other.bindings.Count; i++)
            {
                if (other == changed && i == changedIndex) continue;

                var b = other.bindings[i];
                if (b.isComposite) continue;
                if (!b.effectivePath.StartsWith("<Keyboard>")) continue;

                if (b.effectivePath == newPath)
                {
                    other.Disable();
                    other.ApplyBindingOverride(i, oldPath);
                    other.Enable();
                    return;
                }
            }
        }
    }

    private int FindBindingIndex(InputAction action, string part)
    {
        for (int i = 0; i < action.bindings.Count; i++)
        {
            var b = action.bindings[i];

            if (string.IsNullOrEmpty(part))
            {
                if (!b.isComposite && !b.isPartOfComposite && b.path.StartsWith("<Keyboard>"))
                    return i;
            }
            else if (b.isPartOfComposite &&
                     string.Equals(b.name, part, StringComparison.OrdinalIgnoreCase) &&
                     b.path.StartsWith("<Keyboard>"))
            {
                return i;
            }
        }
        return -1;
    }


    public string GetKeyDisplay(string actionName, string part = null)
    {
        var action = actions.FindAction(actionName);
        if (action == null) return "";
        int index = FindBindingIndex(action, part);
        return index < 0 ? "" : action.GetBindingDisplayString(index);
    }

    public void ResetToDefault()
    {
        actions.RemoveAllBindingOverrides();
        PlayerPrefs.DeleteKey(SaveKey);
    }

    private void SaveBindings()
    {
        PlayerPrefs.SetString(SaveKey, actions.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
    }

    private void LoadBindings()
    {
        string json = PlayerPrefs.GetString(SaveKey, "");
        if (!string.IsNullOrEmpty(json))
            actions.LoadBindingOverridesFromJson(json);
    }
}