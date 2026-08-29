using System.Collections.Generic;
using WaterCity.Utility;

namespace WaterCity.Structures
{
    public interface IConsumer
    {
        IReadOnlyList<ResourceAmount> Inputs { get; }
    }
}