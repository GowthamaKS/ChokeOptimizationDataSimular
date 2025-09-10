namespace ChokeOptimizationDataGenrator.Models
{
    public class RangeSet
    {
        public (double Min, double Max) ChokePosition { get; set; }
        public (double Min, double Max) WellHeadPressure { get; set; }
        public (double Min, double Max) WellHeadTemperature { get; set; }
        public (double Min, double Max) OilRate { get; set; }
        public string Status { get; set; }
    }
}
