using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Labor
{
    public class LaborJobQueue
    {
        private const float k_AssignRetryMinutes = 1f;

        private readonly LaborManager _manager;
        private readonly List<LaborJob> _jobs = new List<LaborJob>();
        private readonly Dictionary<LaborJob, float> _retryTimers = new Dictionary<LaborJob, float>();

        // Reused when picking a worker
        private readonly List<LaborUnit> _candidates = new List<LaborUnit>();

        public LaborJobQueue(LaborManager manager)
        {
            _manager = manager;
        }

        public IReadOnlyList<LaborJob> Jobs => _jobs;

        public void Enqueue(LaborJob job)
        {
            if (job == null || _jobs.Contains(job)) return;

            _jobs.Add(job);
        }

        // Frees the worker and drops the job
        public void Cancel(LaborJob job)
        {
            if (job == null || job.IsFinished) return;

            ReleaseWorker(job);
            job.Cancel();
            job.OnCancelled?.Invoke(job);
        }

        // Get Labor job
        public LaborJob GetJobOf(LaborUnit unit)
        {
            for (int i = 0; i < _jobs.Count; i++)
            {
                if (!_jobs[i].IsFinished && _jobs[i].Worker == unit) return _jobs[i];
            }

            return null;
        }

        // Labor is gone
        public void OnWorkerRemoved(LaborUnit unit)
        {
            LaborJob job = GetJobOf(unit);
            if (job == null) return;

            ReleaseWorker(job);
            job.Unassign();
        }

        public void RequeueJobOf(LaborUnit unit) => OnWorkerRemoved(unit);

        public void UpdateJobs(float deltaGameMinutes)
        {
            int count = _jobs.Count;

            for (int i = 0; i < count; i++)
            {
                LaborJob job = _jobs[i];
                if (job.IsFinished) continue;

                if (!job.CheckValid())
                {
                    Cancel(job);
                    continue;
                }

                if (job.State == LaborJobState.Queued)
                {
                    TryAssign(job, deltaGameMinutes);
                    continue;
                }

                UpdateActive(job, deltaGameMinutes);
            }

            for (int i = _jobs.Count - 1; i >= 0; i--)
            {
                if (!_jobs[i].IsFinished) continue;

                _retryTimers.Remove(_jobs[i]);
                _jobs.RemoveAt(i);
            }
        }

        private void UpdateActive(LaborJob job, float deltaTime)
        {
            LaborUnit worker = job.Worker;

            if (worker == null)
            {
                job.Unassign();
                return;
            }

            if (!IsReadyToWork(job, worker.Movement)) return;

            float multiplier = LaborManager.GetMultiplier(worker, job.Type);
            DoWork(job, worker, multiplier, deltaTime);
            FinishOrRelease(job, worker, multiplier);
        }

        // Walking, blocked or pushed off by water
        private bool IsReadyToWork(LaborJob job, LaborMovement movement)
        {
            if (movement.IsBlocked)
            {
                Requeue(job);
                return false;
            }

            if (job.State == LaborJobState.Walking)
            {
                // If cancel by anything, find someone again
                if (!movement.HasCommand)
                {
                    Requeue(job);
                    return false;
                }

                if (!movement.HasArrived) return false;

                job.StartWorking();
            }

            return !movement.IsEscapingWater && movement.HasArrived;
        }

        // Progress, energy and happiness for one frame of work
        private void DoWork(LaborJob job, LaborUnit worker, float multiplier, float deltaTime)
        {
            float speed = multiplier * _manager.GetHappinessMultiplier(worker);
            float work = Mathf.Min(deltaTime * speed, job.WorkAmount - job.WorkDone);
            float workShare = job.WorkAmount > 0f ? work / job.WorkAmount : 1f;

            // Minutes actually worked
            float workedMinutes = speed > 0f ? work / speed : deltaTime;

            bool atNight = _manager.IsNight;
            float energyMultiplier = atNight ? _manager.NightEnergyMultiplier : 1f;

            job.AddWork(work);
            worker.SpendEnergy(workShare * job.EnergyCost / multiplier * energyMultiplier);
            ApplyHappinessLoss(worker, atNight, workedMinutes);
        }

        private void ApplyHappinessLoss(LaborUnit worker, bool atNight, float workedMinutes)
        {
            float happinessLossPerHour = 0f;
            if (worker.EnergyZone == LaborEnergyZone.Overworked) happinessLossPerHour += _manager.OverworkHappinessLossPerHour;
            if (atNight) happinessLossPerHour += _manager.NightShiftHappinessLossPerHour;

            if (happinessLossPerHour <= 0f) return;

            float loss = happinessLossPerHour / 100f * workedMinutes / 60f;
            worker.SetHappiness(worker.Happiness - loss);
        }

        private static void FinishOrRelease(LaborJob job, LaborUnit worker, float multiplier)
        {
            if (job.WorkDone >= job.WorkAmount)
            {
                ReleaseWorker(job);
                job.Finish();
                job.OnCompleted?.Invoke(job, multiplier);
                return;
            }

            // Out of energy before the end
            if (!worker.CanWork) Requeue(job);
        }

        // Free the worker, the job goes back to the queue
        private static void Requeue(LaborJob job)
        {
            ReleaseWorker(job);
            job.Unassign();
        }

        // Best idle labor first
        private void TryAssign(LaborJob job, float deltaTime)
        {
            if (_manager.IsAsleepForJobs) return;

            if (_retryTimers.TryGetValue(job, out float timer) && timer > 0f)
            {
                _retryTimers[job] = timer - deltaTime;
                return;
            }

            // no Exhausted, Normal before Overworked, best stat first
            _manager.GetIdleWorkers(job.Type, _candidates);

            for (int i = 0; i < _candidates.Count; i++)
            {
                LaborUnit unit = _candidates[i];

                if (!unit.Movement.MoveToArea(job.TargetArea, job.StopNextToTarget)) continue;

                _manager.Schedule.Wake(unit);
                unit.SetAssignedJob(job.Type);
                job.Assign(unit);
                _retryTimers.Remove(job);
                return;
            }

            _retryTimers[job] = k_AssignRetryMinutes;
        }

        private static void ReleaseWorker(LaborJob job)
        {
            LaborUnit worker = job.Worker;
            if (worker == null) return;

            worker.ClearAssignedJob();
            worker.Movement.Stop();
        }
    }
}
