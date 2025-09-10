//using ChokeOptimizationDataGenrator.Models;
//using Confluent.Kafka;
//using CsvHelper;
//using CsvHelper.Configuration;
//using Microsoft.Extensions.Configuration;
//using Microsoft.Extensions.Hosting;
//using Microsoft.Extensions.Logging;
//using System;
//using System.Collections.Concurrent;
//using System.Collections.Generic;
//using System.Globalization;
//using System.IO;
//using System.Linq;
//using System.Text.Json;
//using System.Threading;
//using System.Threading.Tasks;

//namespace ChokeOptimizationDataGenrator.Services
//{
//    public class KafkaProducerBackgroundService : BackgroundService
//    {
//        private readonly IConfiguration _configuration;
//        private readonly ILogger<KafkaProducerBackgroundService> _logger;
//        private readonly ProducerConfig _producerConfig;
//        private readonly string _topic;
//        private readonly string _csvFilePath = "eventlogs.csv";
//        private readonly Random _rnd = new Random();
//        private readonly ConcurrentDictionary<int, int?> _deviceStatuses = new ConcurrentDictionary<int, int?>();
//        private readonly Dictionary<int, RangeSet> _ranges;
//        private const int MaxDeviceId = 39999; 
//        private int _idCounter = 1; 

//        public KafkaProducerBackgroundService(
//            IConfiguration configuration,
//            ILogger<KafkaProducerBackgroundService> logger)
//        {
//            _configuration = configuration;
//            _logger = logger;
//            _producerConfig = new ProducerConfig { BootstrapServers = _configuration["Kafka:BootstrapServers"] };
//            _topic = _configuration["Kafka:Topic"];


//            _ranges = new Dictionary<int, RangeSet>
//            {
//                [0] = new RangeSet
//                {
//                    Pressure = (900, 1100),
//                    PressureDrop = (0.0, 0.5),
//                    Temperature = (30, 70),
//                    FlowRate = (80, 150),
//                    Vibration = (0.5, 3.0),
//                    CorrosionLevel = (0.02, 0.08),
//                    Status = "Normal"
//                },
//                [1] = new RangeSet
//                {
//                    Pressure = (750, 1250),
//                    PressureDrop = (0.5, 1.5),
//                    Temperature = (10, 85),
//                    FlowRate = (60, 180),
//                    Vibration = (3.1, 6.0),
//                    CorrosionLevel = (0.08, 0.15),
//                    Status = "Monitor"
//                },
//                [2] = new RangeSet
//                {
//                    Pressure = (700, 1300),
//                    PressureDrop = (1.5, 3.0),
//                    Temperature = (5, 95),
//                    FlowRate = (40, 220),
//                    Vibration = (6.1, 9.0),
//                    CorrosionLevel = (0.15, 0.3),
//                    Status = "Schedule maintenance"
//                },
//                [3] = new RangeSet
//                {
//                    Pressure = (400, 700),
//                    PressureDrop = (3.0, 8.0),
//                    Temperature = (-20, 10),
//                    FlowRate = (0, 50),
//                    Vibration = (9.1, 15.0),
//                    CorrosionLevel = (0.3, 0.6),
//                    Status = "Immediate shutdown / alert"
//                }
//            };

//            for (int i = 1; i <= MaxDeviceId; i++)
//            {
//                _deviceStatuses[i] = null;
//            }

//            if (!File.Exists(_csvFilePath))
//            {
//                using var writer = new StreamWriter(_csvFilePath);
//                using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);
//                csv.WriteHeader<EventLog>();
//                csv.NextRecord();
//            }
//        }

//        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
//        {
//            using var producer = new ProducerBuilder<Null, string>(_producerConfig).Build();

//            while (!stoppingToken.IsCancellationRequested)
//            {
//                int deviceId = _rnd.Next(1, MaxDeviceId + 1); 
//                int? currentStatus = _deviceStatuses[deviceId];
//                int leakLevel = WeightedRandom(_rnd, new[] { 60, 20, 15, 5 });

//                if (leakLevel == currentStatus)
//                {
//                    await Task.Delay(1000, stoppingToken);
//                    continue;
//                }

//                _deviceStatuses[deviceId] = leakLevel;
//                var vals = _ranges[leakLevel];

//                var log = new EventLog
//                {
//                    Id = Interlocked.Increment(ref _idCounter), 
//                    DeviceId = deviceId,
//                    EventTimestamp = DateTime.UtcNow,
//                    Pressure = RandomInRange(_rnd, vals.Pressure),
//                    PressureDrop = RandomInRange(_rnd, vals.PressureDrop),
//                    Temperature = RandomInRange(_rnd, vals.Temperature),
//                    FlowRate = (decimal?)RandomInRange(_rnd, vals.FlowRate),
//                    Vibration = RandomInRange(_rnd, vals.Vibration),
//                    CorrosionLevel = RandomInRange(_rnd, vals.CorrosionLevel).ToString("0.00"),
//                    LeakDetected = leakLevel > 0,
//                    LeakLevel = leakLevel,
//                    Status = vals.Status
//                };

//                string message = JsonSerializer.Serialize(log);
//                try
//                {
//                    var deliveryResult = await producer.ProduceAsync(_topic, new Message<Null, string> { Value = message });
//                    _logger.LogInformation($"Produced message to {_topic} [Partition: {deliveryResult.Partition}]");
//                }
//                catch (ProduceException<Null, string> ex)
//                {
//                    _logger.LogError($"Failed to produce message: {ex.Message}");
//                }

//                if (log.Status == "Schedule maintenance" || log.Status == "Immediate shutdown / alert")
//                {
//                    lock (_csvFilePath)
//                    {
//                        using var writer = new StreamWriter(_csvFilePath, true);
//                        using var csv = new CsvWriter(writer, new CsvConfiguration(CultureInfo.InvariantCulture) { HasHeaderRecord = false });
//                        csv.WriteRecord(log);
//                        csv.NextRecord();
//                    }
//                }

//                await Task.Delay(1000, stoppingToken); 
//            }
//        }

//        private static double RandomInRange(Random rnd, (double Min, double Max) range)
//        {
//            return Math.Round(rnd.NextDouble() * (range.Max - range.Min) + range.Min, 2);
//        }

//        private static int WeightedRandom(Random rnd, int[] weights)
//        {
//            int total = weights.Sum();
//            int choice = rnd.Next(total);
//            int sum = 0;
//            for (int i = 0; i < weights.Length; i++)
//            {
//                sum += weights[i];
//                if (choice < sum)
//                    return i;
//            }
//            return weights.Length - 1;
//        }
//    }
//}