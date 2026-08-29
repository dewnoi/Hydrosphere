using WaterCity.Utility;

namespace WaterCity.Structures
{
    /*  Only Produce, we seperate produce from consume
        Imagine a house, what would house consume in order to produce Fullfillment meter?
    */
    public interface IProducer
    {
        ResourceType OutputType { get; }
    }
}