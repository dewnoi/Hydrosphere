using UnityEngine;
using UnityEngine.UI;

namespace Hydrosphere.Calendar
{
    public class TimeUI : MonoBehaviour {
        [SerializeField] Text _timeText; 

        private void Start() {
            if (TimeManager.Instance != null) {
                TimeManager.Instance.OnMinuteChanged += UpdateTime;
                UpdateTime();
            } else {
                Debug.LogError("[TimeUI] TimeManager instance not found in the scene!");
            }
        }

        private void OnDisable(){
            if (TimeManager.Instance != null){
                    TimeManager.Instance.OnMinuteChanged -= UpdateTime;
            }
        }

        private void UpdateTime(){
            if (TimeManager.Instance)
                _timeText.text = $"<b>Day {TimeManager.Day:00}</b> {TimeManager.Hour:00}:{TimeManager.Minute:00}";
        }
    }
}