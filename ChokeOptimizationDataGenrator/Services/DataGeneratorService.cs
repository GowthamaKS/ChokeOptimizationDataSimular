using ChokeOptimizationDataGenrator.Models;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Tasks;

namespace ChokeOptimizationDataGenrator.Services
{
    public class DataGeneratorService
    {
        private readonly ConcurrentDictionary<int, int?> _deviceStatuses = new ConcurrentDictionary<int, int?>();
        private readonly Dictionary<int, RangeSet> _ranges;
        private readonly Random _rnd = new Random();
        private readonly string _jsonFilePath = "eventlogs.json";
        private int _idCounter = 1;
        private const int MaxDeviceId = 39999;

        public DataGeneratorService()
        {
            _ranges = new Dictionary<int, RangeSet>
            {
                [2] = new RangeSet
                {
                    ChokePosition = (20, 60),
                    WellHeadPressure = (700, 1300),
                    WellHeadTemperature = (5, 95),
                    OilRate = (200, 1500),
                    Status = "Schedule maintenance"
                },
                [3] = new RangeSet
                {
                    ChokePosition = (0, 30),
                    WellHeadPressure = (400, 700),
                    WellHeadTemperature = (-20, 10),
                    OilRate = (0, 300),
                    Status = "Immediate shutdown / alert"
                }
            };

            for (int i = 1; i <= MaxDeviceId; i++)
            {
                _deviceStatuses[i] = null;
            }

            if (!File.Exists(_jsonFilePath))
            {
                File.WriteAllText(_jsonFilePath, "[]");
            }
        }

        public async IAsyncEnumerable<EventLog> GenerateDataAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                int deviceId = _rnd.Next(1, MaxDeviceId + 1);
                int leakLevel = WeightedRandom(_rnd, new[] { 75, 25 }); // 75% Schedule maintenance, 25% Immediate shutdown / alert
                int? currentStatus = _deviceStatuses[deviceId];

                if (leakLevel == currentStatus)
                {
                    await Task.Delay(1000, ct);
                    continue;
                }

                _deviceStatuses[deviceId] = leakLevel;
                var vals = _ranges[leakLevel + 2]; // Adjust index to map 0->2, 1->3

                var log = new EventLog
                {
                    Id = Interlocked.Increment(ref _idCounter),
                    DeviceId = deviceId,
                    Timestamp = DateTime.UtcNow,
                    ChokePosition = $"{RandomInRange(_rnd, vals.ChokePosition)}%",
                    WellHeadPressure = $"{RandomInRange(_rnd, vals.WellHeadPressure)} psi",
                    WellHeadTemperature = $"{RandomInRange(_rnd, vals.WellHeadTemperature)}°C",
                    OilRate = $"{RandomInRange(_rnd, vals.OilRate)} bbl/day",
                    LeakDetected = true, // Always true since leakLevel >= 2
                    LeakLevel = leakLevel + 2, // Map to 2 or 3
                    Status = vals.Status
                };

                AppendToJsonFile(log);

                yield return log;

                await Task.Delay(1000, ct);
            }
        }

        private void AppendToJsonFile(EventLog log)
        {
            lock (_jsonFilePath)
            {
                var jsonContent = File.ReadAllText(_jsonFilePath);
                var logs = JsonSerializer.Deserialize<List<EventLog>>(jsonContent) ?? new List<EventLog>();
                logs.Add(log);
                var options = new JsonSerializerOptions { WriteIndented = true };
                File.WriteAllText(_jsonFilePath, JsonSerializer.Serialize(logs, options));
            }
        }

        private static double RandomInRange(Random rnd, (double Min, double Max) range)
        {
            return Math.Round(rnd.NextDouble() * (range.Max - range.Min) + range.Min, 2);
        }

        private static int WeightedRandom(Random rnd, int[] weights)
        {
            int total = weights.Sum();
            int choice = rnd.Next(total);
            int sum = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                sum += weights[i];
                if (choice < sum)
                    return i;
            }
            return weights.Length - 1;
        }
    }
}