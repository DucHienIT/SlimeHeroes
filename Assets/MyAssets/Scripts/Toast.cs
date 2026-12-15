using TMPro;
using UnityEngine;

public class Toast : MonoBehaviour
{
    public static Toast Instance;
    public Animator toastAnim;
    public TMP_Text text;

    // Scene-lifetime singleton: lives on the UIRoot prefab. Stateless, so it never needed to
    // survive scene loads — the old DontDestroyOnLoad setup dated from the multi-scene project.
    private void Awake()
    {
        Instance = this;
    }

    public void ShowToast(string message)
    {
        AudioManager.Instance.Play("Toast");
        text.text = message;
        toastAnim.SetTrigger("Toast");
    }
}
