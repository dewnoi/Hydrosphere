using System;
using System.Collections.Generic;

namespace Hydrosphere.Utility
{
    // Job list and display name (beautiful)
    public static class Jobs
    {
        private static readonly Dictionary<JobType, string> NAMES =
            new Dictionary<JobType, string>
            {
                { JobType.Survey, "Survey" },
                { JobType.Farm, "Farm" },
                { JobType.Gather, "Gather" },
                { JobType.ChopWood, "Chop Wood" },
                { JobType.Dig, "Dig" },
                { JobType.Construct, "Construct" },
                { JobType.Craft, "Craft" },
                { JobType.Maintain, "Maintain" }
            };

        private const string MISSING_NAME = "Unknown Job";

        // For functioon want looping around jobs
        private static JobType[] allJobs;

        // Every real job for other file to read
        public static IReadOnlyList<JobType> All
        {
            get
            {
                BuildAllIfNeeded();
                return allJobs;
            }
        }

        // Pretty name for UI
        public static string GetName(JobType job)
        {
            if (NAMES.TryGetValue(job, out string name))
            {
                return name;
            }

            return MISSING_NAME;
        }

        private static void BuildAllIfNeeded()
        {
            if (allJobs != null)
            {
                return;
            }

            Array values = Enum.GetValues(typeof(JobType));
            List<JobType> jobs = new List<JobType>(values.Length);

            foreach (JobType job in values)
            {
                if (job == JobType.None)
                {
                    continue;
                }

                jobs.Add(job);
            }

            allJobs = jobs.ToArray();
        }
    }
}