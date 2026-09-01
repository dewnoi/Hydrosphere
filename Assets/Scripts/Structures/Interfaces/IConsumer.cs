using System.Collections.Generic;
using Hydrosphere.Utility;

namespace Hydrosphere.Structures
{
    public interface IConsumer
    {
        IReadOnlyList<ResourceAmount> Inputs { get; }
    }
}