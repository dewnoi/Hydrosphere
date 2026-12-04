using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.Calendar
{
    // Use for Time progression UI
    [RequireComponent(typeof(UIDocument))]
    public class TimeProgressDialUIS : MonoBehaviour
    {
        private const float k_MinutesPerDay = TimeManager.k_HourInDay * TimeManager.k_MinuteInHour;

        [SerializeField] private float _startDayDegrees = 0f;
        [SerializeField] private float _endDayDegrees = 180f;

        private UIDocument _document;
        private Image _progress;
        private Label _dateLabel;
        private Label _hourLabel;
        private Label _minuteLabel;

        private float _rotationDegrees = 0f;

        private bool _hasStarted = false;

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            if (_hasStarted)
            {
                SubscribeToTime();
            }
        }

        private void Start()
        {
            VisualElement root = _document.rootVisualElement;
            _progress = root.Q<Image>("TimeProg");
            _dateLabel = root.Q<Label>("Date");
            _hourLabel = root.Q<Label>("Hour");
            _minuteLabel = root.Q<Label>("Minute");

            _hasStarted = true;

            _rotationDegrees = _endDayDegrees - _startDayDegrees;

            ResetRotation();
            SubscribeToTime();
        }

        private void OnDisable()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnMinuteChanged -= UpdateDisplay;
                TimeManager.Instance.OnDayChanged -= ResetRotation;
            }
        }

        // Subscribe time manager method
        private void SubscribeToTime()
        {
            if (TimeManager.Instance == null)
            {
                Debug.LogError("[TimeProgressDialUIS] TimeManager instance not found");
                return;
            }

            TimeManager.Instance.OnMinuteChanged -= UpdateDisplay;
            TimeManager.Instance.OnMinuteChanged += UpdateDisplay;

            TimeManager.Instance.OnDayChanged -= ResetRotation;
            TimeManager.Instance.OnDayChanged += ResetRotation;
            UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            if (_dateLabel != null)
            {
                // Since we can input day = 0, i think its best if day 0 = 1 in Date.
                // This way we start with date 1/1
                int dayOfMonth = (TimeManager.Day % TimeManager.k_DayInMonth) + 1;
                int month = (TimeManager.Day / TimeManager.k_DayInMonth) + 1;
                _dateLabel.text = $"{dayOfMonth}/{month}";
            }

            if (_hourLabel != null) _hourLabel.text = $"{TimeManager.Hour:00}";
            if (_minuteLabel != null) _minuteLabel.text = $"{TimeManager.Minute:00}";

            if (_progress == null) return;

            float minutesToday = TimeManager.Hour * TimeManager.k_MinuteInHour + TimeManager.Minute;
            float angle = ((minutesToday / k_MinutesPerDay) * _rotationDegrees) + _startDayDegrees;

            _progress.style.rotate = new Rotate(angle);
        }

        private void ResetRotation()
        {
            if (_progress == null) return;
            _progress.style.rotate = new Rotate(_startDayDegrees);
        }
    }
}
