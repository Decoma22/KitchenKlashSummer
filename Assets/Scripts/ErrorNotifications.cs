using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ErrorNotifications : MonoBehaviour
{
    public static ErrorNotifications Instance;
    [SerializeField] private GameObject tooManyPopup;
    [SerializeField] private float showSeconds = 3f;
    private GameObject currentPopup;
    private Coroutine hideRoutine;

    // Start is called before the first frame update
    void Awake()
    {
        Instance = this;
        if (tooManyPopup != null) tooManyPopup.SetActive(false);
        
    }

    // Update is called once per frame
    public void TooMany()
    {
        Show(tooManyPopup);
    }

    public void Show(GameObject popup)
    {
        if (popup == null) return;
        if(hideRoutine != null) StopCoroutine(hideRoutine);
        if (currentPopup != null && currentPopup != popup) currentPopup.SetActive(false);
        currentPopup = popup;
        popup.SetActive(true);
        hideRoutine = StartCoroutine(HideAfter(popup, showSeconds));


    }

    private IEnumerator HideAfter(GameObject popup, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        popup.SetActive(false);
        currentPopup = null;
        hideRoutine = null;
    }
}
