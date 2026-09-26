using UnityEngine;
using TMPro;

public class TimeUI : MonoBehaviour {
    public TextMeshProUGUI timeText; 


    private void Start() {
        if (TimeManager.Instance != null) {
            TimeManager.Instance.OnMinuteChanged += UpdateTime;
            TimeManager.Instance.OnHourChanged += UpdateTime; 
            
            UpdateTime();
        } else {
            Debug.LogError("TimeManager instance not found in the scene!");
        }
    }

    private void OnDisable(){
    if (TimeManager.Instance != null){
            TimeManager.Instance.OnMinuteChanged -= UpdateTime;
            TimeManager.Instance.OnHourChanged -= UpdateTime; 
        }
    }

    private void UpdateTime(){
        Debug.Log("[time UI] Update");

        if (TimeManager.Instance)
            timeText.text = $"<b>Day {TimeManager.Day:00}</b>\n{TimeManager.Hour:00}:{TimeManager.Minute:00}";
    }
}