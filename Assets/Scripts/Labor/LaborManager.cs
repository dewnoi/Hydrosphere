using UnityEngine;
using Hydrosphere.Utility;
using System.Collections.Generic;


namespace Hydrosphere.Labor
{
    public class LaborManager : MonoBehaviour
    {
        private const string k_ManagerObjectName = "LaborManager";
        private const int k_NoOutput = 0;
        private static LaborManager _instance;
        private readonly List<LaborUnit> _units = new List<LaborUnit>();
        public static LaborManager Instance => _instance;

        public int Count => _units.Count;

        public IReadOnlyList<LaborUnit> AllUnits => _units;
        
        // For always start when play
        /*
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateInstance()
        {
            if (_instance != null)
            {
                return;
            }

            GameObject managerObject = new GameObject(k_ManagerObjectName);
            DontDestroyOnLoad(managerObject);
            _instance = managerObject.AddComponent<LaborManager>();
        }*/

        // Update is called once per frame
        void Update()
        {
            float deltaTime = Time.deltaTime;

            for (int i = 0; i < _units.Count; i++)
            {
                _units[i].UpdatePosition(deltaTime);
            }
        }

        public int CountOnJob (JobType job)
        {
            int count = 0;
 
            for (int i = 0; i < _units.Count; i++)
            {
                if (_units[i].AssignedJob == job)
                {
                    count++;
                }
            }
 
            return count;
        }

        public int CountBySpecies (LaborSpecies species)
        {
            int count = 0;
 
            for (int i = 0; i < _units.Count; i++)
            {
                if (_units[i].Species == species)
                {
                    count++;
                }
            }
 
            return count;
        }

        public int CountIdle()
        {
            int count = 0;
 
            for (int i = 0; i < _units.Count; i++)
            {
                if (_units[i].IsIdle)
                {
                    count++;
                }
            }
 
            return count;
        }

        public LaborUnit FindIdleLabor()
        {
            for (int i = 0;i < _units.Count;i++)
            {
                if (_units[i].IsIdle)
                {
                    return _units[i];
                }
            }
            Debug.LogWarning($"No labor is ready");
            return null;
        }

        public void Register (LaborUnit unit)
        {
            if (unit == null || _units.Contains(unit))
            {
                return;
            }

            _units.Add(unit);
        }

        public void Unregister (LaborUnit unit)
        {
            if (unit == null )
            {
                return;
            }

            _units.Remove(unit);
        }

        public void AssignJob (LaborUnit unit, JobType job)
        {
            if( unit == null)
            {
                return;
            }

            unit.SetAssignedJob(job);
        }

        public void ClearJob (LaborUnit unit)
        {
            if( unit == null)
            {
                return;
            } 

            unit.ClearAssignedJob();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
 
            _instance = this;
        }
 
        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

    }

}

