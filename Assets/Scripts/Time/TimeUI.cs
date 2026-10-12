using UnityEngine;
using UnityEngine.UI;

namespace Hydrosphere.Calendar
{
    public class TimeUI : MonoBehaviour {
        [SerializeField] Text _timeText; 

        private bool _hasStarted = false;

        // Re-subscribe time manager when enable
        private void OnEnable()
        {
            if (_hasStarted)
            {
                SubscribeToTime();
            }
        }

        // First attempt subscribe time manager
        private void Start() {
            _hasStarted = true;
            SubscribeToTime();
        }

        private void OnDisable(){
            if (TimeManager.Instance != null){
                TimeManager.Instance.OnMinuteChanged -= UpdateTime;
            }
        }

        // Subscribe time manager method
        private void SubscribeToTime(){
            if (TimeManager.Instance == null) {
                Debug.LogError("[TimeUI] TimeManager instance not found in the scene!");
                return;
            }

            // Remove first so second call never subscribe
            TimeManager.Instance.OnMinuteChanged -= UpdateTime;
            TimeManager.Instance.OnMinuteChanged += UpdateTime;
            UpdateTime();
        }

        private void UpdateTime(){
            if (TimeManager.Instance)
                _timeText.text = $"<b>Day {TimeManager.Day:00}</b> {TimeManager.Hour:00}:{TimeManager.Minute:00}";
        }
    }
}