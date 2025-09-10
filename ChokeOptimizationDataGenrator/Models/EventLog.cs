// Models/EventLog.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ChokeOptimizationDataGenrator.Models
{
    public class EventLog
    {
        public int Id { get; set; }
        public int DeviceId { get; set; }
        public DateTime Timestamp { get; set; }
        public string ChokePosition { get; set; } // Includes "%" unit
        public string WellHeadPressure { get; set; } // Includes "psi" unit
        public string WellHeadTemperature { get; set; } // Includes "°C" unit
        public string OilRate { get; set; } // Includes "bbl/day" unit
        public bool LeakDetected { get; set; }
        public int LeakLevel { get; set; }
        public string Status { get; set; }
    }
}